using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Models;
using VeterinerKlinigiSistemi.Services;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize]
    public class MusteriController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly IKlinikServisi _klinikServisi;

        public MusteriController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env,
            IKlinikServisi klinikServisi)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
            _klinikServisi = klinikServisi;
        }

        private List<string> HayvanTurleriGetir() => new List<string>
        {
            "Kedi",
            "Köpek",
            "Kuş",
            "Tavşan",
            "Hamster / Kemirgen",
            "Kaplumbağa / Sürüngen",
            "Diğer"
        };

        // ==================== 1. EVCİL HAYVANLARIM (CRUD + AŞI & MUAYENE GEÇMİŞİ) ====================
        public async Task<IActionResult> Hayvanlarim()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .Include(h => h.AsiKayitlari)
                .Include(h => h.Randevular)
                .ToListAsync();

            return View(hayvanlar);
        }

        public IActionResult HayvanEkle()
        {
            ViewBag.Turler = new SelectList(HayvanTurleriGetir());
            return View(new EvcilHayvan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HayvanEkle([Bind("Ad,Tur,Irk,Cinsiyet,DogumTarihi,Kilo")] EvcilHayvan hayvan, IFormFile? fotografDosyasi)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            hayvan.SahipId = userId;
            ModelState.Remove(nameof(hayvan.SahipId));
            FotografiDogrula(fotografDosyasi);

            if (ModelState.IsValid)
            {
                if (fotografDosyasi != null && fotografDosyasi.Length > 0)
                {
                    hayvan.FotografUrl = await FotografKaydetAsync(fotografDosyasi);
                }

                _context.EvcilHayvanlar.Add(hayvan);
                await _context.SaveChangesAsync();
                TempData["Basari"] = $"{hayvan.Ad} başarıyla eklendi.";
                return RedirectToAction(nameof(Hayvanlarim));
            }

            ViewBag.Turler = new SelectList(HayvanTurleriGetir(), hayvan.Tur);
            return View(hayvan);
        }

        public async Task<IActionResult> HayvanDuzenle(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);
            if (hayvan == null) return NotFound();

            ViewBag.Turler = new SelectList(HayvanTurleriGetir(), hayvan.Tur);
            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HayvanDuzenle(int id, EvcilHayvan formModel, IFormFile? fotografDosyasi)
        {
            if (id != formModel.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);
            if (hayvan == null) return NotFound();

            ModelState.Remove(nameof(formModel.SahipId));
            FotografiDogrula(fotografDosyasi);

            if (ModelState.IsValid)
            {
                hayvan.Ad = formModel.Ad;
                hayvan.Tur = formModel.Tur;
                hayvan.Irk = formModel.Irk;
                hayvan.Cinsiyet = formModel.Cinsiyet;
                hayvan.DogumTarihi = formModel.DogumTarihi;
                hayvan.Kilo = formModel.Kilo;

                if (fotografDosyasi != null && fotografDosyasi.Length > 0)
                {
                    hayvan.FotografUrl = await FotografKaydetAsync(fotografDosyasi);
                }

                await _context.SaveChangesAsync();
                TempData["Basari"] = $"{hayvan.Ad} bilgileri güncellendi.";
                return RedirectToAction(nameof(Hayvanlarim));
            }

            ViewBag.Turler = new SelectList(HayvanTurleriGetir(), formModel.Tur);
            return View(formModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HayvanSil(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);

            if (hayvan != null)
            {
                if (hayvan.Randevular.Any())
                {
                    TempData["Hata"] = "Randevu geçmişi bulunan evcil hayvan kaydı silinemez.";
                    return RedirectToAction(nameof(Hayvanlarim));
                }

                _context.EvcilHayvanlar.Remove(hayvan);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Evcil hayvan kaydı silindi.";
            }
            return RedirectToAction(nameof(Hayvanlarim));
        }

        // Evcil Hayvan Detay: Dijital Aşı Karnesi + Muayene Geçmişi
        public async Task<IActionResult> HayvanDetay(int id)
        {
            var userId = _userManager.GetUserId(User);
            var hayvan = await _context.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                    .ThenInclude(a => a.UygulayanVeteriner)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .Include(h => h.Randevular)
                    .ThenInclude(r => r.Veteriner)
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == userId);

            if (hayvan == null) return NotFound();
            return View(hayvan);
        }

        // Yalnızca resim dosyalarına ve en fazla 5 MB'a izin verir
        private void FotografiDogrula(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return;

            string[] izinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
            if (!izinliUzantilar.Contains(Path.GetExtension(dosya.FileName).ToLowerInvariant()))
                ModelState.AddModelError(string.Empty, "Fotoğraf yalnızca JPG, PNG veya WEBP olabilir.");
            else if (dosya.Length > 5 * 1024 * 1024)
                ModelState.AddModelError(string.Empty, "Fotoğraf en fazla 5 MB olabilir.");
        }
        private async Task<string> FotografKaydetAsync(IFormFile dosya)
        {
            var klasor = Path.Combine(_env.WebRootPath, "uploads", "pets");
            Directory.CreateDirectory(klasor);

            var uzanti = Path.GetExtension(dosya.FileName);
            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var stream = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(stream);
            }

            return $"/uploads/pets/{dosyaAdi}";
        }

        // ==================== 2. RANDEVU YÖNETİMİ & ÇAKIŞMA KONTROLÜ ====================
        public async Task<IActionResult> Randevularim()
        {
            var userId = _userManager.GetUserId(User);
            var randevular = await _context.Randevular
                .Where(r => r.MusteriId == userId)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                    .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(randevular);
        }

        public async Task<IActionResult> RandevuAl()
        {
            var userId = _userManager.GetUserId(User);
            var hayvanlar = await _context.EvcilHayvanlar
                .Where(h => h.SahipId == userId)
                .ToListAsync();

            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Randevu alabilmek için önce en az bir evcil hayvan eklemelisiniz.";
                return RedirectToAction(nameof(HayvanEkle));
            }

            await RandevuFormVerileriniDoldurAsync(userId!);
            return View(new Randevu
            {
                RandevuTarihi = DateTime.Today.AddDays(1).AddHours(10)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuAl(Randevu randevu, int? seciliKlinikId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            ModelState.Remove(nameof(randevu.MusteriId));

            if (ModelState.IsValid)
            {
                // Tüm randevu kuralları servis katmanında kontrol edilir
                var sonuc = await _klinikServisi.RandevuOlusturAsync(IstegeDonustur(randevu), userId);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = "Randevu talebiniz oluşturuldu. Klinik onayı bekleniyor.";
                    return RedirectToAction(nameof(Randevularim));
                }

                ModelState.AddModelError(nameof(randevu.RandevuTarihi), sonuc.Mesaj);
            }

            await RandevuFormVerileriniDoldurAsync(userId, seciliKlinikId, randevu.VeterinerId, randevu.HizmetId);
            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuIptal(int id)
        {
            var userId = _userManager.GetUserId(User);
            var randevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.MusteriId == userId);

            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Beklemede)
            {
                TempData["Hata"] = "Onaylanmış veya tamamlanmış randevular müşteri tarafından iptal edilemez. Lütfen klinik ile iletişime geçiniz.";
                return RedirectToAction(nameof(Randevularim));
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Beklemedeki randevunuz iptal edildi.";
            return RedirectToAction(nameof(Randevularim));
        }

        // RANDEVU DÜZENLEME (GET) - Sadece Beklemede olan kendi randevusu
        public async Task<IActionResult> RandevuDuzenle(int id)
        {
            var userId = _userManager.GetUserId(User);
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id && r.MusteriId == userId);

            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Beklemede)
            {
                TempData["Hata"] = "Sadece 'Beklemede' durumundaki randevular düzenlenebilir.";
                return RedirectToAction(nameof(Randevularim));
            }

            await RandevuFormVerileriniDoldurAsync(userId!, randevu.Veteriner?.KlinikId, randevu.VeterinerId, randevu.HizmetId);
            return View(randevu);
        }

        // RANDEVU DÜZENLEME (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuDuzenle(int id, Randevu formModel, int? seciliKlinikId)
        {
            if (id != formModel.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            var mevcutRandevu = await _context.Randevular
                .FirstOrDefaultAsync(r => r.Id == id && r.MusteriId == userId);

            if (mevcutRandevu == null) return NotFound();

            if (mevcutRandevu.Durum != RandevuDurumu.Beklemede)
            {
                TempData["Hata"] = "Sadece 'Beklemede' durumundaki randevular düzenlenebilir.";
                return RedirectToAction(nameof(Randevularim));
            }

            ModelState.Remove(nameof(formModel.MusteriId));

            if (ModelState.IsValid)
            {
                var sonuc = await _klinikServisi.RandevuGuncelleAsync(id, IstegeDonustur(formModel), userId!);
                if (sonuc.Basarili)
                {
                    TempData["Basari"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Randevularim));
                }

                ModelState.AddModelError(nameof(formModel.RandevuTarihi), sonuc.Mesaj);
            }

            await RandevuFormVerileriniDoldurAsync(userId!, seciliKlinikId, formModel.VeterinerId, formModel.HizmetId);
            return View(formModel);
        }

        // Formdan gelen randevuyu servis katmanının beklediği DTO'ya çevirir
        private static RandevuOlusturIstekDto IstegeDonustur(Randevu randevu) => new()
        {
            EvcilHayvanId = randevu.EvcilHayvanId,
            VeterinerId = randevu.VeterinerId,
            HizmetId = randevu.HizmetId,
            RandevuTarihi = randevu.RandevuTarihi,
            MusteriNotu = randevu.MusteriNotu
        };

        // AJAX: Seçilen şubeye göre hekimleri getir
        [HttpGet]
        public async Task<IActionResult> SubeHekimleriGetir(int klinikId)
        {
            var hekimler = await _context.Veterinerler
                .Where(v => v.KlinikId == klinikId)
                .Select(v => new
                {
                    id = v.Id,
                    adSoyad = v.AdSoyad,
                    uzmanlik = v.UzmanlikAlani,
                    calismaGunleri = v.CalismaGunleri,
                    mesai = $"{v.MesaiBaslangic:hh\\:mm} - {v.MesaiBitis:hh\\:mm}"
                })
                .ToListAsync();

            return Json(hekimler);
        }

        // AJAX: Seçilen hekime göre verebildiği hizmetleri getir
        [HttpGet]
        public async Task<IActionResult> HekimHizmetleriGetir(int veterinerId)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null) return Json(new List<object>());

            var hizmetler = veteriner.Hizmetler.Select(h => new
            {
                id = h.Id,
                ad = h.Ad,
                sure = h.SureDakika,
                ucret = h.Ucret
            });

            return Json(hizmetler);
        }

        private async Task RandevuFormVerileriniDoldurAsync(string userId, int? seciliKlinikId = null, int? seciliVeterinerId = null, int? seciliHizmetId = null)
        {
            ViewBag.Hayvanlar = new SelectList(
                await _context.EvcilHayvanlar.Where(h => h.SahipId == userId).ToListAsync(),
                "Id", "Ad");

            ViewBag.Klinikler = new SelectList(
                await _context.Klinikler.ToListAsync(),
                "Id", "Ad", seciliKlinikId);

            ViewBag.SeciliKlinikId = seciliKlinikId;
            ViewBag.SeciliVeterinerId = seciliVeterinerId;
            ViewBag.SeciliHizmetId = seciliHizmetId;
        }
    }
}