namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>
    /// Logs an exception on the server and returns null, so the browser only sees a
    /// friendly message (never SQL text, table names or connection details).
    /// </summary>
    public static class ErrorLog
    {
        private static ILogger? _logger;

        public static void Configure(ILoggerFactory factory) =>
            _logger = factory.CreateLogger("HMWSSB_Works_Management_API");

        public static string? Write(Exception ex)
        {
            _logger?.LogError(ex, "Unhandled API error");
            return null;
        }
    }
}
