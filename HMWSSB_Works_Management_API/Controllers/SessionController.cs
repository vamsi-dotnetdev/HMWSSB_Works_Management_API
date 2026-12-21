using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using HMWSSB_Works_Management_API.Services;
using Microsoft.AspNetCore.Mvc;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.Controllers
{
    /// <summary>The signed-in user's own session: refresh the token and change the password.</summary>
    [ApiController]
    [Route("api/session")]
    public class SessionController : ModuleController
    {
        private readonly IUserRepository _users;
        private readonly JwtService _jwt;

        public SessionController(IUserRepository users, JwtService jwt)
        {
            _users = users;
            _jwt = jwt;
        }

        /// <summary>Issues a new token for a still-valid session. Role and status are re-read from the database.</summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            try
            {
                var uid = User.GetUserId();
                if (uid == null) return Fail(401, "Sign in again");

                var u = await _users.GetUserByIdAsync(uid.Value);
                if (u == null || !string.Equals(u.Status, "active", StringComparison.OrdinalIgnoreCase))
                    return Fail(401, "This account is no longer active");

                var token = _jwt.GenerateAccessToken(u.Id, u.Username, u.Role.Id, u.Role.Key, u.Role.Name, u.Place);
                return Ok2("Session refreshed", new { token });
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        /// <summary>Changes the password of the signed-in user (for every role they hold).</summary>
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            try
            {
                var uid = User.GetUserId();
                if (uid == null) return Fail(401, "Sign in again");
                if (request == null || string.IsNullOrEmpty(request.CurrentPassword))
                    return Fail(400, "Enter your current password.");

                var policy = PasswordHasher.PolicyError(request.NewPassword);
                if (policy != null) return Fail(400, policy);

                var u = await _users.GetUserByIdAsync(uid.Value);
                if (u == null) return Fail(401, "Sign in again");
                if (!PasswordHasher.Verify(u.Password, request.CurrentPassword))
                    return Fail(400, "The current password is not correct.");

                await _users.SetPasswordByUsernameAsync(u.Username, PasswordHasher.Hash(request.NewPassword!));
                await _users.AuditAsync("User", u.Username, "password-changed", u.Username, null, "web");
                return Ok2("Password changed");
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }
    }
}