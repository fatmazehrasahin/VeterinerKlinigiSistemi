using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize]
    public class MusteriController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public MusteriController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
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
        public async Task<IActionResult> HayvanEkle(EvcilHayvan hayvan, IFormFile? fotografDosyasi)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId)) return Challenge();

            hayvan.SahipId = userId;
            ModelState.Remove(nameof(hayvan.SahipId));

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

            randevu.MusteriId = userId;
            randevu.Durum = RandevuDurumu.Beklemede;
            ModelState.Remove(nameof(randevu.MusteriId));

            // 1. Geçmiş tarih kontrolü
            if (randevu.RandevuTarihi <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(randevu.RandevuTarihi), "Geçmiş bir tarih veya saat için randevu alınamaz.");
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == randevu.VeterinerId);

            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Id == randevu.HizmetId);

            if (veteriner != null && hizmet != null)
            {
                // 2. Hekimin seçilen hizmeti verip vermediği kontrolü
                if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                {
                    ModelState.AddModelError(nameof(randevu.HizmetId), "Seçilen veteriner hekim bu hizmeti vermemektedir.");
                }

                // 3. Hekimin çalışma günü kontrolü
                var turkceKultur = new CultureInfo("tr-TR");
                var secilenGunAdi = randevu.RandevuTarihi.ToString("dddd", turkceKultur);
                if (!veteriner.CalismaGunleri.Split(',', StringSplitOptions.TrimEntries).Contains(secilenGunAdi, StringComparer.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                        $"{veteriner.AdSoyad} {secilenGunAdi} günleri çalışmamaktadır. (Çalışma günleri: {veteriner.CalismaGunleri})");
                }

                // 4. Hekimin mesai saatleri kontrolü (Hizmet süresi dahil)
                var baslangicSaati = randevu.RandevuTarihi.TimeOfDay;
                var bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

                if (baslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
                {
                    ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                        $"Randevu saati hekimin mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) içinde tamamlanmalıdır.");
                }

                // 5. Dakika bazlı randevu çakışma kontrolü (Bitiş dakikası dahil: <= ve >=)
                var yeniBaslangic = new DateTime(
                    randevu.RandevuTarihi.Year, randevu.RandevuTarihi.Month, randevu.RandevuTarihi.Day,
                    randevu.RandevuTarihi.Hour, randevu.RandevuTarihi.Minute, 0);
                var yeniBitis = yeniBaslangic.AddMinutes(hizmet.SureDakika);

                var ayniGunRandevular = await _context.Randevular
                    .Include(r => r.Hizmet)
                    .Where(r => r.Durum != RandevuDurumu.IptalEdildi
                                && r.RandevuTarihi.Date == yeniBaslangic.Date
                                && (r.VeterinerId == veteriner.Id || r.EvcilHayvanId == randevu.EvcilHayvanId))
                    .ToListAsync();

                var cakisanRandevu = ayniGunRandevular.FirstOrDefault(mevcut =>
                {
                    var mevcutBaslangic = new DateTime(
                        mevcut.RandevuTarihi.Year, mevcut.RandevuTarihi.Month, mevcut.RandevuTarihi.Day,
                        mevcut.RandevuTarihi.Hour, mevcut.RandevuTarihi.Minute, 0);
                    var mevcutSure = mevcut.Hizmet?.SureDakika ?? 30;
                    var mevcutBitis = mevcutBaslangic.AddMinutes(mevcutSure);

                    return yeniBaslangic <= mevcutBitis && yeniBitis >= mevcutBaslangic;
                });

                if (cakisanRandevu != null)
                {
                    var mevcutSure = cakisanRandevu.Hizmet?.SureDakika ?? 30;
                    var doluAralik = $"{cakisanRandevu.RandevuTarihi:HH:mm} - {cakisanRandevu.RandevuTarihi.AddMinutes(mevcutSure):HH:mm}";

                    if (cakisanRandevu.VeterinerId == veteriner.Id)
                    {
                        ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                            $"Seçtiğiniz hekim {doluAralik} saatleri arasında (bitiş dakikası dahil) doludur. Lütfen farklı bir saat seçiniz.");
                    }
                    else
                    {
                        ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                            $"Seçtiğiniz evcil hayvanın {doluAralik} saatleri arasında (bitiş dakikası dahil) başka bir randevusu bulunmaktadır.");
                    }
                }
            }

            if (ModelState.IsValid)
            {
                _context.Randevular.Add(randevu);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu talebiniz oluşturuldu. Klinik onayı bekleniyor.";
                return RedirectToAction(nameof(Randevularim));
            }

            await RandevuFormVerileriniDoldurAsync(userId, seciliKlinikId ?? veteriner?.KlinikId, randevu.VeterinerId, randevu.HizmetId);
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
            await RandevuKurallariniDogrulaAsync(formModel, haricTutulacakRandevuId: id);

            var veteriner = await _context.Veterinerler.FirstOrDefaultAsync(v => v.Id == formModel.VeterinerId);

            if (ModelState.IsValid)
            {
                mevcutRandevu.EvcilHayvanId = formModel.EvcilHayvanId;
                mevcutRandevu.VeterinerId = formModel.VeterinerId;
                mevcutRandevu.HizmetId = formModel.HizmetId;
                mevcutRandevu.RandevuTarihi = formModel.RandevuTarihi;
                mevcutRandevu.MusteriNotu = formModel.MusteriNotu;

                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu bilgileriniz başarıyla güncellendi.";
                return RedirectToAction(nameof(Randevularim));
            }

            await RandevuFormVerileriniDoldurAsync(userId!, seciliKlinikId ?? veteriner?.KlinikId, formModel.VeterinerId, formModel.HizmetId);
            return View(formModel);
        }

        // Ortak Randevu Doğrulama & Çakışma Kontrolü (Hem RandevuAl hem RandevuDuzenle için)
        private async Task RandevuKurallariniDogrulaAsync(Randevu randevu, int? haricTutulacakRandevuId = null)
        {
            if (randevu.RandevuTarihi <= DateTime.Now)
            {
                ModelState.AddModelError(nameof(randevu.RandevuTarihi), "Geçmiş bir tarih veya saat için randevu alınamaz.");
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == randevu.VeterinerId);

            var hizmet = await _context.Hizmetler
                .FirstOrDefaultAsync(h => h.Id == randevu.HizmetId);

            if (veteriner != null && hizmet != null)
            {
                if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                {
                    ModelState.AddModelError(nameof(randevu.HizmetId), "Seçilen veteriner hekim bu hizmeti vermemektedir.");
                }

                var turkceKultur = new CultureInfo("tr-TR");
                var secilenGunAdi = randevu.RandevuTarihi.ToString("dddd", turkceKultur);
                if (!veteriner.CalismaGunleri.Split(',', StringSplitOptions.TrimEntries).Contains(secilenGunAdi, StringComparer.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                        $"{veteriner.AdSoyad} {secilenGunAdi} günleri çalışmamaktadır. (Çalışma günleri: {veteriner.CalismaGunleri})");
                }

                var baslangicSaati = randevu.RandevuTarihi.TimeOfDay;
                var bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

                if (baslangicSaati < veteriner.MesaiBaslangic || bitisSaati > veteriner.MesaiBitis)
                {
                    ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                        $"Randevu saati hekimin mesai saatleri ({veteriner.MesaiBaslangic:hh\\:mm} - {veteriner.MesaiBitis:hh\\:mm}) içinde tamamlanmalıdır.");
                }

                var yeniBaslangic = new DateTime(
                    randevu.RandevuTarihi.Year, randevu.RandevuTarihi.Month, randevu.RandevuTarihi.Day,
                    randevu.RandevuTarihi.Hour, randevu.RandevuTarihi.Minute, 0);
                var yeniBitis = yeniBaslangic.AddMinutes(hizmet.SureDakika);

                var ayniGunRandevular = await _context.Randevular
                    .Include(r => r.Hizmet)
                    .Where(r => r.Durum != RandevuDurumu.IptalEdildi
                                && (!haricTutulacakRandevuId.HasValue || r.Id != haricTutulacakRandevuId.Value)
                                && r.RandevuTarihi.Date == yeniBaslangic.Date
                                && (r.VeterinerId == veteriner.Id || r.EvcilHayvanId == randevu.EvcilHayvanId))
                    .ToListAsync();

                var cakisanRandevu = ayniGunRandevular.FirstOrDefault(mevcut =>
                {
                    var mevcutBaslangic = new DateTime(
                        mevcut.RandevuTarihi.Year, mevcut.RandevuTarihi.Month, mevcut.RandevuTarihi.Day,
                        mevcut.RandevuTarihi.Hour, mevcut.RandevuTarihi.Minute, 0);
                    var mevcutSure = mevcut.Hizmet?.SureDakika ?? 30;
                    var mevcutBitis = mevcutBaslangic.AddMinutes(mevcutSure);

                    return yeniBaslangic <= mevcutBitis && yeniBitis >= mevcutBaslangic;
                });

                if (cakisanRandevu != null)
                {
                    var mevcutSure = cakisanRandevu.Hizmet?.SureDakika ?? 30;
                    var doluAralik = $"{cakisanRandevu.RandevuTarihi:HH:mm} - {cakisanRandevu.RandevuTarihi.AddMinutes(mevcutSure):HH:mm}";

                    ModelState.AddModelError(nameof(randevu.RandevuTarihi),
                        cakisanRandevu.VeterinerId == veteriner.Id
                            ? $"Seçtiğiniz hekim {doluAralik} saatleri arasında (bitiş dakikası dahil) doludur."
                            : $"Seçtiğiniz evcil hayvanın {doluAralik} saatleri arasında başka bir randevusu bulunmaktadır.");
                }
            }
        }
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