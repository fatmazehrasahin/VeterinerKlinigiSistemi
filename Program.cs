using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;
using VeterinerKlinigiSistemi.Security;
using VeterinerKlinigiSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı Bağlantısı (SQL Server)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity (Kullanıcı ve Rol Yönetimi)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TurkishIdentityErrorDescriber>();

// MCP İstemcileri için Başlık Tabanlı Kimlik Doğrulama Şeması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAuthenticationHandler>(
        McpAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes(McpAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();

// MCP (Model Context Protocol) Sunucusu Kaydı
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Yetkilendirme ile Korunan MCP Sunucu Ucu (/mcp)
app.MapMcp("/mcp").RequireAuthorization("McpPolicy");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
