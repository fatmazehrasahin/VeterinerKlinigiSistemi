namespace VeterinerKlinigiSistemi.DTOs
{
    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime YapildigiTarih { get; set; }
        public DateTime? SonrakiAsiTarihi { get; set; }
        public string? UygulayanVeteriner { get; set; }
        public string? Notlar { get; set; }
        public string Durum { get; set; } = string.Empty; // "Tamamlandı", "Yaklaşıyor", "Gecikti"
    }

    public class HayvanAsiGecmisiDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string Irk { get; set; } = string.Empty;
        public string SahipAdSoyad { get; set; } = string.Empty;
        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
    }
}