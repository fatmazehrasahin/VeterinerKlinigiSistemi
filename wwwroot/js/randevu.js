document.addEventListener('DOMContentLoaded', function () {
    const randevuTarihiInput = document.getElementById('RandevuTarihi');
    if (randevuTarihiInput && typeof window.flatpickr === 'function') {
        window.flatpickr(randevuTarihiInput, {
            enableTime: true,
            time_24hr: true,
            locale: 'tr',
            minDate: 'today',
            dateFormat: 'Y-m-d\\TH:i',
            altInput: true,
            altFormat: 'd.m.Y H:i',
            minuteIncrement: 1
        });
    }

    const klinikSelect = document.getElementById('klinikSelect');
    const vetSelect = document.getElementById('veterinerSelect');
    const hizmetSelect = document.getElementById('hizmetSelect');
    const bilgiSpan = document.getElementById('hekimMesaiBilgi');

    if (!klinikSelect || !vetSelect || !hizmetSelect || !bilgiSpan) return;

    let hekimDetaylari = {};

    function hizmetleriYukle(vetId, seciliHizmetId = '') {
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
                    if (String(hz.id) === String(seciliHizmetId)) {
                        opt.selected = true;
                    }
                    hizmetSelect.appendChild(opt);
                });
            });
    }

    function hekimleriYukle(klinikId, seciliVetId = '', seciliHizmetId = '') {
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
                    if (String(h.id) === String(seciliVetId)) {
                        opt.selected = true;
                    }
                    vetSelect.appendChild(opt);
                });

                if (seciliVetId) {
                    hizmetleriYukle(seciliVetId, seciliHizmetId);
                }
            });
    }

    klinikSelect.addEventListener('change', function () {
        hekimleriYukle(this.value);
    });

    vetSelect.addEventListener('change', function () {
        hizmetleriYukle(this.value);
    });

    const baslangicKlinikId = klinikSelect.value;
    const baslangicVetId = vetSelect.getAttribute('data-selected') || '';
    const baslangicHizmetId = hizmetSelect.getAttribute('data-selected') || '';

    if (baslangicKlinikId) {
        hekimleriYukle(baslangicKlinikId, baslangicVetId, baslangicHizmetId);
    }
});