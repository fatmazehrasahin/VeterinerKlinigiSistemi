using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinigiSistemi.Models
{
    public enum RandevuDurumu
    {
        [Display(Name = "Beklemede")]
        Beklemede = 0,

        [Display(Name = "Onaylandı")]
        Onaylandi = 1,

        [Display(Name = "Tamamlandı")]
        Tamamlandi = 2,

        [Display(Name = "İptal Edildi")]
        IptalEdildi = 3
    }

    public class Randevu
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        [Display(Name = "Randevu Tarihi ve Saati")]
        public DateTime RandevuTarihi { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Beklemede;

        [StringLength(500)]
        [Display(Name = "Müşteri Şikayeti / Notu")]
        public string? MusteriNotu { get; set; }

        [StringLength(1000)]
        [Display(Name = "Veteriner Muayene ve Teşhis Notu")]
        public string? VeterinerNotu { get; set; }

        // Randevu alındığı andaki süre ve ücret; hizmetin fiyatı sonradan değişse de bu kayıt değişmez
        [Display(Name = "Süre (Dakika)")]
        public int SureDakika { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        [Display(Name = "Ücret (₺)")]
        public decimal Ucret { get; set; }

        // İlişkiler (Foreign Keys)
        [Required]
        [Display(Name = "Müşteri")]
        public string MusteriId { get; set; } = string.Empty;
        public ApplicationUser? Musteri { get; set; }

        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }
    }
}