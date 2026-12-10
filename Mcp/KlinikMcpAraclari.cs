using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Services;

namespace VeterinerKlinigiSistemi.Mcp
{
    [McpServerToolType]
    public class KlinikMcpAraclari
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions JsonAyarlari = new()
        {
            WriteIndented = true
        };

        public KlinikMcpAraclari(
            IKlinikServisi klinikServisi,
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _klinikServisi = klinikServisi;
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string? userId, bool yetkiliPersonel) AktifKullaniciBilgisi()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            var yetkili = user != null && (user.IsInRole("Admin") || user.IsInRole("Veteriner"));
            return (userId, yetkili);
        }

        // ARAÇ 1 (Okuma - Ortak Servis): Belirli tarih ve hizmet için uygun hekim ve boş saatleri listeler
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir tarihte (yyyy-MM-dd) ve isteğe bağlı hizmetId için müsait veteriner hekimleri ve boş randevu saatlerini listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Sorgulanacak tarih (yyyy-MM-dd formatında, örn: 2026-12-15)")] string tarih,
            [Description("İsteğe bağlı hizmet ID numarası (belirtilmezse varsayılan genel muayene kullanılır)")] int? hizmetId = null)
        {
            if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return JsonSerializer.Serialize(new { hata = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz." }, JsonAyarlari);
            }

            if (secilenTarih.Date < DateTime.Today)
            {
                return JsonSerializer.Serialize(new { hata = "Geçmiş bir tarih için uygun saat sorgulanamaz." }, JsonAyarlari);
            }

            var sonuc = await _klinikServisi.UygunHekimVeSaatleriGetirAsync(secilenTarih, hizmetId);
            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        // ARAÇ 2 (Okuma - Ortak Servis + Kullanıcı İzolasyonu): Evcil hayvanın geçmiş ve yaklaşan aşı takvimini döner
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Adı verilen evcil hayvanın geçmiş aşılarını ve yaklaşan aşı tarihlerini getirir. Üyeler yalnızca kendi hayvanlarını sorgulayabilir.")]
        public async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı (örn: Bulut, Badem)")] string hayvanAdi)
        {
            if (string.IsNullOrWhiteSpace(hayvanAdi))
            {
                return JsonSerializer.Serialize(new { hata = "Lütfen evcil hayvan adını giriniz." }, JsonAyarlari);
            }

            var (userId, yetkiliPersonel) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
            {
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." }, JsonAyarlari);
            }

            // Hayvanı adına göre bul (Üye ise sadece kendi hayvanları içinde arar)
            var sorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!yetkiliPersonel)
            {
                sorgu = sorgu.Where(h => h.SahipId == userId);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(h => h.Ad.ToLower() == hayvanAdi.Trim().ToLower());
            if (hayvan == null)
            {
                return JsonSerializer.Serialize(new
                {
                    hata = $"'{hayvanAdi}' isimli evcil hayvan bulunamadı veya bu hayvana erişim yetkiniz yok."
                }, JsonAyarlari);
            }

            // Ortak servis katmanını sahip kontrolüyle çağırıyoruz
            string? sahipFiltresi = yetkiliPersonel ? null : userId;
            var asiGecmisi = await _klinikServisi.HayvanAsiGecmisiGetirAsync(hayvan.Id, sahipFiltresi);

            return JsonSerializer.Serialize(asiGecmisi, JsonAyarlari);
        }

        // ARAÇ 3 (Veri Yazan - Ortak Servis + Kullanıcı İzolasyonu): "Bekliyor" durumunda yeni randevu oluşturur
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Evcil hayvan için belirtilen hekim, hizmet ve tarih/saatte 'Bekliyor' durumunda yeni randevu oluşturur. Çakışma veya mesai dışı durum varsa nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın ID numarası")] int evcilHayvanId,
            [Description("Veteriner hekimin ID numarası")] int veterinerId,
            [Description("Alınacak hizmetin ID numarası")] int hizmetId,
            [Description("Randevu tarih ve saati (yyyy-MM-ddTHH:mm formatında, örn: 2026-12-15T14:00)")] string randevuTarihi,
            [Description("İsteğe bağlı müşteri notu")] string? musteriNotu = null)
        {
            var (userId, yetkiliPersonel) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Yetkisiz erişim." }, JsonAyarlari);
            }

            if (!DateTime.TryParse(randevuTarihi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTarih))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçersiz tarih/saat formatı. Lütfen '2026-12-15T14:00' formatında giriniz."
                }, JsonAyarlari);
            }

            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == evcilHayvanId);
            if (hayvan == null)
            {
                return JsonSerializer.Serialize(new { basarili = false, mesaj = "Belirtilen evcil hayvan bulunamadı." }, JsonAyarlari);
            }

            // Müşteri yalnızca kendi evcil hayvanı adına randevu oluşturabilir
            if (!yetkiliPersonel && hayvan.SahipId != userId)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Güvenlik engeli: Yalnızca kendi adınıza kayıtlı evcil hayvanlar için randevu oluşturabilirsiniz."
                }, JsonAyarlari);
            }

            var istek = new RandevuOlusturIstekDto
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = parsedTarih,
                MusteriNotu = musteriNotu
            };

            // Ortak servis katmanındaki iş kuralları (mesai, çakışma, hizmet süresi) çalışır
            var sonuc = await _klinikServisi.RandevuOlusturAsync(istek, hayvan.SahipId);
            return JsonSerializer.Serialize(sonuc, JsonAyarlari);
        }

        // YARDIMCI ARAÇ 4 (Okuma - Kullanıcı İzolasyonu): Kullanıcının kayıtlı hayvanlarını ve mevcut hizmetleri listeler
        [McpServerTool(Name = "hayvanlarim_ve_hizmetler")]
        [Description("Giriş yapmış kullanıcının erişebildiği evcil hayvanların ID bilgilerini ve klinikte sunulan hizmetlerin ID/ücret/süre listesini getirir.")]
        public async Task<string> HayvanlarimVeHizmetler()
        {
            var (userId, yetkiliPersonel) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(userId))
            {
                return JsonSerializer.Serialize(new { hata = "Yetkisiz erişim." }, JsonAyarlari);
            }

            var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!yetkiliPersonel)
            {
                hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == userId);
            }

            var hayvanlar = await hayvanSorgu
                .Select(h => new { h.Id, h.Ad, h.Tur, h.Irk })
                .ToListAsync();

            var hizmetler = await _context.Hizmetler
                .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                .ToListAsync();

            return JsonSerializer.Serialize(new { evcilHayvanlar = hayvanlar, hizmetler }, JsonAyarlari);
        }
    }
}
