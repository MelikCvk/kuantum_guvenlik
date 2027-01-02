# Kuantum Güvenlik: çalışma notları

ASP.NET Core 10 Razor Pages + SQLite (Dapper). Ayrıntı: README.md. Yanıtlar kısa ve Türkçe.

- **README.md sistem rehberidir; her değişiklikle birlikte, aynı commit içinde güncellenir:**
  1. Yeni ekran, ayar, tablo, adres veya kural eklendiyse "Nereyi değiştireceğim?" tablosuna satır ekleyin (arıza bilgisi de varsa arıza tablosuna).
  2. "Son değişiklikler" tablosunun en üstüne tarih, ne değişti ve nerede olduğunu yazın.
  3. `python3 araclar/rehber.py` çalıştırın. Satır numaralarını ve `otomatik` işaretli tabloları o yazar; elle düzenlemeyin. Kaybolan bir yer varsa söyler.
  4. Koda bağlantı şöyle yazılır: `[[dosya/yolu.cs|satırda geçen metin]]`.
- `main`'e push = yayın (`yayin.yml`). Kullanıcı onayı olmadan main'e push yok. Sırlar yalnızca GitHub Secrets'ta.
- Para kuruş (`long`), zaman UTC ms. Tutarlar yalnızca sunucuda hesaplanır (`Services/Sepet.cs`, `SiparisDeposu.cs`).
- Ürün fiyatı üç türlü: TL (`Fiyat`), dolar listesi (`DolarFiyat`, sent, KDV hariç; `Fiyat` bundan `Katalog.TlFiyat` ile hesaplanır), `FiyatSor` (`Fiyat` anlamsızdır, gösterilmez).
- `Kaynak/dahua-2023.zip` ilk açılışta bir kez aktarılır (`Services/UrunPaketi.cs`); her fotoğraf yalnızca kendi ürününe aittir, eşleşme testle korunur.
- Yeni ayar: `Models/SiteAyari.cs` içine `[Display(GroupName, Name)]` ile özellik ekle; ayarlar sayfası kendiliğinden gösterir. Yeni kart başlatacaksa `Kartlar` sözlüğüne de yaz. Kurulum adımları `Pages/Yonetim/Index.cshtml` içindeki `adimlar` dizisidir.
- Şema: `Veritabani.Adimlar` sonuna yeni adım ekle, yayındaki adımı değiştirme.
- Dekont ve talep fotoğrafı `App_Data/ozel`'de, yalnızca yöneticiye açık. Satır içi stil/betik yok (CSP).
- Razor'da harfe bitişik `@if` kod olarak çalışmaz, metin olarak görünür; önüne boşluk koy.
- Sahte üstü çizili fiyat, sahte yorum ya da referans ekleme.
