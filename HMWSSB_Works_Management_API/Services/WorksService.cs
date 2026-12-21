using System.Text.Json;
using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using HMWSSB_Works_Management_API.Models;

namespace HMWSSB_Works_Management_API.Services
{
    /// <summary>
    /// Works data (proposals / estimates, approvals, tenders, agreements, execution, bills,
    /// rate requests, agencies and settings). All the logic is in the works_data procedure.
    /// </summary>
    public class WorksService
    {
        private readonly WorksProcedureClient _procedures;

        public WorksService(IDatabaseConnectionHelperRepository repository) => _procedures = new WorksProcedureClient(repository);

        private Task<JsonElement> Call(string action, int? userId, string? actor, string? role, string payloadJson) =>
            _procedures.CallAsync(DbProcedures.WORKS_DATA, action, userId, actor, role, payloadJson);

        private static string Json(object value) => JsonSerializer.Serialize(value);

        /// <summary>Everything the web app needs after login.</summary>
        public Task<JsonElement> Load(int userId, string actor, string role) =>
            Call("load", userId, actor, role, "{}");

        /// <summary>Saves the user's changes in one transaction; 409 when someone else changed the same record.</summary>
        public Task<JsonElement> Sync(int userId, string actor, string role, JsonElement changes) =>
            Call("sync", userId, actor, role, changes.GetRawText());

        public Task<JsonElement> ProposalList(ProposalListQuery q, int userId, string actor, string role) =>
            Call("proposal_list", userId, actor, role,
                 Json(new { search = q.Search, head = q.Head, step = q.Step, page = q.Page, pageSize = q.PageSize }));

        public Task<JsonElement> ProposalGet(string id, int userId, string actor, string role) =>
            Call("proposal_get", userId, actor, role, Json(new { id }));

        public Task<JsonElement> ProposalHistory(string id, int userId, string actor, string role) =>
            Call("proposal_history", userId, actor, role, Json(new { id }));

        /// <summary>Admin only: replace all works data with the sample data sent by the web app.</summary>
        public Task<JsonElement> Reset(int userId, string actor, string role, JsonElement sample) =>
            Call("reset", userId, actor, role, sample.GetRawText());
    }
}
