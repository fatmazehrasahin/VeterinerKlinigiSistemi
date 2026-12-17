using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Services
{
    public class KlinikServisi : IKlinikServisi
    {
        private readonly ApplicationDbContext _context;

        public KlinikServisi(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<HekimDto>> TumHekimleriGetirAsync()
        {
            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Select(v => new HekimDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : "Merkez Şube",
                    CalismaGunleri = v.CalismaGunleri,
                    MesaiSaatleri = $"{v.MesaiBaslangic:hh\\:mm} - {v.MesaiBitis:hh\\:mm}",
                    SunduguHizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();
        }

        public async Task<List<HekimUygunlukDto>> UygunHekimVeSaatleriGetirAsync(DateTime tarih, int? hizmetId = null)
        {
            Hizmet? secilenHizmet = null;
            if (hizmetId.HasValue)
            {
                secilenHizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId.Value);
                if (secilenHizmet == null)
                    return new List<HekimUygunlukDto>();
            }

            int islemSuresi = secilenHizmet?.SureDakika ?? 30;
            string hizmetAdi = secilenHizmet?.Ad ?? "Genel Muayene (30 dk)";

            var hekimlerSorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .AsQueryable();

            if (secilenHizmet != null)
            {
                hekimlerSorgu = hekimlerSorgu.Where(v => v.Hizmetler.Any(h => h.Id == secilenHizmet.Id));
            }

            var tumHekimler = await hekimlerSorgu.ToListAsync();

            var oGunRandevular = await _context.Randevular
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.RandevuTarihi.Date == tarih.Date)
                .ToListAsync();

            var sonuc = new List<HekimUygunlukDto>();

            foreach (var hekim in tumHekimler)
            {
                if (!HekimOGunCalisiyorMu(hekim, tarih))
                    continue;

                var hekimRandevulari = oGunRandevular.Where(r => r.VeterinerId == hekim.Id).ToList();
                var uygunSaatler = new List<string>();

                // 30 dakikalık slotlarla mesai içindeki boş saatleri tara
                var slotBaslangic = hekim.MesaiBaslangic;
                while (slotBaslangic.Add(TimeSpan.FromMinutes(islemSuresi)) <= hekim.MesaiBitis)
                {
                    var adayBaslangic = tarih.Date.Add(slotBaslangic);
                    var adayBitis = adayBaslangic.AddMinutes(islemSuresi);

                    if (adayBaslangic > DateTime.Now)
                    {
                        bool cakisiyor = hekimRandevulari.Any(mevcut => CakisiyorMu(adayBaslangic, adayBitis, mevcut));

                        if (!cakisiyor)
                        {
                            uygunSaatler.Add(slotBaslangic.ToString(@"hh\:mm"));
                        }
                    }

                    slotBaslangic = slotBaslangic.Add(TimeSpan.FromMinutes(30));
                }

                if (uygunSaatler.Any())
                {
                    sonuc.Add(new HekimUygunlukDto
                    {
                        HekimId = hekim.Id,
                        HekimAdSoyad = hekim.AdSoyad,
                        UzmanlikAlani = hekim.UzmanlikAlani,
                        KlinikAdi = hekim.Klinik?.Ad ?? "Merkez Şube",
                        Tarih = tarih.ToString("yyyy-MM-dd"),
                        HizmetAdi = hizmetAdi,
                        HizmetSuresiDakika = islemSuresi,
                        UygunSaatler = uygunSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<GenelCiroRaporuDto> HizmetCiroRaporuGetirAsync()
        {
            var hizmetler = await _context.Hizmetler
                .Include(h => h.Randevular)
                .ToListAsync();

            var detaylar = hizmetler.Select(h =>
            {
                var aktifRandevular = h.Randevular.Where(r => r.Durum != RandevuDurumu.IptalEdildi).ToList();
                var tamamlananSayisi = aktifRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);
                var bekleyenOnayliSayisi = aktifRandevular.Count(r => r.Durum == RandevuDurumu.Beklemede || r.Durum == RandevuDurumu.Onaylandi);

                return new HizmetCiroDto
                {
                    HizmetId = h.Id,
                    HizmetAdi = h.Ad,
                    BirimUcret = h.Ucret,
                    ToplamRandevuSayisi = aktifRandevular.Count,
                    TamamlananRandevuSayisi = tamamlananSayisi,
                    BekleyenVeyaOnayliSayisi = bekleyenOnayliSayisi,
                    TamamlananCiro = aktifRandevular.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                    TahminiToplamCiro = aktifRandevular.Sum(r => r.Ucret)
                };
            })
            .OrderByDescending(x => x.TahminiToplamCiro)
            .ToList();

            return new GenelCiroRaporuDto
            {
                RaporTarihi = DateTime.Now,
                GenelToplamRandevu = detaylar.Sum(d => d.ToplamRandevuSayisi),
                GenelTamamlananCiro = detaylar.Sum(d => d.TamamlananCiro),
                HizmetDetaylari = detaylar
            };
        }

        public async Task<HayvanAsiGecmisiDto?> HayvanAsiGecmisiGetirAsync(int hayvanId, string? sahipId = null)
        {
            var sorgu = _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .Include(h => h.AsiKayitlari)
                    .ThenInclude(a => a.UygulayanVeteriner)
                .AsQueryable();

            if (!string.IsNullOrEmpty(sahipId))
            {
                sorgu = sorgu.Where(h => h.SahipId == sahipId);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(h => h.Id == hayvanId);
            if (hayvan == null) return null;

            var bugun = DateTime.Today;

            var gecmisAsilar = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiAsiTarihi = a.SonrakiAsiTarihi,
                    UygulayanVeteriner = a.UygulayanVeteriner?.AdSoyad,
                    Notlar = a.Notlar,
                    Durum = "Tamamlandı"
                })
                .ToList();

            var yaklasanAsilar = hayvan.AsiKayitlari
                .Where(a => a.SonrakiAsiTarihi.HasValue)
                .OrderBy(a => a.SonrakiAsiTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih,
                    SonrakiAsiTarihi = a.SonrakiAsiTarihi,
                    UygulayanVeteriner = a.UygulayanVeteriner?.AdSoyad,
                    Notlar = a.Notlar,
                    Durum = a.SonrakiAsiTarihi!.Value.Date < bugun ? "Gecikti" : "Yaklaşıyor"
                })
                .ToList();

            return new HayvanAsiGecmisiDto
            {
                HayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk ?? "-",
                SahipAdSoyad = hayvan.Sahip?.AdSoyad ?? "-",
                GecmisAsilar = gecmisAsilar,
                YaklasanAsilar = yaklasanAsilar
            };
        }

        // Yeni randevu oluşturur (MVC, REST API, MCP ve Klinik Asistanı bu metodu kullanır)
        public async Task<RandevuIslemSonucDto> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string musteriId)
        {
            var hata = await RandevuKurallariniKontrolEtAsync(istek, musteriId);
            if (hata != null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = hata };

            var hizmet = await _context.Hizmetler.FirstAsync(h => h.Id == istek.HizmetId);

            var yeniRandevu = new Randevu
            {
                MusteriId = musteriId,
                EvcilHayvanId = istek.EvcilHayvanId,
                VeterinerId = istek.VeterinerId,
                HizmetId = istek.HizmetId,
                RandevuTarihi = DakikayaYuvarla(istek.RandevuTarihi),
                MusteriNotu = istek.MusteriNotu,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Beklemede
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId);
            var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);

            return new RandevuIslemSonucDto
            {
                Basarili = true,
                Mesaj = $"{hayvan?.Ad} için {veteriner?.AdSoyad} hekimine {yeniRandevu.RandevuTarihi:dd.MM.yyyy HH:mm} tarihli randevu oluşturuldu.",
                RandevuId = yeniRandevu.Id,
                Durum = yeniRandevu.Durum.ToString()
            };
        }

        // Müşterinin kendi bekleyen randevusunu günceller
        public async Task<RandevuIslemSonucDto> RandevuGuncelleAsync(int randevuId, RandevuOlusturIstekDto istek, string musteriId)
        {
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == randevuId && r.MusteriId == musteriId);

            if (randevu == null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Randevu bulunamadı." };

            if (randevu.Durum != RandevuDurumu.Beklemede)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Sadece 'Beklemede' durumundaki randevular düzenlenebilir." };

            // Randevu kendisiyle çakışmasın diye kendi Id'si kontrol dışında tutulur
            var hata = await RandevuKurallariniKontrolEtAsync(istek, musteriId, randevuId);
            if (hata != null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = hata };

            var hizmet = await _context.Hizmetler.FirstAsync(h => h.Id == istek.HizmetId);

            randevu.EvcilHayvanId = istek.EvcilHayvanId;
            randevu.VeterinerId = istek.VeterinerId;
            randevu.HizmetId = istek.HizmetId;
            randevu.RandevuTarihi = DakikayaYuvarla(istek.RandevuTarihi);
            randevu.MusteriNotu = istek.MusteriNotu;
            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;
            await _context.SaveChangesAsync();

            return new RandevuIslemSonucDto
            {
                Basarili = true,
                Mesaj = "Randevu bilgileriniz başarıyla güncellendi.",
                RandevuId = randevu.Id,
                Durum = randevu.Durum.ToString()
            };
        }

        // ==================== RANDEVU KURALLARI (TEK YER) ====================
        // Kurallara uygunsa null, değilse kullanıcıya gösterilecek hata mesajını döndürür
        private async Task<string?> RandevuKurallariniKontrolEtAsync(RandevuOlusturIstekDto istek, string musteriId, int? haricRandevuId = null)
        {
            // 1. Hayvan bu müşteriye mi ait?
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == musteriId);
            if (hayvan == null)
                return "Evcil hayvan bulunamadı veya bu hayvana erişim yetkiniz yok.";

            // 2. Tarih geçmişte mi?
            if (istek.RandevuTarihi <= DateTime.Now)
                return "Geçmiş bir tarih veya saat için randevu alınamaz.";

            // 3. Hekim ve hizmet var mı, hekim bu hizmeti veriyor mu?
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);
            if (veteriner == null)
                return "Seçilen veteriner hekim bulunamadı.";

            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == istek.HizmetId);
            if (hizmet == null)
                return "Seçilen hizmet bulunamadı.";

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                return "Seçilen veteriner hekim bu hizmeti vermemektedir.";

            // 4. Hekim o gün çalışıyor mu?
            if (!HekimOGunCalisiyorMu(veteriner, istek.RandevuTarihi))
                return $"{veteriner.AdSoyad} {GunAdi(istek.RandevuTarihi)} günleri çalışmamaktadır. (Çalışma günleri: {veteriner.CalismaGunleri})";

            // 5. Randevu, hizmet süresiyle birlikte mesai saatlerine sığıyor mu?
            var baslangic = DakikayaYuvarla(istek.RandevuTarihi);
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (baslangic < baslangic.Date.Add(veteriner.MesaiBaslangic) || bitis > baslangic.Date.Add(veteriner.MesaiBitis))
                return $"Randevu saati hekimin mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) içinde tamamlanmalıdır.";

            // 6. Hekimin veya hayvanın aynı saatte başka randevusu var mı?
            var ayniGunRandevular = await _context.Randevular
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi
                            && (haricRandevuId == null || r.Id != haricRandevuId)
                            && r.RandevuTarihi.Date == baslangic.Date
                            && (r.VeterinerId == veteriner.Id || r.EvcilHayvanId == hayvan.Id))
                .ToListAsync();

            var cakisan = ayniGunRandevular.FirstOrDefault(r => CakisiyorMu(baslangic, bitis, r));
            if (cakisan != null)
            {
                var doluBitis = cakisan.RandevuTarihi.AddMinutes(cakisan.SureDakika);
                var kim = cakisan.VeterinerId == veteriner.Id ? "Seçtiğiniz hekimin" : "Seçtiğiniz evcil hayvanın";
                return $"{kim} {cakisan.RandevuTarihi:HH:mm} - {doluBitis:HH:mm} saatleri arasında (bitiş dakikası dahil) başka bir randevusu var. Lütfen farklı bir saat seçiniz.";
            }

            return null;
        }

        private static string GunAdi(DateTime tarih) => tarih.ToString("dddd", new CultureInfo("tr-TR"));

        // Günler virgülden bölünüp tam eşleştirilir ("Pazar", "Pazartesi" ile karışmasın diye)
        private static bool HekimOGunCalisiyorMu(Veteriner hekim, DateTime tarih) =>
            hekim.CalismaGunleri.Split(',', StringSplitOptions.TrimEntries)
                .Contains(GunAdi(tarih), StringComparer.OrdinalIgnoreCase);

        // İki zaman aralığı kesişiyor mu? (Bitiş dakikası da dolu sayılır)
        private static bool CakisiyorMu(DateTime baslangic, DateTime bitis, Randevu mevcut)
        {
            var mevcutBaslangic = DakikayaYuvarla(mevcut.RandevuTarihi);
            var mevcutBitis = mevcutBaslangic.AddMinutes(mevcut.SureDakika);
            return baslangic <= mevcutBitis && bitis >= mevcutBaslangic;
        }

        // Saniyeleri atar
        private static DateTime DakikayaYuvarla(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
    }
}
