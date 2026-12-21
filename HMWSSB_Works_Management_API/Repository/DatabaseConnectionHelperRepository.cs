using System.Data;
using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using Npgsql;
using NpgsqlTypes;

namespace HMWSSB_Works_Management_API.Repository
{
    public class DatabaseConnectionHelperRepository : IDatabaseConnectionHelperRepository
    {
        private readonly string _connectionString;

        public DatabaseConnectionHelperRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not set in appsettings.json");
        }

        public async Task<DataTable> GetDetailsAsync(string query, List<NpgsqlParameter>? parameters = null)
        {
            var dt = new DataTable();

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(query, conn);
            if (parameters != null)
                cmd.Parameters.AddRange(parameters.ToArray());

            await using var reader = await cmd.ExecuteReaderAsync();
            dt.Load(reader);
            return dt;
        }

        public async Task<int> ExecuteNonQueryAsync(string query, List<NpgsqlParameter>? parameters = null)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(query, conn);
            if (parameters != null)
                cmd.Parameters.AddRange(parameters.ToArray());

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<object?> ExecuteScalarAsync(string query, List<NpgsqlParameter>? parameters = null)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(query, conn);
            if (parameters != null)
                cmd.Parameters.AddRange(parameters.ToArray());

            return await cmd.ExecuteScalarAsync();
        }

        // ================= REF CURSOR HANDLING =================

        public async Task<DataSet> ExecuteProcedureWithRefCursorsAsync(ProcedureDefinition procedure, object businessParameters)
        {
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.OpenAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Business parameters come from the properties of the object passed in
                var businessProps = businessParameters.GetType().GetProperties().ToList();

                var allParamNames = businessProps.Select(p => "@" + p.Name).ToList();
                for (int i = 1; i <= procedure.RefCursorCount; i++)
                    allParamNames.Add("@" + GenerateCursorName(i));

                string callSql = $"CALL {procedure.ProcedureName}({string.Join(", ", allParamNames)})";

                await using var cmd = new NpgsqlCommand(callSql, connection, transaction);

                foreach (var prop in businessProps)
                {
                    var value = prop.GetValue(businessParameters);
                    if (value == null && (prop.PropertyType == typeof(int?) || prop.PropertyType == typeof(int)))
                        cmd.Parameters.Add(new NpgsqlParameter(prop.Name, NpgsqlDbType.Integer) { Value = DBNull.Value });
                    else
                        cmd.Parameters.AddWithValue(prop.Name, value ?? DBNull.Value);
                }

                for (int i = 1; i <= procedure.RefCursorCount; i++)
                {
                    string cursorName = GenerateCursorName(i);
                    cmd.Parameters.Add(new NpgsqlParameter(cursorName, NpgsqlDbType.Refcursor)
                    {
                        Direction = ParameterDirection.InputOutput,
                        Value = cursorName
                    });
                }

                await cmd.ExecuteNonQueryAsync();

                var result = new DataSet();
                for (int i = 1; i <= procedure.RefCursorCount; i++)
                {
                    string cursorName = GenerateCursorName(i);

                    await using var fetchCmd = new NpgsqlCommand($"FETCH ALL IN \"{cursorName}\";", connection, transaction);
                    await using var reader = await fetchCmd.ExecuteReaderAsync();

                    var dt = new DataTable(i == 1 ? "Table" : $"Table{i - 1}");
                    dt.Load(reader);
                    result.Tables.Add(dt);
                }

                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // ================= HELPER =================

        private static string GenerateCursorName(int index)
        {
            return index switch
            {
                1 => "_result_one",
                2 => "_result_two",
                3 => "_result_three",
                4 => "_result_four",
                5 => "_result_five",
                _ => $"_result_{index}"
            };
        }

        public object ConvertDataSet(DataSet ds)
        {
            var result = new Dictionary<string, object>();

            foreach (DataTable table in ds.Tables)
            {
                var rows = new List<Dictionary<string, string?>>();
                foreach (DataRow row in table.Rows)
                {
                    var dict = new Dictionary<string, string?>();
                    foreach (DataColumn col in table.Columns)
                        dict[col.ColumnName] = row[col] == DBNull.Value ? null : row[col].ToString();
                    rows.Add(dict);
                }
                result[table.TableName] = rows;
            }

            return result;
        }
    }
}
