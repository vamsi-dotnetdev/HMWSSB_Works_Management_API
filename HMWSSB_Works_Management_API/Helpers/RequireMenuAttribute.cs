using HMWSSB_Works_Management_API.IRepository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HMWSSB_Works_Management_API.Helpers
{
    /// <summary>
    /// Server-side menu rule (same as the MDMS API): the caller's role must be mapped
    /// (role_mapping) to at least one of the listed menu routes, e.g.
    ///   [RequireMenu("admin")]
    /// Hiding a page in the web app alone does not stop anyone calling its API.
    /// </summary>
    public sealed class RequireMenuAttribute : TypeFilterAttribute
    {
        public RequireMenuAttribute(params string[] routes) : base(typeof(RequireMenuFilter))
        {
            Arguments = new object[] { routes };
        }
    }

    public sealed class RequireMenuFilter : IAsyncAuthorizationFilter
    {
        private readonly IRoleRepository _roles;
        private readonly string[] _routes;

        public RequireMenuFilter(IRoleRepository roles, string[] routes)
        {
            _roles = roles;
            _routes = routes;
        }

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            try
            {
                var roleId = context.HttpContext.User.GetRoleId();
                if (roleId.HasValue)
                {
                    var (has, canWrite) = await _roles.RoleMenuAccessAsync(roleId.Value, _routes);
                    if (has)
                    {
                        var method = context.HttpContext.Request.Method;
                        var readOnly = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
                        if (readOnly || canWrite) return;
                        context.Result = Deny("Your role can only view this page.");
                        return;
                    }
                }
                context.Result = Deny("Your role does not have access to this page.");
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
                context.Result = new ObjectResult(new ApiResponse<object> { Status = false, Message = "Something went wrong. Please try again." }) { StatusCode = 500 };
            }
        }

        private static ObjectResult Deny(string message) =>
            new(new ApiResponse<object> { Status = false, Message = message }) { StatusCode = 403 };
    }
}
