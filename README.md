#  Merkez Veteriner Kliniği — Akıllı Klinik, Randevu ve Aşı Takip Sistemi

**Sakarya Üniversitesi — Bilişim Sistemleri Mühendisliği (3. Sınıf)**  
**Ders:** Web Programlama (2026-2027 Güz Dönemi)  
**Öğrenci:** Fatma Zehra Şahin — **Numara:** B241200037 (1. Öğretim A Grubu)  
**GitHub Deposu:** [VeterinerKlinigiSistemi](https://github.com/fatmazehrasahin/VeterinerKlinigiSistemi)


---

## 1. Proje Tanımı ve Kapsamı

**Merkez Veteriner Kliniği Yönetim Sistemi**, çok şubeli bir veteriner kliniğinin hasta kabul, randevu planlama, hekim çalışma takvimi, dijital aşı karnesi ve klinik muayene süreçlerini tek merkezden yöneten **ASP.NET Core MVC (.NET 10.0)** tabanlı tam kapsamlı bir web uygulamasıdır.

Sistem; **Admin**, **Veteriner Hekim** ve **Müşteri (Hasta Sahibi)** olmak üzere 3 farklı kullanıcı rolünü destekler. Ayrıca dış sistemlerin ve ön yüz bileşenlerinin randevu, ciro raporu, aşı geçmişi ve uygun saat verilerine erişebilmesi için **RESTful Web API** uç noktaları ile **`ModelContextProtocol.AspNetCore`** tabanlı **MCP Klinik Asistanı** entegrasyonunu barındırır.

### Temel Özellikler
* **Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):** Admin, Veteriner ve Müşteri rolleri için özel kontrol panelleri, menüler ve erişim kısıtlamaları.
* **Çok Şubeli Klinik, Hizmet ve Hekim Yönetimi:** Gebze ve Serdivan şubeleri bazında veteriner hekim, uzmanlık alanı, mesai saati ve hekim-hizmet eşleştirmesi (`HizmetVeteriner` çoka-çok ilişkisi) tanımlama.
* **Çakışma Kontrollü Akıllı Randevu Motoru:** Seçilen hekimin çalışma günleri, mesai saatleri ve hizmet süresini (`30 dk`, `20 dk` vb.) LINQ ile analiz ederek çakışan randevuları otomatik engelleyen algoritma.
* **Randevu Onay ve İptal Mekanizması:** Müşteri tarafından `Beklemede` durumunda oluşturulan randevuların Admin veya ilgili Veteriner Hekim tarafından `Onaylandı`, `Reddedildi / İptal` veya `Tamamlandı` durumlarına taşınması; müşterinin ise bekleyen randevusunu iptal edebilmesi.
* **Dijital Aşı Karnesi ve Muayene Notları:** Veteriner hekimlerin muayene sonrasında teşhis/tedavi notu girmesi ve evcil hayvanın dijital aşı karnesine sonraki aşı tarihiyle birlikte kayıt işlemesi.
* **REST API & MCP Klinik Asistanı:** Tüm kullanıcı rollerine açık ortak asistan penceresi üzerinden doğal dil komutları ve hızlı işlem butonları ile hayvan listeleme, uygun saat sorgulama, aşı takvimi görüntüleme ve hızlı randevu oluşturma.

---

## 2. Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji / Kütüphane |
| :--- | :--- |
| **Backend Framework** | ASP.NET Core MVC (`.NET 10.0 LTS`), C# |
| **Veritabanı & ORM** | Microsoft SQL Server / LocalDB, Entity Framework Core (`10.0.1`, Code-First & Migrations), LINQ |
| **Kimlik Doğrulama & Yetki** | ASP.NET Core Identity (`10.0.1`, Role-Based Authorization) & Özel `McpAuthenticationHandler` |
| **Frontend** | Razor Views (`.cshtml`), Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript (Fetch API), jQuery |
| **RESTful Web API** | ASP.NET Core Web API (`KlinikApiController`), DTO & LINQ Sorguları |
| **MCP & AI Entegrasyonu** | `ModelContextProtocol.AspNetCore` (`2.4.1`), MCP Inspector (`@modelcontextprotocol/inspector`) |


---

## 3. Veritabanı Tasarımı (ER Diyagramı)

### 3.1. Kavramsal İlişki Diyagramı (Mermaid)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "sahip olur"
    AspNetUsers ||--o{ Randevular : "talep eder"
    AspNetUsers ||--o| Veterinerler : "hekim profili"
    Klinikler ||--o{ Veterinerler : "barındırır"
    Veterinerler ||--o{ HizmetVeteriner : "sunar"
    Hizmetler ||--o{ HizmetVeteriner : "dahil olur"
    Veterinerler ||--o{ Randevular : "muayene eder"
    Hizmetler ||--o{ Randevular : "kapsar"
    EvcilHayvanlar ||--o{ Randevular : "için alınır"
    EvcilHayvanlar ||--o{ AsiKayitlari : "aşı karnesi"

    AspNetUsers {
        string Id PK
        string Ad
        string Soyad
        string Email
        string PhoneNumber
    }

    Klinikler {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }

    Veterinerler {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string CalismaGunleri
        time MesaiBaslangic
        time MesaiBitis
        int KlinikId FK
        string UserId FK
    }

    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        decimal Ucret
        int SureDakika
    }

    HizmetVeteriner {
        int HizmetlerId PK,FK
        int VeterinerlerId PK,FK
    }

    EvcilHayvanlar {
        int Id PK
        string Ad
        string Tur
        string Irk
        string Cinsiyet
        date DogumTarihi
        string SahipId FK
    }

    Randevular {
        int Id PK
        datetime RandevuTarihi
        string Durum
        string MusteriNotu
        string VeterinerNotu
        int VeterinerId FK
        int HizmetId FK
        int EvcilHayvanId FK
        string MusteriId FK
    }

    AsiKayitlari {
        int Id PK
        string AsiAdi
        date YapildigiTarih
        date SonrakiAsiTarihi
        string Notlar
        int EvcilHayvanId FK
    }
```

### 3.2. SQL Server Management Studio (SSMS) Fiziksel Veritabanı Diyagramı
![SSMS Veritabanı ER Diyagramı](docs/images/er-diyagrami-ssms.png)

---

## 4. Kurulum ve Çalıştırma Adımları

1. **Depoyu Klonlayın:**
   ```bash
   git clone https://github.com/fatmazehrasahin/VeterinerKlinigiSistemi.git
   cd VeterinerKlinigiSistemi
   ```
2. **Veritabanı Bağlantısını Kontrol Edin:**
   `appsettings.json` dosyasındaki `DefaultConnection` bağlantı dizesinin yerel SQL Server / LocalDB örneğinizle uyumlu olduğunu doğrulayın.
3. **Uygulamayı Başlatın:**
   ```bash
   dotnet run
   ```
   *(Uygulama ilk çalıştırıldığında `DbSeeder` sınıfı aracılığıyla veritabanı tabloları, roller, örnek şubeler, hekimler, hizmetler ve başlangıç kayıtları otomatik olarak oluşturulur.)*

### Hazır Demo Hesapları

| Rol | E-Posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241200037@sakarya.edu.tr` | `sau` |
| **Veteriner Hekim (Selin Yılmaz)** | `selin@klinik.com` | `123` |
| **Veteriner Hekim (Mert Kaya)** | `mert@klinik.com` | `123` |
| **Veteriner Hekim (Zeynep Demir)** | `zeynep@klinik.com` | `123` |




---

## 5. Uygulama Ekran Görüntüleri

### 5.1. Ana Sayfa ve Klinik Vitrini
![Ana Sayfa](docs/images/ana-sayfa.png)

### 5.2. Hasta Sahibi Kayıt Ekranı
![Kayıt Ol](docs/images/kayit-ol.png)

### 5.3. Admin Yönetim Paneli ve Rol Duyarlı Asistan
![Admin Paneli](docs/images/admin-paneli.png)

### 5.4. Veteriner Hekim Paneli ve Randevu Yönetimi
![Veteriner Paneli Ana Görünüm](docs/images/veteriner-paneli-2.png)

### 5.5. Muayene Sonucu, Hekim Notu ve Dijital Aşı Karnesi
![Muayene ve Aşı Karnesi](docs/images/veteriner-paneli.png)

### 5.6. Müşteri Online Randevu Oluşturma Ekranı
![Online Randevu Oluştur](docs/images/randevu-olustur.png)

### 5.7. Müşteri Randevularım ve Klinik Asistanı
![Müşteri Randevularım ve Klinik Asistanı](docs/images/musteri-randevu-asistan.png)

---

## 6. RESTful Web API Dokümantasyonu

Uygulama `KlinikApiController` üzerinden `api/klinik` rotası altında dış istemciler ve servisler için DTO tabanlı, HTTP durum kodlarıyla (`200 OK`, `201 Created`, `400 Bad Request`, `404 Not Found`) çalışan REST API uç noktaları sunar:

| HTTP Metodu | Uç Nokta (Endpoint) | Açıklama |
| :--- | :--- | :--- |
| `GET` | `/api/klinik/hekimler` | Sistemdeki tüm veteriner hekimleri, uzmanlık alanlarını ve şube bilgilerini listeler (`200 OK`). |
| `GET` | `/api/klinik/uygun-hekimler?tarih=2026-12-27&hizmetId=1` | Belirtilen tarih ve hizmet süresine göre uygun hekimleri ve çakışmayan boş saat dilimlerini LINQ ile hesaplar (`200` / `400`). |
| `GET` | `/api/klinik/ciro-raporu` | Hizmet türüne göre tamamlanan randevu sayılarını ve toplam ciro dağılımını LINQ gruplama ile raporlar (`200 OK`). |
| `GET` | `/api/klinik/hayvanlar/{hayvanId}/asilar` | İlgili evcil hayvanın geçmiş ve yaklaşan aşı takvimini döndürür (`200` / `400` / `404`). |
| `POST` | `/api/klinik/randevular` | Mesai saati ve çakışma doğrulaması yaparak yeni randevu kaydı oluşturur (`201 Created` / `400` / `404`). |

### Örnek API İsteği ve Canlı JSON Cevabı

**İstek:**
```http
GET /api/klinik/uygun-hekimler?tarih=2026-12-27&hizmetId=1 HTTP/1.1
Host: localhost:7113
Accept: application/json
```

**Canlı JSON Cevabı (`200 OK`):**
![API Örnek JSON Cevabı](docs/images/api-ornek-cevap.png)

---

## 7. Model Context Protocol (MCP) Entegrasyonu

Sistem, hiçbir ücretli harici yapay zekâ API aboneliğine ihtiyaç duymadan resmi **`ModelContextProtocol.AspNetCore` (`v2.4.1`)** paketini kullanarak `POST /mcp` uç noktası üzerinden HTTP Transport destekli bir **MCP Sunucusu** sunar:

* **Özel Yetkilendirme Şeması (`McpPolicy`) ve Veri İzolasyonu:** `/mcp` uç noktası `Program.cs` içerisinde özel başlık tabanlı **`McpAuthenticationHandler`** ve **`RequireAuthorization("McpPolicy")`** politikası ile korunmaktadır. Kimliği doğrulanmamış istekler reddedilir; yetkili isteklerde ise `IHttpContextAccessor` üzerinden aktif kullanıcı bilgisi okunarak MCP araçlarının **yalnızca ilgili kullanıcının kendi evcil hayvanı, aşı kaydı ve randevu verilerini** döndürmesi sağlanmıştır.
* **MCP Inspector Doğrulaması:** Tanımlı 4 MCP aracı (`tools/list`, `tools/call`) **MCP Inspector (`@modelcontextprotocol/inspector`)** aracılığıyla test edilip doğrulanmıştır:

1. **`hayvanlarim_ve_hizmetler`**: Oturum açmış kullanıcının yalnızca kendisine ait evcil hayvanlarını ve klinik hizmet/ücret listesini getirir.
2. **`uygun_saatleri_getir`**: Belirtilen veteriner hekim ve tarih için müsait randevu aralıklarını hesaplar.
3. **`asi_takvimi_getir`**: Kullanıcının kendi evcil hayvanına ait geçmiş aşı kayıtlarını ve yaklaşan sonraki aşı tarihlerini listeler.
4. **`hizli_randevu_olustur`**: Aktif kullanıcının kendi evcil hayvanı adına çakışma kontrolü yaparak yeni randevu oluşturur.

### MCP Inspector Araç Çağrısı Ekran Görüntüleri

| Hayvanlarım & Hizmetler — İstek (`hayvanlarim_ve_hizmetler`) | Hayvanlarım & Hizmetler — Cevap |
| :---: | :---: |
| ![MCP Hayvanlarım ve Hizmetler 1](docs/images/mcp-hayvanlarim-hizmetler-1.jpg) | ![MCP Hayvanlarım ve Hizmetler 2](docs/images/mcp-hayvanlarim-hizmetler-2.jpg) |

| Uygun Saatler — İstek (`uygun_saatleri_getir`) | Uygun Saatler — Cevap |
| :---: | :---: |
| ![MCP Uygun Saatler 1](docs/images/mcp-uygun-saatler-1.jpg) | ![MCP Uygun Saatler 2](docs/images/mcp-uygun-saatler-2.jpg) |

| Dijital Aşı Takvimi (`asi_takvimi_getir`) | Hızlı Randevu Oluşturma (`hizli_randevu_olustur`) |
| :---: | :---: |
| ![MCP Aşı Takvimi](docs/images/mcp-asi-takvimi.jpg) | ![MCP Randevu Oluştur](docs/images/mcp-randevu-olustur.jpg) |
