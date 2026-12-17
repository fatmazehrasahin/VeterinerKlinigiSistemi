using VeterinerKlinigiSistemi.DTOs;
using VeterinerKlinigiSistemi.Models;

namespace VeterinerKlinigiSistemi.ViewModels
{
    // Giriş yapmadan da görülebilen ana sayfa bilgileri
    public class AnaSayfaViewModel
    {
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<HekimDto> Hekimler { get; set; } = new();
        public List<Klinik> Klinikler { get; set; } = new();
    }
}
