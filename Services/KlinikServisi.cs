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
            var turkceKultur = new CultureInfo("tr-TR");
            var gunAdi = tarih.ToString("dddd", turkceKultur);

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
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi && r.RandevuTarihi.Date == tarih.Date)
                .ToListAsync();

            var sonuc = new List<HekimUygunlukDto>();

            foreach (var hekim in tumHekimler)
            {
                if (!hekim.CalismaGunleri.Split(',', StringSplitOptions.TrimEntries).Contains(gunAdi, StringComparer.OrdinalIgnoreCase))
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
                        bool cakisiyor = hekimRandevulari.Any(mevcut =>
                        {
                            var mBaslangic = new DateTime(
                                mevcut.RandevuTarihi.Year, mevcut.RandevuTarihi.Month, mevcut.RandevuTarihi.Day,
                                mevcut.RandevuTarihi.Hour, mevcut.RandevuTarihi.Minute, 0);
                            var mSure = mevcut.Hizmet?.SureDakika ?? 30;
                            var mBitis = mBaslangic.AddMinutes(mSure);

                            return adayBaslangic <= mBitis && adayBitis >= mBaslangic;
                        });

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
                    TamamlananCiro = tamamlananSayisi * h.Ucret,
                    TahminiToplamCiro = aktifRandevular.Count * h.Ucret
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

        public async Task<RandevuIslemSonucDto> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string musteriId)
        {
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == musteriId);

            if (hayvan == null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Evcil hayvan bulunamadı veya bu hayvana erişim yetkiniz yok." };

            if (istek.RandevuTarihi <= DateTime.Now)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Geçmiş bir tarih veya saat için randevu oluşturulamaz." };

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);

            if (veteriner == null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };

            var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == istek.HizmetId);
            if (hizmet == null)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };

            if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Seçilen veteriner hekim bu hizmeti vermemektedir." };

            var turkceKultur = new CultureInfo("tr-TR");
            var secilenGunAdi = istek.RandevuTarihi.ToString("dddd", turkceKultur);
            if (!veteriner.CalismaGunleri.Split(',', StringSplitOptions.TrimEntries).Contains(secilenGunAdi, StringComparer.OrdinalIgnoreCase))
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = $"{veteriner.AdSoyad} {secilenGunAdi} günleri çalışmamaktadır." };

            var baslangicSaati = istek.RandevuTarihi.TimeOfDay;
            var bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));
            if (baslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = $"Randevu saati hekimin mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) içinde olmalıdır." };

            var yeniBaslangic = new DateTime(
                istek.RandevuTarihi.Year, istek.RandevuTarihi.Month, istek.RandevuTarihi.Day,
                istek.RandevuTarihi.Hour, istek.RandevuTarihi.Minute, 0);
            var yeniBitis = yeniBaslangic.AddMinutes(hizmet.SureDakika);

            var ayniGunRandevular = await _context.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.IptalEdildi
                            && r.RandevuTarihi.Date == yeniBaslangic.Date
                            && (r.VeterinerId == veteriner.Id || r.EvcilHayvanId == hayvan.Id))
                .ToListAsync();

            bool cakisiyor = ayniGunRandevular.Any(mevcut =>
            {
                var mBaslangic = new DateTime(
                    mevcut.RandevuTarihi.Year, mevcut.RandevuTarihi.Month, mevcut.RandevuTarihi.Day,
                    mevcut.RandevuTarihi.Hour, mevcut.RandevuTarihi.Minute, 0);
                var mSure = mevcut.Hizmet?.SureDakika ?? 30;
                var mBitis = mBaslangic.AddMinutes(mSure);

                return yeniBaslangic <= mBitis && yeniBitis >= mBaslangic;
            });

            if (cakisiyor)
                return new RandevuIslemSonucDto { Basarili = false, Mesaj = "Seçilen tarih ve saatte hekimin veya evcil hayvanın başka bir randevusu bulunmaktadır." };

            var yeniRandevu = new Randevu
            {
                MusteriId = musteriId,
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veteriner.Id,
                HizmetId = hizmet.Id,
                RandevuTarihi = yeniBaslangic,
                MusteriNotu = istek.MusteriNotu,
                Durum = RandevuDurumu.Beklemede
            };

            _context.Randevular.Add(yeniRandevu);
            await _context.SaveChangesAsync();

            return new RandevuIslemSonucDto
            {
                Basarili = true,
                Mesaj = $"{hayvan.Ad} için {veteriner.AdSoyad} hekimine {yeniBaslangic:dd.MM.yyyy HH:mm} tarihli randevu oluşturuldu.",
                RandevuId = yeniRandevu.Id,
                Durum = yeniRandevu.Durum.ToString()
            };
        }
    }
}