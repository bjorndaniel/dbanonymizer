namespace DBAnonymizer
{
    public class AnonymizerService
    {
        private const int BulkCopyBatchSize = 10_000;

        private const string ColumnsQuery = @"SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH,
                    CAST(ISNULL(COLUMNPROPERTY(OBJECT_ID(QUOTENAME(TABLE_SCHEMA) + '.' + QUOTENAME(TABLE_NAME)), COLUMN_NAME, 'IsComputed'), 0) AS bit)
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table
                ORDER BY ORDINAL_POSITION;";

        private readonly MessageService _messageService;

        public AnonymizerService(MessageService messageService)
        {
            _messageService = messageService;
        }

        /// <summary>Creates the generator for each run. Tests can replace it to get repeatable data.</summary>
        public Func<FakePersonGenerator> GeneratorFactory { get; init; } = () => new FakePersonGenerator();

        public async Task<IEnumerable<string>> ConnectToDatabase(string connectionString)
        {
            try
            {
                if (string.IsNullOrEmpty(connectionString))
                {
                    _messageService.SendMessage("Invalid connection string");
                    return new List<string>();
                }
                _messageService.SendMessage("Connecting...");
                DataTable table;
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync().ConfigureAwait(false);
                    _messageService.SendMessage($"Connected to {connection.Database}");
                    table = await connection.GetSchemaAsync("Tables", restrictionValues: new string[] { null!, null!, null!, "BASE TABLE" }).ConfigureAwait(false);
                }
                var result = new List<string>();
                foreach (DataRow row in table.Rows)
                {
                    result.Add($"{row["TABLE_SCHEMA"]?.ToString() ?? ""}.{row["TABLE_NAME"]?.ToString() ?? ""}");
                }
                return result;
            }
            catch (Exception e)
            {
                _messageService.SendMessage($"Could not connect: {e.Message}");
            }
            return new List<string>();
        }

        /// <summary>
        /// Replaces the values for all columns in the list. Each table is updated with one
        /// set-based UPDATE, and all tables run in a single transaction, so either every
        /// change is saved or none is.
        /// </summary>
        /// <returns>true if the replacements were committed, otherwise false.</returns>
        public async Task<bool> ExecuteReplace(IReadOnlyList<ReplaceObject> replaceObjects, string connectionString, CancellationToken cancellationToken = default)
        {
            if (replaceObjects == null || replaceObjects.Count == 0)
            {
                _messageService.SendMessage("Nothing to replace!");
                return false;
            }

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            var columnsByTable = new Dictionary<string, IReadOnlyList<ColumnInfo>>(StringComparer.OrdinalIgnoreCase);
            foreach (var tableName in replaceObjects.Select(x => x.TableName).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                columnsByTable[tableName] = await GetColumnInfos(connection, tableName, cancellationToken).ConfigureAwait(false);
            }

            var (plans, warnings) = ReplacePlanner.CreatePlans(replaceObjects, columnsByTable);
            foreach (var warning in warnings)
            {
                _messageService.SendMessage(warning);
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
                foreach (var plan in plans)
                {
                    var rows = await AnonymizeTable(connection, transaction, plan, generator, cancellationToken).ConfigureAwait(false);
                    _messageService.SendMessage($"Anonymized {string.Join(", ", plan.Columns.Select(c => c.Column.Name))} in {plan.TableName} ({rows} rows).");
                }
                await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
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
            _messageService.SendMessage("Finished database replacements.");
            return true;
        }

        public async Task<IReadOnlyList<ColumnInfo>> GetColumns(string selectedTable, string connectionString)
        {
            _messageService.SendMessage("Connecting...");
            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync().ConfigureAwait(false);
                _messageService.SendMessage($"Fetching columns for table {selectedTable}");
                return await GetColumnInfos(connection, selectedTable, CancellationToken.None).ConfigureAwait(false);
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
            var before = "";
            var table = SqlHelper.QuoteTableName(selectedTable);
            var column = SqlHelper.QuoteName(selectedColumn);
            await using var connection = new SqlConnection(connectionString);
            using var command = new SqlCommand($"SELECT TOP 1 {column} FROM {table} WHERE {column} IS NOT NULL AND CAST({column} AS nvarchar(max)) <> ''", connection);
            await connection.OpenAsync().ConfigureAwait(false);
            using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            if (await reader.ReadAsync().ConfigureAwait(false))
            {
                before = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? "";
            }
            return (before, after);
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

        private async Task<long> AnonymizeTable(SqlConnection connection, SqlTransaction transaction, TablePlan plan, FakePersonGenerator generator, CancellationToken cancellationToken)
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

            if (rowCount > FakePersonGenerator.TestPersonalNumbers.Count && plan.FakeColumns.Any(c => c.ReplaceType == ReplaceTypes.PersonalNumber))
            {
                _messageService.SendMessage($"{plan.TableName} has more rows than there are test personal numbers ({FakePersonGenerator.TestPersonalNumbers.Count}), so some personal numbers will repeat.");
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
                foreach (var chunk in generator.Generate(rowCount).Chunk(BulkCopyBatchSize))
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

        private static async Task<IReadOnlyList<ColumnInfo>> GetColumnInfos(SqlConnection connection, string tableName, CancellationToken cancellationToken)
        {
            var (schema, table) = SqlHelper.SplitTableName(tableName);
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
