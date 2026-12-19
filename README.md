# KnitFlow (Güldaş Triko) — Akıllı Triko Üretim, Paketleme ve ML Tahmin Sistemi

**KnitFlow**, fason triko dokuma ve paketleme atölyeleri için geliştirilmiş; **ASP.NET Core 10 (Web API + MVC)**, **PostgreSQL 18**, **Python FastAPI + scikit-learn (Makine Öğrenmesi)** ve **Docker Compose** teknolojilerini bir araya getiren uçtan uca üretim takip ve karar destek sistemidir.

Sipariş oluşturmadan renk/beden/parti kırılımına, parça bazlı (**Ön, Arka, Kol 2x, Yaka**) mobil paketleme takibinden otomatik çuval kapamaya, verimlilik/fire raporlamasından **çift yönlü PostgreSQL entegrasyonlu makine öğrenmesi tahminlerine** kadar tüm atölye sürecini tek merkezden yönetir.

---

## Sistem Mimarisi

Sistem, **Docker Compose** üzerinde yalıtılmış bir iç ağ (`knitflow_net`) içinde 4 servis olarak çalışır. Dış dünyaya (yerel ağ / Wi-Fi / internet) **yalnızca `KnitFlow_UI`** açılır; veritabanı, Backend API ve Python ML servisi dışarıdan doğrudan erişilemez.

```mermaid
flowchart LR
    Client["Kullanıcı / Operatör (Web & Mobil PWA)"] -->|HTTP :5011| UI["KnitFlow_UI (.NET 10 MVC)"]

    subgraph Docker["Docker İç Ağı (knitflow_net - Dışarı Kapalı)"]
        UI -->|"REST + JWT + X-Client-IP + X-Internal-Key"| API["KnitFlow_Api (.NET 10 Web API :8080)"]
        API -->|"EF Core (Yazma) & Dapper (Rapor/Sayfalama)"| DB[("PostgreSQL 18 (:5432)")]
        API -->|"POST /predict & /train-and-predict"| ML["KnitFlow_ML (Python FastAPI :8000)"]
        ML <-->|"Çift Yönlü SQL (Eğitim Verisi Oku / Tahmin Yaz)"| DB
        ML <--> PKL[("Eğitilmiş Modeller (.pkl Volume)")]
    end
```

---

## Teknoloji Yığını

| Katman | Proje | Teknolojiler |
|---|---|---|
| **Web Arayüzü & PWA** | `KnitFlow_UI` | .NET 10 ASP.NET Core MVC, Bootstrap 5, Bootstrap Icons, Chart.js, Cookie Auth (JWT taşımalı), PWA (`manifest.json`) |
| **Backend REST API** | `KnitFlow_Api` | .NET 10 ASP.NET Core Web API, Entity Framework Core 10, Dapper, AutoMapper, BCrypt.Net-Next, JWT Bearer, Swagger/OpenAPI |
| **Makine Öğrenmesi** | `KnitFlow_ML` | Python 3.13, FastAPI, Uvicorn, scikit-learn (`RandomForestRegressor`, `RandomForestClassifier`), pandas, psycopg2, joblib |
| **Veritabanı & Altyapı** | `database/` & Docker | PostgreSQL 18 (`pgcrypto`), Multi-Stage `Dockerfile` (3 servis), Docker Compose, Healthcheck & Persistent Volumes |

---

## Öne Çıkan Özellikler

### 1. Kurumsal Vitrin & Mobil PWA Kısayolu
- **Ana Sayfa (`/`):** Halka açık kurumsal tanıtım sitesi (dokuma hizmetleri, süreç, örnek çuval künyesi, iletişim ve harita). Personel giriş linkleri halka açık vitrinden gizlenmiştir.
- **Personel Girişi (`/login`):** Yalnızca atölye personelinin eriştiği giriş ekranı. `manifest.json` sayesinde telefonlarda **"Ana Ekrana Ekle"** yapılarak tarayıcı çubuğu olmadan mobil uygulama gibi açılır.

### 2. Yönetici Paneli (`Admin`)
- **Dashboard:** Aktif/tamamlanan siparişler, son kapatılan çuvallar, eksik/fazla sapma bildirimleri, genel verimlilik ve canlı ML tahmin özetleri.
- **Sipariş & Otomatik Çuval Planlama:** Ürün bileşenleri (ör. `Ön 1x`, `Arka 1x`, `Kol 2x`, `Yaka 1x` ve dakika süreleri) ile renk/beden/parti dağılımı girildiğinde `BagCapacity` değerine göre tüm çuvallar ve çuval bileşenleri otomatik oluşturulur; canlı paralel hat üretim süresi (`gün + saat`) hesaplanır.
- **Raporlar & Analizler:** Haftalık / Aylık / Tüm Zamanlar ve sipariş bazlı filtreleme, **Chart.js** günlük üretim ve operatör performans grafikleri, 7'şerli Dapper sayfalı sapma tablosu ve Türkçe karakter destekli **CSV/Excel dışa aktarım**.
- **Atölye Ayarları & ML Yönetimi:** Aktif paralel makine sayısı (varsayılan `8`) ve günlük performans çalışma saati (`23.0 sa/gün`) dinamik olarak güncellenir; ML modelleri tek tıkla yeniden eğitilebilir.
- **Kullanıcı, Log ve Güvenlik Yönetimi:** Rol bazlı kullanıcı CRUD, Dapper ile aranabilir/filtrelenebilir merkezi işlem logları, 3 hatalı girişte 24 saatlik otomatik IP engelleme ve engel kaldırma ekranı.

### 3. Operatör Paketleme Ekranı (`Operatör`)
- Telefon ekranları için dokunmatik kart tasarımı: **Aktif Siparişler &rarr; Renk/Beden/Parti Kırılımı &rarr; Çuval & Bileşenler**.
- Operatör her çuval içindeki parçaları ayrı ayrı **Başlat** ve **Bitir** alt panelleriyle (Bottom Sheet) yönetir; eksik/fazla adet girildiğinde sapma nedeni kaydedilir.
- Bir çuvaldaki tüm bileşenler tamamlandığında API, `Min(Fiili Adet / Çarpan)` formülüyle net komple adedini hesaplar, çuvalı (ve son çuvalsa siparişi) otomatik kapatır, log yazar ve arka planda **Python ML `/predict`** tahminini tetikler.

---

## Veritabanı Şeması (10 İlişkisel Tablo)

| Tablo | Açıklama |
|---|---|
| `Users` | Admin ve Operatör hesapları (BCrypt parola hash, aktif/pasif durumu) |
| `Orders` | Müşteri, model adı, termin tarihi, çuval kapasitesi ve sipariş durumu |
| `ProductComponents` | Siparişe ait 1 komple ürünün parçaları (`ComponentName`, `Multiplier`, `ComponentTime`) |
| `Distribution` | Siparişin renk, beden, parti (`BatchNo`) ve planlanan adet kırılımları |
| `Bags` | Her kırılım için otomatik üretilen çuvallar, planlanan/fiili adet ve sapma notları |
| `BagComponents` | Çuval içindeki her bir parçanın operatör, başlangıç/bitiş zamanı ve fiili adet kaydı |
| `Logs` | Tüm sistem ve üretim hareketlerinin merkezi denetim kaydı |
| `LoginAttempts` | IP bazlı hatalı giriş sayacı ve 24 saatlik geçici engelleme kayıtları |
| `MlPredictions` | Python ML servisinin aktif siparişler için ürettiği süre, iş yükü ve gecikme riski tahminleri |
| `WorkshopSettings` | Dinamik atölye kapasite parametreleri (`MachineCount`, `DailyWorkHours`) |

---

## Makine Öğrenmesi Modülü (`KnitFlow_ML`)

Python FastAPI servisi **PostgreSQL ile çift yönlü** çalışır: tamamlanan çuval ve sipariş verilerini doğrudan veritabanından çekip modelleri eğitir, eğitilmiş modelleri `.pkl` olarak diske kaydeder ve aktif siparişler için ürettiği tahminleri `MlPredictions` tablosuna yazar.

- **Eğitim / Test Bölünmesi:** `%80 Eğitim / %20 Test` (`random_state=42`, sınıflandırmada `stratify`), `StandardScaler` + `RandomForest` (`n_estimators=100`) Pipeline.
- **Otomatik Tahmin Tetikleme:** Yeni sipariş açıldığında, bir çuval tamamlandığında veya atölye kapasite ayarı değiştiğinde API arka planda `POST /predict` çağırarak tahminleri anında günceller.
- **Soğuk Başlangıç (Cold-Start) Desteği:** Önceden eğitilmiş `.pkl` modelleri `KnitFlow_ML/models/` altında hazır gelir; yeni kurulan boş bir veritabanında ilk sipariş açıldığı andan itibaren tahmin üretilebilir.

### Doğrulanmış Model Metrikleri (80/20 Test Sonuçları)

| Model | Dosya | Algoritma | Örnek Sayısı | Öznitelikler (Features) | Test Performansı |
|---|---|---|---|---|---|
| **Çuval Süre Tahmini** | `bag_time_model.pkl` | `RandomForestRegressor` | 460 eğitim / 115 test | `PlannedQty`, `BagCapacity`, `ComponentCount`, `KompleMinutes` | **R² = 0.946** · **MAE = 12.0 dk** · **RMSE = 15.3 dk** |
| **Termin Gecikme Riski** | `delay_risk_model.pkl` | `RandomForestClassifier` | 28 eğitim / 7 test | `TotalBags`, `TotalPlannedQty`, `ComponentCount`, `KompleMinutes`, `AllowedDays` | **Accuracy = %100** · **F1 = 1.00** |

---

## API Endpoint Özeti

### ASP.NET Core Web API (`KnitFlow_Api`)

| Modül | Metot | Endpoint | Açıklama | Yetki |
|---|---|---|---|---|
| **Auth** | `POST` | `/api/Auth/login` | Giriş, IP ban kontrolü ve JWT üretimi | Herkese açık |
| **Auth** | `GET` | `/api/Auth/me` | Oturum açan kullanıcı bilgisi | `[Authorize]` |
| **Auth** | `GET` | `/api/Auth/banned-ips` | Engelli IP listesi | `Admin` |
| **Auth** | `POST` | `/api/Auth/unban/{id}` | IP engelini kaldırma | `Admin` |
| **Users** | `GET / POST / PUT / PATCH / DELETE` | `/api/Users` (+ `/{id}`, `/{id}/toggle-status`) | Kullanıcı yönetimi | `Admin` |
| **Orders** | `GET` | `/api/Orders`, `/api/Orders/{orderNo}` | Sayfalı sipariş listesi ve detay | `[Authorize]` |
| **Orders** | `POST / DELETE` | `/api/Orders`, `/api/Orders/{orderNo}` | Sipariş + otomatik çuval oluşturma / silme | `Admin` |
| **Packaging** | `GET` | `/api/Packaging/distribution/{distributionId}/bags` | Kırılıma ait çuvallar ve bileşenler | `[Authorize]` |
| **Packaging** | `POST` | `/api/Packaging/components/{BagComponentId}/start` | Parça paketlemeyi başlat | `[Authorize]` |
| **Packaging** | `POST` | `/api/Packaging/components/{BagComponentId}/complete` | Parça tamamla (otomatik çuval kapama + ML) | `[Authorize]` |
| **Packaging** | `PUT` | `/api/Packaging/bags/{bagId}/admin-update` | Yönetici yetkisiyle çuval güncelle | `Admin` |
| **Reports** | `GET` | `/api/Reports/dashboard`, `/summary`, `/deviations` | Dashboard, KPI/grafik özeti ve sapma raporu | `Admin` |
| **Logs** | `GET` | `/api/Logs` | Filtreli ve sayfalı sistem logları | `Admin` |
| **Settings** | `GET / PUT` | `/api/Settings` | Atölye makine sayısı ve çalışma saati | `Admin` |
| **ML** | `POST` | `/api/Ml/retrain` | Python ML modellerini yeniden eğit & tahmin et | `Admin` |

### Python ML Servisi (`KnitFlow_ML` — Yalnızca İç Ağ)
- `GET /` — Servis sağlık kontrolü
- `POST /train` — PostgreSQL verisiyle iki modeli eğitip `.pkl` olarak kaydeder
- `POST /predict` — Aktif siparişler için tahmin üretip `MlPredictions` tablosuna yazar
- `POST /train-and-predict` — Yeniden eğitim + aktif tahminleri tek çağrıda çalıştırır

---

## Hızlı Kurulum ve Çalıştırma (Docker Compose — Önerilen)

### Gereksinimler
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Docker Compose destekli)

### 1. Projeyi Klonlayın
```bash
git clone https://github.com/mrboomer44/KnitFlow.git
cd KnitFlow
```

### 2. Ortam Değişkenlerini Hazırlayın
`.env.example` dosyasını `.env` olarak kopyalayıp kendi güçlü şifrelerinizi girin *(boşluk bırakmadan)*:

```bash
cp .env.example .env
```

```env
DB_NAME=knitFlow_db
DB_USER=postgres
DB_PASSWORD=guclu_veritabani_sifresi

JWT_KEY=en_az_32_karakter_uzunlugunda_gizli_jwt_anahtari
JWT_ISSUER=KnitFlowApi
JWT_AUDIENCE=KnitFlowClient

INTERNAL_PROXY_KEY=ui_ve_api_arasi_gizli_ic_anahtar
UI_PORT=5011
```

### 3. Tüm Sistemi Tek Komutla Başlatın
```bash
docker compose up -d --build
```

İlk açılışta `database/01-schema.sql` tüm 10 tabloyu, `database/02-seed.sql` ise varsayılan atölye ayarlarını ve ilk yönetici hesabını otomatik oluşturur.

### Erişim Adresleri
- **Kurumsal Ana Sayfa:** `http://localhost:5011`
- **Personel / Yönetici Girişi:** `http://localhost:5011/login`
- **İlk Kurulum Admin Hesabı:** Kullanıcı adı `admin` / Şifre `Admin123!` *(İlk girişten sonra Kullanıcılar panelinden şifreyi değiştirin.)*
- **Aynı Wi-Fi Ağındaki Telefonlardan:** `http://<bilgisayar-yerel-ip>:5011/login`

### Faydalı Docker Komutları
```bash
docker compose ps          # Servis durumlarını gör
docker compose logs -f     # Canlı logları izle
docker compose down        # Sistemi durdur (veritabanı pgdata volume'ünde saklanır)
docker compose up -d       # Tekrar başlat
```

---

## Yerel Geliştirme Ortamı (Docker Olmadan)

Gereksinimler: **.NET 10 SDK**, **PostgreSQL 18**, **Python 3.13+**

1. PostgreSQL'de `knitFlow_db` veritabanını oluşturup `database/01-schema.sql` ve `database/02-seed.sql` dosyalarını çalıştırın.
2. `KnitFlow_Api/.env` ve `KnitFlow_ML/.env` dosyalarını kendi bağlantı bilgilerinizle oluşturun.
3. Servisleri ayrı terminallerde başlatın:
   ```bash
   # 1. Python ML Servisi (http://127.0.0.1:8000)
   cd KnitFlow_ML
   pip install -r requirements.txt
   uvicorn main:app --reload

   # 2. ASP.NET Core Web API (https://localhost:7106)
   dotnet run --project KnitFlow_Api

   # 3. ASP.NET Core MVC UI (https://localhost:7268)
   dotnet run --project KnitFlow_UI
   ```

---

## Güvenlik Tasarımı

- **Ağ İzolasyonu:** Docker Compose üzerinde yalnızca `KnitFlow_UI` dışarı açılır; `PostgreSQL`, `KnitFlow_Api` ve `KnitFlow_ML` kapalı köprü ağında (`knitflow_net`) haberleşir.
- **Kimlik Doğrulama & Yetkilendirme:** BCrypt parola hash'leme, JWT Bearer token, MVC Cookie Authentication ve rol bazlı `[Authorize(Roles = "Admin")]` koruması.
- **Güvenli Gerçek IP İletimi & Brute-Force Koruması:** `KnitFlow_UI`, istemcinin gerçek IP adresini `X-Client-IP` + gizli `X-Internal-Key` (sabit zamanlı doğrulama) ile API'ye iletir; 3 hatalı girişte yalnızca ilgili cihazın IP adresi 24 saat engellenir.
- **Form & SQL Koruması:** Tüm MVC POST formlarında `[ValidateAntiForgeryToken]` (CSRF koruması), tüm Dapper sorgularında parametreli SQL kullanılır.
- **Gizli Bilgi Hijyeni:** Tüm `.env` dosyaları `.gitignore` ve `.dockerignore` ile sürüm kontrolü ve imaj katmanları dışında tutulur.

---

## Proje Klasör Yapısı

```text
KnitFlow/
├── database/
│   ├── 01-schema.sql            # PostgreSQL 18 - 10 tablo şeması
│   └── 02-seed.sql              # Varsayılan WorkshopSettings ve ilk Admin hesabı
├── KnitFlow_Api/                # ASP.NET Core 10 Web API (EF Core + Dapper + JWT)
│   └── Dockerfile
├── KnitFlow_ML/                 # Python 3.13 FastAPI + scikit-learn ML Servisi
│   ├── models/                  # Eğitilmiş .pkl modelleri (Cold-Start hazır)
│   └── Dockerfile
├── KnitFlow_UI/                 # ASP.NET Core 10 MVC + Mobil PWA Arayüzü
│   ├── wwwroot/manifest.json
│   └── Dockerfile
├── docker-compose.yml           # 4 konteynerli izole orkestrasyon
├── .dockerignore
├── .env.example                 # Ortam değişkenleri şablonu
└── README.md
```
