// @ts-nocheck
document.addEventListener("DOMContentLoaded", function () {
    var pencere = document.getElementById("asistan-pencere");
    var acBtn = document.getElementById("asistan-ac");
    var kapatBtn = document.getElementById("asistan-kapat");
    var form = document.getElementById("asistan-form");
    var input = document.getElementById("asistan-input");
    var mesajlar = document.getElementById("asistan-mesajlar");

    if (!pencere || !acBtn || !kapatBtn || !form || !input || !mesajlar) return;

    acBtn.addEventListener("click", function () {
        pencere.classList.toggle("d-none");
        if (!pencere.classList.contains("d-none")) {
            input.focus();
        }
    });

    kapatBtn.addEventListener("click", function () {
        pencere.classList.add("d-none");
    });

    function formatla(metin) {
        var div = document.createElement("div");
        div.textContent = metin;
        return div.innerHTML
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;")
            .replace(/\[SECENEK:(.*?)\]/g, "<button type='button' class='btn btn-outline-success btn-sm rounded-3 text-start my-1 w-100 secenek-btn' data-komut='$1'>👉 $1</button>")
            .replace(/\*\*(.*?)\*\*/g, "<strong>$1</strong>")
            .replace(/`(.*?)`/g, "<code class='bg-light px-1 rounded text-success'>$1</code>")
            .replace(/\n/g, "<br/>");
    }

    function mesajEkle(metin, kullaniciMi) {
        var div = document.createElement("div");
        div.className = kullaniciMi
            ? "bg-success text-white p-2 rounded-3 shadow-sm mb-2 ms-4"
            : "bg-white text-dark p-2 rounded-3 shadow-sm mb-2 me-3 border";
        div.innerHTML = formatla(metin);

        div.querySelectorAll(".secenek-btn").forEach(function (btn) {
            btn.addEventListener("click", function () {
                soruGonder(btn.getAttribute("data-komut"));
            });
        });

        mesajlar.appendChild(div);
        mesajlar.scrollTop = mesajlar.scrollHeight;
    }

    function soruGonder(metin) {
        if (!metin || !metin.trim()) return;
        mesajEkle(metin, true);
        input.value = "";

        fetch("/Asistan/Sor", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ mesaj: metin })
        })
            .then(function (yanit) { return yanit.json(); })
            .then(function (veri) {
                mesajEkle(veri.cevap || "Yanıt alınamadı.", false);
            })
            .catch(function () {
                mesajEkle("⚠️ Sunucu ile iletişim kurulurken bir hata oluştu.", false);
            });
    }

    form.addEventListener("submit", function (e) {
        e.preventDefault();
        soruGonder(input.value);
    });

    document.querySelectorAll(".hizli-soru").forEach(function (btn) {
        btn.addEventListener("click", function () {
            soruGonder(btn.getAttribute("data-soru"));
        });
    });
});
