using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HMWSSB_Works_Management_API.Helpers;
using Microsoft.IdentityModel.Tokens;

namespace HMWSSB_Works_Management_API.Services
{
    public class JwtService
    {
        private readonly IConfiguration _configuration;

        public JwtService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /// <summary>
        /// The token carries who the caller is and their role. Controllers read these
        /// signed claims; they never trust a user or role sent by the browser.
        /// </summary>
        public string GenerateAccessToken(int userId, string username, int roleId, string roleKey, string roleName, string? place)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var expiryMinutes = Convert.ToDouble(jwtSettings["ExpiryMinutes"] ?? "60");

            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, roleKey),
                new Claim(UserScope.UserIdClaim, userId.ToString()),
                new Claim(UserScope.RoleIdClaim, roleId.ToString()),
                new Claim(UserScope.RoleKeyClaim, roleKey),
                new Claim("role_name", roleName ?? ""),
                new Claim(UserScope.PlaceClaim, place ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var creds = new SigningCredentials(GetSigningKey(), SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private SymmetricSecurityKey GetSigningKey()
        {
            var secretKey = _configuration["JwtSettings:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey))
                throw new InvalidOperationException("JWT SecretKey is missing.");

            var keyBytes = Encoding.UTF8.GetBytes(secretKey);
            if (keyBytes.Length < 32)
                throw new InvalidOperationException("JWT SecretKey must be at least 32 bytes.");

            return new SymmetricSecurityKey(keyBytes);
        }
    }
}
