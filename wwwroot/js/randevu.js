document.addEventListener('DOMContentLoaded', function () {
    const klinikSelect = document.getElementById('klinikSelect');
    const vetSelect = document.getElementById('veterinerSelect');
    const hizmetSelect = document.getElementById('hizmetSelect');
    const bilgiSpan = document.getElementById('hekimMesaiBilgi');

    if (!klinikSelect || !vetSelect || !hizmetSelect || !bilgiSpan) return;

    let hekimDetaylari = {};

    klinikSelect.addEventListener('change', function () {
        const klinikId = this.value;
        bilgiSpan.textContent = '';
        vetSelect.innerHTML = '<option value="">Yükleniyor...</option>';
        hizmetSelect.innerHTML = '<option value="">-- Önce Hekim Seçiniz --</option>';

        if (!klinikId) {
            vetSelect.innerHTML = '<option value="">-- Önce Şube Seçiniz --</option>';
            return;
        }

        fetch(`/Musteri/SubeHekimleriGetir?klinikId=${klinikId}`)
            .then(res => res.json())
            .then(data => {
                hekimDetaylari = {};
                vetSelect.innerHTML = '<option value="">-- Veteriner Hekim Seçiniz --</option>';
                data.forEach(h => {
                    hekimDetaylari[h.id] = h;
                    const opt = document.createElement('option');
                    opt.value = h.id;
                    opt.textContent = `${h.adSoyad} (${h.uzmanlik})`;
                    vetSelect.appendChild(opt);
                });
            });
    });

    vetSelect.addEventListener('change', function () {
        const vetId = this.value;

        if (vetId && hekimDetaylari[vetId]) {
            const h = hekimDetaylari[vetId];
            bilgiSpan.textContent = `Çalışma: ${h.calismaGunleri} | Mesai: ${h.mesai}`;
        } else {
            bilgiSpan.textContent = '';
        }

        if (!vetId) {
            hizmetSelect.innerHTML = '<option value="">-- Önce Hekim Seçiniz --</option>';
            return;
        }

        hizmetSelect.innerHTML = '<option value="">Yükleniyor...</option>';
        fetch(`/Musteri/HekimHizmetleriGetir?veterinerId=${vetId}`)
            .then(res => res.json())
            .then(data => {
                hizmetSelect.innerHTML = '<option value="">-- Hizmet Seçiniz --</option>';
                data.forEach(hz => {
                    const opt = document.createElement('option');
                    opt.value = hz.id;
                    opt.textContent = `${hz.ad} (${hz.sure} dk - ${hz.ucret} ₺)`;
                    hizmetSelect.appendChild(opt);
                });
            });
    });
});