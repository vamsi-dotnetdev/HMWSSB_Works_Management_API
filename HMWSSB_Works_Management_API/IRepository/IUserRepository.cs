using static HMWSSB_Works_Management_API.Models.AuthenticationModels;

namespace HMWSSB_Works_Management_API.IRepository
{
    public interface IUserRepository
    {
        /// <summary>Every row (one per role) for this login user ID.</summary>
        Task<List<UserResult>> GetLoginCandidatesAsync(string username);
        Task<UserResult?> GetUserByIdAsync(int userId);
        Task<List<UserListItem>> GetAllUsersAsync();
        Task<bool> UserExistsAsync(string username, int roleId);
        Task<int> CreateUserAsync(CreateUserRequest request, int roleId, string passwordHash, string createdBy);
        Task<int> UpdateStatusAsync(int userId, string status);
        Task<int> SetPasswordByUserIdAsync(int userId, string passwordHash);
        /// <summary>Same password for every role row of this login user ID.</summary>
        Task<int> SetPasswordByUsernameAsync(string username, string passwordHash);
        Task MarkLoginAsync(int userId);
        Task AuditAsync(string entity, string? entityId, string action, string? actor, string? reason, string? source);
    }
}
