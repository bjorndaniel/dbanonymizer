namespace DBAnonymizer
{
    public sealed record ConnectResult(bool Connected, string Server, string Database, IReadOnlyList<string> Tables)
    {
        public static ConnectResult Failed { get; } = new(false, "", "", Array.Empty<string>());
    }

    public sealed record TablePreview(string TableName, long Rows, IReadOnlyList<string> Columns);

    /// <summary>What a run would do, worked out without changing anything.</summary>
    /// <param name="Error">Set when the run cannot start at all.</param>
    public sealed record ReplacePreview(
        IReadOnlyList<TablePreview> Tables,
        IReadOnlyList<SkippedEntry> Skipped,
        IReadOnlyList<string> Warnings,
        string? Error = null)
    {
        public long TotalRows => Tables.Sum(t => t.Rows);

        public static ReplacePreview Failed(string error) =>
            new(Array.Empty<TablePreview>(), Array.Empty<SkippedEntry>(), Array.Empty<string>(), error);
    }

    public class AnonymizerService
    {
        private const int BulkCopyBatchSize = 10_000;

        private const string ColumnsQuery = @"SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH,
                    CAST(ISNULL(COLUMNPROPERTY(OBJECT_ID(QUOTENAME(TABLE_SCHEMA) + '.' + QUOTENAME(TABLE_NAME)), COLUMN_NAME, 'IsComputed'), 0) AS bit)
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table
                ORDER BY ORDINAL_POSITION;";

        // Matches the whole "schema.table" name, so schema and table names that contain
        // dots still resolve. More than one row means the name is ambiguous.
        private const string TableQuery = @"SELECT s.name, t.name, CAST(t.is_memory_optimized AS bit),
                    CAST(CASE WHEN t.temporal_type = 2 THEN 1 ELSE 0 END AS bit),
                    t.is_tracked_by_cdc,
                    (SELECT COUNT(*) FROM sys.triggers AS tr WHERE tr.parent_id = t.object_id AND tr.is_disabled = 0),
                    CAST(CASE WHEN EXISTS (
                        SELECT 1 FROM sys.security_predicates AS sp
                        INNER JOIN sys.security_policies AS p ON p.object_id = sp.object_id
                        WHERE p.is_enabled = 1 AND sp.target_object_id = t.object_id) THEN 1 ELSE 0 END AS bit)
                FROM sys.tables AS t
                INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
                WHERE s.name + N'.' + t.name = @name;";

        private readonly MessageService _messageService;
        private readonly AnonymizerOptions _options;
        private readonly RunLimiter _runLimiter;
        private int _running;

        public AnonymizerService(MessageService messageService, IOptions<AnonymizerOptions> options, RunLimiter runLimiter)
        {
            _messageService = messageService;
            _options = options.Value;
            _runLimiter = runLimiter;
        }

        /// <summary>Creates the generator for each run. Tests can replace it to get repeatable data.</summary>
        public Func<FakePersonGenerator> GeneratorFactory { get; init; } = () => new FakePersonGenerator();

        public async Task<ConnectResult> ConnectToDatabase(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                _messageService.SendMessage("Invalid connection string");
                return ConnectResult.Failed;
            }
            try
            {
                _messageService.SendMessage("Connecting...");
                DataTable table;
                string server, database;
                await using (var connection = await OpenAsync(connectionString, CancellationToken.None).ConfigureAwait(false))
                {
                    server = connection.DataSource;
                    database = connection.Database;
                    _messageService.SendMessage($"Connected to {database} on {server}");
                    table = await connection.GetSchemaAsync("Tables", restrictionValues: new string[] { null!, null!, null!, "BASE TABLE" }).ConfigureAwait(false);
                }
                var tables = new List<string>();
                foreach (DataRow row in table.Rows)
                {
                    tables.Add($"{row["TABLE_SCHEMA"]?.ToString() ?? ""}.{row["TABLE_NAME"]?.ToString() ?? ""}");
                }
                return new ConnectResult(true, server, database, tables);
            }
            catch (ConnectionRejectedException e)
            {
                _messageService.SendMessage(e.Message);
            }
            catch (Exception e)
            {
                _messageService.SendMessage(ConnectionError(e));
            }
            return ConnectResult.Failed;
        }

        /// <summary>
        /// Works out what <see cref="ExecuteReplace"/> would do: the tables and row counts,
        /// the entries that would be skipped and any warnings. Nothing is changed.
        /// </summary>
        public async Task<ReplacePreview> PreviewReplace(IReadOnlyList<ReplaceObject> replaceObjects, string connectionString, CancellationToken cancellationToken = default)
        {
            if (replaceObjects == null || replaceObjects.Count == 0)
            {
                return ReplacePreview.Failed("Nothing to replace!");
            }
            try
            {
                await using var connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false);
                var (plans, skipped, warnings) = await LoadPlan(connection, replaceObjects, cancellationToken).ConfigureAwait(false);
                var tables = new List<TablePreview>();
                foreach (var plan in plans)
                {
                    // A timeout, so a table locked by someone else gives an error instead of an endless wait.
                    using var command = new SqlCommand(ReplaceSqlBuilder.Count(plan), connection) { CommandTimeout = 300 };
                    var rows = (long)(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);
                    tables.Add(new TablePreview(plan.TableName, rows, plan.Columns.Select(c => c.Column.Name).ToList()));
                }

                var allWarnings = warnings.ToList();
                var personalNumberRows = tables.Where((_, i) => plans[i].NeedsPersonalNumbers).Sum(t => t.Rows);
                if (personalNumberRows > FakePersonGenerator.TestPersonalNumbers.Count)
                {
                    allWarnings.Add($"{personalNumberRows} rows get a personal number, but there are only {FakePersonGenerator.TestPersonalNumbers.Count} test personal numbers, so some will repeat.");
                }

                var preview = new ReplacePreview(tables, skipped, allWarnings);
                if (_options.MaxRowsPerRun > 0 && preview.TotalRows > _options.MaxRowsPerRun)
                {
                    return preview with { Error = RowLimitMessage(preview.TotalRows) };
                }
                return preview;
            }
            catch (ConnectionRejectedException e)
            {
                return ReplacePreview.Failed(e.Message);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                return ReplacePreview.Failed($"Could not check the replace list: {e.Message}");
            }
        }

        /// <summary>
        /// Replaces the values for all columns in the list. Each table is updated with one
        /// set-based UPDATE, and all tables run in a single transaction, so either every
        /// change is saved or none is.
        /// </summary>
        /// <param name="allowSkipped">
        /// When false (the default), nothing runs if any entry would be skipped, because
        /// the real data in those columns would stay. Pass true once the user has seen
        /// the skipped entries (see <see cref="PreviewReplace"/>).
        /// </param>
        /// <returns>true if the replacements were committed, otherwise false.</returns>
        public async Task<bool> ExecuteReplace(IReadOnlyList<ReplaceObject> replaceObjects, string connectionString, CancellationToken cancellationToken = default, bool allowSkipped = false)
        {
            if (replaceObjects == null || replaceObjects.Count == 0)
            {
                _messageService.SendMessage("Nothing to replace!");
                return false;
            }
            if (Interlocked.Exchange(ref _running, 1) == 1)
            {
                _messageService.SendMessage("A run is already in progress.");
                return false;
            }
            try
            {
                if (!_runLimiter.TryEnter())
                {
                    _messageService.SendMessage("Too many anonymizations are running on this server right now. Try again in a minute, or run the application locally.");
                    return false;
                }
                try
                {
                    return await ExecuteCore(replaceObjects, connectionString, allowSkipped, cancellationToken).ConfigureAwait(false);
                }
                finally
                {
                    _runLimiter.Exit();
                }
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }

        private async Task<bool> ExecuteCore(IReadOnlyList<ReplaceObject> replaceObjects, string connectionString, bool allowSkipped, CancellationToken cancellationToken)
        {
            SqlConnection connection;
            try
            {
                connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false);
            }
            catch (ConnectionRejectedException e)
            {
                _messageService.SendMessage(e.Message);
                return false;
            }
            await using var _ = connection;

            var (plans, skipped, warnings) = await LoadPlan(connection, replaceObjects, cancellationToken).ConfigureAwait(false);
            foreach (var entry in skipped)
            {
                _messageService.SendMessage(entry.Message);
            }
            foreach (var warning in warnings)
            {
                _messageService.SendMessage(warning);
            }
            if (skipped.Count > 0 && !allowSkipped)
            {
                _messageService.SendMessage($"Nothing was changed: {skipped.Count} entries in the list can't be run, and their data would be left as it is. Fix or remove them first.");
                return false;
            }
            if (plans.Count == 0)
            {
                _messageService.SendMessage("Nothing to replace: none of the columns in the list can be anonymized.");
                return false;
            }

            var generator = GeneratorFactory();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                long totalRows = 0;
                foreach (var plan in plans)
                {
                    var rows = await AnonymizeTable(connection, transaction, plan, generator, totalRows, cancellationToken).ConfigureAwait(false);
                    totalRows += rows;
                    _messageService.SendMessage($"Anonymized {string.Join(", ", plan.Columns.Select(c => c.Column.Name))} in {plan.TableName} ({rows} rows).");
                }
            }
            catch (Exception e)
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                }
#pragma warning disable CA1031 // The original error is the one worth reporting.
                catch (Exception)
#pragma warning restore CA1031
                {
                    // A broken connection rolls the transaction back on the server anyway.
                }
                _messageService.SendMessage(e is OperationCanceledException
                    ? "Cancelled, all changes were rolled back."
                    : $"An error occurred, all changes were rolled back: {e.Message}");
                return false;
            }

            try
            {
                await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                // The commit may have reached the server before the error (for example when
                // the connection drops), so whether the changes were saved is not known.
                _messageService.SendMessage($"The commit failed: {e.Message} The changes may or may not have been saved. Check the database before you run again.");
                return false;
            }
            _messageService.SendMessage("Finished database replacements.");
            return true;
        }

        public async Task<IReadOnlyList<ColumnInfo>> GetColumns(string selectedTable, string connectionString)
        {
            _messageService.SendMessage("Connecting...");
            try
            {
                await using var connection = await OpenAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
                _messageService.SendMessage($"Fetching columns for table {selectedTable}");
                var schema = await GetTableSchema(connection, selectedTable, CancellationToken.None).ConfigureAwait(false);
                if (schema.IsAmbiguous)
                {
                    _messageService.SendMessage($"The name {selectedTable} matches more than one table.");
                }
                return schema.Columns;
            }
            catch (Exception e)
            {
                _messageService.SendMessage($"Could not fetch columns: {e.Message}");
            }
            return Array.Empty<ColumnInfo>();
        }

        public async Task<(string before, string after)> ShowExample(string selectedReplaceType, string selectedColumn, string selectedTable, string connectionString)
        {
            var after = ReplaceTypes.GetValue(selectedReplaceType, GeneratorFactory().Next()) ?? "";
            await using var connection = await OpenAsync(connectionString, CancellationToken.None).ConfigureAwait(false);
            var schema = await GetTableSchema(connection, selectedTable, CancellationToken.None).ConfigureAwait(false);
            var columnInfo = schema.Columns.FirstOrDefault(c => c.Name == selectedColumn);
            if (schema.SqlName == null || columnInfo == null)
            {
                return ("", after);
            }
            using var command = new SqlCommand(ReplaceSqlBuilder.SelectExample(schema.SqlName, columnInfo), connection) { CommandTimeout = 30 };
            using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            var before = await reader.ReadAsync().ConfigureAwait(false) ? FormatExample(reader.GetValue(0)) : "";
            return (before, after);
        }

        /// <summary>A current value as text for the preview. Binary values are shown as (the start of) their hex.</summary>
        public static string FormatExample(object value)
        {
            const int MaxBytes = 32;
            return value switch
            {
                DBNull => "",
                byte[] bytes => "0x" + Convert.ToHexString(bytes, 0, Math.Min(bytes.Length, MaxBytes)) + (bytes.Length > MaxBytes ? "..." : ""),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? ""
            };
        }

        /// <summary>The rows bulk copied into the temporary table: a row number plus one value per fake column.</summary>
        public static DataTable CreateFakeRows(TablePlan plan, IEnumerable<FakePerson> people, long firstRowNumber)
        {
            var table = new DataTable();
            table.Columns.Add("rn", typeof(long));
            foreach (var fakeColumn in plan.FakeColumns)
            {
                table.Columns.Add(fakeColumn.Name, typeof(string));
            }
            var rowNumber = firstRowNumber;
            foreach (var person in people)
            {
                var row = table.NewRow();
                row[0] = rowNumber++;
                for (var i = 0; i < plan.FakeColumns.Count; i++)
                {
                    row[i + 1] = ReplaceTypes.GetValue(plan.FakeColumns[i].ReplaceType, person) ?? "";
                }
                table.Rows.Add(row);
            }
            return table;
        }

        private async Task<long> AnonymizeTable(SqlConnection connection, SqlTransaction transaction, TablePlan plan, FakePersonGenerator generator, long rowsBefore, CancellationToken cancellationToken)
        {
            long rowCount;
            using (var countCommand = CreateCommand(connection, transaction, ReplaceSqlBuilder.LockAndCount(plan)))
            {
                rowCount = (long)(await countCommand.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) ?? 0L);
            }
            if (rowCount == 0)
            {
                return 0;
            }
            if (_options.MaxRowsPerRun > 0 && rowsBefore + rowCount > _options.MaxRowsPerRun)
            {
                throw new InvalidOperationException(RowLimitMessage(rowsBefore + rowCount));
            }

            var needsPersonalNumbers = plan.NeedsPersonalNumbers;
            if (needsPersonalNumbers && rowCount > generator.RemainingPersonalNumbers)
            {
                _messageService.SendMessage($"{plan.TableName} needs {rowCount} personal numbers, but only {generator.RemainingPersonalNumbers} unused test personal numbers are left, so some will repeat.");
            }
            _messageService.SendMessage($"Generating {rowCount} values for {plan.TableName}...");
            await ExecuteNonQuery(connection, transaction, ReplaceSqlBuilder.DropFakeTable() + ReplaceSqlBuilder.CreateFakeTable(plan), cancellationToken).ConfigureAwait(false);
            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction)
            {
                DestinationTableName = ReplaceSqlBuilder.FakeTable,
                BulkCopyTimeout = 0
            })
            {
                long nextRowNumber = 1;
                foreach (var chunk in generator.Generate(rowCount, needsPersonalNumbers).Chunk(BulkCopyBatchSize))
                {
                    using var rows = CreateFakeRows(plan, chunk, nextRowNumber);
                    await bulkCopy.WriteToServerAsync(rows, cancellationToken).ConfigureAwait(false);
                    nextRowNumber += chunk.Length;
                }
            }

            _messageService.SendMessage($"Updating {plan.TableName}...");
            await ExecuteNonQuery(connection, transaction, ReplaceSqlBuilder.BuildUpdate(plan), cancellationToken).ConfigureAwait(false);
            await ExecuteNonQuery(connection, transaction, ReplaceSqlBuilder.DropFakeTable(), cancellationToken).ConfigureAwait(false);
            return rowCount;
        }

        private string RowLimitMessage(long rows) =>
            $"The run covers {rows} rows, but this server allows at most {_options.MaxRowsPerRun} rows per run. Run the application locally for larger databases.";

        /// <summary>Checks the connection string against the connection rules, then opens it.</summary>
        private async Task<SqlConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            var prepared = await ConnectionGuard.PrepareAsync(connectionString, _options, cancellationToken).ConfigureAwait(false);
            var connection = new SqlConnection(prepared);
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>
        /// On a restricted (public) server, connection errors are kept generic, so the app
        /// can't be used to find out which hosts and ports exist.
        /// </summary>
        private string ConnectionError(Exception e)
        {
            if (!_options.RestrictConnections || e is SqlException { Number: 18456 or 18487 or 18488 or 4060 or 4064 })
            {
                return $"Could not connect: {e.Message}";
            }
            return "Could not connect. Check the server name and connection string, and that the server accepts connections from the internet.";
        }

        private static async Task<ReplacePlanResult> LoadPlan(SqlConnection connection, IReadOnlyList<ReplaceObject> replaceObjects, CancellationToken cancellationToken)
        {
            var schemaByTable = new Dictionary<string, TableSchema>(StringComparer.Ordinal);
            foreach (var tableName in replaceObjects.Select(x => x.TableName).Distinct(StringComparer.Ordinal))
            {
                schemaByTable[tableName] = await GetTableSchema(connection, tableName, cancellationToken).ConfigureAwait(false);
            }
            return ReplacePlanner.CreatePlans(replaceObjects, schemaByTable);
        }

        private static async Task<TableSchema> GetTableSchema(SqlConnection connection, string tableName, CancellationToken cancellationToken)
        {
            using var command = new SqlCommand(TableQuery, connection);
            command.Parameters.AddWithValue("@name", tableName);
            var matches = new List<(string Schema, string Table, bool MemoryOptimized, bool Temporal, bool Cdc, int Triggers, bool RowLevelSecurity)>();
            using (var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    matches.Add((reader.GetString(0), reader.GetString(1), reader.GetBoolean(2), reader.GetBoolean(3), reader.GetBoolean(4), reader.GetInt32(5), reader.GetBoolean(6)));
                }
            }
            if (matches.Count == 0)
            {
                return TableSchema.NotFound;
            }
            if (matches.Count > 1)
            {
                return TableSchema.Ambiguous;
            }
            var match = matches[0];
            var columns = await GetColumnInfos(connection, match.Schema, match.Table, cancellationToken).ConfigureAwait(false);
            return new TableSchema(columns, match.RowLevelSecurity, match.MemoryOptimized, match.Temporal, match.Cdc, match.Triggers,
                SqlName: $"{SqlHelper.QuoteName(match.Schema)}.{SqlHelper.QuoteName(match.Table)}");
        }

        private static async Task<IReadOnlyList<ColumnInfo>> GetColumnInfos(SqlConnection connection, string schema, string table, CancellationToken cancellationToken)
        {
            using var command = new SqlCommand(ColumnsQuery, connection);
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@table", table);
            var result = new List<ColumnInfo>();
            using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(new ColumnInfo(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    reader.GetBoolean(3)));
            }
            return result;
        }

        /// <summary>Commands get no timeout: a large table can take far longer than the default 30 seconds.</summary>
        private static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction transaction, string sql) =>
            new(sql, connection, transaction) { CommandTimeout = 0 };

        private static async Task ExecuteNonQuery(SqlConnection connection, SqlTransaction transaction, string sql, CancellationToken cancellationToken)
        {
            using var command = CreateCommand(connection, transaction, sql);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
