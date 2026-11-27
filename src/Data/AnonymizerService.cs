using System.Globalization;

namespace DBAnonymizer
{
    public class AnonymizerService
    {
        private const int UpdateBatchSize = 500;
        private readonly MessageService _messageService;
        private readonly IHttpClientFactory _clientFactory;
        private readonly Random _random;
        private string _randomUserUrl = "https://randomuser.me/api/";
        private readonly string _primaryKeyCommand = @"SELECT KU.COLUMN_NAME
                                                 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS AS TC
                                                 INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE AS KU
                                                     ON TC.CONSTRAINT_TYPE = 'PRIMARY KEY'
                                                     AND TC.CONSTRAINT_NAME = KU.CONSTRAINT_NAME
                                                     AND TC.CONSTRAINT_SCHEMA = KU.CONSTRAINT_SCHEMA
                                                 WHERE KU.TABLE_SCHEMA = @schema AND KU.TABLE_NAME = @table
                                                 ORDER BY KU.ORDINAL_POSITION;";
        public AnonymizerService(MessageService messageService, IHttpClientFactory clientFactory)
        {
            _messageService = messageService;
            _clientFactory = clientFactory;
            _random = new Random();
        }

        public async Task<IEnumerable<string>> ConnectToDatabase(string connectionString)
        {
            DataTable table = null!;
            try
            {
                if (string.IsNullOrEmpty(connectionString))
                {
                    _messageService.SendMessage("Invalid connection string");
                    return new List<string>();
                }
                _messageService.SendMessage("Connecting...");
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
                _messageService.SendMessage(e.ToString());
            }
            return new List<string>();
        }

        /// <summary>
        /// Replaces the values for all columns in the list. All updates run in a single
        /// transaction, so either every change is saved or none is.
        /// </summary>
        /// <returns>true if the replacements were committed, otherwise false.</returns>
        public async Task<bool> ExecuteReplace(List<ReplaceObject> replaceObjects, string connectionString)
        {
            var maxRowCount = 0;
            if (replaceObjects == null || !replaceObjects.Any())
            {
                _messageService.SendMessage("Nothing to replace!");
                return false;
            }
            foreach (var replacer in replaceObjects)
            {
                using (var connection = new SqlConnection(connectionString))
                using (var countCommand = new SqlCommand($"SELECT COUNT(*) FROM {replacer.TableNameToSql()}", connection))
                {
                    await connection.OpenAsync().ConfigureAwait(false);
                    var rows = (int)(await countCommand.ExecuteScalarAsync().ConfigureAwait(false) ?? 0);
                    if (maxRowCount < rows)
                    {
                        maxRowCount = rows;
                    }
                }
            }
            var names = new List<Person>();
            if (maxRowCount > 5000)
            {
                while (names.Count < maxRowCount)
                {
                    var batch = await GetNames(5000).ConfigureAwait(false);
                    if (!batch.Any())
                    {
                        break;
                    }
                    names.AddRange(batch);
                }
            }
            else
            {
                names = await GetNames(Math.Max(maxRowCount, 1)).ConfigureAwait(false);
            }
            if (!names.Any())
            {
                _messageService.SendMessage("COULD NOT CONTACT API, PLEASE TRY AGAIN!");
                return false;
            }
            var commands = new List<string>();
            foreach (var replacer in replaceObjects)
            {
                var pkColumns = await GetPrimaryKeyColumns(replacer.SchemaName, replacer.TableNameWithoutSchema, connectionString).ConfigureAwait(false);
                if (pkColumns.Count == 0)
                {
                    _messageService.SendMessage($"Skipping {replacer.TableName}.{replacer.ColumnName}: the table has no primary key.");
                    continue;
                }
                if (pkColumns.Count > 1)
                {
                    _messageService.SendMessage($"Skipping {replacer.TableName}.{replacer.ColumnName}: composite primary keys are not supported.");
                    continue;
                }
                var pkColumn = SqlHelper.QuoteName(pkColumns[0]);
                var column = replacer.ColumnNameToSql();
                var keepValues = replacer.ValuesToKeep
                    .Where(x => !string.IsNullOrEmpty(x.Value))
                    .Select(x => SqlHelper.QuoteString(x.Value))
                    .ToList();
                var toKeep = keepValues.Any()
                    ? $" AND ({column} IS NULL OR {column} NOT IN ({string.Join(",", keepValues)}))"
                    : string.Empty;

                // The counter restarts for every column, so columns in the same table
                // (e.g. first name and email) get values from the same random person per row.
                int counter = 0;
                _messageService.SendMessage($"Starting replacements for {replacer.ColumnName}");
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand($"SELECT {pkColumn} FROM {replacer.TableNameToSql()} WHERE 1=1{toKeep} ORDER BY {pkColumn}", connection))
                {
                    await connection.OpenAsync().ConfigureAwait(false);
                    using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                    while (await reader.ReadAsync().ConfigureAwait(false))
                    {
                        if (counter >= names.Count)
                        {
                            names.AddRange(await GetNames(200).ConfigureAwait(false));
                            if (counter >= names.Count)
                            {
                                _messageService.SendMessage("COULD NOT CONTACT API, PLEASE TRY AGAIN!");
                                return false;
                            }
                        }
                        var primaryKey = FormatSqlValue(reader.GetValue(0));
                        var newValue = GenerateValue(replacer.ReplaceType, names[counter]);
                        if (newValue == null)
                        {
                            break;
                        }
                        commands.Add($"UPDATE {replacer.TableNameToSql()} SET {column} = {SqlHelper.QuoteString(newValue)} WHERE {pkColumn} = {primaryKey}");
                        counter++;
                    }
                }
            }

            _messageService.SendMessage($"Running {commands.Count} updates...");
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                using var transaction = (SqlTransaction)await connection.BeginTransactionAsync().ConfigureAwait(false);
                try
                {
                    foreach (var batch in commands.Chunk(UpdateBatchSize))
                    {
                        using var replaceCommand = new SqlCommand(string.Join(";\n", batch), connection, transaction);
                        await replaceCommand.ExecuteNonQueryAsync().ConfigureAwait(false);
                    }
                    await transaction.CommitAsync().ConfigureAwait(false);
                }
                catch
                {
                    await transaction.RollbackAsync().ConfigureAwait(false);
                    _messageService.SendMessage("An error occurred, all changes were rolled back.");
                    throw;
                }
            }
            _messageService.SendMessage("Finished database replacements.");
            return true;
        }

        public async Task<IEnumerable<string>> GetColumns(string selectedTable, string connectionString)
        {
            _messageService.SendMessage("Connecting...");
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync().ConfigureAwait(false);
                    var parts = selectedTable.Split(".");
                    var columnRestrictions = new string[4];
                    if (parts.Length > 1)
                    {
                        columnRestrictions[1] = parts.First();
                    }
                    columnRestrictions[2] = parts.Last();
                    _messageService.SendMessage($"Fetching columns for table {selectedTable}");
                    var columns = await connection.GetSchemaAsync("Columns", columnRestrictions).ConfigureAwait(false);
                    var result = new List<string>();
                    foreach (DataRow row in columns.Rows)
                    {
                        result.Add(row["COLUMN_NAME"]?.ToString() ?? "");
                    }
                    return result;
                }
            }
            catch (Exception e)
            {
                _messageService.SendMessage(e.ToString());
            }
            return new List<string>();
        }

        public async Task<(string before, string after)> ShowExample(string selectedReplaceType, string selectedColumn, string selectedTable, string connectionString)
        {
            var names = await GetNames(1).ConfigureAwait(false);
            var before = "";
            if (!names.Any())
            {
                _messageService.SendMessage("COULD NOT CONTACT API, PLEASE TRY AGAIN!");
                return ("", "");
            }
            var after = GenerateValue(selectedReplaceType, names[0]) ?? "";

            var table = string.Join(".", selectedTable.Split(".").Select(SqlHelper.QuoteName));
            var column = SqlHelper.QuoteName(selectedColumn);
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand($"SELECT TOP 1 {column} FROM {table} WHERE {column} IS NOT NULL AND CAST({column} AS nvarchar(max)) <> ''", connection))
            {
                await connection.OpenAsync().ConfigureAwait(false);
                using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                {
                    before = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? "";
                }
            }
            return (before, after);
        }

        private string? GenerateValue(string replaceType, Person person) => replaceType switch
        {
            "Email" => $"{person.name.first}.{person.name.last}@nomail.com",
            "First name" => person.name.first,
            "Last name" => person.name.last,
            "First and last name" => $"{person.name.first} {person.name.last}",
            "Username" => person.login.username,
            "Phonenumber" => person.phone,
            "Personal number (yyyymmdd-xxxx)" => $"{person.dob.date:yyyyMMdd}-{_random.Next(0, 10000):D4}",
            "Firstname.Lastname" => $"{person.name.first}.{person.name.last}",
            _ => null
        };

        /// <summary>Formats a primary key value as a SQL literal.</summary>
        private static string FormatSqlValue(object value) => value switch
        {
            byte or short or int or long or decimal => Convert.ToString(value, CultureInfo.InvariantCulture)!,
            _ => SqlHelper.QuoteString(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "")
        };

        private async Task<List<string>> GetPrimaryKeyColumns(string schema, string tableName, string connectionString)
        {
            var result = new List<string>();
            using (var connection = new SqlConnection(connectionString))
            using (var primaryKeyCommand = new SqlCommand(_primaryKeyCommand, connection))
            {
                primaryKeyCommand.Parameters.AddWithValue("@schema", schema);
                primaryKeyCommand.Parameters.AddWithValue("@table", tableName);
                await connection.OpenAsync().ConfigureAwait(false);
                using var reader = await primaryKeyCommand.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    result.Add(reader.GetString(0));
                }
            }
            return result;
        }

        private async Task<List<Person>> GetNames(int rows)
        {
            var counter = 0;
            while (counter < 50)
            {
                try
                {
                    var client = _clientFactory.CreateClient();
                    var result = await client.GetAsync($"{_randomUserUrl}?results={rows}").ConfigureAwait(false);
                    if (result.IsSuccessStatusCode)
                    {
                        var content = await result.Content.ReadAsStringAsync().ConfigureAwait(false);
                        var options = new JsonSerializerOptions
                        {
                            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                        };
                        return JsonSerializer.Deserialize<RandomUserGeneratorResult>(content, options)?.results ?? new List<Person>();
                    }
                    else
                    {
                        counter++;
                        await Task.Delay(_random.Next(1000, 2000) * _random.Next(1, 3)).ConfigureAwait(false);
                    }
                }
#pragma warning disable CA1031 // Do not catch general exception types
                catch (Exception)
#pragma warning restore CA1031 // Do not catch general exception types
                {
                    counter++;
                }
            }
            return new List<Person>();
        }
    }
}
