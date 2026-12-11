using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigiSistemi.Controllers
{
    [Authorize]
    public class AsistanController : Controller
    {
        [HttpGet]
        public IActionResult Durum()
        {
            return Ok(new { aktif = true, mesaj = "Klinik Asistanı altyapısı hazır." });
        }
    }
}
