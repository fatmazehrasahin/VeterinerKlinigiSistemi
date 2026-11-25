using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı Bağlantısı (SQL Server)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Identity (Kullanıcı ve Rol Yönetimi)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Güçlü Parola Kuralları
    options.Password.RequireDigit = true;           // En az 1 rakam
    options.Password.RequiredLength = 8;            // En az 8 karakter
    options.Password.RequireNonAlphanumeric = true; // En az 1 özel karakter (!, @, # vb.)
    options.Password.RequireUppercase = true;       // En az 1 büyük harf
    options.Password.RequireLowercase = true;       // En az 1 küçük harf

    // Kullanıcı ve Kilit Güvenliği (Brute-Force Koruması)
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>()
.AddDefaultTokenProviders();

builder.Services.AddControllersWithViews();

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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}


app.Run();
