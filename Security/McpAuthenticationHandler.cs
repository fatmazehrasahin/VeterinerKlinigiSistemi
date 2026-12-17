using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Security
{
    // MCP istemcisini e-posta ve şifre başlıklarıyla doğrular
    public class McpAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "McpHeaderAuth";
        private const string KullaniciBasligi = "X-Mcp-User";
        private const string SifreBasligi = "X-Mcp-Password";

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
            var email = Request.Headers[KullaniciBasligi].ToString().Trim();
            var sifre = Request.Headers[SifreBasligi].ToString();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(sifre))
            {
                return AuthenticateResult.Fail($"{KullaniciBasligi} ve {SifreBasligi} başlıkları zorunludur.");
            }

            // Hangisinin yanlış olduğu belli olmasın diye iki durumda da aynı mesaj döner
            var kullanici = await _userManager.FindByEmailAsync(email);
            if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, sifre))
            {
                return AuthenticateResult.Fail("E-posta veya şifre hatalı.");
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, kullanici.Id),
                new Claim(ClaimTypes.Name, kullanici.UserName ?? kullanici.Email ?? ""),
                new Claim(ClaimTypes.Email, kullanici.Email ?? "")
            };

            foreach (var rol in await _userManager.GetRolesAsync(kullanici))
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var identity = new ClaimsIdentity(claims, SchemeName);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

            return AuthenticateResult.Success(ticket);
        }
    }
}
