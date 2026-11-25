using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigiSistemi.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Adınız en az 2 karakter olmalıdır.")]
        [RegularExpression(@"^[a-zA-ZçğıöşüÇĞİÖŞÜ\s]+$", ErrorMessage = "Ad alanı yalnızca harflerden oluşmalıdır.")]
        [Display(Name = "Adınız")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyadınız en az 2 karakter olmalıdır.")]
        [RegularExpression(@"^[a-zA-ZçğıöşüÇĞİÖŞÜ\s]+$", ErrorMessage = "Soyad alanı yalnızca harflerden oluşmalıdır.")]
        [Display(Name = "Soyadınız")]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", ErrorMessage = "Lütfen geçerli bir e-posta adresi giriniz (örn: ad@site.com).")]
        [Display(Name = "E-posta Adresi")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifreniz en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
        [Display(Name = "Şifre Tekrar")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}