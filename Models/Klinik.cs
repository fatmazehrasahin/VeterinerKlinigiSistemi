using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiSistemi.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Klinik / Şube Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres alanı zorunludur.")]
        [StringLength(250)]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Çalışma saatleri zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Çalışma Saatleri")]
        public string CalismaSaatleri { get; set; } = "09:00 - 19:00";

        // İlişkiler
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
