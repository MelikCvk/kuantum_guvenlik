# Kuantum Güvenlik

Kamera sistemleri satış ve hizmet sitesi. ASP.NET Core 10 (Razor Pages) + SQLite. Plesk'e GitHub Actions ile yüklenir.

## Nereyi değiştireceğim?

Dosya ve satırı gösterir; bağlantıya basınca GitHub o satırı açar. Burada yoksa ekranda gördüğünüz yazıyı sayfada aratın (Ctrl+F): [Satır satır harita](#satır-satır-harita) bütün ekranları, tabloları ve işlemleri listeler.

| Değiştirmek istediğim | Yeri |
|---|---|
| Renkler | Panel > Ayarlar > Görünüm. Kodu: [site.css:6](wwwroot/css/site.css#L6 ":root{--zemin") |
| Üst menü | [_Duzen.cshtml:59](Pages/Shared/_Duzen.cshtml#L59 "aria-label=&quot;Ana menü&quot;") |
| Telefon menüsü | [_Duzen.cshtml:52](Pages/Shared/_Duzen.cshtml#L52 "aria-label=&quot;Site menüsü&quot;") |
| Alt bilgi (footer) | [_Duzen.cshtml:73](Pages/Shared/_Duzen.cshtml#L73 "aria-label=&quot;Alışveriş&quot;") |
| Panelin sol menüsü | [_Panel.cshtml:25](Pages/Shared/_Panel.cshtml#L25 "<span>Özet</span>") |
| Hangi rol hangi ekranı görür | [Hesap.cs:39](Services/Hesap.cs#L39 "string[]> Yollar") |
| Ana sayfa | `Pages/Index.cshtml`; yazıları Panel > Ayarlar > Ana sayfa |
| Ürün kartı | `Pages/Shared/_UrunKarti.cshtml` |
| Ürün sayfası | `Pages/Urun.cshtml` |
| Ayar ekleme veya ayarın adı | [SiteAyari.cs:9](Models/SiteAyari.cs#L9 "public sealed class SiteAyari") |
| Dolar fiyatının TL’ye çevrilmesi | [Katalog.cs:233](Services/Katalog.cs#L233 "long TlFiyat(") |
| Sepet toplamı, kupon, kargo hesabı | [Sepet.cs:28](Services/Sepet.cs#L28 "SepetOzeti Hesapla(") |
| Kargo ücreti ayarı | [SiteAyari.cs:84](Models/SiteAyari.cs#L84 "long KargoUcreti") |
| Sipariş oluşturma | [SiparisDeposu.cs:14](Services/SiparisDeposu.cs#L14 " Olustur(Siparis s") |
| Sipariş durumları ve sırası | [Modeller.cs:238](Models/Modeller.cs#L238 "static class Durumlar") |
| Ödenmeyen siparişin iptali | [SiparisDeposu.cs:91](Services/SiparisDeposu.cs#L91 "SuresiDolanlariIptalEt(") |
| Müşteriye giden sipariş e-postası | [Eposta.cs:20](Services/Eposta.cs#L20 "void Musteriye(") |
| Telefona bildirim | `Services/Bildirim.cs` |
| PDF teklifin görünümü | [Belgeler.cs:116](Services/Belgeler.cs#L116 "byte[] Olustur(Teklif") |
| Excel sütunları | [Belgeler.cs:13](Services/Belgeler.cs#L13 "string[] Basliklar") |
| Google başlık ve açıklamaları | [Seo.cs:17](Services/Seo.cs#L17 "static string AnaBaslik(") |
| Veritabanına tablo veya sütun ekleme | [Veritabani.cs:58](Services/Veritabani.cs#L58 "Adimlar =") (sonuna yeni adım, eskisi değişmez) |
| “Satışa hazırlık” adımları | [Index.cshtml:10](Pages/Yonetim/Index.cshtml#L10 "var adimlar") |

### Hata nerede?

| Belirti | İlk bakılacak yer | Sonra |
|---|---|---|
| Site ziyaretçiye kapalı | Panel > Ayarlar > Yayın ve Google | `Program.cs` |
| Panele girilmiyor | Hesabın rolü, kilit süresi | `Services/Hesap.cs` |
| Menüde bölüm yok | Kullanıcının rolü | [Hesap.cs:39](Services/Hesap.cs#L39 "string[]> Yollar") |
| Fiyat yanlış | Ürün TL mi dolar mı? Ayarlar > Satış: kur ve kâr | [Katalog.cs:233](Services/Katalog.cs#L233 "long TlFiyat(") |
| “Fiyat sorunuz” yazıyor | Ürünün fiyat türü | `Pages/Yonetim/Urun.cshtml` |
| Sepet toplamı yanlış | Kupon, montaj, ücretsiz kargo sınırı | [Sepet.cs:28](Services/Sepet.cs#L28 "SepetOzeti Hesapla(") |
| Sipariş verilemiyor | Ayarlar > Satış: sipariş alımı açık mı, stok var mı, açık banka hesabı var mı | [SiparisDeposu.cs:14](Services/SiparisDeposu.cs#L14 " Olustur(Siparis s") |
| Sipariş kendiliğinden iptal oldu | Ödeme süresi dolmuş | [SiparisDeposu.cs:91](Services/SiparisDeposu.cs#L91 "SuresiDolanlariIptalEt(") |
| E-posta gitmiyor | Ayarlar > E-posta, deneme gönder | `Services/Eposta.cs` |
| Fotoğraf görünmüyor | `App_Data` içinde dosya var mı | `Services/DosyaDeposu.cs` |
| Site açılmıyor | `/saglik` adresi, Actions’taki son yayın, `App_Data` yazma izni | `.github/workflows/yayin.yml` |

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
   - Secrets: `FTP_USERNAME`, `FTP_PASSWORD`
   - Variables (isteğe bağlı): `SITE_HOST` = alan adı, `https://` olmadan; yoksa `kuantumguvenlik.cevikpos.com`. Dosyalar farklı klasördeyse `FTP_KLASORU` (ör. `httpdocs`)
3. Actions → **Kuantum Güvenlik yayını** → Run workflow. Sonraki yayınlar `main` dalına her gönderimde kendiliğinden olur. Bu ayarlar eksikse sunucuya dokunulmaz.
4. Plesk → Dosya Yöneticisi → `App_Data` klasörüne uygulama havuzu için yazma izni verin.
5. `App_Data/kurulum-kodu.txt` içindeki kodla `/yonetim/kurulum` sayfasında hesabınızı açın.
6. Paneldeki "Satışa hazırlık" adımlarını tamamlayın. Site, siz açana kadar ziyaretçilere kapalıdır.

Veriler (`App_Data`) git'e ve yayın paketine girmez. Her gece şifreli yedek alınır (Actions → Yedek); geri yükleme için Actions → Geri yükle.

## Yerelde çalıştırma
```
dotnet run --urls http://localhost:5400
dotnet test tests/Guvenlik.Testler
```

## Satır satır harita

Bu bölümü `python3 araclar/rehber.py` koddan yazar; elle düzenlenmez. Başlığa basınca açılır.

<details>
<summary><b>Sayfalar: ekranda ne yazıyor, hangi satırda</b></summary>

<!-- otomatik:sayfalar Pages -->

| Adres | Sayfa adı | Görünüm | İşlemler | Ekrandaki başlıklar | Alanlar, düğmeler, sütunlar |
|---|---|---|---|---|---|
| `/hata` |  | [Hata.cshtml](Pages/Hata.cshtml#L1) |  | [Bu sayfa yok](Pages/Hata.cshtml#L4) · [Bu sayfaya yetkiniz yok](Pages/Hata.cshtml#L4) · [Form gönderilemedi](Pages/Hata.cshtml#L4) · [Bir sorun oluştu](Pages/Hata.cshtml#L4) |  |
| `/hizmet-talebi` |  | [Hizmet.cshtml](Pages/Hizmet.cshtml#L1) · [kod](Pages/Hizmet.cshtml.cs#L1) | [OnGet](Pages/Hizmet.cshtml.cs#L26), [OnPost](Pages/Hizmet.cshtml.cs#L32) | [Talebinizi aldık](Pages/Hizmet.cshtml#L5) · [Ne istiyorsunuz?](Pages/Hizmet.cshtml#L14) · [nasıl yapılır?](Pages/Hizmet.cshtml#L28) · [Hangi işleri yapıyoruz?](Pages/Hizmet.cshtml#L30) · [Montaj fiyatını ne belirler?](Pages/Hizmet.cshtml#L31) · [Keşiften önce ne hazırlamalısınız?](Pages/Hizmet.cshtml#L34) | [Ad soyad &lt;span](Pages/Hizmet.cshtml#L15) · [Telefon &lt;span](Pages/Hizmet.cshtml#L15) · [İl &lt;span](Pages/Hizmet.cshtml#L16) · [İlçe &lt;span](Pages/Hizmet.cshtml#L16) · [Adres isteğe bağlı](Pages/Hizmet.cshtml#L17) · [Size uygun gün isteğe bağlı](Pages/Hizmet.cshtml#L18) · [Açıklama&lt;span](Pages/Hizmet.cshtml#L19) · [Fotoğraf isteğe bağlı](Pages/Hizmet.cshtml#L20) · [Talebi gönder](Pages/Hizmet.cshtml#L21) |
| `/iletisim` | İletişim | [Iletisim.cshtml](Pages/Iletisim.cshtml#L1) |  | [İletişim](Pages/Iletisim.cshtml#L3) | [Telefon](Pages/Iletisim.cshtml#L6) · [WhatsApp](Pages/Iletisim.cshtml#L7) · [E-posta](Pages/Iletisim.cshtml#L8) · [Adres](Pages/Iletisim.cshtml#L9) · [Çalışma saatleri](Pages/Iletisim.cshtml#L10) · [Ticari unvan](Pages/Iletisim.cshtml#L11) · [Vergi](Pages/Iletisim.cshtml#L11) |
| `/` |  | [Index.cshtml](Pages/Index.cshtml#L1) |  | [Ne arıyorsunuz?](Pages/Index.cshtml#L51) · [Nerede olursanız olun, iş yeriniz cebinizde](Pages/Index.cshtml#L56) · [Keşiften servise, tek yerden](Pages/Index.cshtml#L63) · [Yaptığımız işler](Pages/Index.cshtml#L67) · [Almadan önce okuyun](Pages/Index.cshtml#L71) · [Sık sorulanlar](Pages/Index.cshtml#L75) · [Kaç kamera gerektiğini birlikte belirleyelim](Pages/Index.cshtml#L78) |  |
| `/rehber` | Rehber | [Rehber.cshtml](Pages/Rehber.cshtml#L1) |  | [Kamera rehberi](Pages/Rehber.cshtml#L4) |  |
| `/sayfa/{slug}` |  | [Sayfa.cshtml](Pages/Sayfa.cshtml#L1) · [kod](Pages/Sayfa.cshtml.cs#L1) | [OnGet](Pages/Sayfa.cshtml.cs#L11) |  |  |
| `/sepet` | Sepet | [Sepet.cshtml](Pages/Sepet.cshtml#L1) · [kod](Pages/Sepet.cshtml.cs#L1) | [OnGet](Pages/Sepet.cshtml.cs#L14), [OnPostEkle](Pages/Sepet.cshtml.cs#L28), [OnPostGuncelle](Pages/Sepet.cshtml.cs#L45), [OnPostSil](Pages/Sepet.cshtml.cs#L51), [OnPostKupon](Pages/Sepet.cshtml.cs#L57) | [Sepetiniz](Pages/Sepet.cshtml#L5) · [Özet](Pages/Sepet.cshtml#L30) · [Kupon kodum var](Pages/Sepet.cshtml#L32) | [Adet](Pages/Sepet.cshtml#L20) · [Montaj (…)](Pages/Sepet.cshtml#L21) · [Güncelle](Pages/Sepet.cshtml#L22) · [Çıkar](Pages/Sepet.cshtml#L22) · [Kaldır](Pages/Sepet.cshtml#L31) · [Kupon kodu](Pages/Sepet.cshtml#L32) · [Uygula](Pages/Sepet.cshtml#L32) |
| parça |  | [_Duzen.cshtml](Pages/Shared/_Duzen.cshtml#L1) |  | [Alışveriş](Pages/Shared/_Duzen.cshtml#L73) · [Bilgi](Pages/Shared/_Duzen.cshtml#L74) · [İletişim](Pages/Shared/_Duzen.cshtml#L75) | [Ekle](Pages/Shared/_Duzen.cshtml#L67) · [Kapat](Pages/Shared/_Duzen.cshtml#L67) |
| parça |  | [_Ozet.cshtml](Pages/Shared/_Ozet.cshtml#L1) |  |  |  |
| parça | Yönetim | [_Panel.cshtml](Pages/Shared/_Panel.cshtml#L1) |  |  |  |
| parça |  | [_Simge.cshtml](Pages/Shared/_Simge.cshtml#L1) |  |  |  |
| parça |  | [_UrunGorsel.cshtml](Pages/Shared/_UrunGorsel.cshtml#L1) |  |  |  |
| parça |  | [_UrunKarti.cshtml](Pages/Shared/_UrunKarti.cshtml#L1) |  |  | [Sepete ekle](Pages/Shared/_UrunKarti.cshtml#L14) |
| parça |  | [_YaziKarti.cshtml](Pages/Shared/_YaziKarti.cshtml#L1) |  |  |  |
| `/siparis/{no}` | Sipariş | [Siparis.cshtml](Pages/Siparis.cshtml#L1) · [kod](Pages/Siparis.cshtml.cs#L1) | [OnPostAbone](Pages/Siparis.cshtml.cs#L16), [OnGet](Pages/Siparis.cshtml.cs#L26), [OnPostDekont](Pages/Siparis.cshtml.cs#L28) | [Sipariş](Pages/Siparis.cshtml#L8) · [Montaj randevunuz](Pages/Siparis.cshtml#L35) · [Kargo](Pages/Siparis.cshtml#L37) · [Geçmiş](Pages/Siparis.cshtml#L38) · [Teslimat](Pages/Siparis.cshtml#L45) · [Onayladığınız metinler](Pages/Siparis.cshtml#L46) | [Kopyala](Pages/Siparis.cshtml#L24) · [isteğe bağlı; JPG, PNG ya da PDF, en fazla 5 MB](Pages/Siparis.cshtml#L30) · [Dekontu gönder](Pages/Siparis.cshtml#L31) · [Bildirimleri aç](Pages/Siparis.cshtml#L36) |
| `/siparis-ver` | Sipariş ver | [SiparisVer.cshtml](Pages/SiparisVer.cshtml#L1) · [kod](Pages/SiparisVer.cshtml.cs#L1) | [OnGet](Pages/SiparisVer.cshtml.cs#L47), [OnPost](Pages/SiparisVer.cshtml.cs#L55) | [Sipariş bilgileri](Pages/SiparisVer.cshtml#L5) · [İletişim](Pages/SiparisVer.cshtml#L11) · [Teslimat adresi](Pages/SiparisVer.cshtml#L16) · [Fatura](Pages/SiparisVer.cshtml#L20) | [Ad soyad &lt;span](Pages/SiparisVer.cshtml#L12) · [Telefon &lt;span](Pages/SiparisVer.cshtml#L13) · [E-posta &lt;span](Pages/SiparisVer.cshtml#L14) · [İl &lt;span](Pages/SiparisVer.cshtml#L17) · [İlçe &lt;span](Pages/SiparisVer.cshtml#L17) · [Açık adres&lt;span](Pages/SiparisVer.cshtml#L18) · [Şirket adına fatura istiyorum](Pages/SiparisVer.cshtml#L21) · [Şirket unvanı &lt;span](Pages/SiparisVer.cshtml#L22) · [Vergi dairesi&lt;input](Pages/SiparisVer.cshtml#L23) · [Vergi numarası &lt;span](Pages/SiparisVer.cshtml#L23) · [Sipariş notu isteğe bağlı &lt;span](Pages/SiparisVer.cshtml#L25) · [Ön bilgilendirme formunu ve mesafeli satış sözleşmesini…](Pages/SiparisVer.cshtml#L31) · [Ödeme yükümlülüğüyle sipariş ver](Pages/SiparisVer.cshtml#L32) |
| `/siparis-takip` | Sipariş takibi | [Takip.cshtml](Pages/Takip.cshtml#L1) · [kod](Pages/Takip.cshtml.cs#L1) | [OnGet](Pages/Takip.cshtml.cs#L11), [OnPost](Pages/Takip.cshtml.cs#L13) | [Sipariş takibi](Pages/Takip.cshtml#L4) | [Sipariş numarası](Pages/Takip.cshtml#L6) · [Telefon](Pages/Takip.cshtml#L6) · [Siparişi göster](Pages/Takip.cshtml#L6) |
| `/teklif/{no}` | Teklif | [Teklif.cshtml](Pages/Teklif.cshtml#L1) | [Uyelik.cshtml.cs:146](Pages/Uyelik.cshtml.cs#L146) | [Notlar](Pages/Teklif.cshtml#L9) · [Teşekkürler, teklifi onayladınız](Pages/Teklif.cshtml#L10) · [Özet](Pages/Teklif.cshtml#L13) | [Kopyala](Pages/Teklif.cshtml#L11) · [Teklifi onayla](Pages/Teklif.cshtml#L16) · [Reddet](Pages/Teklif.cshtml#L16) |
| `/urun/{slug}` |  | [Urun.cshtml](Pages/Urun.cshtml#L1) · [kod](Pages/Urun.cshtml.cs#L1) | [OnGet](Pages/Urun.cshtml.cs#L13) | [Seçenek](Pages/Urun.cshtml#L35) · [Teknik özellikler](Pages/Urun.cshtml#L49) · [Açıklama](Pages/Urun.cshtml#L50) · [Benzer ürünler](Pages/Urun.cshtml#L51) | [Montaj da istiyorum Adet başına](Pages/Urun.cshtml#L37) · [Adet](Pages/Urun.cshtml#L38) · [ekle](Pages/Urun.cshtml#L38) · [Ürün kodu](Pages/Urun.cshtml#L49) |
| `/urunler` `/kategori/{kategori}` |  | [Urunler.cshtml](Pages/Urunler.cshtml#L1) · [kod](Pages/Urunler.cshtml.cs#L1) | [OnGet](Pages/Urunler.cshtml.cs#L26) | [ve sırala](Pages/Urunler.cshtml#L15) | [Marka](Pages/Urunler.cshtml#L17) · [En az (TL)](Pages/Urunler.cshtml#L18) · [En çok (TL)](Pages/Urunler.cshtml#L19) · [Sırala](Pages/Urunler.cshtml#L20) · [Stokta olanlar](Pages/Urunler.cshtml#L21) · [İndirimdekiler](Pages/Urunler.cshtml#L22) · [Uygula](Pages/Urunler.cshtml#L23) |
| `/uyelik/giris` | Giriş yap | [UyeGiris.cshtml](Pages/UyeGiris.cshtml#L1) | [Uyelik.cshtml.cs:80](Pages/Uyelik.cshtml.cs#L80) | [Giriş yapın](Pages/UyeGiris.cshtml#L4) | [E-posta](Pages/UyeGiris.cshtml#L5) · [Şifre](Pages/UyeGiris.cshtml#L5) · [Giriş yap](Pages/UyeGiris.cshtml#L5) |
| `/uyelik/kayit` | Üye ol | [UyeKayit.cshtml](Pages/UyeKayit.cshtml#L1) | [Uyelik.cshtml.cs:95](Pages/Uyelik.cshtml.cs#L95) | [Üye olun](Pages/UyeKayit.cshtml#L4) | [Ad soyad](Pages/UyeKayit.cshtml#L5) · [E-posta](Pages/UyeKayit.cshtml#L5) · [Şifre en az 10 karakter](Pages/UyeKayit.cshtml#L5) · [Üye ol](Pages/UyeKayit.cshtml#L5) |
| `/uyelik/sifre` | Şifre yenile | [UyeSifre.cshtml](Pages/UyeSifre.cshtml#L1) | [Uyelik.cshtml.cs:115](Pages/Uyelik.cshtml.cs#L115) | [Şifrenizi yenileyin](Pages/UyeSifre.cshtml#L4) | [Yeni şifre en az 10 karakter](Pages/UyeSifre.cshtml#L5) · [Şifreyi kaydet](Pages/UyeSifre.cshtml#L5) · [E-posta](Pages/UyeSifre.cshtml#L7) · [Bağlantı gönder](Pages/UyeSifre.cshtml#L7) |
| `/uyelik` | Hesabım | [Uyelik.cshtml](Pages/Uyelik.cshtml#L1) · [kod](Pages/Uyelik.cshtml.cs#L1) | [OnGet](Pages/Uyelik.cshtml.cs#L43), [OnPostBilgi](Pages/Uyelik.cshtml.cs#L45), [OnPostSifre](Pages/Uyelik.cshtml.cs#L57), [OnPostSil](Pages/Uyelik.cshtml.cs#L68), [OnPostCikis](Pages/Uyelik.cshtml.cs#L77), [OnGet](Pages/Uyelik.cshtml.cs#L84), [OnPost](Pages/Uyelik.cshtml.cs#L86), [OnGet](Pages/Uyelik.cshtml.cs#L100), [OnPost](Pages/Uyelik.cshtml.cs#L102), [OnGet](Pages/Uyelik.cshtml.cs#L120), [OnPostIste](Pages/Uyelik.cshtml.cs#L122), [OnPost](Pages/Uyelik.cshtml.cs#L133), [OnGet](Pages/Uyelik.cshtml.cs#L152), [OnPost](Pages/Uyelik.cshtml.cs#L154) | [Merhaba](Pages/Uyelik.cshtml#L5) · [Siparişleriniz](Pages/Uyelik.cshtml#L9) · [Bilgileriniz](Pages/Uyelik.cshtml#L14) · [Şifre değiştir](Pages/Uyelik.cshtml#L18) · [Hesabı sil](Pages/Uyelik.cshtml#L19) | [yap](Pages/Uyelik.cshtml#L5) · [Ad soyad &lt;span](Pages/Uyelik.cshtml#L16) · [Telefon &lt;span](Pages/Uyelik.cshtml#L16) · [İl](Pages/Uyelik.cshtml#L17) · [İlçe](Pages/Uyelik.cshtml#L17) · [Açık adres](Pages/Uyelik.cshtml#L17) · [Kaydet](Pages/Uyelik.cshtml#L17) · [Şu anki şifre](Pages/Uyelik.cshtml#L18) · [Yeni şifre en az 10 karakter](Pages/Uyelik.cshtml#L18) · [Şifreyi değiştir](Pages/Uyelik.cshtml#L18) · [Şifreniz](Pages/Uyelik.cshtml#L19) · [Hesabımı sil](Pages/Uyelik.cshtml#L19) |
| `/rehber/{slug}` |  | [Yazi.cshtml](Pages/Yazi.cshtml#L1) · [kod](Pages/Yazi.cshtml.cs#L1) | [OnGet](Pages/Yazi.cshtml.cs#L11) | [Emin değil misiniz?](Pages/Yazi.cshtml#L10) |  |
| `/yonetim/ayarlar` |  | [Ayarlar.cshtml](Pages/Yonetim/Ayarlar.cshtml#L1) | [Modeller.cs:387](Pages/Yonetim/Modeller.cs#L387) |  | [ekle](Pages/Yonetim/Ayarlar.cshtml#L32) · [kaldırılsın](Pages/Yonetim/Ayarlar.cshtml#L56) · [Kaydet](Pages/Yonetim/Ayarlar.cshtml#L61) · [Bildirim adresine deneme e-postası gönder](Pages/Yonetim/Ayarlar.cshtml#L63) |
| `/yonetim/bankalar` | Banka hesapları | [Bankalar.cshtml](Pages/Yonetim/Bankalar.cshtml#L1) | [Modeller.cs:283](Pages/Yonetim/Modeller.cs#L283) |  | [Banka](Pages/Yonetim/Bankalar.cshtml#L9) · [Hesap sahibi](Pages/Yonetim/Bankalar.cshtml#L9) · [IBAN](Pages/Yonetim/Bankalar.cshtml#L9) · [Müşterilere gösterilsin](Pages/Yonetim/Bankalar.cshtml#L9) · [Yönetici şifreniz](Pages/Yonetim/Bankalar.cshtml#L9) · [Kaydet](Pages/Yonetim/Bankalar.cshtml#L10) · [Hesabı sil](Pages/Yonetim/Bankalar.cshtml#L10) |
| `/yonetim/ekip` | Ekip | [Ekip.cshtml](Pages/Yonetim/Ekip.cshtml#L1) | [Oturumlar.cs:150](Pages/Yonetim/Oturumlar.cs#L150) | [, iki aşamalı giriş](Pages/Yonetim/Ekip.cshtml#L7) · [Yeni kişi ekle](Pages/Yonetim/Ekip.cshtml#L16) · [Yetkisi](Pages/Yonetim/Ekip.cshtml#L17) | [Rol](Pages/Yonetim/Ekip.cshtml#L11) · [Yeni şifre yalnızca şifre yenilerken](Pages/Yonetim/Ekip.cshtml#L11) · [Kendi şifreniz](Pages/Yonetim/Ekip.cshtml#L11) · [Rolü kaydet](Pages/Yonetim/Ekip.cshtml#L12) · [Şifresini yenile](Pages/Yonetim/Ekip.cshtml#L12) · [Ekipten çıkar](Pages/Yonetim/Ekip.cshtml#L12) · [Ad soyad](Pages/Yonetim/Ekip.cshtml#L16) · [Kullanıcı adı](Pages/Yonetim/Ekip.cshtml#L16) · [İlk şifresi en az 10 karakter](Pages/Yonetim/Ekip.cshtml#L16) · [Ekle](Pages/Yonetim/Ekip.cshtml#L18) |
| `/yonetim/excel` | Excel ile ürün yükle | [Excel.cshtml](Pages/Yonetim/Excel.cshtml#L1) | [EkModeller.cs:74](Pages/Yonetim/EkModeller.cs#L74) | [1. Listeyi indirin](Pages/Yonetim/Excel.cshtml#L5) · [2. Düzenleyip yükleyin](Pages/Yonetim/Excel.cshtml#L6) · [Bilmeniz gerekenler](Pages/Yonetim/Excel.cshtml#L7) | [Excel dosyası (.xlsx)](Pages/Yonetim/Excel.cshtml#L6) · [Yükle](Pages/Yonetim/Excel.cshtml#L6) |
| `/yonetim/fiyatlar` | Toplu fiyat | [Fiyatlar.cshtml](Pages/Yonetim/Fiyatlar.cshtml#L1) | [Modeller.cs:46](Pages/Yonetim/Modeller.cs#L46) | [Ne yapılsın?](Pages/Yonetim/Fiyatlar.cshtml#L9) · [Son işlemler](Pages/Yonetim/Fiyatlar.cshtml#L27) | [İndirim](Pages/Yonetim/Fiyatlar.cshtml#L9) · [Zam](Pages/Yonetim/Fiyatlar.cshtml#L9) · [Yüzde (%)](Pages/Yonetim/Fiyatlar.cshtml#L10) · [Kategori](Pages/Yonetim/Fiyatlar.cshtml#L10) · [Marka](Pages/Yonetim/Fiyatlar.cshtml#L10) · [Yeni fiyatları göster](Pages/Yonetim/Fiyatlar.cshtml#L12) · [ürüne uygula](Pages/Yonetim/Fiyatlar.cshtml#L21) · [Geri al](Pages/Yonetim/Fiyatlar.cshtml#L28) |
| `/yonetim/giris` |  | [Giris.cshtml](Pages/Yonetim/Giris.cshtml#L1) | [Oturumlar.cs:23](Pages/Yonetim/Oturumlar.cs#L23) |  | [Kod](Pages/Yonetim/Giris.cshtml#L8) · [Devam et](Pages/Yonetim/Giris.cshtml#L8) · [Kullanıcı adı](Pages/Yonetim/Giris.cshtml#L12) · [Şifre](Pages/Yonetim/Giris.cshtml#L12) · [Giriş yap](Pages/Yonetim/Giris.cshtml#L12) |
| `/yonetim/hesap` | Hesabım | [Hesap.cshtml](Pages/Yonetim/Hesap.cshtml#L1) | [Oturumlar.cs:66](Pages/Yonetim/Oturumlar.cs#L66) | [aşamalı giriş](Pages/Yonetim/Hesap.cshtml#L7) · [değiştir](Pages/Yonetim/Hesap.cshtml#L27) · [Son işlemler](Pages/Yonetim/Hesap.cshtml#L30) | [Kodları kopyala](Pages/Yonetim/Hesap.cshtml#L11) · [Uygulamadaki kod](Pages/Yonetim/Hesap.cshtml#L17) · [Aç](Pages/Yonetim/Hesap.cshtml#L17) · [Kapatmak için şifreniz](Pages/Yonetim/Hesap.cshtml#L19) · [Kapat](Pages/Yonetim/Hesap.cshtml#L19) · [Şu anki şifreniz](Pages/Yonetim/Hesap.cshtml#L20) · [Kurulumu başlat](Pages/Yonetim/Hesap.cshtml#L20) · [Bu cihazda aç](Pages/Yonetim/Hesap.cshtml#L24) · [Deneme bildirimi gönder](Pages/Yonetim/Hesap.cshtml#L25) · [Şu anki şifre](Pages/Yonetim/Hesap.cshtml#L27) · [Yeni şifre en az 10 karakter](Pages/Yonetim/Hesap.cshtml#L27) · [Yeni şifre, tekrar](Pages/Yonetim/Hesap.cshtml#L27) · [Şifreyi değiştir](Pages/Yonetim/Hesap.cshtml#L27) · [yap](Pages/Yonetim/Hesap.cshtml#L29) |
| `/yonetim` | Özet | [Index.cshtml](Pages/Yonetim/Index.cshtml#L1) | [Modeller.cs:17](Pages/Yonetim/Modeller.cs#L17) | [Sonraki … adım](Pages/Yonetim/Index.cshtml#L59) · [Bekleyen işler](Pages/Yonetim/Index.cshtml#L62) · [Onaylanan satış, son 14 gün](Pages/Yonetim/Index.cshtml#L71) · [Tablo olarak gör](Pages/Yonetim/Index.cshtml#L88) · [Yaklaşan işler](Pages/Yonetim/Index.cshtml#L92) | [0 ? "sessiz" : ana ? "" : "cizgili")">](Pages/Yonetim/Index.cshtml#L50) · [Gün](Pages/Yonetim/Index.cshtml#L88) · [Satış](Pages/Yonetim/Index.cshtml#L88) · [Sipariş](Pages/Yonetim/Index.cshtml#L88) |
| `/yonetim/kampanyalar` | Kampanyalar | [Kampanyalar.cshtml](Pages/Yonetim/Kampanyalar.cshtml#L1) | [EkModeller.cs:27](Pages/Yonetim/EkModeller.cs#L27) |  | [Başlık](Pages/Yonetim/Kampanyalar.cshtml#L8) · [Metin](Pages/Yonetim/Kampanyalar.cshtml#L8) · [Düğme yazısı](Pages/Yonetim/Kampanyalar.cshtml#L8) · [Açılacak sayfa örnek: /kategori/ip-kamera](Pages/Yonetim/Kampanyalar.cshtml#L8) · [İlk gün yoksa boş](Pages/Yonetim/Kampanyalar.cshtml#L9) · [Son gün yoksa boş](Pages/Yonetim/Kampanyalar.cshtml#L9) · [Sıra](Pages/Yonetim/Kampanyalar.cshtml#L9) · [Görseli kaldır](Pages/Yonetim/Kampanyalar.cshtml#L10) · [Görsel yatay, en az 1200 piksel; yazı görselin üstüne gelir](Pages/Yonetim/Kampanyalar.cshtml#L10) · [Ana sayfada görünsün](Pages/Yonetim/Kampanyalar.cshtml#L10) · [Kaydet](Pages/Yonetim/Kampanyalar.cshtml#L11) · [Sil](Pages/Yonetim/Kampanyalar.cshtml#L11) |
| `/yonetim/kategoriler` | Kategoriler | [Kategoriler.cshtml](Pages/Yonetim/Kategoriler.cshtml#L1) | [Modeller.cs:261](Pages/Yonetim/Modeller.cs#L261) |  | [Ad](Pages/Yonetim/Kategoriler.cshtml#L7) · [Çizim](Pages/Yonetim/Kategoriler.cshtml#L7) · [Sıra](Pages/Yonetim/Kategoriler.cshtml#L7) · [Açıklama](Pages/Yonetim/Kategoriler.cshtml#L7) · [Google başlığı boşsa addan üretilir](Pages/Yonetim/Kategoriler.cshtml#L7) · [Alt yazı ürünlerin altında görünür. Başlık için ## madde…](Pages/Yonetim/Kategoriler.cshtml#L7) · [Sitede görünsün](Pages/Yonetim/Kategoriler.cshtml#L7) · [Kaydet](Pages/Yonetim/Kategoriler.cshtml#L8) · [Sil](Pages/Yonetim/Kategoriler.cshtml#L8) |
| `/yonetim/kuponlar` | Kuponlar | [Kuponlar.cshtml](Pages/Yonetim/Kuponlar.cshtml#L1) | [EkModeller.cs:8](Pages/Yonetim/EkModeller.cs#L8) |  | [Kod](Pages/Yonetim/Kuponlar.cshtml#L8) · [Tür](Pages/Yonetim/Kuponlar.cshtml#L8) · [İndirim](Pages/Yonetim/Kuponlar.cshtml#L8) · [En az ürün tutarı (TL) yoksa boş](Pages/Yonetim/Kuponlar.cshtml#L9) · [Son gün yoksa boş](Pages/Yonetim/Kuponlar.cshtml#L9) · [Kaç kez kullanılabilir 0 sınırsız](Pages/Yonetim/Kuponlar.cshtml#L9) · [Kullanıma açık](Pages/Yonetim/Kuponlar.cshtml#L9) · [Kaydet](Pages/Yonetim/Kuponlar.cshtml#L10) · [Sil](Pages/Yonetim/Kuponlar.cshtml#L10) |
| `/yonetim/kurulum` | Yönetici hesabını oluşturun | [Kurulum.cshtml](Pages/Yonetim/Kurulum.cshtml#L1) | [Oturumlar.cs:9](Pages/Yonetim/Oturumlar.cs#L9) |  | [Kurulum kodu](Pages/Yonetim/Kurulum.cshtml#L6) · [Kullanıcı adı](Pages/Yonetim/Kurulum.cshtml#L6) · [Şifre en az 10 karakter](Pages/Yonetim/Kurulum.cshtml#L6) · [Hesabı oluştur](Pages/Yonetim/Kurulum.cshtml#L6) |
| `/yonetim/sayfa/{slug?}` |  | [Sayfa.cshtml](Pages/Yonetim/Sayfa.cshtml#L1) | [Modeller.cs:364](Pages/Yonetim/Modeller.cs#L364) |  | [Başlık](Pages/Yonetim/Sayfa.cshtml#L5) · [Sıra](Pages/Yonetim/Sayfa.cshtml#L5) · [Metin “## ” başlık, “- ” madde yapar](Pages/Yonetim/Sayfa.cshtml#L6) · [&lt;input görünsün](Pages/Yonetim/Sayfa.cshtml#L8) · [Kaydet](Pages/Yonetim/Sayfa.cshtml#L9) · [Sayfayı sil](Pages/Yonetim/Sayfa.cshtml#L10) |
| `/yonetim/sayfalar` | Sayfalar | [Sayfalar.cshtml](Pages/Yonetim/Sayfalar.cshtml#L1) |  |  |  |
| `/yonetim/siparis/{id:long}` | Sipariş | [Siparis.cshtml](Pages/Yonetim/Siparis.cshtml#L1) | [Modeller.cs:307](Pages/Yonetim/Modeller.cs#L307) | [Dekont](Pages/Yonetim/Siparis.cshtml#L11) · [Ürünler](Pages/Yonetim/Siparis.cshtml#L13) · [Montaj randevusu](Pages/Yonetim/Siparis.cshtml#L14) · [Kargo ve not](Pages/Yonetim/Siparis.cshtml#L15) · [Müşteri](Pages/Yonetim/Siparis.cshtml#L18) · [Fatura](Pages/Yonetim/Siparis.cshtml#L19) · [Müşteri notu](Pages/Yonetim/Siparis.cshtml#L19) · [Geçmiş](Pages/Yonetim/Siparis.cshtml#L21) | [Gün ve saat](Pages/Yonetim/Siparis.cshtml#L14) · [Teknisyen](Pages/Yonetim/Siparis.cshtml#L14) · [Randevuyu kaydet](Pages/Yonetim/Siparis.cshtml#L14) · [Kargo firması](Pages/Yonetim/Siparis.cshtml#L15) · [Takip numarası](Pages/Yonetim/Siparis.cshtml#L15) · [İç not müşteri görmez](Pages/Yonetim/Siparis.cshtml#L15) · [Kaydet](Pages/Yonetim/Siparis.cshtml#L15) · [Yazdır](Pages/Yonetim/Siparis.cshtml#L20) |
| `/yonetim/siparisler` | Siparişler | [Siparisler.cshtml](Pages/Yonetim/Siparisler.cshtml#L1) |  |  |  |
| `/yonetim/takvim` |  | [Takvim.cshtml](Pages/Yonetim/Takvim.cshtml#L1) | [EkModeller.cs:94](Pages/Yonetim/EkModeller.cs#L94) |  | [Not](Pages/Yonetim/Takvim.cshtml#L17) · [İş bitti](Pages/Yonetim/Takvim.cshtml#L17) · [Yalnızca not ekle](Pages/Yonetim/Takvim.cshtml#L17) |
| `/yonetim/talepler` | Hizmet talepleri | [Talepler.cshtml](Pages/Yonetim/Talepler.cshtml#L1) | [Modeller.cs:342](Pages/Yonetim/Modeller.cs#L342) |  | [Durum](Pages/Yonetim/Talepler.cshtml#L14) · [Randevu](Pages/Yonetim/Talepler.cshtml#L14) · [Teknisyen](Pages/Yonetim/Talepler.cshtml#L14) · [İç not](Pages/Yonetim/Talepler.cshtml#L14) · [Kaydet](Pages/Yonetim/Talepler.cshtml#L14) |
| `/yonetim/teklif/{id:long?}` |  | [Teklif.cshtml](Pages/Yonetim/Teklif.cshtml#L1) | [EkModeller.cs:129](Pages/Yonetim/EkModeller.cs#L129) | [Müşteri](Pages/Yonetim/Teklif.cshtml#L10) · [Ürün ve hizmetler](Pages/Yonetim/Teklif.cshtml#L11) | [Bağlantıyı kopyala](Pages/Yonetim/Teklif.cshtml#L5) · [Ad soyad](Pages/Yonetim/Teklif.cshtml#L10) · [Şirket varsa](Pages/Yonetim/Teklif.cshtml#L10) · [Telefon](Pages/Yonetim/Teklif.cshtml#L10) · [E-posta yazarsanız teklif buraya gider](Pages/Yonetim/Teklif.cshtml#L10) · [Adres](Pages/Yonetim/Teklif.cshtml#L10) · [Teklif başlığı](Pages/Yonetim/Teklif.cshtml#L11) · [Ad](Pages/Yonetim/Teklif.cshtml#L13) · [Adet](Pages/Yonetim/Teklif.cshtml#L13) · [Birim fiyat (TL)](Pages/Yonetim/Teklif.cshtml#L13) · [ekle](Pages/Yonetim/Teklif.cshtml#L14) · [İskonto (TL) yoksa boş](Pages/Yonetim/Teklif.cshtml#L14) · [Son geçerlilik günü](Pages/Yonetim/Teklif.cshtml#L14) · [Notlar müşteri görür](Pages/Yonetim/Teklif.cshtml#L15) · [Kaydet ve gönder](Pages/Yonetim/Teklif.cshtml#L16) · [Yalnızca kaydet](Pages/Yonetim/Teklif.cshtml#L16) · [Teklifi sil](Pages/Yonetim/Teklif.cshtml#L18) |
| `/yonetim/teklifler` | Teklifler | [Teklifler.cshtml](Pages/Yonetim/Teklifler.cshtml#L1) |  |  |  |
| `/yonetim/urun/{id:long?}` |  | [Urun.cshtml](Pages/Yonetim/Urun.cshtml#L1) | [Modeller.cs:162](Pages/Yonetim/Modeller.cs#L162) | [Ürün](Pages/Yonetim/Urun.cshtml#L7) · [Fiyat ve stok](Pages/Yonetim/Urun.cshtml#L9) · [Fotoğraflar](Pages/Yonetim/Urun.cshtml#L14) · [Görünürlük](Pages/Yonetim/Urun.cshtml#L17) · [Açıklama ve teknik özellikler](Pages/Yonetim/Urun.cshtml#L18) · [İndirim, montaj ve KDV](Pages/Yonetim/Urun.cshtml#L21) · [Seçenekler 2 MP, 4 MP gibi çeşitleri olan ürünler için](Pages/Yonetim/Urun.cshtml#L23) | [Ürün adı](Pages/Yonetim/Urun.cshtml#L7) · [Kategori](Pages/Yonetim/Urun.cshtml#L8) · [Marka](Pages/Yonetim/Urun.cshtml#L8) · [Ürün kodu&lt;input](Pages/Yonetim/Urun.cshtml#L8) · [Fiyat türü](Pages/Yonetim/Urun.cshtml#L9) · [Fiyat, KDV dahil (TL)](Pages/Yonetim/Urun.cshtml#L10) · [Liste fiyatı, KDV hariç ($)](Pages/Yonetim/Urun.cshtml#L10) · [Stok](Pages/Yonetim/Urun.cshtml#L13) · [Sıra](Pages/Yonetim/Urun.cshtml#L15) · [Sil](Pages/Yonetim/Urun.cshtml#L15) · [Fotoğraf ekleyin birden fazla seçebilirsiniz; ilk…](Pages/Yonetim/Urun.cshtml#L16) · [Sitede görünsün](Pages/Yonetim/Urun.cshtml#L17) · [Ana sayfada öne çıkar](Pages/Yonetim/Urun.cshtml#L17) · [Kısa açıklama&lt;input](Pages/Yonetim/Urun.cshtml#L18) · [Teknik özellikler her satır “Özellik: Değer”](Pages/Yonetim/Urun.cshtml#L19) · [Açıklama “## ” başlık, “- ” madde yapar](Pages/Yonetim/Urun.cshtml#L20) · [İndirim öncesi fiyat (TL) isteğe bağlı](Pages/Yonetim/Urun.cshtml#L21) · [Montaj bedeli, adet başına (TL) montaj yoksa boş](Pages/Yonetim/Urun.cshtml#L21) · [KDV oranı (%)](Pages/Yonetim/Urun.cshtml#L21) · [Ad](Pages/Yonetim/Urun.cshtml#L24) · [Fiyat (TL)](Pages/Yonetim/Urun.cshtml#L24) · [ekle](Pages/Yonetim/Urun.cshtml#L25) · [Kaydet](Pages/Yonetim/Urun.cshtml#L26) · [Ürünü sil](Pages/Yonetim/Urun.cshtml#L28) |
| `/yonetim/urunler` | Ürünler | [Urunler.cshtml](Pages/Yonetim/Urunler.cshtml#L1) | [Modeller.cs:94](Pages/Yonetim/Modeller.cs#L94) | [Toplu işlemler](Pages/Yonetim/Urunler.cshtml#L24) · [Toplu stok gir](Pages/Yonetim/Urunler.cshtml#L25) | [Örnekleri sil](Pages/Yonetim/Urunler.cshtml#L8) · [Stok](Pages/Yonetim/Urunler.cshtml#L16) · [Kaydet](Pages/Yonetim/Urunler.cshtml#L17) · [Kaydet, sonraki](Pages/Yonetim/Urunler.cshtml#L17) · [Kategori](Pages/Yonetim/Urunler.cshtml#L25) · [Marka](Pages/Yonetim/Urunler.cshtml#L25) · [Uygula](Pages/Yonetim/Urunler.cshtml#L25) |
| `/yonetim/yazi/{id:long?}` |  | [Yazi.cshtml](Pages/Yonetim/Yazi.cshtml#L1) | [EkModeller.cs:50](Pages/Yonetim/EkModeller.cs#L50) |  | [Başlık](Pages/Yonetim/Yazi.cshtml#L5) · [Özet listede ve Google’da görünür](Pages/Yonetim/Yazi.cshtml#L5) · [Yazı “## ” başlık, “- ” madde yapar](Pages/Yonetim/Yazi.cshtml#L6) · [Kapak fotoğrafı yoksa seçtiğiniz çizim görünür](Pages/Yonetim/Yazi.cshtml#L7) · [Çizim](Pages/Yonetim/Yazi.cshtml#L7) · [Fotoğrafı kaldır](Pages/Yonetim/Yazi.cshtml#L8) · [&lt;input](Pages/Yonetim/Yazi.cshtml#L9) · [Kaydet](Pages/Yonetim/Yazi.cshtml#L10) · [Yazıyı sil](Pages/Yonetim/Yazi.cshtml#L11) |
| `/yonetim/yazilar` | Yazılar | [Yazilar.cshtml](Pages/Yonetim/Yazilar.cshtml#L1) |  |  |  |

<!-- /otomatik -->

</details>

<details>
<summary><b>Panel ekranlarının kodu</b></summary>

<!-- otomatik:siniflar Pages/Yonetim -->

| Sınıf | Ne yapar | Yeri | İşlemleri |
|---|---|---|---|
| **KuponlarModel** |  | [EkModeller.cs:8](Pages/Yonetim/EkModeller.cs#L8) | [OnGet](Pages/Yonetim/EkModeller.cs#L11), [OnPost](Pages/Yonetim/EkModeller.cs#L13), [OnPostSil](Pages/Yonetim/EkModeller.cs#L24) |
| **KampanyalarModel** |  | [EkModeller.cs:27](Pages/Yonetim/EkModeller.cs#L27) | [OnGet](Pages/Yonetim/EkModeller.cs#L30), [OnPostAsync](Pages/Yonetim/EkModeller.cs#L32), [OnPostSil](Pages/Yonetim/EkModeller.cs#L47) |
| **PanelYaziModel** |  | [EkModeller.cs:50](Pages/Yonetim/EkModeller.cs#L50) | [OnGet](Pages/Yonetim/EkModeller.cs#L53), [OnPostAsync](Pages/Yonetim/EkModeller.cs#L55), [OnPostSil](Pages/Yonetim/EkModeller.cs#L71) |
| **ExcelModel** |  | [EkModeller.cs:74](Pages/Yonetim/EkModeller.cs#L74) | [OnGet](Pages/Yonetim/EkModeller.cs#L77), [OnPost](Pages/Yonetim/EkModeller.cs#L82) |
| **TakvimModel** |  | [EkModeller.cs:94](Pages/Yonetim/EkModeller.cs#L94) | [OnGet](Pages/Yonetim/EkModeller.cs#L104), [OnPost](Pages/Yonetim/EkModeller.cs#L113) |
| **PanelTeklifModel** |  | [EkModeller.cs:129](Pages/Yonetim/EkModeller.cs#L129) | [OnGet](Pages/Yonetim/EkModeller.cs#L137), [OnPost](Pages/Yonetim/EkModeller.cs#L152), [OnPostSil](Pages/Yonetim/EkModeller.cs#L190) |
| **PanelOzetModel** |  | [Modeller.cs:17](Pages/Yonetim/Modeller.cs#L17) | [OnGet](Pages/Yonetim/Modeller.cs#L19), [OnPostAdim](Pages/Yonetim/Modeller.cs#L22) |
| **FiyatlarModel** | Bütün ürünlere ya da bir kategoriye/markaya yüzdeyle indirim ve zam: önce önizleme, sonra uygulama; son işlem geri alınabilir. | [Modeller.cs:46](Pages/Yonetim/Modeller.cs#L46) | [OnGet](Pages/Yonetim/Modeller.cs#L66), [OnPost](Pages/Yonetim/Modeller.cs#L74), [OnPostGeri](Pages/Yonetim/Modeller.cs#L86) |
| **PanelUrunlerModel** |  | [Modeller.cs:94](Pages/Yonetim/Modeller.cs#L94) | [OnGet](Pages/Yonetim/Modeller.cs#L106), [Adres](Pages/Yonetim/Modeller.cs#L115), [OnPostHizli](Pages/Yonetim/Modeller.cs#L127), [OnPostOrnekler](Pages/Yonetim/Modeller.cs#L152), [OnPostStok](Pages/Yonetim/Modeller.cs#L154) |
| **PanelUrunModel** |  | [Modeller.cs:162](Pages/Yonetim/Modeller.cs#L162) | [OnGet](Pages/Yonetim/Modeller.cs#L173), [OnPostAsync](Pages/Yonetim/Modeller.cs#L199), [OnPostSil](Pages/Yonetim/Modeller.cs#L251) |
| **KategorilerModel** |  | [Modeller.cs:261](Pages/Yonetim/Modeller.cs#L261) | [OnGet](Pages/Yonetim/Modeller.cs#L264), [OnPost](Pages/Yonetim/Modeller.cs#L266), [OnPostSil](Pages/Yonetim/Modeller.cs#L276) |
| **BankalarModel** |  | [Modeller.cs:283](Pages/Yonetim/Modeller.cs#L283) | [OnGet](Pages/Yonetim/Modeller.cs#L285), [OnPost](Pages/Yonetim/Modeller.cs#L295), [OnPostSil](Pages/Yonetim/Modeller.cs#L304) |
| **PanelSiparisModel** |  | [Modeller.cs:307](Pages/Yonetim/Modeller.cs#L307) | [OnGet](Pages/Yonetim/Modeller.cs#L310), [OnPostDurum](Pages/Yonetim/Modeller.cs#L312), [OnPostRandevu](Pages/Yonetim/Modeller.cs#L328), [OnPostNot](Pages/Yonetim/Modeller.cs#L338) |
| **TaleplerModel** |  | [Modeller.cs:342](Pages/Yonetim/Modeller.cs#L342) | [OnGet](Pages/Yonetim/Modeller.cs#L344), [Randevu](Pages/Yonetim/Modeller.cs#L347), [Oku](Pages/Yonetim/Modeller.cs#L349), [OnPost](Pages/Yonetim/Modeller.cs#L351) |
| **PanelSayfaModel** |  | [Modeller.cs:364](Pages/Yonetim/Modeller.cs#L364) | [OnGet](Pages/Yonetim/Modeller.cs#L367), [OnPost](Pages/Yonetim/Modeller.cs#L369), [OnPostSil](Pages/Yonetim/Modeller.cs#L384) |
| **AyarlarModel** |  | [Modeller.cs:387](Pages/Yonetim/Modeller.cs#L387) | [Alanlar](Pages/Yonetim/Modeller.cs#L392), [OnGet](Pages/Yonetim/Modeller.cs#L398), [OnPostAsync](Pages/Yonetim/Modeller.cs#L400), [OnPostDenemeAsync](Pages/Yonetim/Modeller.cs#L447) |
| **KurulumModel** |  | [Oturumlar.cs:9](Pages/Yonetim/Oturumlar.cs#L9) | [OnGet](Pages/Yonetim/Oturumlar.cs#L11), [OnPostAsync](Pages/Yonetim/Oturumlar.cs#L13) |
| **GirisModel** |  | [Oturumlar.cs:23](Pages/Yonetim/Oturumlar.cs#L23) | [OnGet](Pages/Yonetim/Oturumlar.cs#L29), [OnPostAsync](Pages/Yonetim/Oturumlar.cs#L37), [OnPostKodAsync](Pages/Yonetim/Oturumlar.cs#L46) |
| **HesapModel** |  | [Oturumlar.cs:66](Pages/Yonetim/Oturumlar.cs#L66) | [OnGet](Pages/Yonetim/Oturumlar.cs#L83), [OnPostAsync](Pages/Yonetim/Oturumlar.cs#L94), [OnPostTotpBasla](Pages/Yonetim/Oturumlar.cs#L108), [OnPostTotpAc](Pages/Yonetim/Oturumlar.cs#L126), [OnPostTotpKapat](Pages/Yonetim/Oturumlar.cs#L136), [OnPostAbone](Pages/Yonetim/Oturumlar.cs#L142), [OnPostAboneSil](Pages/Yonetim/Oturumlar.cs#L144), [OnPostDene](Pages/Yonetim/Oturumlar.cs#L145), [OnPostCikisAsync](Pages/Yonetim/Oturumlar.cs#L147) |
| **EkipModel** |  | [Oturumlar.cs:150](Pages/Yonetim/Oturumlar.cs#L150) | [OnGet](Pages/Yonetim/Oturumlar.cs#L154), [OnPostEkle](Pages/Yonetim/Oturumlar.cs#L167), [OnPostRol](Pages/Yonetim/Oturumlar.cs#L170), [OnPostSifre](Pages/Yonetim/Oturumlar.cs#L173), [OnPostSil](Pages/Yonetim/Oturumlar.cs#L182) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Özel adresler</b></summary>

<!-- otomatik:adresler -->

| Adres | Yeri |
|---|---|
| `GET /favicon.ico` | [Program.cs:195](Program.cs#L195) |
| `GET /g/{ad}` | [Program.cs:151](Program.cs#L151) |
| `GET /robots.txt` | [Program.cs:197](Program.cs#L197) |
| `GET /saglik` | [Program.cs:149](Program.cs#L149) |
| `GET /simge.png` | [Program.cs:194](Program.cs#L194) |
| `GET /sitemap.xml` | [Program.cs:198](Program.cs#L198) |
| `GET /teklif/{no}/pdf` | [Program.cs:163](Program.cs#L163) |
| `GET /tema.css` | [Program.cs:173](Program.cs#L173) |
| `GET /uygulama.webmanifest` | [Program.cs:180](Program.cs#L180) |
| `GET /yonetim/dosya/{ad}` | [Program.cs:159](Program.cs#L159) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Veritabanı tabloları</b></summary>

<!-- otomatik:sema -->

| Tablo | Kurulduğu yer | Sonradan eklenen |
|---|---|---|
| `Abonelik` | [Veritabani.cs:114](Services/Veritabani.cs#L114) |  |
| `Ayar` | [Veritabani.cs:61](Services/Veritabani.cs#L61) |  |
| `Banka` | [Veritabani.cs:69](Services/Veritabani.cs#L69) |  |
| `Kampanya` | [Veritabani.cs:111](Services/Veritabani.cs#L111) |  |
| `Kategori` | [Veritabani.cs:63](Services/Veritabani.cs#L63) | [SeoBaslik](Services/Veritabani.cs#L120), [Metin](Services/Veritabani.cs#L121) |
| `Kayit` | [Veritabani.cs:84](Services/Veritabani.cs#L84) |  |
| `Kupon` | [Veritabani.cs:97](Services/Veritabani.cs#L97) |  |
| `Musteri` | [Veritabani.cs:92](Services/Veritabani.cs#L92) |  |
| `Sayfa` | [Veritabani.cs:83](Services/Veritabani.cs#L83) |  |
| `Secenek` | [Veritabani.cs:95](Services/Veritabani.cs#L95) |  |
| `SifreIstegi` | [Veritabani.cs:94](Services/Veritabani.cs#L94) |  |
| `Siparis` | [Veritabani.cs:70](Services/Veritabani.cs#L70) | [MusteriId](Services/Veritabani.cs#L99), [Indirim](Services/Veritabani.cs#L100), [KuponKod](Services/Veritabani.cs#L101), [Randevu](Services/Veritabani.cs#L102), [TeknisyenId](Services/Veritabani.cs#L103) |
| `SiparisOlayi` | [Veritabani.cs:79](Services/Veritabani.cs#L79) |  |
| `SiparisSatiri` | [Veritabani.cs:76](Services/Veritabani.cs#L76) | [SecenekId](Services/Veritabani.cs#L105), [SecenekAd](Services/Veritabani.cs#L106) |
| `Talep` | [Veritabani.cs:81](Services/Veritabani.cs#L81) | [TeknisyenId](Services/Veritabani.cs#L107) |
| `Teklif` | [Veritabani.cs:112](Services/Veritabani.cs#L112) |  |
| `TopluFiyat` | [Veritabani.cs:117](Services/Veritabani.cs#L117) |  |
| `Urun` | [Veritabani.cs:64](Services/Veritabani.cs#L64) | [DolarFiyat](Services/Veritabani.cs#L108), [FiyatSor](Services/Veritabani.cs#L109) |
| `Yazi` | [Veritabani.cs:110](Services/Veritabani.cs#L110) |  |
| `Yonetici` | [Veritabani.cs:62](Services/Veritabani.cs#L62) | [Rol](Services/Veritabani.cs#L87), [AdSoyad](Services/Veritabani.cs#L88), [Totp](Services/Veritabani.cs#L89), [TotpAdim](Services/Veritabani.cs#L90), [KurtarmaKodlari](Services/Veritabani.cs#L91) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Kayıtların alanları ve ayarlar</b></summary>

<!-- otomatik:veri Models -->

| Kayıt | Ne tutar | Yeri | Alanlar |
|---|---|---|---|
| **Kategori** |  | [Modeller.cs:5](Models/Modeller.cs#L5) | [Id](Models/Modeller.cs#L7), [Ad](Models/Modeller.cs#L8), [Slug](Models/Modeller.cs#L9), [Aciklama](Models/Modeller.cs#L10), [SeoBaslik](Models/Modeller.cs#L12), [Metin](Models/Modeller.cs#L14), [Ikon](Models/Modeller.cs#L15), [Sira](Models/Modeller.cs#L16), [Aktif](Models/Modeller.cs#L17), [UrunSayisi](Models/Modeller.cs#L18) |
| **Urun** |  | [Modeller.cs:21](Models/Modeller.cs#L21) | [Id](Models/Modeller.cs#L23), [KategoriId](Models/Modeller.cs#L24), [KategoriAd](Models/Modeller.cs#L25), [KategoriSlug](Models/Modeller.cs#L26), [Ikon](Models/Modeller.cs#L27), [Ad](Models/Modeller.cs#L28), [Slug](Models/Modeller.cs#L29), [Marka](Models/Modeller.cs#L30), [StokKodu](Models/Modeller.cs#L31), [KisaAciklama](Models/Modeller.cs#L32), [Aciklama](Models/Modeller.cs#L33), [Ozellikler](Models/Modeller.cs#L35), [Fiyat](Models/Modeller.cs#L36), [EskiFiyat](Models/Modeller.cs#L37), [DolarFiyat](Models/Modeller.cs#L39), [FiyatSor](Models/Modeller.cs#L41), [KdvOrani](Models/Modeller.cs#L42), [MontajFiyat](Models/Modeller.cs#L44), [Stok](Models/Modeller.cs#L45), [Gorseller](Models/Modeller.cs#L47), [OneCikan](Models/Modeller.cs#L48), [Aktif](Models/Modeller.cs#L49), [Ornek](Models/Modeller.cs#L51), [Secenekler](Models/Modeller.cs#L53), [GorselListesi](Models/Modeller.cs#L55), [Kapak](Models/Modeller.cs#L56), [Indirimli](Models/Modeller.cs#L57), [Alinabilir](Models/Modeller.cs#L58) |
| **Secenek** | Ürünün satın alınabilen çeşidi (2 MP, 4 MP gibi). Seçenekli üründe ürünün fiyatı en ucuz seçeneğin fiyatı, stoğu seçeneklerin toplamıdır. | [Modeller.cs:65](Models/Modeller.cs#L65) | [Id](Models/Modeller.cs#L67), [UrunId](Models/Modeller.cs#L68), [Ad](Models/Modeller.cs#L69), [Fiyat](Models/Modeller.cs#L70), [Stok](Models/Modeller.cs#L71), [Sira](Models/Modeller.cs#L72) |
| **Kupon** |  | [Modeller.cs:75](Models/Modeller.cs#L75) | [Id](Models/Modeller.cs#L77), [Kod](Models/Modeller.cs#L78), [Yuzde](Models/Modeller.cs#L80), [Tutar](Models/Modeller.cs#L81), [EnAz](Models/Modeller.cs#L82), [SonGun](Models/Modeller.cs#L84), [Azami](Models/Modeller.cs#L86), [Kullanilan](Models/Modeller.cs#L87), [Aktif](Models/Modeller.cs#L88) |
| **Musteri** |  | [Modeller.cs:99](Models/Modeller.cs#L99) | [Id](Models/Modeller.cs#L101), [Eposta](Models/Modeller.cs#L102), [SifreOzeti](Models/Modeller.cs#L103), [Damga](Models/Modeller.cs#L104), [AdSoyad](Models/Modeller.cs#L105), [Telefon](Models/Modeller.cs#L106), [Il](Models/Modeller.cs#L107), [Ilce](Models/Modeller.cs#L108), [Adres](Models/Modeller.cs#L109), [Olusturma](Models/Modeller.cs#L110) |
| **Yazi** |  | [Modeller.cs:113](Models/Modeller.cs#L113) | [Id](Models/Modeller.cs#L115), [Slug](Models/Modeller.cs#L116), [Baslik](Models/Modeller.cs#L117), [Ozet](Models/Modeller.cs#L118), [Icerik](Models/Modeller.cs#L119), [Kapak](Models/Modeller.cs#L120), [Cizim](Models/Modeller.cs#L121), [Yayinda](Models/Modeller.cs#L122), [Tarih](Models/Modeller.cs#L123) |
| **Kampanya** |  | [Modeller.cs:126](Models/Modeller.cs#L126) | [Id](Models/Modeller.cs#L128), [Baslik](Models/Modeller.cs#L129), [Metin](Models/Modeller.cs#L130), [Dugme](Models/Modeller.cs#L131), [Baglanti](Models/Modeller.cs#L132), [Gorsel](Models/Modeller.cs#L133), [IlkGun](Models/Modeller.cs#L134), [SonGun](Models/Modeller.cs#L135), [Sira](Models/Modeller.cs#L136), [Aktif](Models/Modeller.cs#L137) |
| **TeklifKalemi** |  | [Modeller.cs:140](Models/Modeller.cs#L140) | Ad, Adet, Fiyat |
| **Teklif** |  | [Modeller.cs:142](Models/Modeller.cs#L142) | [Id](Models/Modeller.cs#L144), [No](Models/Modeller.cs#L145), [Anahtar](Models/Modeller.cs#L146), [Durum](Models/Modeller.cs#L147), [AdSoyad](Models/Modeller.cs#L148), [Unvan](Models/Modeller.cs#L149), [Telefon](Models/Modeller.cs#L150), [Eposta](Models/Modeller.cs#L151), [Adres](Models/Modeller.cs#L152), [Baslik](Models/Modeller.cs#L153), [Kalemler](Models/Modeller.cs#L154), [Iskonto](Models/Modeller.cs#L155), [Toplam](Models/Modeller.cs#L156), [Notlar](Models/Modeller.cs#L157), [SonGun](Models/Modeller.cs#L158), [TalepId](Models/Modeller.cs#L159), [Olusturma](Models/Modeller.cs#L160), [Yanit](Models/Modeller.cs#L161), [KalemListesi](Models/Modeller.cs#L163) |
| **Banka** |  | [Modeller.cs:169](Models/Modeller.cs#L169) | [Id](Models/Modeller.cs#L171), [BankaAdi](Models/Modeller.cs#L172), [Sahip](Models/Modeller.cs#L173), [Iban](Models/Modeller.cs#L174), [Aktif](Models/Modeller.cs#L175) |
| **Siparis** |  | [Modeller.cs:178](Models/Modeller.cs#L178) | [Id](Models/Modeller.cs#L180), [No](Models/Modeller.cs#L181), [Anahtar](Models/Modeller.cs#L182), [Durum](Models/Modeller.cs#L183), [AdSoyad](Models/Modeller.cs#L184), [Telefon](Models/Modeller.cs#L185), [Eposta](Models/Modeller.cs#L186), [Il](Models/Modeller.cs#L187), [Ilce](Models/Modeller.cs#L188), [Adres](Models/Modeller.cs#L189), [Kurumsal](Models/Modeller.cs#L190), [Unvan](Models/Modeller.cs#L191), [VergiDairesi](Models/Modeller.cs#L192), [VergiNo](Models/Modeller.cs#L193), [MusteriNotu](Models/Modeller.cs#L194), [IcNot](Models/Modeller.cs#L195), [AraToplam](Models/Modeller.cs#L196), [Indirim](Models/Modeller.cs#L197), [KuponKod](Models/Modeller.cs#L198), [MusteriId](Models/Modeller.cs#L199), [Randevu](Models/Modeller.cs#L201), [TeknisyenId](Models/Modeller.cs#L202), [MontajToplam](Models/Modeller.cs#L203), [Kargo](Models/Modeller.cs#L204), [Toplam](Models/Modeller.cs#L205), [KargoFirma](Models/Modeller.cs#L206), [TakipNo](Models/Modeller.cs#L207), [Dekont](Models/Modeller.cs#L208), [Sozlesme](Models/Modeller.cs#L210), [Olusturma](Models/Modeller.cs#L211), [SonOdeme](Models/Modeller.cs#L212), [Satirlar](Models/Modeller.cs#L213), [Olaylar](Models/Modeller.cs#L214) |
| **SiparisSatiri** |  | [Modeller.cs:217](Models/Modeller.cs#L217) | [UrunId](Models/Modeller.cs#L219), [Ad](Models/Modeller.cs#L220), [StokKodu](Models/Modeller.cs#L221), [SecenekId](Models/Modeller.cs#L222), [SecenekAd](Models/Modeller.cs#L223), [TamAd](Models/Modeller.cs#L224), [Fiyat](Models/Modeller.cs#L225), [KdvOrani](Models/Modeller.cs#L226), [Adet](Models/Modeller.cs#L227), [MontajFiyat](Models/Modeller.cs#L228) |
| **SiparisOlayi** |  | [Modeller.cs:231](Models/Modeller.cs#L231) | [Durum](Models/Modeller.cs#L233), [Kim](Models/Modeller.cs#L234), [Zaman](Models/Modeller.cs#L235) |
| **Talep** |  | [Modeller.cs:271](Models/Modeller.cs#L271) | [Id](Models/Modeller.cs#L273), [No](Models/Modeller.cs#L274), [Tur](Models/Modeller.cs#L275), [AdSoyad](Models/Modeller.cs#L276), [Telefon](Models/Modeller.cs#L277), [Il](Models/Modeller.cs#L278), [Ilce](Models/Modeller.cs#L279), [Adres](Models/Modeller.cs#L280), [TercihTarihi](Models/Modeller.cs#L281), [Mesaj](Models/Modeller.cs#L282), [Foto](Models/Modeller.cs#L283), [Durum](Models/Modeller.cs#L284), [Randevu](Models/Modeller.cs#L285), [IcNot](Models/Modeller.cs#L286), [TeknisyenId](Models/Modeller.cs#L287), [Olusturma](Models/Modeller.cs#L288) |
| **Sayfa** |  | [Modeller.cs:296](Models/Modeller.cs#L296) | [Slug](Models/Modeller.cs#L298), [Baslik](Models/Modeller.cs#L299), [Icerik](Models/Modeller.cs#L300), [Gorunur](Models/Modeller.cs#L301), [Sira](Models/Modeller.cs#L302), [Zorunlu](Models/Modeller.cs#L303), [Guncelleme](Models/Modeller.cs#L304) |
| **SiteAyari** | Panelden değişen bütün site ayarları. Ayarlar sayfası bu sınıftan kendiliğinden üretilir: yeni ayar için buraya (Display) ile bir özellik eklemek yeterlidir (GroupName = sekme). | [SiteAyari.cs:9](Models/SiteAyari.cs#L9) | [GecilenAdimlar](Models/SiteAyari.cs#L44), [SiteAdi](Models/SiteAyari.cs#L48) (Site adı), [Unvan](Models/SiteAyari.cs#L49) (Ticari unvan), [Vergi](Models/SiteAyari.cs#L50) (Vergi dairesi ve numarası), [Mersis](Models/SiteAyari.cs#L51) (MERSİS numarası), [Telefon](Models/SiteAyari.cs#L52) (Telefon), [WhatsApp](Models/SiteAyari.cs#L53) (WhatsApp numarası), [Eposta](Models/SiteAyari.cs#L54) (E-posta), [Adres](Models/SiteAyari.cs#L55) (Adres), [CalismaSaatleri](Models/SiteAyari.cs#L56) (Çalışma saatleri), [HizmetBolgesi](Models/SiteAyari.cs#L57) (Hizmet bölgesi), [Instagram](Models/SiteAyari.cs#L58) (Instagram adresi), [Facebook](Models/SiteAyari.cs#L59) (Facebook adresi), [Logo](Models/SiteAyari.cs#L62) (Logo), [Simge](Models/SiteAyari.cs#L63) (Uygulama simgesi), [Duyuru](Models/SiteAyari.cs#L68) (Duyuru çubuğu), [Baslik](Models/SiteAyari.cs#L69) (Büyük başlık), [AltBaslik](Models/SiteAyari.cs#L70) (Başlık altı yazı), [KapakGorsel](Models/SiteAyari.cs#L71) (Kapak fotoğrafı), [BolumSirasi](Models/SiteAyari.cs#L73) (Bölüm sırası), [Hizmetler](Models/SiteAyari.cs#L75) (Hizmetler), [Referanslar](Models/SiteAyari.cs#L76) (Referanslar), [Sorular](Models/SiteAyari.cs#L78) (Sık sorulan sorular), [SiparisAcik](Models/SiteAyari.cs#L81) (Sipariş alımı açık), [DolarKuru](Models/SiteAyari.cs#L82) (Dolar kuru (TL)), [KarOrani](Models/SiteAyari.cs#L83) (Kâr oranı (%)), [KargoUcreti](Models/SiteAyari.cs#L84) (Kargo ücreti (TL)), [UcretsizKargo](Models/SiteAyari.cs#L85) (Ücretsiz kargo alt sınırı (TL)), [TeslimSuresi](Models/SiteAyari.cs#L86) (Kargoya teslim süresi), [OdemeSaati](Models/SiteAyari.cs#L87) (Ödeme süresi (saat)), [AzStok](Models/SiteAyari.cs#L88) (Azalan stok uyarısı (adet)), [BildirimEposta](Models/SiteAyari.cs#L91) (Bildirim adresi), [SmtpSunucu](Models/SiteAyari.cs#L92) (SMTP sunucusu), [SmtpPort](Models/SiteAyari.cs#L93) (SMTP portu), [SmtpKullanici](Models/SiteAyari.cs#L94) (Gönderen e-posta hesabı), [SmtpSifre](Models/SiteAyari.cs#L96) (E-posta şifresi), [BakimModu](Models/SiteAyari.cs#L99) (Site ziyaretçilere kapalı), [SeoBaslik](Models/SiteAyari.cs#L101) (Google başlığı), [SeoAciklama](Models/SiteAyari.cs#L102) (Google açıklaması), [GoogleKodu](Models/SiteAyari.cs#L103) (Google doğrulama kodu) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Servisler (iş kuralları)</b></summary>

<!-- otomatik:siniflar Services Models -->

| Sınıf | Ne yapar | Yeri | İşlemleri |
|---|---|---|---|
| **Secenek** | Ürünün satın alınabilen çeşidi (2 MP, 4 MP gibi). Seçenekli üründe ürünün fiyatı en ucuz seçeneğin fiyatı, stoğu seçeneklerin toplamıdır. | [Modeller.cs:65](Models/Modeller.cs#L65) |  |
| **Kupon** |  | [Modeller.cs:75](Models/Modeller.cs#L75) | [Engel](Models/Modeller.cs#L90), [Indirim](Models/Modeller.cs#L96) |
| **Teklif** |  | [Modeller.cs:142](Models/Modeller.cs#L142) | [Renk](Models/Modeller.cs#L166) |
| **Durumlar** |  | [Modeller.cs:238](Models/Modeller.cs#L238) | [Sonrakiler](Models/Modeller.cs#L263), [Odendi](Models/Modeller.cs#L264), [Renk](Models/Modeller.cs#L265) |
| **SiteAyari** | Panelden değişen bütün site ayarları. Ayarlar sayfası bu sınıftan kendiliğinden üretilir: yeni ayar için buraya (Display) ile bir özellik eklemek yeterlidir (GroupName = sekme). | [SiteAyari.cs:9](Models/SiteAyari.cs#L9) | [Gecildi](Models/SiteAyari.cs#L45), [Satirlar](Models/SiteAyari.cs#L105), [WhatsAppBaglantisi](Models/SiteAyari.cs#L109) |
| **AyarDeposu** |  | [AyarDeposu.cs:8](Services/AyarDeposu.cs#L8) | [Oku](Services/AyarDeposu.cs#L14), [Yaz](Services/AyarDeposu.cs#L20), [Sifrele](Services/AyarDeposu.cs#L28), [SmtpSifresi](Services/AyarDeposu.cs#L29) |
| **Baslangic** | İlk açılışta kategoriler, rehber yazıları ve yasal metin taslakları. Bir kez çalışır. | [Baslangic.cs:7](Services/Baslangic.cs#L7) | [Ekle](Services/Baslangic.cs#L30), [Doldur](Services/Baslangic.cs#L48) |
| **Bekci** | Dakikada bir süresi dolan siparişleri iptal eder; dört dakikada bir siteye istek atıp IIS'in uygulamayı uyutmasını önler. | [Bekci.cs:6](Services/Bekci.cs#L6) | [ExecuteAsync](Services/Bekci.cs#L8) |
| **UrunExcel** | Ürün listesini Excel'e yazar ve Excel'den alır. | [Belgeler.cs:11](Services/Belgeler.cs#L11) | [Yaz](Services/Belgeler.cs#L16), [Al](Services/Belgeler.cs#L44) |
| **TeklifPdf** | PDF fiyat teklifi. Yazı tipi uygulamanın içindedir; sunucuda kurulu olması gerekmez. | [Belgeler.cs:103](Services/Belgeler.cs#L103) | [GetFont](Services/Belgeler.cs#L107), [ResolveTypeface](Services/Belgeler.cs#L111), [Olustur](Services/Belgeler.cs#L116) |
| **Bildirici** | Telefona ve bilgisayara anlık bildirim (Web Push). Yöneticiler rolüne göre, müşteri yalnızca kendi siparişi için abone olur. Gönderim arka plandadır; bildirim gitmezse sipariş etkilenmez. | [Bildirim.cs:13](Services/Bildirim.cs#L13) | [Gecerli](Services/Bildirim.cs#L41), [Ekle](Services/Bildirim.cs#L45), [Cikar](Services/Bildirim.cs#L57), [Sayi](Services/Bildirim.cs#L58), [Panele](Services/Bildirim.cs#L67), [Kisiye](Services/Bildirim.cs#L74), [Siparise](Services/Bildirim.cs#L77), [ExecuteAsync](Services/Bildirim.cs#L80) |
| **DosyaDeposu** | Açık görseller (ürün, logo) App_Data/gorseller'de ve /g/… ile herkese; dekont ve talep fotoğrafları App_Data/ozel'de ve yalnızca girişli yöneticiye açıktır. Tür, dosyanın ilk baytlarından anlaşılır. | [DosyaDeposu.cs:9](Services/DosyaDeposu.cs#L9) | [Kaydet](Services/DosyaDeposu.cs#L13), [Bul](Services/DosyaDeposu.cs#L29), [Sil](Services/DosyaDeposu.cs#L36), [Uzanti](Services/DosyaDeposu.cs#L38) |
| **KuponDeposu** |  | [EkDepolar.cs:8](Services/EkDepolar.cs#L8) | [Normal](Services/EkDepolar.cs#L10), [Liste](Services/EkDepolar.cs#L12), [Kodla](Services/EkDepolar.cs#L13), [Dene](Services/EkDepolar.cs#L16), [Kaydet](Services/EkDepolar.cs#L25), [Sil](Services/EkDepolar.cs#L33) |
| **YaziDeposu** |  | [EkDepolar.cs:36](Services/EkDepolar.cs#L36) | [Liste](Services/EkDepolar.cs#L38), [Slugla](Services/EkDepolar.cs#L39), [Bul](Services/EkDepolar.cs#L40), [Kaydet](Services/EkDepolar.cs#L42), [Sil](Services/EkDepolar.cs#L53) |
| **KampanyaDeposu** |  | [EkDepolar.cs:56](Services/EkDepolar.cs#L56) | [Hepsi](Services/EkDepolar.cs#L58), [Gorunenler](Services/EkDepolar.cs#L59), [Bul](Services/EkDepolar.cs#L60), [Kaydet](Services/EkDepolar.cs#L61), [Sil](Services/EkDepolar.cs#L67) |
| **TeklifDeposu** |  | [EkDepolar.cs:70](Services/EkDepolar.cs#L70) | [Liste](Services/EkDepolar.cs#L72), [Bul](Services/EkDepolar.cs#L73), [NoIle](Services/EkDepolar.cs#L74), [Ac](Services/EkDepolar.cs#L76), [Kaydet](Services/EkDepolar.cs#L82), [Gonderildi](Services/EkDepolar.cs#L102), [SuresiGecti](Services/EkDepolar.cs#L103), [Yanitla](Services/EkDepolar.cs#L105), [Sil](Services/EkDepolar.cs#L111) |
| **Is** | Takvimde tek listede görünen iş: hizmet talebi randevusu ya da sipariş montajı. | [EkDepolar.cs:115](Services/EkDepolar.cs#L115) |  |
| **TakvimDeposu** |  | [EkDepolar.cs:132](Services/EkDepolar.cs#L132) | [Isler](Services/EkDepolar.cs#L143), [Bul](Services/EkDepolar.cs#L149), [FotoTeknisyenin](Services/EkDepolar.cs#L150), [NotEkle](Services/EkDepolar.cs#L153) |
| **Postaci** | E-postalar arka planda gider: posta sunucusu yavaş ya da kapalıysa müşteri beklemez, sipariş etkilenmez. | [Eposta.cs:12](Services/Eposta.cs#L12) | [Birak](Services/Eposta.cs#L16), [Yoneticiye](Services/Eposta.cs#L18), [Musteriye](Services/Eposta.cs#L20), [Gonder](Services/Eposta.cs#L27), [ExecuteAsync](Services/Eposta.cs#L41) |
| **Roller** | Kimin panelde nereye girebildiği. Listede olmayan sayfa yalnızca yöneticiye açıktır. | [Hesap.cs:27](Services/Hesap.cs#L27) | [Izinli](Services/Hesap.cs#L46), [AnaSayfa](Services/Hesap.cs#L53) |
| **Totp** | RFC 6238 (SHA-1, 30 sn, 6 hane): Google Authenticator ve benzerleriyle uyumlu. | [Hesap.cs:57](Services/Hesap.cs#L57) | [Base32](Services/Hesap.cs#L61), [Kod](Services/Hesap.cs#L73), [Dogrula](Services/Hesap.cs#L82) |
| **HesapDeposu** |  | [Hesap.cs:91](Services/Hesap.cs#L91) | [Bul](Services/Hesap.cs#L96), [KimlikId](Services/Hesap.cs#L98), [Liste](Services/Hesap.cs#L99), [KurulumKoduHazirla](Services/Hesap.cs#L105), [Kur](Services/Hesap.cs#L112), [Ekle](Services/Hesap.cs#L125), [RolVer](Services/Hesap.cs#L137), [Sil](Services/Hesap.cs#L144), [Dogrula](Services/Hesap.cs#L154), [SifreDogruMu](Services/Hesap.cs#L157), [SifreDegistir](Services/Hesap.cs#L160), [BiletVer](Services/Hesap.cs#L168), [BiletOku](Services/Hesap.cs#L169), [TotpTaslagi](Services/Hesap.cs#L175), [TotpAnahtari](Services/Hesap.cs#L176), [TotpAc](Services/Hesap.cs#L179), [TotpKapat](Services/Hesap.cs#L188), [KodDogrula](Services/Hesap.cs#L191) |
| **MusteriDeposu** | Müşteri hesapları. Yönetici oturumundan tamamen ayrı bir çerez kullanır. | [Hesap.cs:204](Services/Hesap.cs#L204) | [Bul](Services/Hesap.cs#L206), [Epostayla](Services/Hesap.cs#L207), [Sayi](Services/Hesap.cs#L208), [Ekle](Services/Hesap.cs#L211), [Dogrula](Services/Hesap.cs#L220), [Kaydet](Services/Hesap.cs#L226), [SifreDegistir](Services/Hesap.cs#L228), [SifirlamaKodu](Services/Hesap.cs#L235), [KoduIle](Services/Hesap.cs#L243), [Sil](Services/Hesap.cs#L252) |
| **Oturum** |  | [Hesap.cs:260](Services/Hesap.cs#L260) | [Ekle](Services/Hesap.cs#L264), [Ac](Services/Hesap.cs#L294), [Rol](Services/Hesap.cs#L300), [Musteri](Services/Hesap.cs#L303) |
| **SayfaDeposu** |  | [IcerikDepolari.cs:6](Services/IcerikDepolari.cs#L6) | [Menu](Services/IcerikDepolari.cs#L9), [Hepsi](Services/IcerikDepolari.cs#L10), [Bul](Services/IcerikDepolari.cs#L11), [Kaydet](Services/IcerikDepolari.cs#L13), [Sil](Services/IcerikDepolari.cs#L24) |
| **BankaDeposu** |  | [IcerikDepolari.cs:27](Services/IcerikDepolari.cs#L27) | [Liste](Services/IcerikDepolari.cs#L29), [Kaydet](Services/IcerikDepolari.cs#L30), [Sil](Services/IcerikDepolari.cs#L35) |
| **TalepDeposu** |  | [IcerikDepolari.cs:38](Services/IcerikDepolari.cs#L38) | [Ekle](Services/IcerikDepolari.cs#L40), [Liste](Services/IcerikDepolari.cs#L50), [Bul](Services/IcerikDepolari.cs#L56), [Guncelle](Services/IcerikDepolari.cs#L57) |
| **Ikon** | Tek çizgi kalınlığında simge takımı (24×24). | [Ikon.cs:6](Services/Ikon.cs#L6) | [Al](Services/Ikon.cs#L21) |
| **Katalog** |  | [Katalog.cs:11](Services/Katalog.cs#L11) | [Kategoriler](Services/Katalog.cs#L16), [Listele](Services/Katalog.cs#L22), [Markalar](Services/Katalog.cs#L44), [Slugla](Services/Katalog.cs#L50), [Bul](Services/Katalog.cs#L51), [PanelListesi](Services/Katalog.cs#L68), [PanelSayfasi](Services/Katalog.cs#L87), [Sayilar](Services/Katalog.cs#L95), [Kaydet](Services/Katalog.cs#L101), [HepsiniKaydet](Services/Katalog.cs#L112), [SecenekleriKaydet](Services/Katalog.cs#L143), [SecenekToplami](Services/Katalog.cs#L157), [KoduIle](Services/Katalog.cs#L160), [AdiIle](Services/Katalog.cs#L161), [Sil](Services/Katalog.cs#L163), [OrnekleriSil](Services/Katalog.cs#L164), [TopluFiyatOnizle](Services/Katalog.cs#L181), [TopluFiyat](Services/Katalog.cs#L185), [TopluFiyatlar](Services/Katalog.cs#L203), [TopluFiyatGeriAl](Services/Katalog.cs#L206), [TlFiyat](Services/Katalog.cs#L233), [KuruUygula](Services/Katalog.cs#L237), [TopluStok](Services/Katalog.cs#L248), [KategoriKaydet](Services/Katalog.cs#L254), [KategoriSil](Services/Katalog.cs#L265), [BosSlug](Services/Katalog.cs#L267) |
| **Seo** | Google'da görünen başlık, açıklama ve yapısal veri. Panelde yazılan metin her zaman önceliklidir. | [Seo.cs:10](Services/Seo.cs#L10) | [Baslik](Services/Seo.cs#L15), [AnaBaslik](Services/Seo.cs#L17), [Bolgeli](Services/Seo.cs#L20), [AnaAciklama](Services/Seo.cs#L22), [UrunAdi](Services/Seo.cs#L25), [UrunAciklama](Services/Seo.cs#L27), [KategoriBaslik](Services/Seo.cs#L31), [KategoriAciklama](Services/Seo.cs#L32), [Ozet](Services/Seo.cs#L35), [Veri](Services/Seo.cs#L54), [Firma](Services/Seo.cs#L65), [Hizmet](Services/Seo.cs#L80), [BolgeEkle](Services/Seo.cs#L84), [Yol](Services/Seo.cs#L93), [Urun](Services/Seo.cs#L97), [Yazi](Services/Seo.cs#L102), [MetinleriEkle](Services/Seo.cs#L106) |
| **SepetKalemi** |  | [Sepet.cs:6](Services/Sepet.cs#L6) | [Ayni](Services/Sepet.cs#L8) |
| **SepetOzeti** | Bütün tutarlar burada, veritabanındaki fiyattan hesaplanır; tarayıcıdan gelen tutar kullanılmaz. | [Sepet.cs:22](Services/Sepet.cs#L22) | [Siparisten](Services/Sepet.cs#L25), [Hesapla](Services/Sepet.cs#L28) |
| **SepetCerezi** | Sepet çerezde yalnızca "ürün-adet-montaj(-seçenek)" olarak durur; fiyat içermez. | [Sepet.cs:48](Services/Sepet.cs#L48) | [Coz](Services/Sepet.cs#L53), [Oku](Services/Sepet.cs#L67), [Kupon](Services/Sepet.cs#L68), [Yaz](Services/Sepet.cs#L72), [KuponYaz](Services/Sepet.cs#L78) |
| **Sifre** | Şifre özeti: "pbkdf2-sha256$yineleme$tuz$özet" (PBKDF2-SHA256, 600.000 yineleme). | [Sifre.cs:8](Services/Sifre.cs#L8) | [Ozetle](Services/Sifre.cs#L12), [DogruMu](Services/Sifre.cs#L19), [Kontrol](Services/Sifre.cs#L28), [KodOzeti](Services/Sifre.cs#L33), [KodNormalle](Services/Sifre.cs#L37) |
| **DenemeSiniri** | Kaba kuvvet koruması: bir IP'den 15 dk içinde 5 hatalı deneme olursa 15 dk kilit. Giriş ve kayıt sayfaları ayrı örnek kullanır. | [Sifre.cs:45](Services/Sifre.cs#L45) | [KilitliMi](Services/Sifre.cs#L51), [Hata](Services/Sifre.cs#L54), [Temizle](Services/Sifre.cs#L69) |
| **FormSiniri** | Herkese açık formlar: bir IP'den saatte en çok bu kadar gönderim. | [Sifre.cs:84](Services/Sifre.cs#L84) | [HakVar](Services/Sifre.cs#L89) |
| **SiparisDeposu** |  | [SiparisDeposu.cs:8](Services/SiparisDeposu.cs#L8) | [Olustur](Services/SiparisDeposu.cs#L14), [DurumDegistir](Services/SiparisDeposu.cs#L65), [SuresiDolanlariIptalEt](Services/SiparisDeposu.cs#L91), [DekontEkle](Services/SiparisDeposu.cs#L108), [NotKaydet](Services/SiparisDeposu.cs#L120), [RandevuVer](Services/SiparisDeposu.cs#L123), [Musterinin](Services/SiparisDeposu.cs#L124), [GunlukSatis](Services/SiparisDeposu.cs#L127), [Bul](Services/SiparisDeposu.cs#L135), [NoIle](Services/SiparisDeposu.cs#L136), [Listele](Services/SiparisDeposu.cs#L147), [Ozetle](Services/SiparisDeposu.cs#L154) |
| **TurkceDogrulama** | Kendi mesajı yazılmamış doğrulama kurallarına (uzunluk, aralık, zorunlu alan, e-posta) ve form bağlama hatalarına Türkçe mesaj verir. Özel mesajı olan alanlara dokunmaz. | [TurkceDogrulama.cs:11](Services/TurkceDogrulama.cs#L11) | [Ekle](Services/TurkceDogrulama.cs#L13), [CreateValidationMetadata](Services/TurkceDogrulama.cs#L28) |
| **UrunPaketi** | Uygulamanın içindeki Dahua fiyat listesini (366 ürün ve fotoğraf) ilk açılışta bir kez içe aktarır. Aktarılan ürünler panelden eklenmiş gibidir; sonradan değişen ya da silinen ürüne bir daha dokunulmaz. | [UrunPaketi.cs:12](Services/UrunPaketi.cs#L12) | [StokAc](Services/UrunPaketi.cs#L19), [Ekle](Services/UrunPaketi.cs#L30) |
| **VeriYollari** |  | [Veritabani.cs:6](Services/Veritabani.cs#L6) | [YazmaDene](Services/Veritabani.cs#L17) |
| **Veritabani** |  | [Veritabani.cs:25](Services/Veritabani.cs#L25) | [Ac](Services/Veritabani.cs#L29), [Calistir](Services/Veritabani.cs#L31), [Kaydet](Services/Veritabani.cs#L39), [Hazirla](Services/Veritabani.cs#L42) |
| **Anahtar** |  | [Yardimci.cs:9](Services/Yardimci.cs#L9) | [Uret](Services/Yardimci.cs#L12), [EsitMi](Services/Yardimci.cs#L13) |
| **Saat** | Zaman: veritabanında UTC milisaniye, ekranda Türkiye saati. | [Yardimci.cs:18](Services/Yardimci.cs#L18) | [Ms](Services/Yardimci.cs#L25), [Yerel](Services/Yardimci.cs#L26), [Gun](Services/Yardimci.cs#L28), [Yaz](Services/Yardimci.cs#L29), [GunBasi](Services/Yardimci.cs#L31), [AyBasi](Services/Yardimci.cs#L32) |
| **Bicim** |  | [Yardimci.cs:36](Services/Yardimci.cs#L36) | [Tl](Services/Yardimci.cs#L40), [Kutu](Services/Yardimci.cs#L42), [Kurus](Services/Yardimci.cs#L48), [Sade](Services/Yardimci.cs#L59), [Slug](Services/Yardimci.cs#L67), [Telefon](Services/Yardimci.cs#L74), [Eposta](Services/Yardimci.cs#L81), [Iban](Services/Yardimci.cs#L84), [IbanYaz](Services/Yardimci.cs#L93), [Html](Services/Yardimci.cs#L96), [YaziRengi](Services/Yardimci.cs#L121), [Ip](Services/Yardimci.cs#L128), [Donus](Services/Yardimci.cs#L129) |
| **YedekAnligi** | Gece yedeği App_Data'yı site çalışırken FTP ile indirir; o sırada site.db, -wal ve -shm farklı anlarda kopyalanabildiği için tutarsız olabilir. Bu servis saatte bir veritabanının tutarlı bir kopyasını (VACUUM INTO)… | [YedekAnligi.cs:9](Services/YedekAnligi.cs#L9) | [ExecuteAsync](Services/YedekAnligi.cs#L15), [Al](Services/YedekAnligi.cs#L30) |

<!-- /otomatik -->

</details>

<details>
<summary><b>Görünüm ve betik dosyaları</b></summary>

<!-- otomatik:stil wwwroot -->

| Dosya | Satır | Bölümler |
|---|---|---|
| [panel.css](wwwroot/css/panel.css#L1) | 38 |  |
| [site.css](wwwroot/css/site.css#L1) | 128 | [düğmeler](wwwroot/css/site.css#L21) · [üst](wwwroot/css/site.css#L28) · [telefon ve tablet: tarayıcıda üst menü, ana ekrandan açılınca alt menü](wwwroot/css/site.css#L39) · [kapak](wwwroot/css/site.css#L49) · [kategoriler](wwwroot/css/site.css#L59) · [ürün kartı](wwwroot/css/site.css#L65) · [izleme](wwwroot/css/site.css#L74) · [hizmet, sss, yazı](wwwroot/css/site.css#L77) · [liste sayfası](wwwroot/css/site.css#L84) · [formlar](wwwroot/css/site.css#L88) |

<!-- /otomatik -->

<!-- otomatik:betik wwwroot -->

| Dosya | Ne yapar | Satır | İşlemleri |
|---|---|---|---|
| [js/site.js](wwwroot/js/site.js#L1) |  | 206 | [kucult](wwwroot/js/site.js#L34), [saklanan](wwwroot/js/site.js#L194), [kapat](wwwroot/js/site.js#L196) |
| [wwwroot/sw.js](wwwroot/sw.js#L1) | Fiyat, stok, sepet ve panel sayfaları hiçbir zaman önbellekten gösterilmez. | 16 |  |

<!-- /otomatik -->

</details>

<details>
<summary><b>Testler</b></summary>

<!-- otomatik:siniflar tests -->

| Sınıf | Ne yapar | Yeri | İşlemleri |
|---|---|---|---|
| **Ortam** |  | [Testler.cs:9](tests/Guvenlik.Testler/Testler.cs#L9) | [Urun](tests/Guvenlik.Testler/Testler.cs#L23), [Stok](tests/Guvenlik.Testler/Testler.cs#L24), [Ver](tests/Guvenlik.Testler/Testler.cs#L25), [Dispose](tests/Guvenlik.Testler/Testler.cs#L27) |
| **SiparisTestleri** |  | [Testler.cs:30](tests/Guvenlik.Testler/Testler.cs#L30) | [Dispose](tests/Guvenlik.Testler/Testler.cs#L33), [Siparis_stogu_ayirir_ve_tutari_sunucuda_hesaplar](tests/Guvenlik.Testler/Testler.cs#L36), [Yanlis_tutar_ya_da_yetersiz_stok_hicbir_sey_yazmaz](tests/Guvenlik.Testler/Testler.cs#L46), [Ornek_ve_gizli_urun_siparis_edilemez](tests/Guvenlik.Testler/Testler.cs#L55), [Cift_tiklama_tek_siparis_olusturur](tests/Guvenlik.Testler/Testler.cs#L64), [Son_urunu_ayni_anda_isteyenlerden_yalniz_biri_alir](tests/Guvenlik.Testler/Testler.cs#L72), [Suresi_dolan_siparis_iptal_olur_stok_bir_kez_doner](tests/Guvenlik.Testler/Testler.cs#L80), [Dekontlu_siparis_kendiliginden_iptal_olmaz_ve_onaylanmis_sayilmaz](tests/Guvenlik.Testler/Testler.cs#L91), [Urun_kaydi_arada_satilan_stogu_ezmez](tests/Guvenlik.Testler/Testler.cs#L104), [Ucretsiz_kargo_siniri_ve_toplu_fiyat](tests/Guvenlik.Testler/Testler.cs#L112), [Arama_turkce_harfe_takilmaz](tests/Guvenlik.Testler/Testler.cs#L119) |
| **BicimTestleri** |  | [Testler.cs:122](tests/Guvenlik.Testler/Testler.cs#L122) | [Kurus_okur](tests/Guvenlik.Testler/Testler.cs#L125), [Bozuk_tutari_reddeder](tests/Guvenlik.Testler/Testler.cs#L127) |
| **PaketOrtami** | Aktarım pahalı olduğu için sınıfta bir kez yapılır; denemeler farklı ürünleri değiştirir. | [UrunPaketiTestleri.cs:11](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L11) | [Aktar](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L15), [U](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L16), [Dispose](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L17) |
| **UrunPaketiTestleri** |  | [UrunPaketiTestleri.cs:20](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L20) | [Butun_urunler_kendi_fotografiyla_gelir_ve_ikinci_kez_eklenmez](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L23), [Dolar_fiyati_kur_ve_kdv_ile_tl_olur](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L38), [Fiyat_sorunuz_urunu_siparis_edilemez_ve_fiyat_suzgecine_girmez](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L41), [Site_bos_kategoriyi_gostermez](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L50) |
| **FiyatTestleri** |  | [UrunPaketiTestleri.cs:57](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L57) | [Dispose](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L60), [Kur_ve_kar_degisince_yalniz_dolar_fiyatlilar_degisir](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L64), [Toplu_zam_kur_guncellenince_kaybolmaz](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L71), [Toplu_indirim_onizlemeyle_ayni_cift_uygulanmaz_ve_geri_alinir](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L79), [Toplu_islemler_sondan_basa_geri_alinir_kur_degisse_de_dogru_doner](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L98), [Toplu_stok_secenekli_urune_dokunmaz](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L109), [Excel_dolar_ve_sorunuz_fiyati_korur_ikisini_birden_kabul_etmez](tests/Guvenlik.Testler/UrunPaketiTestleri.cs#L116) |
| **SecenekVeKuponTestleri** |  | [YeniOzellikler.cs:11](tests/Guvenlik.Testler/YeniOzellikler.cs#L11) | [Dispose](tests/Guvenlik.Testler/YeniOzellikler.cs#L16), [Secenek_kendi_fiyati_ve_stoguyla_satilir_iptalde_stogu_doner](tests/Guvenlik.Testler/YeniOzellikler.cs#L29), [Hic_stok_girilmemis_urun_azalan_sayilmaz_satilip_biten_sayilir](tests/Guvenlik.Testler/YeniOzellikler.cs#L42), [Acilis_stogu_bir_kez_verilir_sonra_panelde_girilen_ezilmez](tests/Guvenlik.Testler/YeniOzellikler.cs#L54), [Baska_urunun_secenegi_kabul_edilmez](tests/Guvenlik.Testler/YeniOzellikler.cs#L67), [Kupon_yalniz_urunden_duser_hakki_biter_iptalde_geri_gelir](tests/Guvenlik.Testler/YeniOzellikler.cs#L74), [Tek_kullanimlik_kuponu_ayni_anda_yalniz_bir_siparis_alir](tests/Guvenlik.Testler/YeniOzellikler.cs#L84), [Kupon_sinirlari](tests/Guvenlik.Testler/YeniOzellikler.cs#L92), [Kampanya_yalniz_tarihleri_arasinda_gorunur](tests/Guvenlik.Testler/YeniOzellikler.cs#L102) |
| **HesapTestleri** |  | [YeniOzellikler.cs:110](tests/Guvenlik.Testler/YeniOzellikler.cs#L110) | [Dispose](tests/Guvenlik.Testler/YeniOzellikler.cs#L119), [Totp_standarda_uyar](tests/Guvenlik.Testler/YeniOzellikler.cs#L123), [Ikinci_adimda_kod_ve_kurtarma_kodu_bir_kez_gecer](tests/Guvenlik.Testler/YeniOzellikler.cs#L127), [Son_yonetici_silinemez_ve_yetkisi_alinamaz](tests/Guvenlik.Testler/YeniOzellikler.cs#L139), [Rol_yalniz_kendi_sayfalarini_acar](tests/Guvenlik.Testler/YeniOzellikler.cs#L151), [Musteri_sifre_sifirlama_bir_saat_ve_bir_kez_gecerli](tests/Guvenlik.Testler/YeniOzellikler.cs#L154), [Hesap_silinince_siparis_kalir_bagi_kopar](tests/Guvenlik.Testler/YeniOzellikler.cs#L165), [Bildirim_yalniz_bilinen_servislere_gider](tests/Guvenlik.Testler/YeniOzellikler.cs#L173) |
| **BelgeTestleri** |  | [YeniOzellikler.cs:176](tests/Guvenlik.Testler/YeniOzellikler.cs#L176) | [Dispose](tests/Guvenlik.Testler/YeniOzellikler.cs#L179), [Excel_indirilip_degismeden_yuklenince_urun_ayni_kalir](tests/Guvenlik.Testler/YeniOzellikler.cs#L182), [Excelde_tek_hata_varsa_hicbir_urun_degismez](tests/Guvenlik.Testler/YeniOzellikler.cs#L191), [Teklif_yalniz_gorulen_tutarla_suresi_icinde_ve_bir_kez_yanitlanir](tests/Guvenlik.Testler/YeniOzellikler.cs#L202), [Teklif_pdf_olusur](tests/Guvenlik.Testler/YeniOzellikler.cs#L214), [Teknisyen_yalniz_kendi_isini_gorur](tests/Guvenlik.Testler/YeniOzellikler.cs#L222) |
| **SeoTestleri** |  | [YeniOzellikler.cs:232](tests/Guvenlik.Testler/YeniOzellikler.cs#L232) | [Dispose](tests/Guvenlik.Testler/YeniOzellikler.cs#L235), [Urun_aciklamasi_markayi_ve_kodu_tasir_sinira_sigar_yarim_kalmaz](tests/Guvenlik.Testler/YeniOzellikler.cs#L238), [Kategori_metni_bir_kez_ve_yalniz_bos_olana_yazilir](tests/Guvenlik.Testler/YeniOzellikler.cs#L248), [Bolge_yalniz_bosken_bir_kez_yazilir_ve_basliga_girer](tests/Guvenlik.Testler/YeniOzellikler.cs#L257), [Veri_etiketi_kacis_yapar_ve_adres_yoksa_yerel_isletme_demez](tests/Guvenlik.Testler/YeniOzellikler.cs#L267) |

<!-- /otomatik -->

</details>

## Son değişiklikler

En yenisi üstte. Her yenilikte bir satır eklenir.

| Tarih | Ne değişti | Nerede |
|---|---|---|
| 2 Ocak 2027 | README’ye satır numaralı harita ve “Nereyi değiştireceğim?” tablosu eklendi | `araclar/rehber.py` |
| 27 Aralık 2026 | Google Search Console doğrulama dosyası | `wwwroot/` |
