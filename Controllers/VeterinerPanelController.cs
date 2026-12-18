using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerPanelController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task<Veteriner?> GirisYapanHekimiGetirAsync()
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return null;

            return await _context.Veterinerler
                .Include(v => v.Klinik)
                .FirstOrDefaultAsync(v => v.ApplicationUserId == userId);
        }

        // 1. HEKİM DASHBOARD & RANDEVULARIM
        public async Task<IActionResult> Index(string? durumFiltre)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null)
            {
                ViewBag.ProfilHatasi = "Hesabınıza bağlı bir veteriner hekim profili bulunamadı. Lütfen yönetici ile iletişime geçin.";
                return View(new List<Randevu>());
            }

            ViewBag.Hekim = hekim;
            ViewBag.DurumFiltre = durumFiltre;

            var sorgu = _context.Randevular
                .Where(r => r.VeterinerId == hekim.Id)
                .Include(r => r.Musteri)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .AsQueryable();

            var tumRandevular = await sorgu.ToListAsync();
            ViewBag.ToplamRandevu = tumRandevular.Count;
            ViewBag.BekleyenSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Beklemede);
            ViewBag.OnayliSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Onaylandi);
            ViewBag.TamamlananSayisi = tumRandevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi);

            if (!string.IsNullOrEmpty(durumFiltre) && Enum.TryParse<RandevuDurumu>(durumFiltre, out var seciliDurum))
            {
                sorgu = sorgu.Where(r => r.Durum == seciliDurum);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        // 2. SADECE KENDİ RANDEVUSUNU ONAYLA / REDDET
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuDurumGuncelle(int id, RandevuDurumu yeniDurum)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == hekim.Id);

            if (randevu == null)
            {
                TempData["Hata"] = "Sadece size ait randevular üzerinde işlem yapabilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            if (yeniDurum == RandevuDurumu.Tamamlandi && randevu.RandevuTarihi > DateTime.Now)
            {
                TempData["Hata"] = "Randevu tarihi henüz gelmediği için 'Tamamlandı' olarak işaretlenemez.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = yeniDurum;
            await _context.SaveChangesAsync();

            TempData["Basari"] = yeniDurum switch
            {
                RandevuDurumu.Onaylandi => "Randevu onaylandı.",
                RandevuDurumu.IptalEdildi => "Randevu reddedildi / iptal edildi.",
                RandevuDurumu.Tamamlandi => "Randevu tamamlandı olarak işaretlendi.",
                _ => "Randevu durumu güncellendi."
            };

            return RedirectToAction(nameof(Index));
        }

        // 3. MUAYENE TAMAMLA & NOT GİRİŞİ (GET)
        public async Task<IActionResult> MuayeneTamamla(int id)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var randevu = await _context.Randevular
                .Include(r => r.Musteri)
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(h => h!.AsiKayitlari)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == hekim.Id);

            if (randevu == null)
            {
                TempData["Hata"] = "Randevu bulunamadı veya bu randevuya erişim yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            return View(randevu);
        }

        // 3. MUAYENE TAMAMLAMA VE NOT EKLEME (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneTamamla(int id, string? veterinerNotu, bool tamamlandiOlsunMu)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var randevu = await _context.Randevular
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.VeterinerId == hekim.Id);

            if (randevu == null) return NotFound();

            if (tamamlandiOlsunMu && randevu.RandevuTarihi > DateTime.Now)
            {
                TempData["Hata"] = "Randevu tarihi ve saati henüz gelmediği için 'Tamamlandı' olarak kaydedilemez.";
                return RedirectToAction(nameof(MuayeneTamamla), new { id });
            }

            bool asiHizmetiMi = randevu.Hizmet != null &&
                randevu.Hizmet.Ad.Contains("Aşı", StringComparison.OrdinalIgnoreCase);

            if (tamamlandiOlsunMu && asiHizmetiMi && randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                bool asiGirilmisMi = await _context.AsiKayitlari.AnyAsync(a =>
                    a.EvcilHayvanId == randevu.EvcilHayvanId &&
                    a.UygulayanVeterinerId == hekim.Id &&
                    a.YapildigiTarih.Date >= randevu.RandevuTarihi.Date);

                if (!asiGirilmisMi)
                {
                    TempData["Hata"] = "Bu randevu bir aşı hizmetidir. Randevuyu 'Tamamlandı' olarak kapatmadan önce dijital aşı karnesine aşı kaydı girmelisiniz.";
                    return RedirectToAction(nameof(MuayeneTamamla), new { id });
                }
            }

            randevu.VeterinerNotu = veterinerNotu;
            if (tamamlandiOlsunMu)
            {
                randevu.Durum = RandevuDurumu.Tamamlandi;
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Muayene kaydı ve hekim notu güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // 4. DİJİTAL AŞI KAYDI EKLEME (GET)
        public async Task<IActionResult> AsiEkle(int hayvanId, int? randevuId)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .FirstOrDefaultAsync(h => h.Id == hayvanId);

            if (hayvan == null) return NotFound();

            ViewBag.Hayvan = hayvan;
            ViewBag.RandevuId = randevuId;

            return View(new AsiKaydi
            {
                EvcilHayvanId = hayvanId,
                YapildigiTarih = DateTime.Today,
                SonrakiAsiTarihi = DateTime.Today.AddYears(1)
            });
        }

        // 4. DİJİTAL AŞI KAYDI EKLEME (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiEkle(AsiKaydi asiKaydi, int? randevuId)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            asiKaydi.UygulayanVeterinerId = hekim.Id;

            if (ModelState.IsValid)
            {
                _context.AsiKayitlari.Add(asiKaydi);
                await _context.SaveChangesAsync();
                TempData["Basari"] = $"{asiKaydi.AsiAdi} dijital aşı karnesine işlendi.";

                if (randevuId.HasValue)
                {
                    return RedirectToAction(nameof(MuayeneTamamla), new { id = randevuId.Value });
                }
                return RedirectToAction(nameof(Index));
            }

            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .FirstOrDefaultAsync(h => h.Id == asiKaydi.EvcilHayvanId);
            ViewBag.Hayvan = hayvan;
            ViewBag.RandevuId = randevuId;
            return View(asiKaydi);
        }
        // 5. DİJİTAL AŞI KAYDI DÜZENLEME (GET)
        public async Task<IActionResult> AsiDuzenle(int id, int? randevuId)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var asiKaydi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                    .ThenInclude(h => h!.Sahip)
                .FirstOrDefaultAsync(a => a.Id == id && a.UygulayanVeterinerId == hekim.Id);

            if (asiKaydi == null)
            {
                TempData["Hata"] = "Aşı kaydı bulunamadı veya bu kaydı düzenleme yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Hayvan = asiKaydi.EvcilHayvan;
            ViewBag.RandevuId = randevuId;
            return View(asiKaydi);
        }

        // 5. DİJİTAL AŞI KAYDI DÜZENLEME (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiDuzenle(int id, AsiKaydi formModel, int? randevuId)
        {
            if (id != formModel.Id) return NotFound();

            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var asiKaydi = await _context.AsiKayitlari
                .FirstOrDefaultAsync(a => a.Id == id && a.UygulayanVeterinerId == hekim.Id);

            if (asiKaydi == null) return NotFound();

            if (ModelState.IsValid)
            {
                asiKaydi.AsiAdi = formModel.AsiAdi;
                asiKaydi.YapildigiTarih = formModel.YapildigiTarih;
                asiKaydi.SonrakiAsiTarihi = formModel.SonrakiAsiTarihi;
                asiKaydi.Notlar = formModel.Notlar;

                await _context.SaveChangesAsync();
                TempData["Basari"] = $"{asiKaydi.AsiAdi} kaydı güncellendi.";

                if (randevuId.HasValue)
                    return RedirectToAction(nameof(MuayeneTamamla), new { id = randevuId.Value });

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Sahip)
                .FirstOrDefaultAsync(h => h.Id == asiKaydi.EvcilHayvanId);
            ViewBag.RandevuId = randevuId;
            return View(formModel);
        }

        // 6. DİJİTAL AŞI KAYDI SİLME (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AsiSil(int id, int? randevuId)
        {
            var hekim = await GirisYapanHekimiGetirAsync();
            if (hekim == null) return Forbid();

            var asiKaydi = await _context.AsiKayitlari
                .FirstOrDefaultAsync(a => a.Id == id && a.UygulayanVeterinerId == hekim.Id);

            if (asiKaydi == null)
            {
                TempData["Hata"] = "Aşı kaydı bulunamadı veya silme yetkiniz yok.";
                return RedirectToAction(nameof(Index));
            }

            _context.AsiKayitlari.Remove(asiKaydi);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı silindi.";

            if (randevuId.HasValue)
                return RedirectToAction(nameof(MuayeneTamamla), new { id = randevuId.Value });

            return RedirectToAction(nameof(Index));
        }
    }
}