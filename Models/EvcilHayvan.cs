using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigiSistemi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçimi zorunludur.")]
        [StringLength(30)]
        [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Irk / Cins")]
        public string? Irk { get; set; }

        [StringLength(15)]
        [Display(Name = "Cinsiyet")]
        public string? Cinsiyet { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        [Range(0.1, 150, ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
        [Display(Name = "Kilo (kg)")]
        public decimal? Kilo { get; set; }

        [Display(Name = "Fotoğraf")]
        public string? FotografUrl { get; set; }

        // Sahibi (Müşteri) İlişkisi
        [Required]
        public string SahipId { get; set; } = string.Empty;
        public ApplicationUser? Sahip { get; set; }

        // İlişkiler
        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}