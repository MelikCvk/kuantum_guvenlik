using System.ComponentModel.DataAnnotations;

namespace Guvenlik.Models;

/// <summary>
/// Panelden değişen bütün site ayarları. Ayarlar sayfası bu sınıftan kendiliğinden üretilir:
/// yeni ayar için buraya [Display] ile bir özellik eklemek yeterlidir (GroupName = sekme).
/// </summary>
public sealed class SiteAyari
{
    public const string F = "Firma", G = "Görünüm", A = "Ana sayfa", S = "Satış", E = "E-posta", Y = "Yayın ve Google";
    public static readonly string[] Bolumler = [F, G, A, S, E, Y];

    /// <summary>Ayarlar sayfasındaki listede bölümün simgesi ve ne işe yaradığı.</summary>
    public static readonly IReadOnlyDictionary<string, (string Ikon, string Aciklama)> BolumBilgisi = new Dictionary<string, (string, string)>
    {
        [F] = ("ev", "Unvan, telefon, WhatsApp, adres, sosyal medya"),
        [G] = ("resim", "Logo, uygulama simgesi, renkler"),
        [A] = ("izgara", "Duyuru, başlık, hizmetler, referanslar, sorular"),
        [S] = ("sepet", "Sipariş alımı, dolar kuru, kâr oranı, kargo"),
        [E] = ("eposta", "Bildirimlerin geleceği adres ve gönderim hesabı"),
        [Y] = ("ara", "Siteyi açıp kapatma, site adresi, Google"),
    };

    /// <summary>Bu ayardan itibaren yeni bir kart başlar.</summary>
    public static readonly IReadOnlyDictionary<string, string> Kartlar = new Dictionary<string, string>
    {
        [nameof(SiteAdi)] = "Firma", [nameof(Telefon)] = "İletişim", [nameof(Instagram)] = "Sosyal medya",
        [nameof(Logo)] = "Logo ve simge", [nameof(AnaRenk)] = "Renkler",
        [nameof(Duyuru)] = "Sayfanın üstü", [nameof(BolumSirasi)] = "Bölümler", [nameof(Hizmetler)] = "Hizmetler", [nameof(Referanslar)] = "Referanslar", [nameof(Sorular)] = "Sık sorulan sorular",
        [nameof(SiparisAcik)] = "Sipariş alımı", [nameof(DolarKuru)] = "Dolar kuru ve kâr", [nameof(KargoUcreti)] = "Kargo", [nameof(OdemeSaati)] = "Ödeme ve stok",
        [nameof(BildirimEposta)] = "Bildirimler", [nameof(SmtpSunucu)] = "Gönderim hesabı",
        [nameof(BakimModu)] = "Yayın", [nameof(SeoBaslik)] = "Google",
    };

    /// <summary>Ana sayfada gösterilebilen bölümler.</summary>
    public static readonly IReadOnlyDictionary<string, string> AnaBolumler = new Dictionary<string, string>
    {
        ["kampanyalar"] = "Kampanyalar", ["kategoriler"] = "Kategoriler", ["one-cikanlar"] = "Öne çıkan ürünler", ["izleme"] = "Telefondan izleme", ["hizmetler"] = "Hizmetler",
        ["indirimler"] = "İndirimdeki ürünler", ["yeni-urunler"] = "Yeni ürünler", ["referanslar"] = "Referanslar", ["rehber"] = "Rehber yazıları", ["sorular"] = "Sık sorulan sorular",
    };

    /// <summary>Kurulum listesinde “böyle kalsın” denen adımlar, virgülle. Ayarlar sayfasında görünmez.</summary>
    public string GecilenAdimlar { get; set; } = "";
    public bool Gecildi(string adim) => GecilenAdimlar.Split(',').Contains(adim);

    // --- Firma
    [Display(GroupName = F, Name = "Site adı"), Required, StringLength(60)] public string SiteAdi { get; set; } = "Kuantum Güvenlik";
    [Display(GroupName = F, Name = "Ticari unvan", Description = "Sözleşmelerde ve alt bilgide görünür."), StringLength(200)] public string Unvan { get; set; } = "";
    [Display(GroupName = F, Name = "Vergi dairesi ve numarası"), StringLength(120)] public string Vergi { get; set; } = "";
    [Display(GroupName = F, Name = "MERSİS numarası"), StringLength(30)] public string Mersis { get; set; } = "";
    [Display(GroupName = F, Name = "Telefon"), StringLength(30)] public string Telefon { get; set; } = "0534 696 5734";
    [Display(GroupName = F, Name = "WhatsApp numarası", Description = "Örnek: 0532 123 45 67. Boşsa WhatsApp düğmeleri gizlenir."), StringLength(30)] public string WhatsApp { get; set; } = "0534 696 5734";
    [Display(GroupName = F, Name = "E-posta"), StringLength(120)] public string Eposta { get; set; } = "";
    [Display(GroupName = F, Name = "Adres"), DataType(DataType.MultilineText), StringLength(400)] public string Adres { get; set; } = "";
    [Display(GroupName = F, Name = "Çalışma saatleri"), StringLength(120)] public string CalismaSaatleri { get; set; } = "";
    [Display(GroupName = F, Name = "Hizmet bölgesi", Description = "Örnek: Ankara ve ilçeleri"), StringLength(200)] public string HizmetBolgesi { get; set; } = "";
    [Display(GroupName = F, Name = "Instagram adresi"), StringLength(200)] public string Instagram { get; set; } = "https://www.instagram.com/kuantumguvenlik.tr";
    [Display(GroupName = F, Name = "Facebook adresi"), StringLength(200)] public string Facebook { get; set; } = "";

    // --- Görünüm
    [Display(GroupName = G, Name = "Logo", Description = "Yatay, saydam arka planlı PNG önerilir. Yoksa Kuantum Güvenlik logosu görünür."), UIHint("gorsel")] public string Logo { get; set; } = "";
    [Display(GroupName = G, Name = "Uygulama simgesi", Description = "Kare PNG, en az 512×512. Ana ekrana eklenince görünen simge."), UIHint("simge")] public string Simge { get; set; } = "";
    [Display(GroupName = G, Name = "Zemin rengi", Description = "Yazı, kart ve çizgi renkleri buna göre kendiliğinden ayarlanır."), UIHint("renk"), RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Renk #123abc biçiminde olmalı.")] public string AnaRenk { get; set; } = "#0a0a0b";
    [Display(GroupName = G, Name = "Vurgu rengi", Description = "Satın alma düğmeleri. Üzerindeki yazı rengi okunabilirliğe göre kendiliğinden seçilir."), UIHint("renk"), RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Renk #123abc biçiminde olmalı.")] public string VurguRenk { get; set; } = "#e3120b";

    // --- Ana sayfa
    [Display(GroupName = A, Name = "Duyuru çubuğu", Description = "Boş bırakılırsa görünmez."), StringLength(160)] public string Duyuru { get; set; } = "";
    [Display(GroupName = A, Name = "Büyük başlık", Description = "*Yıldız* arasına yazılan kelime vurgu renginde görünür."), StringLength(120)] public string Baslik { get; set; } = "Güvenliğiniz *bizimle* güvende";
    [Display(GroupName = A, Name = "Başlık altı yazı"), DataType(DataType.MultilineText), StringLength(400)] public string AltBaslik { get; set; } = "Ev, iş yeri, site, okul, depo ve fabrikalar için kamera sistemleri. Ürünü alın ya da keşiften montaja kadar bize bırakın.";
    [Display(GroupName = A, Name = "Kapak fotoğrafı", Description = "Boşsa ziyaretçiyi takip eden 3B kamera görünür."), UIHint("gorsel")] public string KapakGorsel { get; set; } = "";
    [Display(GroupName = A, Name = "Bölüm sırası", Description = "İşareti kaldırılan bölüm ana sayfada görünmez. Oklarla sırasını değiştirin."), UIHint("bolumler"), StringLength(300)]
    public string BolumSirasi { get; set; } = "kampanyalar\nkategoriler\none-cikanlar\nizleme\nhizmetler\nindirimler\nyeni-urunler\nreferanslar\nrehber\nsorular";
    [Display(GroupName = A, Name = "Hizmetler", Prompt = "Hizmet|Açıklama"), UIHint("satirlar"), StringLength(3000)]
    public string Hizmetler { get; set; } = "Kamera montajı | Yerinize gelir, kamera noktalarını birlikte belirler ve cihazları takarız.\nKurulum | Kaydı ve telefonunuzdan izlemeyi ayarlar, kullanımını gösteririz.\nBakım | Kayıtları, diskleri ve bağlantıları belirli aralıklarla kontrol ederiz.\nToplu sistem kurulumu | Site, okul, depo ve fabrikalarda çok kameralı sistemleri kurarız.\nTeknik destek | Görüntü gelmiyor ya da kayıt durduysa arızayı bulur, parçayı değiştiririz.";
    [Display(GroupName = A, Name = "Referanslar", Description = "Boşsa bölüm görünmez. Yalnızca gerçek işlerinizi yazın.", Prompt = "Yer|Yapılan iş"), UIHint("satirlar"), StringLength(3000)] public string Referanslar { get; set; } = "";
    [Display(GroupName = A, Name = "Sık sorulan sorular", Prompt = "Soru|Cevap"), UIHint("satirlar"), StringLength(6000)]
    public string Sorular { get; set; } = "Ödemeyi nasıl yapıyorum? | Siparişten sonra banka hesabımız ve sipariş numaranız ekrana gelir. Havale ya da EFT ile gönderir, isterseniz dekontu aynı sayfadan yüklersiniz.\nÜrünü alıp montajı size yaptırabilir miyim? | Evet. Montaj sunulan ürünlerde sepete eklerken “Montaj da istiyorum” seçeneğini işaretleyin.\nKaç kameraya ihtiyacım var? | Giriş sayısına, açık alana ve görülmesi gereken noktalara bağlıdır. Keşif isteyin, yerinde birlikte belirleyelim.";

    // --- Satış
    [Display(GroupName = S, Name = "Sipariş alımı açık", Description = "Kapalıyken ürünler ve fiyatlar görünür, sipariş verilemez.")] public bool SiparisAcik { get; set; }
    [Display(GroupName = S, Name = "Dolar kuru (TL)", Description = "Dolar fiyatlı ürünlerin TL fiyatı buradan hesaplanır. Kaydedince hepsi güncellenir."), UIHint("para"), Range(1_00, 10_000_00, ErrorMessage = "Dolar kuru 1 ile 10.000 arasında olmalı.")] public long DolarKuru { get; set; } = 51_49;
    [Display(GroupName = S, Name = "Kâr oranı (%)", Description = "Dolar fiyatlı ürünlerde liste fiyatının üzerine eklenir. Sonra KDV eklenir."), Range(0, 500)] public int KarOrani { get; set; }
    [Display(GroupName = S, Name = "Kargo ücreti (TL)"), UIHint("para")] public long KargoUcreti { get; set; } = 0;
    [Display(GroupName = S, Name = "Ücretsiz kargo alt sınırı (TL)", Description = "0 ise ücretsiz kargo sınırı yoktur."), UIHint("para")] public long UcretsizKargo { get; set; } = 0;
    [Display(GroupName = S, Name = "Kargoya teslim süresi", Description = "Sözleşmede ve ürün sayfasında görünür."), StringLength(80)] public string TeslimSuresi { get; set; } = "1-3 iş günü";
    [Display(GroupName = S, Name = "Ödeme süresi (saat)", Description = "Bu sürede dekont yüklenmez ya da ödeme onaylanmazsa sipariş iptal olur, stok geri döner."), Range(1, 720)] public int OdemeSaati { get; set; } = 48;
    [Display(GroupName = S, Name = "Azalan stok uyarısı (adet)", Description = "Stok bu sayıya inince panelde uyarı çıkar."), Range(0, 1000)] public int AzStok { get; set; } = 3;

    // --- E-posta
    [Display(GroupName = E, Name = "Bildirim adresi", Description = "Yeni sipariş, dekont ve hizmet talepleri buraya gelir."), StringLength(120)] public string BildirimEposta { get; set; } = "";
    [Display(GroupName = E, Name = "SMTP sunucusu", Description = "Plesk'te genellikle mail.alanadiniz.com. Boşsa e-posta gönderilmez."), StringLength(120)] public string SmtpSunucu { get; set; } = "";
    [Display(GroupName = E, Name = "SMTP portu", Description = "465 (SSL) ya da 587 (STARTTLS)"), Range(1, 65535)] public int SmtpPort { get; set; } = 465;
    [Display(GroupName = E, Name = "Gönderen e-posta hesabı"), StringLength(120)] public string SmtpKullanici { get; set; } = "";
    /// <summary>Data Protection ile şifreli durur; sayfaya hiç yazılmaz.</summary>
    [Display(GroupName = E, Name = "E-posta şifresi", Description = "Kayıtlı şifre gösterilmez. Değiştirmeyecekseniz boş bırakın."), DataType(DataType.Password)] public string SmtpSifre { get; set; } = "";

    // --- Yayın ve Google
    [Display(GroupName = Y, Name = "Site ziyaretçilere kapalı", Description = "Açıkken ziyaretçiler “hazırlanıyor” sayfasını görür; siz panele girişliyken siteyi normal görürsünüz.")] public bool BakimModu { get; set; } = true;
    [Display(GroupName = Y, Name = "Site adresi", Description = "Örnek: https://alanadiniz.com. E-postalardaki bağlantılar için gerekir."), RegularExpression(@"^https?://[^/\s]+$", ErrorMessage = "Adres https://alanadiniz.com biçiminde olmalı, sonda / olmamalı.")] public string SiteAdresi { get; set; } = "";
    [Display(GroupName = Y, Name = "Google başlığı"), StringLength(70)] public string SeoBaslik { get; set; } = "";
    [Display(GroupName = Y, Name = "Google açıklaması"), DataType(DataType.MultilineText), StringLength(170)] public string SeoAciklama { get; set; } = "";
    [Display(GroupName = Y, Name = "Google doğrulama kodu", Description = "Search Console’un verdiği content değeri."), StringLength(120)] public string GoogleKodu { get; set; } = "";

    public static IEnumerable<(string Baslik, string Metin)> Satirlar(string s) =>
        s.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.Split('|', 2, StringSplitOptions.TrimEntries)).Select(p => (p[0], p.Length > 1 ? p[1] : ""));

    public string? WhatsAppBaglantisi(string? mesaj = null)
    {
        var n = new string(WhatsApp.Where(char.IsAsciiDigit).ToArray());
        if (n.Length < 10) return null;
        if (n.StartsWith("00")) n = n[2..];
        else if (n.StartsWith('0')) n = "9" + n;
        else if (n.Length == 10) n = "90" + n;
        return $"https://wa.me/{n}" + (mesaj is null ? "" : "?text=" + Uri.EscapeDataString(mesaj));
    }
}
