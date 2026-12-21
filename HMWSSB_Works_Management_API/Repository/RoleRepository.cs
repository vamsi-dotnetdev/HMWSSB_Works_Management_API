using System.Data;
using HMWSSB_Works_Management_API.IRepository;
using Npgsql;
using NpgsqlTypes;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.Repository
{
    public class RoleRepository : IRoleRepository
    {
        private readonly IDatabaseConnectionHelperRepository _connectionHelperRepository;

        public RoleRepository(IDatabaseConnectionHelperRepository connectionHelperRepository)
        {
            _connectionHelperRepository = connectionHelperRepository;
        }

        private static Role ToRole(DataRow row) => new Role
        {
            Id = Convert.ToInt32(row["role_id"]),
            Key = row["role_key"].ToString() ?? "",
            Name = row["name"].ToString() ?? "",
            Description = row["description"] == DBNull.Value ? null : row["description"].ToString(),
            Permissions = row["permissions"] == DBNull.Value ? null : row["permissions"].ToString()
        };

        private static Menus ToMenu(DataRow row) => new Menus
        {
            MenuId = Convert.ToInt32(row["menu_id"]),
            SectionName = row["section_name"] == DBNull.Value ? null : row["section_name"].ToString(),
            MenuName = row["menu_name"]?.ToString(),
            Route = row["route"]?.ToString(),
            IconName = row["icon_name"] == DBNull.Value ? null : row["icon_name"].ToString(),
            DisplayOrder = row["display_order"] == DBNull.Value ? null : Convert.ToInt32(row["display_order"]),
            CanWrite = !row.Table.Columns.Contains("can_write") || row["can_write"] == DBNull.Value || Convert.ToBoolean(row["can_write"])
        };

        public async Task<List<Role>> GetAllRoles()
        {
            string query = "SELECT role_id, role_key, name, description, permissions FROM roles ORDER BY display_order, role_id";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query);
            return dt.Rows.Cast<DataRow>().Select(ToRole).ToList();
        }

        public async Task<Role?> GetRoleByKey(string roleKey)
        {
            string query = "SELECT role_id, role_key, name, description, permissions FROM roles WHERE role_key = @key";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query, new List<NpgsqlParameter> { new("@key", roleKey) });
            return dt.Rows.Count == 0 ? null : ToRole(dt.Rows[0]);
        }

        public async Task<List<Menus>> GetAllMenus()
        {
            string query = @"
                SELECT menu_id, section_name, menu_name, route, icon_name, display_order
                FROM menus
                ORDER BY display_order";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query);
            return dt.Rows.Cast<DataRow>().Select(ToMenu).ToList();
        }

        public async Task<List<Menus>> GetMenusByRoleId(int roleId)
        {
            string query = @"
                SELECT m.menu_id, m.section_name, m.menu_name, m.route, m.icon_name, m.display_order, rm.can_write
                FROM role_mapping rm
                JOIN menus m ON m.menu_id = rm.menu_id
                WHERE rm.role_id = @roleId
                ORDER BY m.display_order";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query, new List<NpgsqlParameter> { new("@roleId", roleId) });
            return dt.Rows.Cast<DataRow>().Select(ToMenu).ToList();
        }

        public async Task<(bool Has, bool CanWrite)> RoleMenuAccessAsync(int roleId, string[] routes)
        {
            string query = @"
                SELECT bool_or(rm.can_write) AS can_write, count(*) AS n
                FROM role_mapping rm
                JOIN menus m ON m.menu_id = rm.menu_id
                WHERE rm.role_id = @roleId AND m.route = ANY(@routes)";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query, new List<NpgsqlParameter>
            {
                new("@roleId", roleId),
                new("@routes", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = routes }
            });
            if (dt.Rows.Count == 0 || Convert.ToInt64(dt.Rows[0]["n"]) == 0) return (false, false);
            var canWrite = dt.Rows[0]["can_write"] != DBNull.Value && Convert.ToBoolean(dt.Rows[0]["can_write"]);
            return (true, canWrite);
        }
    }
}
