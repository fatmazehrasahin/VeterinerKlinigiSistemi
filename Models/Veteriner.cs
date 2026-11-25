using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiSistemi.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Veteriner hekim adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [Display(Name = "Çalışma Günleri")]
        [StringLength(100)]
        public string CalismaGunleri { get; set; } = "Pazartesi, Salı, Çarşamba, Perşembe, Cuma";

        [Display(Name = "Mesai Başlangıç")]
        public TimeSpan MesaiBaslangic { get; set; } = new TimeSpan(9, 0, 0);

        [Display(Name = "Mesai Bitiş")]
        public TimeSpan MesaiBitis { get; set; } = new TimeSpan(18, 0, 0);

        [Display(Name = "Fotoğraf URL")]
        public string? FotografUrl { get; set; }

        // Şube (Klinik) İlişkisi
        [Display(Name = "Çalıştığı Şube")]
        public int KlinikId { get; set; }
        public Klinik? Klinik { get; set; }

        // İsteğe Bağlı Kullanıcı Hesabı Bağlantısı (Veteriner kendi paneline giriş yapabilsin diye)
        public string? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        // Verdiği Hizmetler (Çoka-Çok İlişki) ve Randevular
        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}
