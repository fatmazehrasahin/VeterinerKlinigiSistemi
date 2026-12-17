using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==================== DASHBOARD ====================
        public async Task<IActionResult> Index()
        {
            ViewBag.KlinikSayisi = await _context.Klinikler.CountAsync();
            ViewBag.HizmetSayisi = await _context.Hizmetler.CountAsync();
            ViewBag.VeterinerSayisi = await _context.Veterinerler.CountAsync();
            ViewBag.RandevuSayisi = await _context.Randevular.CountAsync();
            ViewBag.BekleyenRandevuSayisi = await _context.Randevular
                .CountAsync(r => r.Durum == RandevuDurumu.Beklemede);

            var sonRandevular = await _context.Randevular
                .Include(r => r.Musteri)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .OrderByDescending(r => r.RandevuTarihi)
                .Take(5)
                .ToListAsync();

            return View(sonRandevular);
        }

        // ==================== 1. KLİNİK YÖNETİMİ (CRUD) ====================
        public async Task<IActionResult> Klinikler()
        {
            var klinikler = await _context.Klinikler
                .Include(k => k.Veterinerler)
                .ToListAsync();
            return View(klinikler);
        }

        public IActionResult KlinikEkle()
        {
            return View(new Klinik());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikEkle(Klinik klinik)
        {
            if (ModelState.IsValid)
            {
                _context.Klinikler.Add(klinik);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Yeni klinik şubesi başarıyla eklendi.";
                return RedirectToAction(nameof(Klinikler));
            }
            return View(klinik);
        }

        public async Task<IActionResult> KlinikDuzenle(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikDuzenle(int id, Klinik klinik)
        {
            if (id != klinik.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(klinik);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Klinik bilgileri güncellendi.";
                return RedirectToAction(nameof(Klinikler));
            }
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikSil(int id)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik != null)
            {
                if (klinik.Veterinerler.Any())
                {
                    TempData["Hata"] = "Bu şubede görevli veteriner hekimler bulunduğu için silinemez. Önce hekimleri başka şubeye aktarın.";
                    return RedirectToAction(nameof(Klinikler));
                }

                _context.Klinikler.Remove(klinik);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Klinik şubesi silindi.";
            }
            return RedirectToAction(nameof(Klinikler));
        }

        // ==================== 2. HİZMET YÖNETİMİ (CRUD) ====================
        public async Task<IActionResult> Hizmetler()
        {
            var hizmetler = await _context.Hizmetler.ToListAsync();
            return View(hizmetler);
        }

        public IActionResult HizmetEkle()
        {
            return View(new Hizmet());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetEkle(Hizmet hizmet)
        {
            if (ModelState.IsValid)
            {
                _context.Hizmetler.Add(hizmet);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Yeni hizmet başarıyla eklendi.";
                return RedirectToAction(nameof(Hizmetler));
            }
            return View(hizmet);
        }

        public async Task<IActionResult> HizmetDuzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetDuzenle(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(hizmet);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Hizmet bilgileri güncellendi.";
                return RedirectToAction(nameof(Hizmetler));
            }
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetSil(int id)
        {
            var hizmet = await _context.Hizmetler
                .Include(h => h.Randevular)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hizmet != null)
            {
                if (hizmet.Randevular.Any())
                {
                    TempData["Hata"] = "Bu hizmete ait randevu kayıtları olduğu için silinemez.";
                    return RedirectToAction(nameof(Hizmetler));
                }

                _context.Hizmetler.Remove(hizmet);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Hizmet silindi.";
            }
            return RedirectToAction(nameof(Hizmetler));
        }

        // ==================== 3. VETERİNER HEKİM YÖNETİMİ (CRUD) ====================
        private List<string> UzmanlikListesiGetir() => new List<string>
        {
            "Küçük Hayvan Hekimliği",
            "Egzotik Hayvan ve İç Hastalıkları",
            "Cerrahi ve Ortopedi",
            "Cerrahi",
            "Küçük Hayvan ve Dermatoloji",
            "Dermatoloji",
            "Koruyucu Hekimlik ve Aşılama",
            "Diş ve Ağız Sağlığı"
        };

        private List<string> UnvanListesiGetir() => new List<string>
        {
            "Vet. Hek.",
            "Uzm. Vet. Hek.",
            "Dr. Vet. Hek.",
            "Doç. Dr. Vet. Hek.",
            "Prof. Dr. Vet. Hek."
        };

        private string UnvanVeIsimBirlestir(string? unvan, string adSoyad)
        {
            var temizIsim = adSoyad.Trim();
            foreach (var u in UnvanListesiGetir())
            {
                if (temizIsim.StartsWith(u, StringComparison.OrdinalIgnoreCase))
                {
                    temizIsim = temizIsim.Substring(u.Length).Trim();
                    break;
                }
            }
            return string.IsNullOrWhiteSpace(unvan) ? temizIsim : $"{unvan} {temizIsim}";
        }

        public async Task<IActionResult> Veterinerler()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.Hizmetler)
                .Include(v => v.ApplicationUser)
                .ToListAsync();
            return View(veterinerler);
        }

        public async Task<IActionResult> VeterinerEkle()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            ViewBag.Uzmanliklar = new SelectList(UzmanlikListesiGetir());
            ViewBag.Unvanlar = new SelectList(UnvanListesiGetir(), "Vet. Hek.");
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(new Veteriner());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerEkle(Veteriner veteriner, string? seciliUnvan, int[] seciliHizmetIds, string? hekimEmail, string? hekimSifre)
        {
            if (ModelState.IsValid)
            {
                veteriner.AdSoyad = UnvanVeIsimBirlestir(seciliUnvan, veteriner.AdSoyad);

                if (!string.IsNullOrWhiteSpace(hekimEmail) && !string.IsNullOrWhiteSpace(hekimSifre))
                {
                    var mevcutUser = await _userManager.FindByEmailAsync(hekimEmail);
                    if (mevcutUser == null)
                    {
                        var parcalar = veteriner.AdSoyad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                        var yeniUser = new ApplicationUser
                        {
                            UserName = hekimEmail,
                            Email = hekimEmail,
                            Ad = parcalar.FirstOrDefault() ?? "Veteriner",
                            Soyad = parcalar.Length > 1 ? string.Join(" ", parcalar.Skip(1)) : "Hekim",
                            EmailConfirmed = true
                        };
                        var userResult = await _userManager.CreateAsync(yeniUser, hekimSifre);
                        if (userResult.Succeeded)
                        {
                            await _userManager.AddToRoleAsync(yeniUser, "Veteriner");
                            veteriner.ApplicationUserId = yeniUser.Id;
                        }
                        else
                        {
                            foreach (var err in userResult.Errors)
                                ModelState.AddModelError("", err.Description);

                            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
                            ViewBag.Uzmanliklar = new SelectList(UzmanlikListesiGetir(), veteriner.UzmanlikAlani);
                            ViewBag.Unvanlar = new SelectList(UnvanListesiGetir(), seciliUnvan);
                            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
                            return View(veteriner);
                        }
                    }
                    else
                    {
                        veteriner.ApplicationUserId = mevcutUser.Id;
                        if (!await _userManager.IsInRoleAsync(mevcutUser, "Veteriner"))
                            await _userManager.AddToRoleAsync(mevcutUser, "Veteriner");
                    }
                }

                if (seciliHizmetIds != null && seciliHizmetIds.Length > 0)
                {
                    veteriner.Hizmetler = await _context.Hizmetler
                        .Where(h => seciliHizmetIds.Contains(h.Id))
                        .ToListAsync();
                }

                _context.Veterinerler.Add(veteriner);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Veteriner hekim başarıyla tanımlandı.";
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.Uzmanliklar = new SelectList(UzmanlikListesiGetir(), veteriner.UzmanlikAlani);
            ViewBag.Unvanlar = new SelectList(UnvanListesiGetir(), seciliUnvan);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        public async Task<IActionResult> VeterinerDuzenle(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            string mevcutUnvan = "Vet. Hek.";
            foreach (var u in UnvanListesiGetir().OrderByDescending(x => x.Length))
            {
                if (veteriner.AdSoyad.StartsWith(u, StringComparison.OrdinalIgnoreCase))
                {
                    mevcutUnvan = u;
                    veteriner.AdSoyad = veteriner.AdSoyad.Substring(u.Length).Trim();
                    break;
                }
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", veteriner.KlinikId);
            ViewBag.Uzmanliklar = new SelectList(UzmanlikListesiGetir(), veteriner.UzmanlikAlani);
            ViewBag.Unvanlar = new SelectList(UnvanListesiGetir(), mevcutUnvan);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerDuzenle(int id, Veteriner formModel, string? seciliUnvan, int[] seciliHizmetIds)
        {
            if (id != formModel.Id) return NotFound();

            var veteriner = await _context.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null) return NotFound();

            if (ModelState.IsValid)
            {
                veteriner.AdSoyad = UnvanVeIsimBirlestir(seciliUnvan, formModel.AdSoyad);
                veteriner.UzmanlikAlani = formModel.UzmanlikAlani;
                veteriner.CalismaGunleri = formModel.CalismaGunleri;
                veteriner.MesaiBaslangic = formModel.MesaiBaslangic;
                veteriner.MesaiBitis = formModel.MesaiBitis;
                veteriner.KlinikId = formModel.KlinikId;
                veteriner.FotografUrl = formModel.FotografUrl;

                veteriner.Hizmetler.Clear();
                if (seciliHizmetIds != null && seciliHizmetIds.Length > 0)
                {
                    var secilenler = await _context.Hizmetler
                        .Where(h => seciliHizmetIds.Contains(h.Id))
                        .ToListAsync();
                    foreach (var h in secilenler)
                        veteriner.Hizmetler.Add(h);
                }

                await _context.SaveChangesAsync();
                TempData["Basari"] = "Veteriner hekim bilgileri güncellendi.";
                return RedirectToAction(nameof(Veterinerler));
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", formModel.KlinikId);
            ViewBag.Uzmanliklar = new SelectList(UzmanlikListesiGetir(), formModel.UzmanlikAlani);
            ViewBag.Unvanlar = new SelectList(UnvanListesiGetir(), seciliUnvan);
            ViewBag.TumHizmetler = await _context.Hizmetler.ToListAsync();
            return View(formModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VeterinerSil(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Randevular)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner != null)
            {
                if (veteriner.Randevular.Any())
                {
                    TempData["Hata"] = "Bu veteriner hekime ait randevu kayıtları bulunduğu için silinemez.";
                    return RedirectToAction(nameof(Veterinerler));
                }

                _context.Veterinerler.Remove(veteriner);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Veteriner hekim kaydı silindi.";
            }
            return RedirectToAction(nameof(Veterinerler));
        }


        // ==================== 4. TÜM RANDEVULAR YÖNETİMİ ====================
        public async Task<IActionResult> Randevular()
        {
            var randevular = await _context.Randevular
                .Include(r => r.Musteri)
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .ThenInclude(v => v!.Klinik)
                .Include(r => r.Hizmet)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();
            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuDurumGuncelle(int id, RandevuDurumu yeniDurum)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu != null)
            {
                randevu.Durum = yeniDurum;
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu durumu güncellendi.";
            }
            return RedirectToAction(nameof(Randevular));
        }

        // Tamamlanan randevular muayene geçmişi ve ciro kaydı olduğu için silinemez
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuSil(int id)
        {
            var randevu = await _context.Randevular.FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Tamamlandi)
            {
                _context.Randevular.Remove(randevu);
                await _context.SaveChangesAsync();
                TempData["Basari"] = "Randevu silindi.";
            }
            return RedirectToAction(nameof(Randevular));
        }
    }
}