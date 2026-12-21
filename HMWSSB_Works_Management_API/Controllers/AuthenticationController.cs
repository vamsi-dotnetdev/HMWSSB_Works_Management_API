using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using HMWSSB_Works_Management_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [Route("api/[controller]")]
    public class AuthenticationController : ControllerBase
    {
        private const string BadCredentials = "Invalid user ID or password";

        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly JwtService _jwtService;

        public AuthenticationController(IUserRepository userRepository, IRoleRepository roleRepository, JwtService jwtService)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _jwtService = jwtService;
        }

        /// <summary>Rows for this user ID whose password matches and that are active.</summary>
        private async Task<List<UserResult>> AuthenticateAsync(string username, string password)
        {
            var candidates = await _userRepository.GetLoginCandidatesAsync(username);
            var verified = new List<UserResult>();
            foreach (var c in candidates)
            {
                // Always run the hash check (even for inactive rows) so timing does not reveal status.
                var ok = PasswordHasher.Verify(c.Password, password);
                if (ok && string.Equals(c.Status, "active", StringComparison.OrdinalIgnoreCase))
                    verified.Add(c);
            }
            return verified;
        }

        private string Ip => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "web";

        private async Task LoginAudit(string? who, string action, string? reason)
        {
            try
            {
                var name = (who ?? "").Trim();
                if (name.Length > 60) name = name[..60];
                await _userRepository.AuditAsync("Login", name, action, name, reason, Ip);
            }
            catch (Exception ex) { ErrorLog.Write(ex); }
        }

        private async Task<IActionResult> IssueSessionAsync(UserResult user)
        {
            var menus = await _roleRepository.GetMenusByRoleId(user.Role.Id);
            string token = _jwtService.GenerateAccessToken(user.Id, user.Username, user.Role.Id, user.Role.Key, user.Role.Name, user.Place);

            await _userRepository.MarkLoginAsync(user.Id);
            await LoginAudit(user.Username, "login", $"role {user.Role.Key}");

            return Ok(new ApiResponse<object>
            {
                Status = true,
                Message = "Login successful",
                Data = new
                {
                    RequiresRoleSelection = false,
                    Token = token,
                    User = new
                    {
                        Id = user.Id,
                        Username = user.Username,
                        FullName = user.FullName,
                        Place = user.Place,
                        RoleId = user.Role.Id,
                        RoleKey = user.Role.Key,
                        RoleName = user.Role.Name
                    },
                    Menus = menus
                }
            });
        }

        /// <summary>
        /// Login with user ID + password in the body. Always returns the token.
        /// Optional ?roleKey=GM picks the role when the user has more than one; without it the first role is used.
        /// </summary>
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestModel loginRequest, [FromQuery] string? roleKey = null)
        {
            if (loginRequest == null || string.IsNullOrWhiteSpace(loginRequest.Username) || string.IsNullOrWhiteSpace(loginRequest.Password))
                return BadRequest(new ApiResponse<object> { Status = false, Message = "User ID and password are required" });

            try
            {
                var rows = await AuthenticateAsync(loginRequest.Username, loginRequest.Password);

                // Same message for unknown user, wrong password and inactive account.
                if (rows.Count == 0)
                {
                    await LoginAudit(loginRequest.Username, "login-failed", "invalid credentials or inactive account");
                    return Unauthorized(new ApiResponse<object> { Status = false, Message = BadCredentials });
                }

                // Token straight from Login:
                //  - roleKey given (?roleKey=GM)  -> that role (must be held by this user)
                //  - no roleKey                   -> the user's first role
                var chosen = rows[0];
                if (!string.IsNullOrWhiteSpace(roleKey))
                {
                    var match = rows.FirstOrDefault(r => string.Equals(r.Role.Key, roleKey.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (match == null)
                    {
                        await LoginAudit(loginRequest.Username, "login-failed", "role " + roleKey + " not held");
                        return Unauthorized(new ApiResponse<object> { Status = false, Message = "This user ID does not have the selected role" });
                    }
                    chosen = match;
                }

                return await IssueSessionAsync(chosen);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ApiResponse<object>
                {
                    Status = false,
                    Message = "An internal server error occurred during login",
                    Error = ErrorLog.Write(ex)
                });
            }
        }
    }
}