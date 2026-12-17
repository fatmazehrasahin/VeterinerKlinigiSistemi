using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.Models;
using VeterinerKlinigiSistemi.Services;
using VeterinerKlinigiSistemi.ViewModels;

namespace VeterinerKlinigiSistemi.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IKlinikServisi _klinikServisi;

        public HomeController(ApplicationDbContext context, IKlinikServisi klinikServisi)
        {
            _context = context;
            _klinikServisi = klinikServisi;
        }

        // Ana sayfa herkese açıktır; hizmetler, hekimler ve şubeler veritabanından gelir
        public async Task<IActionResult> Index()
        {
            var model = new AnaSayfaViewModel
            {
                Hizmetler = await _context.Hizmetler.ToListAsync(),
                Hekimler = await _klinikServisi.TumHekimleriGetirAsync(),
                Klinikler = await _context.Klinikler.ToListAsync()
            };
            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
