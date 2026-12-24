# Kuantum Güvenlik

Kamera sistemleri satış ve hizmet sitesi. ASP.NET Core 10 (Razor Pages) + SQLite. Plesk'e GitHub Actions ile yüklenir.

## Neler var
- **Mağaza:** kategori, arama, filtre, montaj seçeneği, sepet, üyeliksiz sipariş
- **Ürün listesi:** Dahua 2023 Q4 fiyat listesi (366 ürün, fotoğraflı) ilk açılışta bir kez eklenir; sonrası panelden yönetilir
- **Fiyat:** TL, dolar liste fiyatı (kur + kâr + KDV ile TL'ye çevrilir) ya da "Fiyat sorunuz". Kur ve kâr oranı: Ayarlar → Satış
- **Üyelik, kupon, kampanya, rehber yazıları, PDF teklif, Excel ile toplu ürün, telefona bildirim**
- **Ödeme:** havale/EFT; müşteri dekont yükler, ödemeyi yalnızca yönetici onaylar. Süresinde ödenmeyen sipariş iptal olur, stok geri döner
- **Hizmet:** keşif, montaj, bakım ve arıza talebi; panelde randevu
- **Yönetim (`/yonetim`):** ekip ve yetkiler, iki aşamalı giriş, takvim, ürün, kategori, sipariş, talep, banka hesabı, sayfa metinleri, görünüm, kargo, e-posta, işlem kaydı
- **Uygulama gibi kullanım:** site ve panel ana ekrana ayrı ayrı eklenebilir

## Yayına alma (Plesk)
1. Plesk'te alan adını açın, SSL sertifikasını kurun. Sunucuda .NET 10 Hosting Bundle olmalı (diğer siteler de kullanıyor).
2. GitHub → Settings → Secrets and variables → Actions:
   - Secrets: `FTP_SERVER`, `FTP_USERNAME`, `FTP_PASSWORD`
   - Variables (isteğe bağlı): `SITE_HOST` = alan adı, `https://` olmadan; yoksa `kuantumguvenlik.cevikpos.com`. Dosyalar farklı klasördeyse `FTP_KLASORU` (ör. `httpdocs`)
3. Actions → **Kuantum Güvenlik yayını** → Run workflow. Sonraki yayınlar `main` dalına her gönderimde kendiliğinden olur. Bu ayarlar eksikse sunucuya dokunulmaz.
4. Plesk → Dosya Yöneticisi → `App_Data` klasörüne uygulama havuzu için yazma izni verin.
5. `App_Data/kurulum-kodu.txt` içindeki kodla `/yonetim/kurulum` sayfasında hesabınızı açın.
6. Paneldeki "Yayına kalan adımlar" listesini tamamlayın. Site, siz açana kadar ziyaretçilere kapalıdır.

Veriler (`App_Data`) git'e ve yayın paketine girmez. Her gece şifreli yedek alınır (Actions → Yedek); geri yükleme için Actions → Geri yükle.

## Yerelde çalıştırma
```
dotnet run --urls http://localhost:5400
dotnet test tests/Guvenlik.Testler
```
