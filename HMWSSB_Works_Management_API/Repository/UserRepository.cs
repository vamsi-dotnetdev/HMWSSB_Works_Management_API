using System.Data;
using HMWSSB_Works_Management_API.IRepository;
using Npgsql;
using NpgsqlTypes;
using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly IDatabaseConnectionHelperRepository _connectionHelperRepository;

        public UserRepository(IDatabaseConnectionHelperRepository connectionHelperRepository)
        {
            _connectionHelperRepository = connectionHelperRepository;
        }

        private const string LoginSelect = @"
            SELECT u.user_id, u.name AS username, u.full_name, u.place, u.password_hash, u.status,
                   r.role_id, r.role_key, r.name AS role_name, r.description, r.permissions
            FROM users u
            JOIN roles r ON r.role_id = u.role_id";

        private static UserResult ToUserResult(DataRow row) => new UserResult
        {
            Id = Convert.ToInt32(row["user_id"]),
            Username = row["username"].ToString() ?? "",
            FullName = row["full_name"] == DBNull.Value ? null : row["full_name"].ToString(),
            Place = row["place"] == DBNull.Value ? null : row["place"].ToString(),
            Password = row["password_hash"] == DBNull.Value ? null : row["password_hash"].ToString(),
            Status = row["status"] == DBNull.Value ? null : row["status"].ToString(),
            Role = new Role
            {
                Id = Convert.ToInt32(row["role_id"]),
                Key = row["role_key"].ToString() ?? "",
                Name = row["role_name"].ToString() ?? "",
                Description = row["description"] == DBNull.Value ? null : row["description"].ToString(),
                Permissions = row["permissions"] == DBNull.Value ? null : row["permissions"].ToString()
            }
        };

        public async Task<List<UserResult>> GetLoginCandidatesAsync(string username)
        {
            string query = LoginSelect + " WHERE lower(u.name) = lower(@username) ORDER BY r.display_order, u.user_id";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query,
                new List<NpgsqlParameter> { new("@username", username.Trim()) });
            return dt.Rows.Cast<DataRow>().Select(ToUserResult).ToList();
        }

        public async Task<UserResult?> GetUserByIdAsync(int userId)
        {
            string query = LoginSelect + " WHERE u.user_id = @userId";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query,
                new List<NpgsqlParameter> { new("@userId", userId) });
            return dt.Rows.Count == 0 ? null : ToUserResult(dt.Rows[0]);
        }

        public async Task<List<UserListItem>> GetAllUsersAsync()
        {
            string query = @"
                SELECT u.user_id, u.name, u.full_name, u.email, u.place, u.status, u.created_at, u.last_login_at,
                       r.role_id, r.role_key, r.name AS role_name
                FROM users u
                JOIN roles r ON r.role_id = u.role_id
                ORDER BY r.display_order, u.name";
            var dt = await _connectionHelperRepository.GetDetailsAsync(query);
            return dt.Rows.Cast<DataRow>().Select(row => new UserListItem
            {
                UserId = Convert.ToInt32(row["user_id"]),
                Name = row["name"].ToString() ?? "",
                FullName = row["full_name"] == DBNull.Value ? null : row["full_name"].ToString(),
                Email = row["email"] == DBNull.Value ? null : row["email"].ToString(),
                Place = row["place"] == DBNull.Value ? null : row["place"].ToString(),
                Status = row["status"].ToString() ?? "active",
                CreatedAt = Convert.ToDateTime(row["created_at"]),
                LastLoginAt = row["last_login_at"] == DBNull.Value ? null : Convert.ToDateTime(row["last_login_at"]),
                RoleId = Convert.ToInt32(row["role_id"]),
                RoleKey = row["role_key"].ToString() ?? "",
                RoleName = row["role_name"].ToString() ?? ""
            }).ToList();
        }

        public async Task<bool> UserExistsAsync(string username, int roleId)
        {
            string query = "SELECT count(*) FROM users WHERE lower(name) = lower(@name) AND role_id = @roleId";
            var count = await _connectionHelperRepository.ExecuteScalarAsync(query, new List<NpgsqlParameter>
            {
                new("@name", username.Trim()),
                new("@roleId", roleId)
            });
            return Convert.ToInt64(count) > 0;
        }

        public async Task<int> CreateUserAsync(CreateUserRequest request, int roleId, string passwordHash, string createdBy)
        {
            string query = @"
                INSERT INTO users (name, full_name, email, place, password_hash, role_id, status, created_by)
                VALUES (@name, @full_name, @email, @place, @password_hash, @role_id, 'active', @created_by)
                RETURNING user_id";
            var result = await _connectionHelperRepository.ExecuteScalarAsync(query, new List<NpgsqlParameter>
            {
                new("@name", request.Name!.Trim()),
                new("@full_name", NpgsqlDbType.Text) { Value = (object?)request.FullName?.Trim() ?? DBNull.Value },
                new("@email", NpgsqlDbType.Text) { Value = (object?)request.Email?.Trim() ?? DBNull.Value },
                new("@place", NpgsqlDbType.Text) { Value = (object?)request.Place?.Trim() ?? DBNull.Value },
                new("@password_hash", passwordHash),
                new("@role_id", roleId),
                new("@created_by", createdBy)
            });
            return Convert.ToInt32(result);
        }

        public async Task<int> UpdateStatusAsync(int userId, string status)
        {
            string query = "UPDATE users SET status = @status WHERE user_id = @userId";
            return await _connectionHelperRepository.ExecuteNonQueryAsync(query, new List<NpgsqlParameter>
            {
                new("@status", status),
                new("@userId", userId)
            });
        }

        public async Task<int> SetPasswordByUserIdAsync(int userId, string passwordHash)
        {
            string query = "UPDATE users SET password_hash = @hash, password_changed_at = CURRENT_TIMESTAMP WHERE user_id = @userId";
            return await _connectionHelperRepository.ExecuteNonQueryAsync(query, new List<NpgsqlParameter>
            {
                new("@hash", passwordHash),
                new("@userId", userId)
            });
        }

        public async Task<int> SetPasswordByUsernameAsync(string username, string passwordHash)
        {
            string query = "UPDATE users SET password_hash = @hash, password_changed_at = CURRENT_TIMESTAMP WHERE lower(name) = lower(@name)";
            return await _connectionHelperRepository.ExecuteNonQueryAsync(query, new List<NpgsqlParameter>
            {
                new("@hash", passwordHash),
                new("@name", username)
            });
        }

        public async Task MarkLoginAsync(int userId)
        {
            string query = "UPDATE users SET last_login_at = CURRENT_TIMESTAMP WHERE user_id = @userId";
            await _connectionHelperRepository.ExecuteNonQueryAsync(query, new List<NpgsqlParameter> { new("@userId", userId) });
        }

        public async Task AuditAsync(string entity, string? entityId, string action, string? actor, string? reason, string? source)
        {
            string query = @"
                INSERT INTO audit_records (entity, entity_id, action, actor, reason, source)
                VALUES (@entity, @entity_id, @action, @actor, @reason, @source)";
            await _connectionHelperRepository.ExecuteNonQueryAsync(query, new List<NpgsqlParameter>
            {
                new("@entity", entity),
                new("@entity_id", NpgsqlDbType.Text) { Value = (object?)entityId ?? DBNull.Value },
                new("@action", action),
                new("@actor", NpgsqlDbType.Text) { Value = (object?)actor ?? DBNull.Value },
                new("@reason", NpgsqlDbType.Text) { Value = (object?)reason ?? DBNull.Value },
                new("@source", NpgsqlDbType.Text) { Value = (object?)source ?? DBNull.Value }
            });
        }
    }
}
