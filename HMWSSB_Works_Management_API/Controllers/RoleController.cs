using HMWSSB_Works_Management_API.Helpers;
using HMWSSB_Works_Management_API.IRepository;
using Microsoft.AspNetCore.Mvc;

namespace HMWSSB_Works_Management_API.Controllers
{
    /// <summary>Roles and menus (read only). Any signed-in user can read them.</summary>
    [ApiController]
    [Route("api/[controller]")]
    public class RoleController : ModuleController
    {
        private readonly IRoleRepository _roles;

        public RoleController(IRoleRepository roles)
        {
            _roles = roles;
        }

        [HttpGet("GetRoles")]
        public async Task<IActionResult> GetRoles()
        {
            try
            {
                var roles = await _roles.GetAllRoles();
                return Ok2("Roles retrieved successfully", roles);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        [HttpGet("GetAllMenus")]
        public async Task<IActionResult> GetAllMenus()
        {
            try
            {
                var menus = await _roles.GetAllMenus();
                return Ok2("Menus retrieved successfully", menus);
            }
            catch (ApiException e) { return Fail(e.Code, e.Message); }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                return Fail(500, "Something went wrong. Please try again.");
            }
        }

        /// <summary>The menus of the signed-in user's role.</summary>
        [HttpGet("GetMyMenus")]
        public async Task<IActionResult> GetMyMenus()
        {
            try
            {
                var roleId = User.GetRoleId();
                if (roleId == null) return Fail(401, "Sign in again");

                var menus = await _roles.GetMenusByRoleId(roleId.Value);
                return Ok2("Menus retrieved successfully", menus);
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