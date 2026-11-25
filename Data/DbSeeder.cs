using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            // 1. Rolleri Oluştur (Admin, Veteriner, Musteri)
            string[] roller = { "Admin", "Veteriner", "Musteri" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Varsayılan Admin Kullanıcısını Oluştur
            var adminEmail = "admin@veteriner.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Ad = "Sistem",
                    Soyad = "Yöneticisi",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "Admin123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // 3. Örnek Klinikleri (2 Şube) Oluştur
            if (!await context.Klinikler.AnyAsync())
            {
                var merkezKlinik = new Klinik
                {
                    Ad = "Merkez Veteriner Kliniği - Ana Şube",
                    Adres = "İstiklal Mah. Bağdat Cad. No:42 Serdivan / Sakarya",
                    Telefon = "0264 211 10 10",
                    CalismaSaatleri = "09:00 - 20:00"
                };

                var gebzeKlinik = new Klinik
                {
                    Ad = "Merkez Veteriner Kliniği - Gebze Şubesi",
                    Adres = "Mevlana Mah. Issıkgöl Cad. No:18 Gebze / Kocaeli",
                    Telefon = "0262 644 20 20",
                    CalismaSaatleri = "09:00 - 19:00"
                };

                context.Klinikler.AddRange(merkezKlinik, gebzeKlinik);
                await context.SaveChangesAsync();

                // 4. Örnek Hizmetleri Oluştur
                var hizmetler = new List<Hizmet>
                {
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve sağlık kontrolü", SureDakika = 30, Ucret = 650 },
                    new Hizmet { Ad = "Karma / Kuduz Aşısı", Aciklama = "Periyodik koruyucu aşılama ve aşı karnesi kaydı", SureDakika = 20, Ucret = 850 },
                    new Hizmet { Ad = "İç - Dış Parazit Uygulaması", Aciklama = "Tablet veya damla ile parazit koruması", SureDakika = 15, Ucret = 500 },
                    new Hizmet { Ad = "Kısırlaştırma Operasyonu", Aciklama = "Genel anestezi altında steril cerrahi operasyon", SureDakika = 90, Ucret = 3500 },
                    new Hizmet { Ad = "Diş Taşı Temizliği ve Bakım", Aciklama = "Ultrasonik ağız ve diş sağlığı bakımı", SureDakika = 45, Ucret = 1600 }
                };
                context.Hizmetler.AddRange(hizmetler);
                await context.SaveChangesAsync();

                // 5. Örnek Veteriner Hekimleri Oluştur
                var vet1 = new Veteriner
                {
                    AdSoyad = "Uzm. Vet. Hek. Selin Yılmaz",
                    UzmanlikAlani = "İç Hastalıkları ve Egzotik Hayvanlar",
                    CalismaGunleri = "Pazartesi, Salı, Çarşamba, Perşembe, Cuma",
                    MesaiBaslangic = new TimeSpan(9, 0, 0),
                    MesaiBitis = new TimeSpan(18, 0, 0),
                    KlinikId = merkezKlinik.Id,
                    Hizmetler = hizmetler
                };

                var vet2 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Mert Kaya",
                    UzmanlikAlani = "Cerrahi ve Ortopedi",
                    CalismaGunleri = "Salı, Çarşamba, Perşembe, Cuma, Cumartesi",
                    MesaiBaslangic = new TimeSpan(10, 0, 0),
                    MesaiBitis = new TimeSpan(19, 0, 0),
                    KlinikId = merkezKlinik.Id,
                    Hizmetler = hizmetler
                };

                var vet3 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Zeynep Demir",
                    UzmanlikAlani = "Koruyucu Hekimlik ve Aşılama",
                    CalismaGunleri = "Pazartesi, Salı, Çarşamba, Perşembe, Cuma",
                    MesaiBaslangic = new TimeSpan(9, 0, 0),
                    MesaiBitis = new TimeSpan(18, 0, 0),
                    KlinikId = gebzeKlinik.Id,
                    Hizmetler = hizmetler
                };

                context.Veterinerler.AddRange(vet1, vet2, vet3);
                await context.SaveChangesAsync();
            }
        }
    }
}

