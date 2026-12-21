using System;
using System.Data;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.IRepository
{
    public interface IRoleRepository
    {
        Task<List<Role>> GetAllRoles();
        Task<Role?> GetRoleByKey(string roleKey);
        Task<List<Menus>> GetAllMenus();
        Task<List<Menus>> GetMenusByRoleId(int roleId);
        Task<(bool Has, bool CanWrite)> RoleMenuAccessAsync(int roleId, string[] routes);
    }
}
