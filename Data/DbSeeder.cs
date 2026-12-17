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
            await context.Database.MigrateAsync();


            // 1. Rolleri Oluştur (Admin, Veteriner, Musteri)
            string[] roller = { "Admin", "Veteriner", "Musteri" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            // 2. Ödev Föyüne Uygun Admin Kullanıcısını Oluştur
            var adminEmail = "b241200037@sakarya.edu.tr";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    Ad = "Fatma Zehra",
                    Soyad = "Şahin",
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(adminUser, "sau");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // 3. Örnek Klinikleri (Kurgusal Adreslerle 2 Şube) Oluştur
            if (!await context.Klinikler.AnyAsync())
            {
                var gebzeKlinik = new Klinik
                {
                    Ad = "Merkez Veteriner Kliniği - Gebze Şubesi",
                    Adres = "Papatya Mah. Karanfil Sok. No:12 Gebze / Kocaeli",
                    Telefon = "0262 000 10 10",
                    CalismaSaatleri = "09:00 - 20:00"
                };

                var serdivanKlinik = new Klinik
                {
                    Ad = "Merkez Veteriner Kliniği - Serdivan Şubesi",
                    Adres = "Menekşe Mah. Orkide Cad. No:24 Serdivan / Sakarya",
                    Telefon = "0264 000 20 20",
                    CalismaSaatleri = "09:00 - 19:00"
                };

                context.Klinikler.AddRange(gebzeKlinik, serdivanKlinik);
                await context.SaveChangesAsync();

                // 4. Örnek Hizmetleri Oluştur
                var hizmetler = new List<Hizmet>
                {
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Kapsamlı fiziksel muayene ve sağlık kontrolü", SureDakika = 30, Ucret = 650 },
                    new Hizmet { Ad = "Karma / Kuduz Aşısı", Aciklama = "Periyodik koruyucu aşılama ve aşı karnesi kaydı", SureDakika = 20, Ucret = 850 },
                    new Hizmet { Ad = "İç - Dış Parazit Uygulaması", Aciklama = "Tablet veya damla ile parazit koruması", SureDakika = 15, Ucret = 500 },
                    new Hizmet { Ad = "Röntgen ve Görüntüleme", Aciklama = "Dijital röntgen çekimi ve travma/ortopedik görüntüleme", SureDakika = 25, Ucret = 950 },
                    new Hizmet { Ad = "Kısırlaştırma Operasyonu", Aciklama = "Genel anestezi altında steril cerrahi operasyon", SureDakika = 90, Ucret = 3500 },
                    new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik ağız ve diş taşı temizliği", SureDakika = 45, Ucret = 1600 },
                    new Hizmet { Ad = "Tıraş", Aciklama = "Hijyenik ve mevsime uygun tüy kesimi", SureDakika = 40, Ucret = 600 },
                    new Hizmet { Ad = "Bakım", Aciklama = "Tırnak kesimi, kulak-göz temizliği ve medikal banyo", SureDakika = 30, Ucret = 450 },
                    new Hizmet { Ad = "Diğer / Özel Müdahale", Aciklama = "Listelenen işlemler dışındaki özel tanı ve tedavi uygulamaları", SureDakika = 30, Ucret = 750 }
                };
                context.Hizmetler.AddRange(hizmetler);
                await context.SaveChangesAsync();

                // 5. Örnek Veteriner Hekimleri Oluştur
                var vet1 = new Veteriner
                {
                    AdSoyad = "Uzm. Vet. Hek. Selin Yılmaz",
                    UzmanlikAlani = "Egzotik Hayvan ve İç Hastalıkları",
                    CalismaGunleri = "Pazartesi, Salı, Çarşamba, Perşembe, Cuma",
                    MesaiBaslangic = new TimeSpan(9, 0, 0),
                    MesaiBitis = new TimeSpan(18, 0, 0),
                    KlinikId = gebzeKlinik.Id,
                    Hizmetler = hizmetler
                };

                var vet2 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Mert Kaya",
                    UzmanlikAlani = "Cerrahi",
                    CalismaGunleri = "Salı, Çarşamba, Perşembe, Cuma, Cumartesi",
                    MesaiBaslangic = new TimeSpan(10, 0, 0),
                    MesaiBitis = new TimeSpan(19, 0, 0),
                    KlinikId = gebzeKlinik.Id,
                    Hizmetler = hizmetler
                };

                var vet3 = new Veteriner
                {
                    AdSoyad = "Vet. Hek. Zeynep Demir",
                    UzmanlikAlani = "Küçük Hayvan ve Dermatoloji",
                    CalismaGunleri = "Pazartesi, Salı, Çarşamba, Perşembe, Cuma",
                    MesaiBaslangic = new TimeSpan(9, 0, 0),
                    MesaiBitis = new TimeSpan(18, 0, 0),
                    KlinikId = serdivanKlinik.Id,
                    Hizmetler = hizmetler
                };

                context.Veterinerler.AddRange(vet1, vet2, vet3);
                await context.SaveChangesAsync();
            } // <--- Klinikler if bloğu BURADA kapanıyor!

            // 6. Mevcut Örnek Veteriner Hekimlere Giriş Hesabı Bağla
            var ornekHekimHesaplari = new (string AdSoyadIcerigi, string Email, string Ad, string Soyad)[]
            {
                ("Selin Yılmaz", "selin@klinik.com", "Selin", "Yılmaz"),
                ("Mert Kaya", "mert@klinik.com", "Mert", "Kaya"),
                ("Zeynep Demir", "zeynep@klinik.com", "Zeynep", "Demir")
            };

            foreach (var h in ornekHekimHesaplari)
            {
                var vetKaydi = await context.Veterinerler
                    .FirstOrDefaultAsync(v => v.AdSoyad.Contains(h.AdSoyadIcerigi) && v.ApplicationUserId == null);

                if (vetKaydi != null)
                {
                    var vetUser = await userManager.FindByEmailAsync(h.Email);
                    if (vetUser == null)
                    {
                        vetUser = new ApplicationUser
                        {
                            UserName = h.Email,
                            Email = h.Email,
                            Ad = h.Ad,
                            Soyad = h.Soyad,
                            EmailConfirmed = true
                        };
                        var res = await userManager.CreateAsync(vetUser, "123");
                        if (res.Succeeded)
                        {
                            await userManager.AddToRoleAsync(vetUser, "Veteriner");
                        }
                    }

                    vetKaydi.ApplicationUserId = vetUser.Id;
                }
            }
            await context.SaveChangesAsync();
        }
    }
} 