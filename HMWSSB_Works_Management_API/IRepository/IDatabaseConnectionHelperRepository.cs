using System.Data;
using HMWSSB_Works_Management_API.Helpers;
using Npgsql;

namespace HMWSSB_Works_Management_API.IRepository
{
    public interface IDatabaseConnectionHelperRepository
    {
        /// <summary>Runs a SELECT and returns the rows. Errors are thrown.</summary>
        Task<DataTable> GetDetailsAsync(string query, List<NpgsqlParameter>? parameters = null);

        /// <summary>Runs INSERT / UPDATE / DELETE and returns the number of rows changed.</summary>
        Task<int> ExecuteNonQueryAsync(string query, List<NpgsqlParameter>? parameters = null);

        /// <summary>Runs a query and returns the first column of the first row.</summary>
        Task<object?> ExecuteScalarAsync(string query, List<NpgsqlParameter>? parameters = null);

        /// <summary>CALLs a procedure that returns refcursors, and reads every cursor into a table.</summary>
        Task<DataSet> ExecuteProcedureWithRefCursorsAsync(ProcedureDefinition procedure, object businessParameters);

        object ConvertDataSet(DataSet ds);
    }
}
