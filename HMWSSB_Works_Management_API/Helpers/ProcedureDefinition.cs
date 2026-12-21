namespace HMWSSB_Works_Management_API.Helpers
{
    public class ProcedureDefinition
    {
        public string ProcedureName { get; set; } = string.Empty;
        public int RefCursorCount { get; set; }
    }

    /// <summary>The stored procedures this API calls (see db/02_procedures.sql).</summary>
    public class DbProcedures
    {
        /// <summary>All works data: load, sync, proposal_list, proposal_get, proposal_history, reset.</summary>
        public static readonly ProcedureDefinition WORKS_DATA =
            new ProcedureDefinition
            {
                ProcedureName = "public.works_data",
                RefCursorCount = 1
            };
    }
}
