using System.Text.RegularExpressions;
using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using Microsoft.AspNetCore.Mvc;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.Controllers
{
    /// <summary>User master (Administration page). Only roles mapped to the "admin" menu can call it.</summary>
    [ApiController]
    [RequireMenu("admin")]
    [Route("api/[controller]")]
    public class UserController : ModuleController
    {
        private static readonly Regex UserIdRx = new(@"^[A-Za-z0-9][A-Za-z0-9._\-]{2,59}$", RegexOptions.Compiled);

        private readonly IUserRepository _users;
        private readonly IRoleRepository _roles;

        public UserController(IUserRepository users, IRoleRepository roles)
        {
            _users = users;
            _roles = roles;
        }

        [HttpGet("GetAllUsers")]
        public async Task<IActionResult> GetAllUsers()
        {
            try
            {
                var list = await _users.GetAllUsersAsync();
                return Ok2("Users retrieved successfully", list);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpPost("CreateUser")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            try
            {
                var name = request?.Name?.Trim() ?? "";
                if (!UserIdRx.IsMatch(name))
                    return Fail(400, "Enter a user ID of 3 to 60 letters, numbers, dots, dashes or underscores (e.g. mgr.habsiguda).");
                if (string.IsNullOrWhiteSpace(request!.RoleKey))
                    return Fail(400, "Select a role.");
                var policy = PasswordHasher.PolicyError(request.Password);
                if (policy != null) return Fail(400, policy);

                var role = await _roles.GetRoleByKey(request.RoleKey.Trim());
                if (role == null) return Fail(400, "The selected role does not exist.");
                if (await _users.UserExistsAsync(name, role.Id))
                    return Fail(400, "This user ID already exists with this role.");

                request.Name = name;
                var id = await _users.CreateUserAsync(request, role.Id, PasswordHasher.Hash(request.Password!), Actor);
                await _users.AuditAsync("User", name, "create", Actor, "role " + role.Key, "web");
                return Ok2("User added", new { UserId = id, Name = name, RoleKey = role.Key });
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpPost("UpdateUserStatus")]
        public async Task<IActionResult> UpdateUserStatus([FromBody] UpdateUserStatusRequest request)
        {
            try
            {
                var status = (request?.Status ?? "").Trim().ToLowerInvariant();
                if (request == null || request.UserId <= 0 || (status != "active" && status != "inactive"))
                    return Fail(400, "A valid user and status (active / inactive) are required.");
                if (request.UserId == User.GetUserId() && status == "inactive")
                    return Fail(400, "You cannot deactivate your own account.");

                var u = await _users.GetUserByIdAsync(request.UserId);
                if (u == null) return Fail(404, "User was not found.");

                await _users.UpdateStatusAsync(request.UserId, status);
                await _users.AuditAsync("User", u.Username, status == "active" ? "activate" : "deactivate", Actor, "role " + u.Role.Key, "web");
                return Ok2("User " + (status == "active" ? "activated" : "deactivated"), new { request.UserId, Status = status });
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            try
            {
                if (request == null || request.UserId <= 0) return Fail(400, "A valid user is required.");
                var policy = PasswordHasher.PolicyError(request.NewPassword);
                if (policy != null) return Fail(400, policy);

                var u = await _users.GetUserByIdAsync(request.UserId);
                if (u == null) return Fail(404, "User was not found.");

                await _users.SetPasswordByUsernameAsync(u.Username, PasswordHasher.Hash(request.NewPassword!));
                await _users.AuditAsync("User", u.Username, "password-reset", Actor, null, "web");
                return Ok2("Password reset");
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