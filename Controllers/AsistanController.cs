using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Models;
using VeterinerKlinigiSistemi.Services;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize]
    public class AsistanController : Controller
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly ApplicationDbContext _context;

        public AsistanController(IKlinikServisi klinikServisi, ApplicationDbContext context)
        {
            _klinikServisi = klinikServisi;
            _context = context;
        }

        public class AsistanMesajIstek
        {
            public string Mesaj { get; set; } = string.Empty;
        }

        [HttpPost]
        public async Task<IActionResult> Sor([FromBody] AsistanMesajIstek istek)
        {
            if (istek == null || string.IsNullOrWhiteSpace(istek.Mesaj))
            {
                return Json(new { cevap = "Lütfen bir soru veya komut yazın." });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { cevap = "Oturum bilginiz doğrulanamadı." });
            }

            var trCulture = new CultureInfo("tr-TR");
            bool isAdmin = User.IsInRole("Admin");
            bool isVet = User.IsInRole("Veteriner");
            bool yetkiliPersonel = isAdmin || isVet;

            string hamMesaj = istek.Mesaj.Trim();
            string kucukMesaj = hamMesaj.ToLower(trCulture);

            // 1. PERSONEL (ADMIN / VETERİNER) İÇİN BEKLEYEN RANDEVULARI LİSTELEME VE ONAYLAMA / REDDETME
            if (yetkiliPersonel && (kucukMesaj.Contains("bekleyen") || kucukMesaj.Contains("onay bekleyen") || kucukMesaj.Contains("randevu onayla") || kucukMesaj.Contains("randevu reddet")))
            {
                // Tek tıkla onaylama veya reddetme komutu geldiyse
                var islemMatch = Regex.Match(kucukMesaj, @"randevu\s+(onayla|reddet)\s*#?\s*(\d+)");
                if (islemMatch.Success)
                {
                    string eylem = islemMatch.Groups[1].Value;
                    int rId = int.Parse(islemMatch.Groups[2].Value);

                    var hedefRandevu = await _context.Randevular
                        .Include(r => r.EvcilHayvan)
                        .Include(r => r.Veteriner)
                        .FirstOrDefaultAsync(r => r.Id == rId);

                    if (hedefRandevu == null)
                    {
                        return Json(new { cevap = $"⚠️ #{rId} numaralı randevu bulunamadı." });
                    }

                    // Veteriner ise sadece kendi randevusunu onaylayıp reddedebilir
                    if (isVet && !isAdmin && hedefRandevu.Veteriner?.ApplicationUserId != userId)
                    {
                        return Json(new { cevap = "⚠️ Güvenlik engeli: Yalnızca kendi adınıza kayıtlı randevuları onaylayabilir veya reddedebilirsiniz." });
                    }

                    if (hedefRandevu.Durum != RandevuDurumu.Beklemede)
                    {
                        return Json(new { cevap = $"⚠️ #{rId} numaralı randevu zaten **{hedefRandevu.Durum}** durumunda." });
                    }

                    if (eylem == "onayla")
                    {
                        hedefRandevu.Durum = RandevuDurumu.Onaylandi;
                        await _context.SaveChangesAsync();
                        return Json(new
                        {
                            cevap = $"✅ **#{rId} Numaralı Randevu Onaylandı!**\n" +
                                    $"• **Hasta:** {hedefRandevu.EvcilHayvan?.Ad}\n" +
                                    $"• **Tarih:** {hedefRandevu.RandevuTarihi:dd.MM.yyyy HH:mm}\n" +
                                    $"• **Yeni Durum:** Onaylandı"
                        });
                    }
                    else
                    {
                        hedefRandevu.Durum = RandevuDurumu.IptalEdildi;
                        await _context.SaveChangesAsync();
                        return Json(new
                        {
                            cevap = $"❌ **#{rId} Numaralı Randevu Reddedildi / İptal Edildi.**"
                        });
                    }
                }

                // Bekleyen randevuları listele
                var sorgu = _context.Randevular
                    .Include(r => r.EvcilHayvan)
                    .Include(r => r.Veteriner)
                    .Include(r => r.Hizmet)
                    .Where(r => r.Durum == RandevuDurumu.Beklemede)
                    .AsQueryable();

                if (isVet && !isAdmin)
                {
                    sorgu = sorgu.Where(r => r.Veteriner != null && r.Veteriner.ApplicationUserId == userId);
                }

                var bekleyenler = await sorgu.OrderBy(r => r.RandevuTarihi).ToListAsync();
                if (bekleyenler.Count == 0)
                {
                    return Json(new { cevap = "🎉 Şu an onay bekleyen randevu bulunmuyor." });
                }

                var sbBekleyen = new StringBuilder();
                sbBekleyen.AppendLine($"⏳ **Onay Bekleyen Randevular ({bekleyenler.Count} Adet):**");
                foreach (var r in bekleyenler)
                {
                    sbBekleyen.AppendLine($"\n🔹 **#{r.Id} - {r.EvcilHayvan?.Ad}** ({r.Hizmet?.Ad})");
                    sbBekleyen.AppendLine($"   Hekim: {r.Veteriner?.AdSoyad} • {r.RandevuTarihi:dd.MM.yyyy HH:mm}");
                    sbBekleyen.AppendLine($"[SECENEK:randevu onayla #{r.Id}]");
                    sbBekleyen.AppendLine($"[SECENEK:randevu reddet #{r.Id}]");
                }

                return Json(new { cevap = sbBekleyen.ToString() });
            }

            // 2. MÜŞTERİ RANDEVU İPTALİ VE RANDEVULARIMI GÖRME (Yalnızca 'Beklemede' olanlar iptal edilebilir)
            if (kucukMesaj.Contains("randevu iptal") || kucukMesaj.Contains("randevumu iptal") || kucukMesaj.Contains("randevularım"))
            {
                var iptalIdMatch = Regex.Match(kucukMesaj, @"iptal\s*#?\s*(\d+)");
                if (iptalIdMatch.Success)
                {
                    int rId = int.Parse(iptalIdMatch.Groups[1].Value);
                    var randevu = await _context.Randevular
                        .Include(r => r.EvcilHayvan)
                        .FirstOrDefaultAsync(r => r.Id == rId && (yetkiliPersonel || r.MusteriId == userId));

                    if (randevu == null)
                    {
                        return Json(new { cevap = $"⚠️ #{rId} numaralı randevu bulunamadı veya size ait değil." });
                    }

                    if (!yetkiliPersonel && randevu.Durum != RandevuDurumu.Beklemede)
                    {
                        return Json(new
                        {
                            cevap = $"🔒 **İptal Engeli:** #{rId} numaralı randevunuz klinik tarafından **{randevu.Durum}** durumuna getirildiği için müşteri tarafından iptal edilemez. Değişiklik için lütfen klinik ile iletişime geçiniz."
                        });
                    }

                    randevu.Durum = RandevuDurumu.IptalEdildi;
                    await _context.SaveChangesAsync();
                    return Json(new { cevap = $"✅ **#{rId}** numaralı ({randevu.EvcilHayvan?.Ad} - {randevu.RandevuTarihi:dd.MM.yyyy HH:mm}) randevunuz iptal edildi." });
                }

                // Kullanıcının aktif randevularını listele
                var randevularim = await _context.Randevular
                    .Include(r => r.EvcilHayvan)
                    .Include(r => r.Veteriner)
                    .Include(r => r.Hizmet)
                    .Where(r => r.MusteriId == userId && r.Durum != RandevuDurumu.IptalEdildi)
                    .OrderByDescending(r => r.RandevuTarihi)
                    .Take(5)
                    .ToListAsync();

                if (randevularim.Count == 0)
                {
                    return Json(new { cevap = "Aktif bir randevunuz bulunmuyor." });
                }

                var sbRand = new StringBuilder();
                sbRand.AppendLine("📋 **Aktif Randevularınız:**");
                foreach (var r in randevularim)
                {
                    sbRand.AppendLine($"\n• **#{r.Id} - {r.EvcilHayvan?.Ad}** ({r.Hizmet?.Ad})");
                    sbRand.AppendLine($"  {r.Veteriner?.AdSoyad} • {r.RandevuTarihi:dd.MM.yyyy HH:mm} • Durum: **{r.Durum}**");
                    if (r.Durum == RandevuDurumu.Beklemede)
                    {
                        sbRand.AppendLine($"[SECENEK:randevu iptal #{r.Id}]");
                    }
                }
                sbRand.AppendLine("\nℹ️ *Not: Onaylanmış randevular klinik politikası gereği sistemden iptal edilemez.*");
                return Json(new { cevap = sbRand.ToString() });
            }

            // 3. DOĞAL DİLLE VEYA KOMUTLA RANDEVU OLUŞTURMA
            if (kucukMesaj.Contains("randevu oluştur") || kucukMesaj.Contains("randevu al") || kucukMesaj.Contains("randevu ver"))
            {
                var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
                if (!yetkiliPersonel)
                    hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

                var hayvanlar = await hayvanSorgu.ToListAsync();
                if (hayvanlar.Count == 0)
                {
                    return Json(new { cevap = "Sistemde adınıza kayıtlı evcil hayvan bulunmadığı için randevu oluşturulamadı." });
                }

                var hekimler = await _klinikServisi.TumHekimleriGetirAsync();
                var hizmetler = await _context.Hizmetler.ToListAsync();

                var secilenHayvan = hayvanlar.FirstOrDefault(h => kucukMesaj.Contains(h.Ad.ToLower(trCulture)));
                if (secilenHayvan == null && hayvanlar.Count == 1)
                {
                    secilenHayvan = hayvanlar[0];
                }

                var secilenHekim = hekimler.FirstOrDefault(v =>
                {
                    var parcalar = v.AdSoyad.ToLower(trCulture)
                        .Replace("uzm.", "").Replace("vet.", "").Replace("hek.", "")
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    return parcalar.Length >= 2 && parcalar.All(p => kucukMesaj.Contains(p));
                }) ?? hekimler.FirstOrDefault(v =>
                {
                    var parcalar = v.AdSoyad.ToLower(trCulture)
                        .Replace("uzm.", "").Replace("vet.", "").Replace("hek.", "")
                        .Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    return parcalar.Any(p => p.Length >= 3 && kucukMesaj.Contains(p));
                });

                var secilenHizmet = hizmetler.FirstOrDefault(hz => kucukMesaj.Contains(hz.Ad.ToLower(trCulture)))
                                    ?? hizmetler.FirstOrDefault();

                DateTime? secilenTarih = null;
                string tarihsizMesaj = hamMesaj;

                var isoTarihMatch = Regex.Match(hamMesaj, @"\b(\d{4}-\d{2}-\d{2})\b");
                var trTarihMatch = Regex.Match(hamMesaj, @"\b(\d{2}\.\d{2}\.\d{4})\b");

                if (isoTarihMatch.Success && DateTime.TryParseExact(isoTarihMatch.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var pIso))
                {
                    secilenTarih = pIso;
                    tarihsizMesaj = tarihsizMesaj.Replace(isoTarihMatch.Value, " ");
                }
                else if (trTarihMatch.Success && DateTime.TryParseExact(trTarihMatch.Value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var pTr))
                {
                    secilenTarih = pTr;
                    tarihsizMesaj = tarihsizMesaj.Replace(trTarihMatch.Value, " ");
                }
                else if (kucukMesaj.Contains("yarın"))
                {
                    secilenTarih = DateTime.Today.AddDays(1);
                }
                else if (kucukMesaj.Contains("bugün"))
                {
                    secilenTarih = DateTime.Today;
                }

                TimeSpan? secilenSaat = null;
                var saatMatch = Regex.Match(tarihsizMesaj, @"(?:saat\s*)?\b([01]?\d|2[0-3])[:\.]([0-5]\d)\b", RegexOptions.IgnoreCase);
                if (saatMatch.Success)
                {
                    int s = int.Parse(saatMatch.Groups[1].Value);
                    int d = int.Parse(saatMatch.Groups[2].Value);
                    secilenSaat = new TimeSpan(s, d, 0);
                }

                if (secilenHayvan == null || secilenHekim == null || secilenHizmet == null || secilenTarih == null || secilenSaat == null)
                {
                    var ornekHayvan = secilenHayvan?.Ad ?? hayvanlar.First().Ad;
                    var ornekHekim = secilenHekim?.AdSoyad.Replace("Uzm. Vet. Hek. ", "").Replace("Vet. Hek. ", "")
                                     ?? hekimler.FirstOrDefault()?.AdSoyad.Replace("Uzm. Vet. Hek. ", "").Replace("Vet. Hek. ", "")
                                     ?? "Selin Yılmaz";
                    var ornekTarih = (secilenTarih ?? DateTime.Today.AddDays(2)).ToString("dd.MM.yyyy");
                    var ornekSaat = secilenSaat.HasValue ? $"{secilenSaat.Value.Hours:D2}:{secilenSaat.Value.Minutes:D2}" : "10:00";

                    var sbEksik = new StringBuilder();
                    sbEksik.AppendLine("🗓️ Randevu oluşturmak için hiçbir ID bilmenize gerek yok! Hayvan adını, hekim adını, tarih ve saati yazmanız yeterli.");
                    sbEksik.AppendLine("\nAşağıdaki hazır şablonlardan birine tıklayarak hemen deneyebilirsiniz:");
                    sbEksik.AppendLine($"[SECENEK:{ornekHekim} için {ornekTarih} saat {ornekSaat} {ornekHayvan} adına randevu oluştur]");

                    if (hayvanlar.Count > 1)
                    {
                        var ikinciHayvan = hayvanlar[1].Ad;
                        sbEksik.AppendLine($"[SECENEK:{ornekHekim} için {ornekTarih} saat 11:00 {ikinciHayvan} adına randevu oluştur]");
                    }

                    return Json(new { cevap = sbEksik.ToString() });
                }

                var randevuTarihi = secilenTarih.Value.Date.Add(secilenSaat.Value);
                var randevuIstek = new RandevuOlusturIstekDto
                {
                    EvcilHayvanId = secilenHayvan.Id,
                    VeterinerId = secilenHekim.Id,
                    HizmetId = secilenHizmet.Id,
                    RandevuTarihi = randevuTarihi,
                    MusteriNotu = "Klinik Asistanı üzerinden doğal dil komutuyla oluşturuldu."
                };

                var sonuc = await _klinikServisi.RandevuOlusturAsync(randevuIstek, secilenHayvan.SahipId);
                if (sonuc.Basarili)
                {
                    return Json(new
                    {
                        cevap = $"✅ **Randevunuz Oluşturuldu!**\n" +
                                $"• **Dostumuz:** {secilenHayvan.Ad}\n" +
                                $"• **Hekim:** {secilenHekim.AdSoyad} ({secilenHekim.KlinikAdi})\n" +
                                $"• **Hizmet:** {secilenHizmet.Ad}\n" +
                                $"• **Tarih / Saat:** {randevuTarihi:dd.MM.yyyy HH:mm}\n" +
                                $"• **Durum:** Bekliyor"
                    });
                }

                return Json(new { cevap = $"⚠️ {sonuc.Mesaj}" });
            }

            // 4. EVCİL HAYVANLARIM VE HİZMETLER
            if (kucukMesaj.Contains("hayvanlarım") || kucukMesaj.Contains("hizmetler") || kucukMesaj.Contains("neler var"))
            {
                var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
                if (!yetkiliPersonel)
                    hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

                var hayvanlar = await hayvanSorgu
                    .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
                    .ToListAsync();

                var hizmetler = await _context.Hizmetler
                    .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                    .ToListAsync();

                var sb = new StringBuilder();
                sb.AppendLine("🐾 **Kayıtlı Evcil Hayvanlar:**");
                if (hayvanlar.Count == 0)
                    sb.AppendLine("- Henüz kayıtlı evcil hayvan bulunmuyor.");
                else
                    foreach (var h in hayvanlar)
                        sb.AppendLine($"- **{h.Ad}** ({h.Tur} - {h.Irk})");

                sb.AppendLine("\n🩺 **Klinik Hizmetlerimiz:**");
                foreach (var hz in hizmetler)
                    sb.AppendLine($"- **{hz.Ad}** ({hz.SureDakika} dk • {hz.Ucret:0.##} ₺)");

                return Json(new { cevap = sb.ToString() });
            }

            // 5. AŞI TAKVİMİ SORGULAMA
            if (kucukMesaj.Contains("aşı") || kucukMesaj.Contains("asi") || kucukMesaj.Contains("takvim"))
            {
                var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
                if (!yetkiliPersonel)
                    hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);

                var kullaniciHayvanlari = await hayvanSorgu.ToListAsync();
                if (kullaniciHayvanlari.Count == 0)
                {
                    return Json(new { cevap = "Sistemde adınıza kayıtlı evcil hayvan bulunamadı." });
                }

                var secilenHayvan = kullaniciHayvanlari
                    .FirstOrDefault(h => kucukMesaj.Contains(h.Ad.ToLower(trCulture)));

                if (secilenHayvan == null && kullaniciHayvanlari.Count == 1)
                {
                    secilenHayvan = kullaniciHayvanlari[0];
                }

                if (secilenHayvan == null)
                {
                    var sbSec = new StringBuilder("Hangi dostumuzun aşı takvimini görmek istersiniz?\n");
                    foreach (var h in kullaniciHayvanlari)
                        sbSec.AppendLine($"[SECENEK:{h.Ad} aşı takvimi]");
                    return Json(new { cevap = sbSec.ToString() });
                }

                string? sahipFiltresi = yetkiliPersonel ? null : userId;
                var gecmis = await _klinikServisi.HayvanAsiGecmisiGetirAsync(secilenHayvan.Id, sahipFiltresi);
                if (gecmis == null)
                {
                    return Json(new { cevap = "Aşı bilgilerine erişilemedi." });
                }

                var sb = new StringBuilder();
                sb.AppendLine($"💉 **{gecmis.HayvanAdi} ({gecmis.Tur}) - Aşı Takvimi**");

                sb.AppendLine("\n📅 **Yaklaşan / Planlı Aşılar:**");
                if (gecmis.YaklasanAsilar.Count == 0)
                    sb.AppendLine("- Yaklaşan aşı kaydı bulunmuyor.");
                else
                    foreach (var a in gecmis.YaklasanAsilar)
                        sb.AppendLine($"- **{a.AsiAdi}**: {a.SonrakiAsiTarihi:dd.MM.yyyy} ({a.Durum})");

                sb.AppendLine("\n✅ **Tamamlanan Aşılar:**");
                if (gecmis.GecmisAsilar.Count == 0)
                    sb.AppendLine("- Geçmiş aşı kaydı bulunmuyor.");
                else
                    foreach (var a in gecmis.GecmisAsilar)
                        sb.AppendLine($"- **{a.AsiAdi}** ({a.YapildigiTarih:dd.MM.yyyy}) - Hekim: {a.UygulayanVeteriner ?? "Belirtilmemiş"}");

                return Json(new { cevap = sb.ToString() });
            }

            // 6. UYGUN SAATLER VE BELİRLİ SAATTE MÜSAİT HEKİM SORGULAMA
            if (kucukMesaj.Contains("uygun") || kucukMesaj.Contains("müsait") || kucukMesaj.Contains("saat"))
            {
                DateTime hedefTarih = DateTime.Today.AddDays(1);
                string tarihsizMesaj = hamMesaj;

                if (kucukMesaj.Contains("bugün"))
                {
                    hedefTarih = DateTime.Today;
                }
                else
                {
                    var isoTarihMatch = Regex.Match(hamMesaj, @"\b(\d{4}-\d{2}-\d{2})\b");
                    var trTarihMatch = Regex.Match(hamMesaj, @"\b(\d{2}\.\d{2}\.\d{4})\b");

                    if (isoTarihMatch.Success && DateTime.TryParseExact(isoTarihMatch.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedIso))
                    {
                        hedefTarih = parsedIso;
                        tarihsizMesaj = tarihsizMesaj.Replace(isoTarihMatch.Value, " ");
                    }
                    else if (trTarihMatch.Success && DateTime.TryParseExact(trTarihMatch.Value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTr))
                    {
                        hedefTarih = parsedTr;
                        tarihsizMesaj = tarihsizMesaj.Replace(trTarihMatch.Value, " ");
                    }
                }

                if (hedefTarih.Date < DateTime.Today)
                {
                    return Json(new { cevap = "Geçmiş bir tarih için uygun randevu saati sorgulanamaz." });
                }

                string? arananSaat = null;
                var saatMatch = Regex.Match(tarihsizMesaj, @"(?:saat\s*)?\b([01]?\d|2[0-3])[:\.]([0-5]\d)\b", RegexOptions.IgnoreCase);
                if (saatMatch.Success)
                {
                    int saat = int.Parse(saatMatch.Groups[1].Value);
                    string dakika = saatMatch.Groups[2].Value;
                    arananSaat = $"{saat:D2}:{dakika}";
                }

                var uygunluklar = await _klinikServisi.UygunHekimVeSaatleriGetirAsync(hedefTarih, null);

                string? subeFiltre = null;
                if (kucukMesaj.Contains("gebze")) subeFiltre = "Gebze";
                else if (kucukMesaj.Contains("serdivan")) subeFiltre = "Serdivan";

                if (!string.IsNullOrEmpty(subeFiltre))
                {
                    uygunluklar = uygunluklar
                        .Where(u => u.KlinikAdi.Contains(subeFiltre, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                var sb = new StringBuilder();
                string subeBaslik = string.IsNullOrEmpty(subeFiltre) ? "" : $" ({subeFiltre} Şubesi)";

                if (!string.IsNullOrEmpty(arananSaat))
                {
                    var oSaatteMusaitler = uygunluklar
                        .Where(u => u.UygunSaatler.Contains(arananSaat))
                        .ToList();

                    sb.AppendLine($"🕒 **{hedefTarih:dd.MM.yyyy} Saat {arananSaat}{subeBaslik} İçin Müsait Hekimler:**");

                    if (oSaatteMusaitler.Count == 0)
                    {
                        sb.AppendLine($"Maalesef **{hedefTarih:dd.MM.yyyy} saat {arananSaat}**{subeBaslik} için uygun veteriner hekim bulunmuyor.");
                    }
                    else
                    {
                        foreach (var u in oSaatteMusaitler)
                        {
                            sb.AppendLine($"\n👨‍⚕️ **{u.HekimAdSoyad}**");
                            sb.AppendLine($"   Şube: {u.KlinikAdi} • Uzmanlık: {u.UzmanlikAlani}");
                        }
                    }

                    return Json(new { cevap = sb.ToString() });
                }

                sb.AppendLine($"🕒 **{hedefTarih:dd.MM.yyyy}{subeBaslik} İçin Uygun Hekim ve Saatler:**");

                if (uygunluklar.Count == 0)
                {
                    sb.AppendLine("Bu tarihte uygun hekim veya boş saat bulunamadı.");
                }
                else
                {
                    foreach (var u in uygunluklar)
                    {
                        var saatler = u.UygunSaatler.Count > 0
                            ? string.Join(", ", u.UygunSaatler)
                            : "Dolu / Mesai Dışı";
                        sb.AppendLine($"\n👨‍⚕️ **{u.HekimAdSoyad}** ({u.KlinikAdi} - {u.UzmanlikAlani})");
                        sb.AppendLine($"   Saatler: {saatler}");
                    }
                }

                return Json(new { cevap = sb.ToString() });
            }

            // 7. ŞUBELER VE VETERİNER HEKİM LİSTESİ
            if (kucukMesaj.Contains("şube") || kucukMesaj.Contains("sube") || kucukMesaj.Contains("veteriner") || kucukMesaj.Contains("hekim") || kucukMesaj.Contains("doktor"))
            {
                var hekimler = await _klinikServisi.TumHekimleriGetirAsync();
                if (hekimler.Count == 0)
                {
                    return Json(new { cevap = "Sistemde kayıtlı veteriner hekim bulunamadı." });
                }

                var sb = new StringBuilder();
                sb.AppendLine("🏥 **Şubelerimiz ve Görevli Veteriner Hekimler:**");

                foreach (var grup in hekimler.GroupBy(h => h.KlinikAdi))
                {
                    sb.AppendLine($"\n📍 **{grup.Key}**");
                    foreach (var h in grup)
                    {
                        sb.AppendLine($"- **{h.AdSoyad}** ({h.UzmanlikAlani})");
                        sb.AppendLine($"  Çalışma: {h.CalismaGunleri} • {h.MesaiSaatleri}");
                    }
                }

                return Json(new { cevap = sb.ToString() });
            }

            // VARSAYILAN YARDIM MESAJI (Role göre özel hızlı komutlar)
            if (yetkiliPersonel)
            {
                return Json(new
                {
                    cevap = "Merhaba! Personel asistanı olarak size şu konularda yardımcı olabilirim:\n" +
                            "[SECENEK:Onay bekleyen randevular]\n" +
                            "[SECENEK:Hangi şubede hangi veteriner var?]\n" +
                            "[SECENEK:Yarın uygun saatler]"
                });
            }

            return Json(new
            {
                cevap = "Merhaba! Aşağıdaki hazır komutlara tıklayabilir veya kendi sorunuzu yazabilirsiniz:\n" +
                        "[SECENEK:Hangi şubede hangi veteriner var?]\n" +
                        "[SECENEK:Randevularım]\n" +
                        "[SECENEK:Mert Kaya için 15.12.2026 saat 10.00 Badem adına randevu oluştur]"
            });
        }
    }
}
