using System.Data;
using System.Globalization;
using System.Text.Json;
using HMWSSB_Works_Management_API.IRepository;

namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>
    /// Calls a consolidated procedure (CALL ... with a refcursor) and reads its envelope
    ///   { "statusCode": 200, "errorMessage": null, "data": { ... } }
    /// Same method as LifecycleProcedureClient in the MDMS API. The data is returned
    /// unchanged as JSON (no renaming of keys), because the works data is the web app's own shape.
    /// </summary>
    public sealed class WorksProcedureClient
    {
        private readonly IDatabaseConnectionHelperRepository _repository;

        public WorksProcedureClient(IDatabaseConnectionHelperRepository repository) => _repository = repository;

        public async Task<JsonElement> CallAsync(
            ProcedureDefinition procedure,
            string action,
            int? userId,
            string? actor,
            string? role,
            string payloadJson)
        {
            DataSet result = await _repository.ExecuteProcedureWithRefCursorsAsync(procedure, new
            {
                p_action = action,
                p_user_id = userId,
                p_actor = actor ?? string.Empty,
                p_role = role ?? string.Empty,
                p_payload = string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson
            });

            if (result.Tables.Count == 0 || result.Tables[0].Rows.Count == 0 || !result.Tables[0].Columns.Contains("result"))
                throw new InvalidOperationException($"Procedure {procedure.ProcedureName} returned no result cursor row.");

            return ReadEnvelope(procedure, CellJson(result.Tables[0].Rows[0]["result"]));
        }

        private static string CellJson(object cell) => cell switch
        {
            JsonDocument document => document.RootElement.GetRawText(),
            JsonElement element => element.GetRawText(),
            _ => Convert.ToString(cell, CultureInfo.InvariantCulture) ?? string.Empty
        };

        private static JsonElement ReadEnvelope(ProcedureDefinition procedure, string json)
        {
            using JsonDocument parsed = JsonDocument.Parse(json);
            JsonElement root = parsed.RootElement;

            int status = root.TryGetProperty("statusCode", out JsonElement statusNode) && statusNode.TryGetInt32(out int code)
                ? code : 500;
            if (status < 200 || status >= 300)
            {
                string? message = root.TryGetProperty("errorMessage", out JsonElement messageNode) && messageNode.ValueKind == JsonValueKind.String
                    ? messageNode.GetString() : null;
                throw new ApiException(status, message ?? "The Works procedure rejected the request.");
            }
            if (!root.TryGetProperty("data", out JsonElement data))
                throw new InvalidOperationException($"Procedure {procedure.ProcedureName} returned no data envelope.");

            // Clone so the value lives on after the JsonDocument is disposed.
            return data.Clone();
        }
    }
}
