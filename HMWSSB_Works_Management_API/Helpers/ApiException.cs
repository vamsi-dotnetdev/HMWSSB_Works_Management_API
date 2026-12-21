using Microsoft.AspNetCore.Mvc;

namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>Expected failure with an HTTP code and a message that is safe to show the user.</summary>
    public sealed class ApiException : Exception
    {
        public int Code { get; }
        public ApiException(int code, string message) : base(message) => Code = code;
    }

    /// <summary>Base class for the module controllers: same Ok2 / Fail / Run helpers as the MDMS API.</summary>
    public abstract class ModuleController : ControllerBase
    {
        protected IActionResult Ok2(string message, object? data = null) =>
            Ok(new ApiResponse<object> { Status = true, Message = message, Data = data });

        protected IActionResult Fail(int code, string message) =>
            StatusCode(code, new ApiResponse<object> { Status = false, Message = message });

        /// <summary>Runs a unit of work; ApiException -> its code/message, anything else -> logged 500.</summary>
        protected async Task<IActionResult> Run(Func<Task<(string, object?)>> work)
        {
            try
            {
                var (message, data) = await work();
                return Ok2(message, data);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex) { ErrorLog.Write(ex); return Fail(500, "Something went wrong. Please try again."); }
        }

        /// <summary>Login user ID of the caller, used as "created by / updated by".</summary>
        protected string Actor => string.IsNullOrWhiteSpace(User.GetUsername()) ? "user-" + User.GetUserId() : User.GetUsername();
    }
}
