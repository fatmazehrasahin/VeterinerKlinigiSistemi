namespace VeterinerKlinigiSistemi.DTOs
{
    public class RandevuOlusturIstekDto
    {
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime RandevuTarihi { get; set; }
        public string? MusteriNotu { get; set; }
    }

    public class RandevuIslemSonucDto
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public int? RandevuId { get; set; }
        public string? Durum { get; set; }
    }
}