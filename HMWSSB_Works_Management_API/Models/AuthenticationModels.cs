namespace HMWSSB_Works_Management_API.Models
{
    public class AuthenticationModels
    {
        public class LoginRequestModel
        {
            public string? Username { get; set; }
            public string? Password { get; set; }
        }

        /// <summary>Second login step for a user who holds more than one role.</summary>
        public class SelectRoleRequest
        {
            public string? Username { get; set; }
            public string? Password { get; set; }
            public int RoleId { get; set; }
        }

        public class ChangePasswordRequest
        {
            public string? CurrentPassword { get; set; }
            public string? NewPassword { get; set; }
        }

        public class Role
        {
            public int Id { get; set; }
            public string Key { get; set; } = "";     // Manager, DGM ... (the key the web app uses)
            public string Name { get; set; } = "";    // Manager (Level 1)
            public string? Description { get; set; }
            public string? Permissions { get; set; }
        }

        public class Menus
        {
            public int MenuId { get; set; }
            public string? SectionName { get; set; }
            public string? MenuName { get; set; }
            public string? Route { get; set; }
            public string? IconName { get; set; }
            public int? DisplayOrder { get; set; }
            public bool CanWrite { get; set; } = true;
        }

        /// <summary>One login row: a user with one of their roles.</summary>
        public class UserResult
        {
            public int Id { get; set; }
            public string Username { get; set; } = "";
            public string? FullName { get; set; }
            public string? Place { get; set; }
            public string? Password { get; set; }
            public string? Status { get; set; }
            public Role Role { get; set; } = new Role();
        }

        /// <summary>A user as shown on the Administration page.</summary>
        public class UserListItem
        {
            public int UserId { get; set; }
            public string Name { get; set; } = "";
            public string? FullName { get; set; }
            public string? Email { get; set; }
            public string? Place { get; set; }
            public int RoleId { get; set; }
            public string RoleKey { get; set; } = "";
            public string RoleName { get; set; } = "";
            public string Status { get; set; } = "active";
            public DateTime CreatedAt { get; set; }
            public DateTime? LastLoginAt { get; set; }
        }

        public class CreateUserRequest
        {
            public string? Name { get; set; }        // login user ID, e.g. mgr.habsiguda
            public string? FullName { get; set; }
            public string? Email { get; set; }
            public string? Place { get; set; }
            public string? RoleKey { get; set; }     // Manager, DGM ...
            public string? Password { get; set; }
        }

        public class UpdateUserStatusRequest
        {
            public int UserId { get; set; }
            public string? Status { get; set; }      // active | inactive
        }

        public class ResetPasswordRequest
        {
            public int UserId { get; set; }
            public string? NewPassword { get; set; }
        }
    }
}
