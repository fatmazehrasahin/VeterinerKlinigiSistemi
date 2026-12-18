# Merkez Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

**Öğrenci:** Fatma Zehra Şahin  
**Öğrenci Numarası:** B241200037  
**Ders Grubu:** 1. Öğretim A Grubu  
**GitHub Deposu:** https://github.com/fatmazehrasahin/VeterinerKlinigiSistemi

**Üniversite / Bölüm:** Sakarya Üniversitesi, Bilişim Sistemleri Mühendisliği (3. Sınıf)  
**Ders:** Web Programlama (2026-2027 Güz Dönemi)

---

## İçindekiler

1. [Projenin Tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan Teknolojiler ve Mimari](#2-kullanılan-teknolojiler-ve-mimari)
3. [Veritabanı Modeli](#3-veritabanı-modeli)
4. [Kurulum ve Çalıştırma](#4-kurulum-ve-çalıştırma)
5. [Ekran Görüntüleri](#5-ekran-görüntüleri)
6. [REST API](#6-rest-api)
7. [MCP Sunucusu](#7-mcp-sunucusu)

---

## 1. Projenin Tanıtımı

Bu proje, iki şubeli bir veteriner kliniğinin randevularını, hekimlerini, hizmetlerini ve hasta kayıtlarını yöneten bir **ASP.NET Core MVC** uygulamasıdır. Hayvan sahipleri üye olup evcil hayvanlarını kaydeder ve randevu alır. Hekimler randevuları onaylar, muayene notu ve aşı kaydı girer. Yönetici ise klinik, hizmet, hekim ve randevuları yönetir.

Uygulama aynı işlevleri **REST API** ve **MCP (Model Context Protocol) sunucusu** üzerinden de sunar. Böylece bir yapay zekâ asistanı, "Badem'in bir sonraki aşısı ne zaman?" sorusunun cevabını doğrudan bu uygulamadan alabilir.

### Roller

| Rol | Yapabildikleri |
| :--- | :--- |
| **Ziyaretçi** | Hizmetleri, hekimleri ve şubeleri görür, asistana genel sorular sorar, üye olur. |
| **Üye (Müşteri)** | Birden fazla evcil hayvan kaydeder, randevu alır, bekleyen randevusunu düzenler veya iptal eder, aşı karnesini görür. |
| **Veteriner** | Yalnızca kendi randevularını onaylar veya reddeder, muayene notu ve aşı kaydı girer. |
| **Admin** | Klinik, hizmet ve hekimleri yönetir, tüm randevuları görür, onaylar, reddeder veya siler, ciro raporunu REST API üzerinden alır. |

### Randevu Kuralları

Randevu `Beklemede` durumunda oluşur. Admin veya ilgili hekim onaylar ya da reddeder. Kayıttan önce şu kurallar kontrol edilir ve uygun olmayan durumda kullanıcıya nedeni gösterilir:

1. Evcil hayvan, randevuyu alan üyeye ait olmalıdır.
2. Tarih ve saat geçmişte olmamalıdır.
3. Seçilen hekim, seçilen hizmeti veriyor olmalıdır.
4. Hekim o gün çalışıyor olmalıdır.
5. Randevu, hizmet süresiyle birlikte hekimin mesai saatlerine sığmalıdır.
6. Hekimin ve evcil hayvanın o saatlerde başka randevusu olmamalıdır. Hizmet süresi hesaba katılır, bitiş dakikası da dolu sayılır.

Hizmetin süresi ve ücreti, randevu alındığı anda randevu kaydına da yazılır. Böylece fiyat sonradan değişse bile eski randevular ve ciro raporu değişmez.

Diğer kurallar:

- Hekim, tarihi gelmemiş bir randevunun muayenesini tamamlayamaz.
- Hekim, aşı randevusunun muayenesini tamamlamadan önce aşı kaydını girmelidir.
- Tamamlanan randevular, muayene geçmişinin parçası olduğu için silinemez.

### Klinik Asistanı

Her sayfanın köşesinde açılan asistan penceresi **kural tabanlıdır**, yani ücretli bir yapay zekâ servisi kullanmaz. Yazılan mesajdaki anahtar kelimeleri tanır ve cevabı veritabanından üretir. Ziyaretçi yalnızca genel bilgileri, üye kendi hayvanlarını ve randevularını, hekim kendi bekleyen randevularını, admin ise tüm bekleyen randevuları görür.

---

## 2. Kullanılan Teknolojiler ve Mimari

| Katman | Teknoloji |
| :--- | :--- |
| **Sunucu tarafı** | ASP.NET Core MVC (.NET 10 LTS), C# |
| **Veritabanı** | SQL Server, Entity Framework Core 10 (Code First, Migration), LINQ |
| **Kimlik ve yetki** | ASP.NET Core Identity (Admin, Veteriner, Musteri rolleri) |
| **Arayüz** | Razor, Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery |
| **Doğrulama** | İstemcide jQuery Validation, sunucuda Data Annotations ve `ModelState` |
| **REST API** | `KlinikApiController`, DTO sınıfları |
| **MCP** | `ModelContextProtocol.AspNetCore` 2.4.1, MCP Inspector |

### MVC Yapısı

Proje, Model-View-Controller düzenine göre klasörlere ayrılmıştır:

| Klasör | Görevi |
| :--- | :--- |
| `Models` | Veritabanı tablolarına karşılık gelen sınıflar (`Klinik`, `Veteriner`, `Hizmet`, `EvcilHayvan`, `Randevu`, `AsiKaydi`, `ApplicationUser`) ve doğrulama kuralları |
| `Views` | Kullanıcının gördüğü Razor sayfaları (`.cshtml`). Her controller'ın sayfaları kendi klasöründedir: `Home`, `Account`, `Musteri`, `VeterinerPanel`, `Admin`. Menü ve asistan penceresi gibi ortak parçalar `Shared` içindedir. |
| `Controllers` | Gelen isteği karşılar, gerekli veriyi alır ve sonucu sayfaya veya API cevabına dönüştürür |
| `ViewModels` | Yalnızca sayfaların ihtiyaç duyduğu veriler (giriş, kayıt ve ana sayfa) |
| `DTOs` | REST API ve MCP cevaplarında entity yerine kullanılan sınıflar |
| `Services` | Randevu kurallarının yazıldığı ortak servis (`IKlinikServisi`, `KlinikServisi`) |
| `Data` | Veritabanı bağlamı (`ApplicationDbContext`), ilk kayıtları ekleyen `DbSeeder` ve Identity hata mesajlarının Türkçeleri (`TurkishIdentityErrorDescriber`) |
| `Migrations` | Veritabanı yapısındaki değişiklikler |
| `Mcp` | MCP araçları (`KlinikMcpAraclari`) |
| `Security` | MCP istemcisinin kimlik doğrulaması (`McpAuthenticationHandler`) |
| `wwwroot` | CSS, JavaScript, görseller, Bootstrap ve jQuery dosyaları, yüklenen hayvan fotoğrafları |
| `docs/images` | Bu rapordaki ekran görüntüleri |

Uygulamanın başlangıç ayarları `Program.cs`, veritabanı bağlantısı ise `appsettings.json` dosyasındadır.

| Controller | Sorumluluğu |
| :--- | :--- |
| `HomeController` | Ana sayfa |
| `AccountController` | Kayıt, giriş ve çıkış |
| `MusteriController` | Üyenin evcil hayvanları ve randevuları |
| `VeterinerPanelController` | Hekimin randevuları, muayene notu ve aşı kayıtları |
| `AdminController` | Klinik, hizmet, hekim ve randevu yönetimi |
| `AsistanController` | Klinik asistanı |
| `KlinikApiController` | REST API uçları |

Örneğin bir üye randevu formunu gönderdiğinde istek `MusteriController`'a gelir. Controller, kuralları kontrol etmesi için `KlinikServisi`'ni çağırır. Randevu uygunsa kaydedilir ve üye **Randevularım** sayfasına yönlendirilir, değilse form uyarı mesajıyla yeniden gösterilir.

### Ortak Servis Katmanı

Randevu kuralları yalnızca `Services/KlinikServisi.cs` içinde yazılmıştır. MVC sayfaları, REST API, MCP araçları ve klinik asistanı randevu oluştururken aynı servisi çağırır.

```mermaid
flowchart LR
    A[MVC sayfaları] --> S[KlinikServisi<br/>iş kuralları]
    B[REST API] --> S
    C[MCP araçları] --> S
    D[Klinik asistanı] --> S
    S --> E[Entity Framework Core]
    E --> F[(SQL Server)]
```

---

## 3. Veritabanı Modeli

Veritabanı Code First yaklaşımıyla, migration'lar üzerinden oluşturulur.

| Tablo | Açıklama |
| :--- | :--- |
| `AspNetUsers` | Identity kullanıcıları. Ad ve soyad alanları eklenmiştir. |
| `Klinikler` | Şubeler ve çalışma saatleri |
| `Veterinerler` | Hekimler, uzmanlık alanları, çalışma günleri ve mesai saatleri. Her hekim bir şubeye bağlıdır. |
| `Hizmetler` | Hizmetlerin süre ve ücretleri |
| `HizmetVeteriner` | Hangi hekimin hangi hizmeti verdiğini tutan çoka-çok ilişki tablosu |
| `EvcilHayvanlar` | Üyelerin evcil hayvanları |
| `Randevular` | Randevular, durumları, notları, randevu anındaki süre ve ücret |
| `AsiKayitlari` | Yapılan aşılar, sonraki doz tarihleri ve uygulayan hekim |

Bir şubenin sunduğu hizmetler, o şubede çalışan hekimlerin verdiği hizmetlerdir.

### Tablolar Arasındaki İlişkiler

- **Üye ve evcil hayvan (bire çok):** Bir üyenin birden fazla evcil hayvanı olabilir, her hayvanın tek bir sahibi vardır (`SahipId`).
- **Klinik ve veteriner (bire çok):** Bir şubede birden fazla hekim çalışabilir, her hekim tek bir şubeye bağlıdır (`KlinikId`).
- **Veteriner ve hizmet (çoka çok):** Bir hekim birden fazla hizmet verebilir, bir hizmeti birden fazla hekim verebilir. Bu ilişki `HizmetVeteriner` ara tablosunda tutulur.
- **Randevu:** Üyeyi, evcil hayvanı, hekimi ve hizmeti bir araya getiren tablodur. Bu dört tabloya yabancı anahtarla bağlıdır (`MusteriId`, `EvcilHayvanId`, `VeterinerId`, `HizmetId`).
- **Evcil hayvan ve aşı kaydı (bire çok):** Bir hayvanın birden fazla aşı kaydı olabilir (`EvcilHayvanId`). Aşıyı uygulayan hekim de kayıtta tutulur (`UygulayanVeterinerId`).
- **Veteriner ve kullanıcı hesabı:** Hekimin kendi paneline girebilmesi için hekim kaydı bir kullanıcı hesabına bağlanabilir (`ApplicationUserId`). Bu alan isteğe bağlıdır.

Randevusu bulunan bir hayvan, hekim veya hizmet silinemez. Böylece geçmiş randevu kayıtları korunur.

### 3.1. ER Diyagramı

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvanlar : "sahibidir"
    AspNetUsers ||--o{ Randevular : "alır"
    AspNetUsers |o--o{ Veterinerler : "giriş hesabı"
    Klinikler ||--o{ Veterinerler : "çalıştırır"
    Veterinerler ||--o{ HizmetVeteriner : "verir"
    Hizmetler ||--o{ HizmetVeteriner : "verilir"
    Veterinerler ||--o{ Randevular : "muayene eder"
    Hizmetler ||--o{ Randevular : "seçilir"
    EvcilHayvanlar ||--o{ Randevular : "için alınır"
    EvcilHayvanlar ||--o{ AsiKayitlari : "aşı karnesi"
    Veterinerler |o--o{ AsiKayitlari : "uygular"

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
        string CalismaSaatleri
    }

    Veterinerler {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string CalismaGunleri
        time MesaiBaslangic
        time MesaiBitis
        string FotografUrl
        int KlinikId FK
        string ApplicationUserId FK
    }

    Hizmetler {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }

    HizmetVeteriner {
        int HizmetlerId PK, FK
        int VeterinerlerId PK, FK
    }

    EvcilHayvanlar {
        int Id PK
        string Ad
        string Tur
        string Irk
        string Cinsiyet
        datetime DogumTarihi
        decimal Kilo
        string FotografUrl
        string SahipId FK
    }

    Randevular {
        int Id PK
        datetime RandevuTarihi
        int Durum
        string MusteriNotu
        string VeterinerNotu
        int SureDakika
        decimal Ucret
        string MusteriId FK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
    }

    AsiKayitlari {
        int Id PK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiAsiTarihi
        string Notlar
        int EvcilHayvanId FK
        int UygulayanVeterinerId FK
    }
```

### 3.2. SQL Server Diyagramı

Aşağıdaki görüntü SQL Server Management Studio'dan alınmıştır ve Identity tablolarını da içerir.

![SQL Server veritabanı diyagramı](docs/images/er-diyagrami.png)

---

## 4. Kurulum ve Çalıştırma

**Gerekenler:** .NET 10 SDK ve SQL Server

1. Depoyu klonlayın:

   ```bash
   git clone https://github.com/fatmazehrasahin/VeterinerKlinigiSistemi.git
   cd VeterinerKlinigiSistemi
   ```

2. `appsettings.json` içindeki `DefaultConnection` değerinin kendi SQL Server'ınıza uygun olduğunu kontrol edin. Bağlantıda Windows hesabı kullanıldığı için (`Trusted_Connection=True`) dosyada veritabanı parolası bulunmaz.

3. Uygulamayı başlatın:

   ```bash
   dotnet run --launch-profile https
   ```

4. Tarayıcıda `https://localhost:7113` adresini açın.

İlk çalıştırmada veritabanı migration'larla otomatik oluşturulur. Roller, demo hesaplar, 2 şube, 9 hizmet ve 3 hekim de eklenir.

### Demo Hesapları

| Rol | E-posta | Şifre |
| :--- | :--- | :--- |
| **Admin** | `b241200037@sakarya.edu.tr` | `sau` |
| **Veteriner** (Selin Yılmaz) | `selin@klinik.com` | `123` |
| **Veteriner** (Mert Kaya) | `mert@klinik.com` | `123` |
| **Veteriner** (Zeynep Demir) | `zeynep@klinik.com` | `123` |

Üye hesabı, uygulamadaki **Kayıt Ol** sayfasından oluşturulur.

---

## 5. Ekran Görüntüleri

### 5.1. Ana Sayfa

![Ana sayfa](docs/images/ana-sayfa.png)

Hizmetler, süreleri ve ücretleri veritabanından listelenir:

![Hizmetler](docs/images/ana-sayfa-hizmetler.png)

Hekimler ve şubeler:

![Hekimler ve şubeler](docs/images/ana-sayfa-hekimler.png)

Klinik asistanı, giriş yapmamış ziyaretçiye yalnızca genel bilgi verir:

![Ziyaretçi için klinik asistanı](docs/images/asistan-ziyaretci.png)

### 5.2. Üye Olma ve Form Doğrulama

![Kayıt ol sayfası ve doğrulama uyarıları](docs/images/kayit-ol.png)

### 5.3. Admin Paneli

![Admin paneli](docs/images/admin-paneli.png)

Tüm randevuların yönetimi:

![Admin randevu yönetimi](docs/images/admin-randevular.png)

### 5.4. Veteriner Paneli

Hekim yalnızca kendi randevularını görür:

![Veteriner paneli](docs/images/hekim-paneli.png)

Muayene notu ve aşı kaydı:

![Muayene ve aşı kaydı](docs/images/muayene-ve-asi.png)

### 5.5. Üye Sayfaları

Evcil hayvanlarım:

![Evcil hayvanlarım](docs/images/hayvanlarim.png)

Aşı karnesi:

![Aşı karnesi](docs/images/asi-karnesi.png)

Randevu alma. Hekimin çalışmadığı bir gün seçildiğinde sistem kullanıcıyı uyarır:

![Randevu alma ve uyarı](docs/images/randevu-al.png)

Randevularım ve asistandan aşı takvimi sorgusu:

![Randevularım](docs/images/musteri-randevularim.png)

---

## 6. REST API

API uçları `KlinikApiController` içinde, `/api/klinik` adresi altındadır. Cevaplarda entity yerine DTO döndürülür.

| Metot | Uç | Açıklama | Yetki | Durum kodları |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/hekimler` | Tüm hekimleri listeler | Herkese açık | 200 |
| `GET` | `/api/klinik/uygun-hekimler?tarih=2026-12-28&hizmetId=1` | Seçilen tarih ve hizmet için uygun hekimleri ve boş saatleri getirir | Herkese açık | 200, 400 |
| `GET` | `/api/klinik/hayvanlar/{hayvanId}/asilar` | Evcil hayvanın aşı geçmişini ve yaklaşan aşılarını getirir | Giriş gerekli, üye yalnızca kendi hayvanı | 200, 400, 401, 404 |
| `GET` | `/api/klinik/ciro-raporu` | Hizmet türüne göre randevu sayısını ve ciroyu hesaplar | Yalnızca Admin | 200, 401, 403 |
| `POST` | `/api/klinik/randevular` | Yeni randevu oluşturur | Giriş gerekli, üye yalnızca kendi hayvanı | 201, 400, 401, 404 |

**LINQ kullanımı:** Uygun hekimler `Where` ve `Any` ile süzülür. Ciro raporunda randevular hizmet bazında `Count` ve `Sum` ile hesaplanır.

### Durum Kodlarının Anlamı

| Kod | Ne zaman döner? |
| :--- | :--- |
| `200 OK` | Sorgu başarılı |
| `201 Created` | Randevu oluşturuldu |
| `400 Bad Request` | Geçersiz tarih, hekimin çalışmadığı gün, mesai dışı saat veya çakışan randevu |
| `401 Unauthorized` | Giriş yapılmamış |
| `403 Forbidden` | Giriş yapılmış ama rol yetersiz (örneğin bir üye ciro raporunu istediğinde) |
| `404 Not Found` | Kayıt yok veya başka bir üyeye ait. İki durumda da aynı cevap döner, böylece başkasının kaydının var olduğu belli edilmez. |

`200`, `201`, `400` ve `404` cevapları controller içinde döndürülür. `401` ve `403` cevaplarını ise `[Authorize]` ve `[Authorize(Roles = "Admin")]` kullanıldığı için ASP.NET Core otomatik üretir.

### Örnek 1: Uygun Hekimleri Sorgulama

```http
GET /api/klinik/uygun-hekimler?tarih=2026-12-28&hizmetId=1 HTTP/1.1
Host: localhost:7113
Accept: application/json
```

Cevap (`200 OK`). Dolu saatler listede yer almaz:

![Uygun hekimler sorgusunun cevabı](docs/images/api-ornek-cevap.png)

### Örnek 2: Randevu Oluşturma

```http
POST /api/klinik/randevular HTTP/1.1
Host: localhost:7113
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "randevuTarihi": "2026-12-27T11:00:00",
  "musteriNotu": "Genel kontrol"
}
```

27 Aralık 2026 Pazar günü olduğu için istek reddedilir (`400 Bad Request`):

```json
{
  "basarili": false,
  "mesaj": "Uzm. Vet. Hek. Selin Yılmaz Pazar günleri çalışmamaktadır. (Çalışma günleri: Pazartesi, Salı, Çarşamba, Perşembe, Cuma)",
  "randevuId": null,
  "durum": null
}
```

### Yetki Kontrolü

Aşağıdaki görüntüde giriş yapmış bir üye, başka bir üyenin hayvanına erişmeye çalıştığında `404`, hekimin çalışmadığı bir gün için randevu istediğinde `400` cevabını alıyor:

![API yetki ve kural kontrolü](docs/images/api-yetki.png)

---

## 7. MCP Sunucusu

MCP sunucusu, resmî `ModelContextProtocol.AspNetCore` paketiyle yazılmıştır ve `/mcp` adresinden HTTP üzerinden çalışır. Araçlar `Mcp/KlinikMcpAraclari.cs` dosyasındadır.

### Araçlar

| Araç | Tür | Açıklama |
| :--- | :--- | :--- |
| `hayvanlarim_ve_hizmetler()` | Okuma | Kullanıcının evcil hayvanlarını ve klinikteki hizmetleri numaralarıyla listeler |
| `uygun_saatler(tarih, hizmetId)` | Okuma | O gün boş olan hekim ve saatleri listeler. `hizmetId` isteğe bağlıdır. |
| `asi_takvimi(hayvanAdi)` | Okuma | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur(evcilHayvanId, veterinerId, hizmetId, randevuTarihi, musteriNotu)` | **Yazma** | `Beklemede` durumunda randevu oluşturur. Kurala uymuyorsa nedenini açıklar. `musteriNotu` isteğe bağlıdır. |

### Yetkilendirme

`/mcp` ucu `McpPolicy` ile korunur. İstemci her istekte iki başlık gönderir:

| Başlık | Değer |
| :--- | :--- |
| `X-Mcp-User` | Kullanıcının e-posta adresi |
| `X-Mcp-Password` | Kullanıcının şifresi |

Bilgiler `McpAuthenticationHandler` içinde ASP.NET Core Identity ile doğrulanır. Başlık eksikse veya şifre yanlışsa `401` döner. Üye yalnızca kendi hayvanlarını sorgulayabilir ve yalnızca onlar için randevu oluşturabilir.

### MCP Inspector ile Test

1. Uygulama çalışırken Inspector'ı başlatın:

   ```bash
   npx @modelcontextprotocol/inspector
   ```

2. Taşıma türü olarak **Streamable HTTP**, adres olarak `https://localhost:7113/mcp` girin.
3. Yukarıdaki iki başlığı ekleyip bağlanın ve **Tools** bölümünden araçları çağırın.

**`hayvanlarim_ve_hizmetler`:**

![hayvanlarim_ve_hizmetler aracının çağrılması](docs/images/mcp-hayvanlarim.png)

**`uygun_saatler`:**

![uygun_saatler aracının çağrılması](docs/images/mcp-uygun-saatler.png)

**`asi_takvimi`:**

![asi_takvimi aracının çağrılması](docs/images/mcp-asi-takvimi.png)

**`randevu_olustur`:**

![randevu_olustur aracının çağrılması](docs/images/mcp-randevu-olustur.png)

### Kullanıcı Verisinin Korunması

Üyeler yalnızca kendi hayvanlarının bilgisine ulaşabilir. Aşağıdaki görüntüde bir üye, başka bir üyeye ait olan Mochi'nin aşı takvimini istiyor ve araç bilgiyi vermiyor:

![Başka üyenin hayvanına erişimin reddedilmesi](docs/images/mcp-yetki.png)