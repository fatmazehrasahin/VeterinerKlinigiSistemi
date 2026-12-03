namespace VeterinerKlinigiSistemi.DTOs
{
    public class HizmetCiroDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public decimal BirimUcret { get; set; }
        public int ToplamRandevuSayisi { get; set; }
        public int TamamlananRandevuSayisi { get; set; }
        public int BekleyenVeyaOnayliSayisi { get; set; }
        public decimal TamamlananCiro { get; set; }
        public decimal TahminiToplamCiro { get; set; }
    }

    public class GenelCiroRaporuDto
    {
        public DateTime RaporTarihi { get; set; } = DateTime.Now;
        public int GenelToplamRandevu { get; set; }
        public decimal GenelTamamlananCiro { get; set; }
        public List<HizmetCiroDto> HizmetDetaylari { get; set; } = new();
    }
}