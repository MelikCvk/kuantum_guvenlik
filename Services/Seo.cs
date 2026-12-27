using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using Guvenlik.Models;
using Microsoft.AspNetCore.Html;

namespace Guvenlik.Services;

/// <summary>Google'da görünen başlık, açıklama ve yapısal veri. Panelde yazılan metin her zaman önceliklidir.</summary>
public static partial class Seo
{
    /// <summary>Google sonuçta başlığın yaklaşık ilk 60-65 karakterini gösterir; firma adı yer varsa eklenir.</summary>
    private const int BaslikSiniri = 65, AciklamaSiniri = 158;

    public static string Baslik(string baslik, string siteAdi) => baslik.Length + siteAdi.Length + 3 <= BaslikSiniri ? $"{baslik} | {siteAdi}" : baslik;

    public static string AnaBaslik(SiteAyari a) => a.SeoBaslik.Length > 0 ? a.SeoBaslik : Baslik(Bolgeli(a, "Güvenlik Kamerası ve Alarm Sistemleri"), a.SiteAdi);

    /// <summary>Hizmet bölgesi tek bir yer adıysa ("İstanbul") başa eklenir; "Ankara ve ilçeleri" gibi uzun metin eklenmez.</summary>
    public static string Bolgeli(SiteAyari a, string metin) => a.HizmetBolgesi.Trim() is { Length: > 0 and <= 15 } b && !b.Contains(' ') ? $"{b} {metin}" : metin;

    public static string AnaAciklama(SiteAyari a) => a.SeoAciklama.Length > 0 ? a.SeoAciklama
        : Birlestir("Ev, iş yeri ve site için güvenlik kamerası, kayıt cihazı ve alarm sistemleri", "Ürünü online alın ya da keşif ve montajı bize bırakın", a.HizmetBolgesi.Length > 0 ? "Hizmet bölgesi: " + a.HizmetBolgesi : "");

    public static string UrunAdi(Urun u) => u.Marka.Length > 0 && !u.Ad.Contains(u.Marka, StringComparison.OrdinalIgnoreCase) ? $"{u.Marka} {u.Ad}" : u.Ad;

    public static string UrunAciklama(Urun u) => Birlestir(
        [UrunAdi(u), u.KisaAciklama, .. u.OzellikListesi.Where(x => !u.KisaAciklama.Contains(x.Deger, StringComparison.OrdinalIgnoreCase) && x.Ad != "Gece görüşü").Select(x => $"{x.Ad}: {x.Deger}"),
            u.FiyatSor ? "Güncel fiyat için bize yazın" : "Fiyatını görün, havale ya da EFT ile sipariş verin"]);

    public static string KategoriBaslik(Kategori k) => k.SeoBaslik.Length > 0 ? k.SeoBaslik : $"{k.Ad} {(CogulDeseni().IsMatch(k.Ad) ? "" : "Modelleri ")}ve Fiyatları";
    public static string KategoriAciklama(Kategori k) => Birlestir(k.Aciklama.Length > 0 ? k.Aciklama : KategoriBaslik(k), $"{k.UrunSayisi} ürünün özelliklerini ve fiyatlarını karşılaştırın, montajı bizden isteyin");

    /// <summary>Panel metninin ("## başlık", "- madde") başından düz özet.</summary>
    public static string Ozet(string metin) => Birlestir(BoslukDeseni().Replace(string.Join(' ', metin.ReplaceLineEndings("\n").Split('\n').Where(s => !s.StartsWith("## ")).Select(s => s.TrimStart('-', ' '))), " "));

    /// <summary>Parçaları cümle yapar; sığmayan parçayı atlar, ilk parça tek başına uzunsa kelimede keser.</summary>
    private static string Birlestir(params IEnumerable<string> parcalar)
    {
        var s = "";
        foreach (var p in parcalar.Select(x => BoslukDeseni().Replace(x, " ").Trim().TrimEnd('.', ',', ';')).Where(x => x.Length > 0))
        {
            var yeni = s.Length == 0 ? p + "." : $"{s} {p}.";
            if (yeni.Length <= AciklamaSiniri) s = yeni;
            else if (s.Length == 0) return p[..p.LastIndexOf(' ', AciklamaSiniri - 1)].TrimEnd(',', ';', '.') + "…";
        }
        return s;
    }

    [GeneratedRegex("(lar|ler|ları|leri)$")] private static partial Regex CogulDeseni();
    [GeneratedRegex(@"\s+")] private static partial Regex BoslukDeseni();

    /// <summary>schema.org verisi. Etiket burada yazılır; Razor "ld+json" içindeki artıyı kodluyor. Serileştirici &lt; ve &gt; işaretlerini kaçırır.</summary>
    public static IHtmlContent Veri(object? o) => o is null ? HtmlString.Empty : new HtmlString("<script type=\"application/ld+json\">" + JsonSerializer.Serialize(o) + "</script>");

    private static Dictionary<string, object> Nesne(string tur, params (string Ad, object? Deger)[] alanlar)
    {
        var d = new Dictionary<string, object> { ["@type"] = tur };
        foreach (var (ad, v) in alanlar) if (v is not (null or "")) d[ad] = v;
        return d;
    }
    private static Dictionary<string, object> Kok(Dictionary<string, object> d) { d["@context"] = "https://schema.org"; return d; }

    /// <summary>Firma ve site adı. Adres girilmediyse yerel işletme olarak bildirilmez.</summary>
    public static object Firma(SiteAyari a, string kok) => new Dictionary<string, object>
    {
        ["@context"] = "https://schema.org",
        ["@graph"] = new object[]
        {
            Nesne(a.Adres.Length > 0 ? "LocalBusiness" : "Organization", ("@id", kok + "/#firma"), ("name", a.SiteAdi), ("legalName", a.Unvan), ("url", kok + "/"), ("logo", kok + "/uygulama/512.png"), ("image", kok + "/gorsel/paylasim.jpg"),
                ("telephone", Uluslararasi(a.Telefon)), ("address", a.Adres.Length > 0 ? Nesne("PostalAddress", ("streetAddress", a.Adres), ("addressCountry", "TR")) : null), ("areaServed", a.HizmetBolgesi),
                ("sameAs", new[] { a.Instagram, a.Facebook }.Where(x => x.StartsWith("https://")).ToArray() is { Length: > 0 } s ? s : null)),
            Nesne("WebSite", ("@id", kok + "/#site"), ("name", a.SiteAdi), ("url", kok + "/"), ("inLanguage", "tr"), ("publisher", new Dictionary<string, string> { ["@id"] = kok + "/#firma" })),
        },
    };

    private static string Uluslararasi(string tel) { var n = new string(tel.Where(char.IsAsciiDigit).ToArray()); return n.Length == 11 && n[0] == '0' ? "+9" + n : n.Length == 12 && n.StartsWith("90") ? "+" + n : ""; }

    /// <summary>Keşif ve montaj hizmeti.</summary>
    public static object Hizmet(SiteAyari a, string kok) => Kok(Nesne("Service", ("name", Bolgeli(a, "Güvenlik Kamerası Montajı")), ("serviceType", "Güvenlik kamerası ve alarm sistemi keşif, montaj ve servis"), ("areaServed", a.HizmetBolgesi), ("url", kok + "/hizmet-talebi"),
        ("provider", Nesne("Organization", ("@id", kok + "/#firma"), ("name", a.SiteAdi), ("telephone", Uluslararasi(a.Telefon)), ("url", kok + "/")))));

    /// <summary>Firmanın bildirdiği hizmet bölgesi; bir kez ve yalnızca boşsa yazılır.</summary>
    public static bool BolgeEkle(Veritabani db, AyarDeposu ayarlar)
    {
        using var b = db.Ac();
        if (b.Execute("INSERT OR IGNORE INTO Ayar VALUES('bolge-1', '1')") == 0) return false;
        var a = ayarlar.Oku(); if (a.HizmetBolgesi.Trim().Length > 0) return false;
        a.HizmetBolgesi = "İstanbul"; ayarlar.Yaz(a); return true;
    }

    /// <summary>Google'daki "Ürünler › Kategori" yolu.</summary>
    public static object Yol(string kok, params (string Ad, string Adres)[] l) =>
        Kok(Nesne("BreadcrumbList", ("itemListElement", l.Select((x, i) => Nesne("ListItem", ("position", i + 1), ("name", x.Ad), ("item", kok + x.Adres))).ToArray())));

    /// <summary>Fiyatı olmayan ürün bildirilmez: Google fiyatsız ürün verisini hatalı sayar.</summary>
    public static object? Urun(Urun u, string kok) => u.FiyatSor || u.Ornek ? null : Kok(Nesne("Product", ("name", UrunAdi(u)), ("description", UrunAciklama(u)), ("sku", u.StokKodu), ("mpn", u.Marka.Length > 0 ? u.StokKodu : ""), ("category", u.KategoriAd),
        ("image", u.GorselListesi.Length > 0 ? u.GorselListesi.Select(x => kok + "/g/" + x).ToArray() : null), ("brand", u.Marka.Length > 0 ? Nesne("Brand", ("name", u.Marka)) : null),
        ("offers", Nesne("Offer", ("priceCurrency", "TRY"), ("price", ((u.Secenekler.Find(x => x.Stok > 0)?.Fiyat ?? u.Fiyat) / 100m).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)),
            ("availability", "https://schema.org/" + (u.Stok > 0 ? "InStock" : "OutOfStock")), ("url", kok + "/urun/" + u.Slug), ("seller", new Dictionary<string, string> { ["@id"] = kok + "/#firma" })))));

    public static object Yazi(Yazi y, SiteAyari a, string kok) => Kok(Nesne("Article", ("headline", y.Baslik), ("description", y.Ozet), ("datePublished", DateTimeOffset.FromUnixTimeMilliseconds(y.Tarih).ToString("yyyy-MM-ddTHH:mm:ssZ")), ("mainEntityOfPage", kok + "/rehber/" + y.Slug),
        ("image", kok + (y.Kapak.Length > 0 ? "/g/" + y.Kapak : "/gorsel/paylasim.jpg")), ("author", Nesne("Organization", ("name", a.SiteAdi), ("url", kok + "/"))), ("publisher", Nesne("Organization", ("name", a.SiteAdi), ("url", kok + "/")))));

    /// <summary>Hazır kategori metinlerini bir kez, yalnızca boş olanlara yazar; panelde yazılanı ezmez.</summary>
    public static int MetinleriEkle(Veritabani db)
    {
        using var b = db.Ac(); using var t = b.BeginTransaction();
        if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Ayar WHERE Anahtar = 'seo-1'", transaction: t) > 0) return 0;
        var n = KategoriMetinleri.Sum(k => b.Execute("UPDATE Kategori SET Metin = @Metin, SeoBaslik = @Baslik WHERE Slug = @Slug AND Metin = '' AND SeoBaslik = ''", new { k.Slug, k.Baslik, k.Metin }, t));
        b.Execute("INSERT INTO Ayar VALUES('seo-1', '1')", transaction: t);
        t.Commit();
        return n;
    }

    public static readonly (string Slug, string Baslik, string Metin)[] KategoriMetinleri =
    [
        ("ip-dome-kamera", "IP Dome Kamera Modelleri ve Fiyatları", """
            ## IP dome kamera nerede kullanılır?
            Dome kamera tavana ya da duvara takılır, az yer kaplar ve hangi yöne baktığı dışarıdan kolay anlaşılmaz. Mağaza, ofis, apartman girişi, koridor ve asansör önü gibi yerlerde bu yüzden çok tercih edilir.

            ## Seçerken nelere bakmalı?
            - Çözünürlük: Genel görüntü için 2 MP yeterlidir. Yüz ya da ayrıntı görmek istiyorsanız 4 MP ve üzerine bakın.
            - Darbe dayanımı: Elle ulaşılabilen yerlerde IK10 yazan modelleri seçin.
            - Lens: Sabit lens geniş açı verir. Motorize lensle görüntüyü sonradan yakınlaştırabilirsiniz.
            - Besleme: PoE destekli modeller elektriği de ağ kablosundan alır, ayrıca priz gerekmez.

            IP kameralar NVR kayıt cihazıyla çalışır.
            """),
        ("ip-bullet-kamera", "IP Bullet Kamera Modelleri ve Fiyatları", """
            ## IP bullet kamera nerede kullanılır?
            Bullet kamera uzun gövdeli, duvara takılan kameradır. Otopark, bahçe, bina cephesi ve depo dışı gibi açık alanlarda kullanılır. Görünür olması caydırıcıdır.

            ## Seçerken nelere bakmalı?
            - Gece görüşü: Metre değeri izlemek istediğiniz en uzak noktadan büyük olmalı.
            - Koruma sınıfı: Dışarıda IP67, yağmura ve toza dayanıklı demektir.
            - Lens: Uzak bir kapıyı ya da girişi izleyecekseniz motorize lensli modele bakın.
            - Renkli gece görüntüsü: Full Color modeller karanlıkta ek ışıkla renkli kayıt alır.

            Kablo mesafesi 100 metreyi geçiyorsa arada switch ya da PoE uzatıcı gerekir.
            """),
        ("hdcvi-kamera", "HDCVI (AHD) Kamera Modelleri ve Fiyatları", """
            ## HDCVI kamera nedir?
            HDCVI kameralar görüntüyü koaksiyel kabloyla taşır. Binanızda eski analog kameralardan kalma kablo varsa çoğu zaman yeni kablo çekmeden yüksek çözünürlüğe geçebilirsiniz.

            ## Seçerken nelere bakmalı?
            - Kayıt cihazı: HDCVI kameralar XVR kayıt cihazıyla çalışır, NVR ile çalışmaz.
            - Kanal sayısı: Kayıt cihazının kanal sayısı kamera sayınızdan az olmamalı.
            - Kablo: Eski kablonun durumu görüntüyü etkiler, değişimden önce kontrol edilmelidir.

            Sıfırdan kurulum yapacaksanız IP kameraları da karşılaştırın.
            """),
        ("kayit-cihazlari", "NVR ve XVR Kayıt Cihazı Modelleri ve Fiyatları", """
            ## NVR ile XVR arasındaki fark nedir?
            NVR, ağ kablosuyla bağlanan IP kameraları kaydeder. XVR, koaksiyel kabloyla gelen HDCVI kameralar içindir. Kameranızın türü hangi cihazı alacağınızı belirler.

            ## Kaç kanallı cihaz almalı?
            - Her kamera bir kanal kullanır. 6 kameranız varsa 8 kanallı cihaz seçin, ileride eklemeye de yer kalır.
            - Kayıt süresi disk boyutuna bağlıdır. Uzun süre saklayacaksanız disk yuvası fazla olan modele bakın.
            - H.265 kayıt, aynı diske daha uzun süre görüntü sığdırır.

            Disk ihtiyacınızı hesaplamak için rehberimizdeki yazıya bakabilir ya da bize sorabilirsiniz.
            """),
        ("speed-dome-kamera", "Speed Dome (PTZ) Kamera Modelleri ve Fiyatları", """
            ## Speed dome kamera ne işe yarar?
            Speed dome ya da PTZ kamera uzaktan sağa sola döner, yukarı aşağı bakar ve optik olarak yakınlaştırır. Meydan, şantiye, fabrika sahası ve büyük otopark gibi geniş alanları tek noktadan izlemek için kullanılır.

            ## Seçerken nelere bakmalı?
            - Optik yakınlaştırma: 25x, 45x gibi değerler uzaktaki ayrıntıyı görüntü bozulmadan yaklaştırır.
            - Gece görüşü: Alanın en uzak noktasını kapsamalı.
            - Sabit kamera desteği: PTZ aynı anda tek yöne bakar. Kritik girişler için ayrıca sabit kamera ekleyin.
            """),
        ("alarm-sistemleri", "Kablosuz Alarm Sistemleri ve Fiyatları", """
            ## Kablosuz alarm sistemi nasıl çalışır?
            Panel, dedektörlerden gelen uyarıyı alır, sireni çalıştırır ve telefonunuza haber verir. Dedektörler pille çalıştığı için kablo çekilmez.

            ## Hangi parçalar gerekir?
            - Panel: Sistemin merkezidir. Wi-Fi dışında SIM kart destekleyen modeller internet kesilse de haber verebilir.
            - Hareket dedektörü: Salon, koridor ve mağaza içi için.
            - Manyetik kontak: Kapı ve pencerenin açıldığını algılar.
            - Duman ve su basma dedektörü: Hırsızlık dışındaki risklere karşı.

            İlk kez kuruyorsanız setler panel ve temel dedektörleri bir arada sunar, sonradan parça ekleyebilirsiniz.
            """),
        ("wi-fi-kamera", "Wi-Fi Kamera Modelleri ve Fiyatları", """
            ## Wi-Fi kamera kimler için uygun?
            Ağ kablosu çekmek istemediğiniz ev, dükkân ve kiralık yerler için pratiktir. Kameranın çalışması için yine de elektrik gerekir.

            ## Almadan önce kontrol edin
            - Kameranın takılacağı yerde Wi-Fi güçlü olmalı. Telefonunuzla o noktada bağlantıyı deneyin.
            - Dışarıya takacaksanız koruma sınıfına bakın.
            - Çok sayıda kamera kuracaksanız kablolu IP sistem daha kararlı çalışır.
            """),
        ("solar-ve-4g-kamera", "Solar (Güneş Enerjili) ve 4G Kamera Fiyatları", """
            ## Solar ve 4G kamera nerede kullanılır?
            Elektrik ve internet hattı olmayan bağ evi, tarla, şantiye, depo ve park alanlarında kullanılır. Görüntü SIM kartla mobil internet üzerinden telefonunuza gelir. Solar modeller elektriği güneş panelinden alır.

            ## Almadan önce kontrol edin
            - Kurulacak yerde 4G çekiyor olmalı.
            - Panel gün boyu güneş alan, gölgesiz bir yere takılmalı.
            - Sürekli izleme mobil internet kotasını hızlı tüketir, uygun bir hat seçin.
            - Adında “Solar” yazmayan 4G modeller için ayrıca elektrik gerekir.
            """),
        ("ozel-kameralar", "Plaka Okuma, Kişi Sayma ve Fisheye Kameralar", """
            ## Özel kamera ne zaman gerekir?
            Standart kameranın yetmediği işler için tasarlanmış modellerdir.

            - Plaka okuma: Otopark ve site girişinde araç plakasını okur.
            - Kişi sayma: Mağazaya giren kişi sayısını verir.
            - Fisheye ve panoramik: Tek kamerayla bütün odayı ya da geniş alanı gösterir.
            - Box kamera: Lensi ihtiyaca göre ayrı seçilir.

            Bu ürünlerde doğru yükseklik ve açı sonucu belirler. Almadan önce yerinizi anlatın, uygun modeli birlikte seçelim.
            """),
        ("switch-ve-ag", "PoE Switch ve Ağ Ürünleri Fiyatları", """
            ## PoE switch ne işe yarar?
            PoE switch, IP kameraya hem ağ bağlantısını hem elektriği tek kabloyla verir. Her kameraya ayrı adaptör ve priz gerekmez.

            ## Seçerken nelere bakmalı?
            - Port sayısı: Kamera sayınızdan en az bir iki fazla olsun.
            - Toplam PoE gücü: Bütün kameraların harcadığı watt toplamını karşılamalı. Speed dome kameralar daha çok güç ister.
            - Mesafe: Ağ kablosunda sınır 100 metredir. Daha uzağı için uzatıcı ya da fiber bağlantı gerekir.
            """),
        ("monitor-ve-video-wall", "Güvenlik Monitörü ve Video Wall Fiyatları", """
            ## Hangi ekranı seçmeli?
            Tek kayıt cihazını izlemek için 22-24 inç monitör çoğu iş yerine yeter. Çok kameralı güvenlik odalarında 43 inç ve üzeri ekranlar görüntüleri okunur boyutta gösterir.

            ## Video wall nedir?
            Yan yana dizilen ince çerçeveli ekranların tek büyük ekran gibi çalışmasıdır. Kontrol merkezlerinde kullanılır, görüntüyü dağıtmak için ayrıca decoder ya da yönetim cihazı gerekir.
            """),
        ("montaj-ve-aksesuar", "Kamera Montaj Ayağı, Kutu ve Aksesuar Fiyatları", """
            ## Doğru montaj parçası nasıl bulunur?
            Her braket ve bağlantı kutusu belli kamera modellerine uyar. Almadan önce kameranızın model kodunu ürün sayfasındaki bilgilerle karşılaştırın.

            - Bağlantı kutusu: Kablo ekini gizler ve dış ortamda sudan korur.
            - Duvar ve tavan braketi: Dome ve speed dome kameralar için uygun açı sağlar.
            - Direk ve köşe aparatı: Duvarın olmadığı yerlerde kullanılır.

            Emin değilseniz kameranızın kodunu bize gönderin, uyan parçayı söyleyelim.
            """),
        ("sunucular", "Kamera Kayıt ve Yönetim Sunucuları", """
            ## Ne zaman sunucu gerekir?
            Onlarca ya da yüzlerce kameranın tek merkezden kaydedildiği okul, fabrika, site ve kamu binalarında standart kayıt cihazı yetmeyebilir. Sunucular daha çok kanal, daha çok disk ve merkezi yönetim sağlar.

            Bu ürünler projeye göre seçilir. Kamera sayınızı ve kayıtları kaç gün saklamak istediğinizi yazın, uygun sistemi birlikte belirleyelim.
            """),
    ];
}
