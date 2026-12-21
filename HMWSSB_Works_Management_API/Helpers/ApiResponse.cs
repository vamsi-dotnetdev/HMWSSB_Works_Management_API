namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>Every API answer has this shape: { status, message, data, error }.</summary>
    public class ApiResponse<T>
    {
        public bool Status { get; set; }

        public string Message { get; set; } = string.Empty;

        public T? Data { get; set; }

        public string? Error { get; set; }
    }
}
