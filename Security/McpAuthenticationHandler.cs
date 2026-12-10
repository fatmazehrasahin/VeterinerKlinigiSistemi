using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Security
{
    public class McpAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpHeaderAuth";
        private readonly UserManager<ApplicationUser> _userManager;

        public McpAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // İstemci 'Authorization: Bearer <email>' veya 'X-Mcp-User: <email>' başlığı gönderebilir
            string? kimlikDegeri = null;

            if (Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var deger = authHeader.ToString();
                if (deger.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    kimlikDegeri = deger["Bearer ".Length..].Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(kimlikDegeri) &&
                Request.Headers.TryGetValue("X-Mcp-User", out var customHeader))
            {
                kimlikDegeri = customHeader.ToString().Trim();
            }

            if (string.IsNullOrWhiteSpace(kimlikDegeri))
            {
                return AuthenticateResult.Fail("MCP yetkilendirme başlığı (Authorization: Bearer <email> veya X-Mcp-User) eksik.");
            }

            var kullanici = await _userManager.FindByEmailAsync(kimlikDegeri);
            if (kullanici == null)
            {
                return AuthenticateResult.Fail("Geçersiz MCP kullanıcı kimliği.");
            }

            var roller = await _userManager.GetRolesAsync(kullanici);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, kullanici.Id),
                new Claim(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? ""),
                new Claim(ClaimTypes.Email, kullanici.Email ?? "")
            };

            foreach (var rol in roller)
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return AuthenticateResult.Success(ticket);
        }
    }
}
