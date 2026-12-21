using System.Security.Claims;

namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>
    /// Who the caller is, read from the signed JWT - never from the query string or body.
    /// </summary>
    public static class UserScope
    {
        public const string UserIdClaim = "user_id";
        public const string RoleIdClaim = "role_id";
        public const string RoleKeyClaim = "role_key";   // Manager, DGM, GM, CGM ... Admin
        public const string PlaceClaim = "place";        // jurisdiction / organisation
    }

    public static class ClaimsPrincipalExtensions
    {
        public static int? GetUserId(this ClaimsPrincipal user) =>
            int.TryParse(user.FindFirstValue(UserScope.UserIdClaim), out var id) ? id : null;

        public static int? GetRoleId(this ClaimsPrincipal user) =>
            int.TryParse(user.FindFirstValue(UserScope.RoleIdClaim), out var id) ? id : null;

        public static string GetRoleKey(this ClaimsPrincipal user) =>
            user.FindFirstValue(UserScope.RoleKeyClaim) ?? "";

        public static string GetPlace(this ClaimsPrincipal user) =>
            user.FindFirstValue(UserScope.PlaceClaim) ?? "";

        public static string GetUsername(this ClaimsPrincipal user) =>
            user.FindFirstValue(ClaimTypes.Name) ?? "";
    }
}
