using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiSistemi.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime YapildigiTarih { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz / Hatırlatma Tarihi")]
        public DateTime? SonrakiAsiTarihi { get; set; }

        [StringLength(250)]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }

        // Evcil Hayvan İlişkisi
        [Required]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        // İsteğe Bağlı Uygulayan Veteriner Hekim İlişkisi
        [Display(Name = "Uygulayan Veteriner")]
        public int? UygulayanVeterinerId { get; set; }
        public Veteriner? UygulayanVeteriner { get; set; }
    }
}
