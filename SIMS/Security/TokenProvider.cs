using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using SIMS.Common;
using SIMS.Interfaces;
using SIMS.SimsDB.Entities;

namespace SIMS.Security
{
    public sealed class TokenProvider : ITokenProvider
    {
        public ClaimsPrincipal CreateToken(User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimNames.FullName, user.Student?.FullName ?? user.Username),
                new(ClaimTypes.Role, user.Role)
            };
            if (!string.IsNullOrEmpty(user.StudentId))
            {
                claims.Add(new Claim(ClaimNames.StudentId, user.StudentId));
            }

            return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        }
    }
}
