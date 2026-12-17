using VeterinerKlinigiSistemi.DTOs;

namespace VeterinerKlinigiSistemi.Services
{
    public interface IKlinikServisi
    {
        // 1. Tüm hekimleri veya belirli tarih/hizmet için uygun hekim ve boş saatleri getirir
        Task<List<HekimDto>> TumHekimleriGetirAsync();
        Task<List<HekimUygunlukDto>> UygunHekimVeSaatleriGetirAsync(DateTime tarih, int? hizmetId = null);

        // 2. Hizmet türüne göre randevu sayısı ve ciro raporu
        Task<GenelCiroRaporuDto> HizmetCiroRaporuGetirAsync();

        // 3. Evcil hayvanın geçmiş ve yaklaşan aşıları (sahipId verilirse sahiplik kontrolü yapar)
        Task<HayvanAsiGecmisiDto?> HayvanAsiGecmisiGetirAsync(int hayvanId, string? sahipId = null);

        // 4. Randevu oluşturma (Çakışma, mesai ve sahiplik kurallarıyla)
        Task<RandevuIslemSonucDto> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string musteriId);

        // 5. Bekleyen randevuyu güncelleme (RandevuOlusturAsync ile aynı kurallar)
        Task<RandevuIslemSonucDto> RandevuGuncelleAsync(int randevuId, RandevuOlusturIstekDto istek, string musteriId);
    }
}