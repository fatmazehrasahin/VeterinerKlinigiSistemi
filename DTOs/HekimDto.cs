namespace VeterinerKlinigiSistemi.DTOs
{
    public class HekimDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public string CalismaGunleri { get; set; } = string.Empty;
        public string MesaiSaatleri { get; set; } = string.Empty;
        public List<string> SunduguHizmetler { get; set; } = new();
    }

    public class HekimUygunlukDto
    {
        public int HekimId { get; set; }
        public string HekimAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string KlinikAdi { get; set; } = string.Empty;
        public string Tarih { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public int HizmetSuresiDakika { get; set; }
        public List<string> UygunSaatler { get; set; } = new();
    }
}