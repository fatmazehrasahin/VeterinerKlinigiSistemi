using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiSistemi.Data;
using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Services;

namespace VeterinerKlinigiSistemi.Controllers
{
    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly IKlinikServisi _klinikServisi;
        private readonly ApplicationDbContext _context;

        public KlinikApiController(IKlinikServisi klinikServisi, ApplicationDbContext context)
        {
            _klinikServisi = klinikServisi;
            _context = context;
        }

        // 1. TÜM HEKİMLERİ LİSTELE (DTO + 200 OK)
        [HttpGet("hekimler")]
        public async Task<ActionResult<List<HekimDto>>> GetHekimler()
        {
            var hekimler = await _klinikServisi.TumHekimleriGetirAsync();
            return Ok(hekimler);
        }

        // 2. BELİRLİ TARİH VE HİZMET İÇİN UYGUN HEKİMLER VE BOŞ SAATLER (LINQ + DTO + 200 / 400)
        // Örnek: /api/klinik/uygun-hekimler?tarih=2026-12-10&hizmetId=1
        [HttpGet("uygun-hekimler")]
        public async Task<ActionResult<List<HekimUygunlukDto>>> GetUygunHekimler(
            [FromQuery] string? tarih,
            [FromQuery] int? hizmetId)
        {
            if (string.IsNullOrWhiteSpace(tarih))
            {
                return BadRequest(new { hata = "Lütfen 'tarih' parametresini yyyy-MM-dd formatında giriniz. (Örn: 2026-12-10)" });
            }

            if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            {
                return BadRequest(new { hata = "Geçersiz tarih formatı. Tarih 'yyyy-MM-dd' biçiminde olmalıdır." });
            }

            if (secilenTarih.Date < DateTime.Today)
            {
                return BadRequest(new { hata = "Geçmiş bir tarih için uygunluk sorgulanamaz." });
            }

            if (hizmetId.HasValue && hizmetId.Value <= 0)
            {
                return BadRequest(new { hata = "Geçersiz hizmetId değeri." });
            }

            var uygunHekimler = await _klinikServisi.UygunHekimVeSaatleriGetirAsync(secilenTarih, hizmetId);
            return Ok(uygunHekimler);
        }

        // 3. HİZMET TÜRÜNE GÖRE RANDEVU SAYISI VE CİRO RAPORU (LINQ Gruplama + DTO + 200 OK)
        // Örnek: /api/klinik/ciro-raporu
        [HttpGet("ciro-raporu")]
        public async Task<ActionResult<GenelCiroRaporuDto>> GetCiroRaporu()
        {
            var rapor = await _klinikServisi.HizmetCiroRaporuGetirAsync();
            return Ok(rapor);
        }

        // 4. EVCİL HAYVANIN GEÇMİŞ VE YAKLAŞAN AŞILARI (LINQ Filtreleme + DTO + 200 / 400 / 404)
        // Örnek: /api/klinik/hayvanlar/1/asilar
        [HttpGet("hayvanlar/{hayvanId:int}/asilar")]
        public async Task<ActionResult<HayvanAsiGecmisiDto>> GetHayvanAsilari(int hayvanId)
        {
            if (hayvanId <= 0)
            {
                return BadRequest(new { hata = "Geçerli bir hayvan ID değeri giriniz." });
            }

            var asiGecmisi = await _klinikServisi.HayvanAsiGecmisiGetirAsync(hayvanId);
            if (asiGecmisi == null)
            {
                return NotFound(new { hata = $"{hayvanId} numaralı evcil hayvan bulunamadı." });
            }

            return Ok(asiGecmisi);
        }

        // 5. API ÜZERİNDEN YENİ RANDEVU OLUŞTURMA (DTO + 201 Created / 400 Bad Request / 404 Not Found)
        // POST: /api/klinik/randevular
        [HttpPost("randevular")]
        public async Task<ActionResult<RandevuIslemSonucDto>> PostRandevu([FromBody] RandevuOlusturIstekDto istek)
        {
            if (istek == null || istek.EvcilHayvanId <= 0 || istek.VeterinerId <= 0 || istek.HizmetId <= 0)
            {
                return BadRequest(new { hata = "Geçersiz randevu isteği. EvcilHayvanId, VeterinerId ve HizmetId zorunludur." });
            }

            var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId);
            if (hayvan == null)
            {
                return NotFound(new { hata = $"{istek.EvcilHayvanId} numaralı evcil hayvan bulunamadı." });
            }

            var sonuc = await _klinikServisi.RandevuOlusturAsync(istek, hayvan.SahipId);
            if (!sonuc.Basarili)
            {
                return BadRequest(sonuc);
            }

            return StatusCode(StatusCodes.Status201Created, sonuc);
        }
    }
}
