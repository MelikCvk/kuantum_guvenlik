using Dapper;
using Guvenlik.Models;

namespace Guvenlik.Services;

/// <summary>İlk açılışta kategoriler, siparişe kapalı örnek ürünler ve yasal metin taslakları. Bir kez çalışır.</summary>
public static class Baslangic
{
    public static void Ekle(Veritabani db, Katalog katalog, TimeProvider zaman)
    {
        using var b = db.Ac();
        if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Ayar WHERE Anahtar = 'baslangic'") > 0) return;

        (string Ad, string Ikon, string Aciklama)[] kategoriler =
        [
            ("IP Kamera", "dome", "Ağ kablosuyla çalışan yüksek çözünürlüklü kameralar"),
            ("AHD Kamera", "kamera", "Koaksiyel kabloyla çalışan kameralar"),
            ("Wi-Fi Kamera", "wifi", "Kablo çekmeden kurulan kameralar"),
            ("Bebek Kamerası", "bebek", "Odayı telefondan izleyin ve dinleyin"),
            ("Solar Kamera", "solar", "Elektrik olmayan yerler için güneş panelli"),
            ("Hazır Paketler", "paket", "Kamera, kayıt cihazı ve kablo bir arada"),
            ("Kayıt Cihazları", "kayit", "NVR, DVR ve kayıt diskleri"),
            ("Kablo ve Yedek Parça", "kablo", "Kablo, adaptör, konnektör ve bağlantı kutusu"),
        ];
        for (var i = 0; i < kategoriler.Length; i++)
            katalog.KategoriKaydet(new() { Ad = kategoriler[i].Ad, Ikon = kategoriler[i].Ikon, Aciklama = kategoriler[i].Aciklama, Sira = i + 1 });
        var k = katalog.Kategoriler(true).ToDictionary(x => x.Ikon, x => x.Id);

        void U(string ikon, string ad, long tl, string kisa, string ozellik, long? montaj = null, bool one = false) => katalog.Kaydet(new()
        {
            KategoriId = k[ikon], Ad = ad, Fiyat = tl * 100, KisaAciklama = kisa, Ozellikler = ozellik, MontajFiyat = montaj * 100, OneCikan = one, Stok = 10, Ornek = true,
            Aciklama = "Bu bir örnek üründür; fiyatı ve özellikleri gerçek değildir. Panelden düzenleyip kaydettiğinizde satışa açılır.",
        });
        U("kablo", "CAT6 kablo, 100 metre", 1500, "Dış mekâna uygun ağ kablosu", "Uzunluk: 100 m\nTür: CAT6");
        U("kablo", "12V 5A kamera adaptörü", 350, "Dört kameraya kadar besleme", "Çıkış: 12 V, 5 A");
        U("solar", "Güneş panelli dış mekân kamerası", 4200, "Bağ evi, şantiye ve tarla için", "Besleme: Güneş paneli ve pil\nBağlantı: 4G", 750);
        U("bebek", "Hareketli bebek kamerası", 1400, "Telefondan izleyin, konuşun", "Bağlantı: Wi-Fi\nSes: Çift yönlü");
        U("wifi", "Wi-Fi dış mekân kamerası", 1950, "Hareket algılayınca telefona bildirim", "Bağlantı: Wi-Fi\nKoruma: IP66", 500, true);
        U("kayit", "8 kanal PoE kayıt cihazı", 6500, "Kameraları tek kabloyla besler ve kaydeder", "Kanal: 8\nDisk yuvası: 1\nBesleme: PoE", 750, true);
        U("dome", "4 MP IP dome kamera", 1850, "Tavana takılan iç mekân kamerası", "Çözünürlük: 4 MP\nLens: 2.8 mm\nGece görüşü: 30 m\nKullanım: İç mekân", 600, true);
        U("kamera", "4 MP AHD bullet kamera", 2100, "Dış cephe için gece görüşlü kamera", "Çözünürlük: 4 MP\nLens: 3.6 mm\nGece görüşü: 40 m\nKoruma: IP67", 600, true);
        U("paket", "4 kameralı ev paketi", 14900, "4 kamera, kayıt cihazı, disk ve kablo", "Kamera: 4 adet, 4 MP\nKayıt: 8 kanal NVR\nDisk: 1 TB", 3500, true);

        var z = zaman.Ms();
        var sira = 0;
        foreach (var (slug, baslik, zorunlu, icerik) in Sayfalar)
            b.Execute("INSERT INTO Sayfa(Slug, Baslik, Icerik, Gorunur, Sira, Zorunlu, Guncelleme) VALUES(@slug, @baslik, @icerik, 1, @sira, @zorunlu, @z)", new { slug, baslik, icerik, sira = ++sira, zorunlu, z });
        b.Execute("INSERT INTO Ayar VALUES('baslangic', '1')");
    }

    /// <summary>Sayfa metinlerindeki {unvan} gibi yer tutucuları güncel ayarla doldurur.</summary>
    public static string Doldur(string metin, SiteAyari a)
    {
        foreach (var (ad, d) in new[] { ("{unvan}", a.Unvan.Length > 0 ? a.Unvan : a.SiteAdi), ("{site}", a.SiteAdi), ("{adres}", a.Adres.ReplaceLineEndings(" ")), ("{telefon}", a.Telefon), ("{eposta}", a.Eposta),
            ("{vergi}", a.Vergi), ("{mersis}", a.Mersis), ("{odeme-suresi}", a.OdemeSaati + " saat"), ("{teslim-suresi}", a.TeslimSuresi), ("{bolge}", a.HizmetBolgesi) })
            metin = metin.Replace(ad, d);
        return metin;
    }

    private static readonly (string, string, bool, string)[] Sayfalar =
    [
        ("hakkimizda", "Hakkımızda", false, """
            {site}, güvenlik kamerası, kayıt cihazı ve yedek parça satar; keşif, montaj ve servis hizmeti verir.

            ## Nasıl çalışıyoruz
            - İhtiyacı yerinde ya da telefonda dinleriz.
            - Gereken ürünleri ve montaj bedelini baştan söyleriz.
            - Kurulumdan sonra telefonunuzdan izlemeyi ayarlar, kullanımını gösteririz.
            """),
        ("on-bilgilendirme", "Ön Bilgilendirme Formu", true, """
            ## Satıcı
            Unvan: {unvan}
            Adres: {adres}
            Telefon: {telefon}
            E-posta: {eposta}
            Vergi dairesi ve numarası: {vergi}
            MERSİS: {mersis}

            ## Ürün ve fiyat
            Sipariş ettiğiniz ürünlerin adı, adedi, KDV dahil fiyatı, varsa montaj ve kargo bedeli sipariş özetinde gösterilir.

            ## Ödeme ve teslimat
            - Ödeme banka havalesi ya da EFT ile yapılır.
            - Ödeme {odeme-suresi} içinde ulaşmazsa sipariş iptal edilir.
            - Ürün, ödeme onaylandıktan sonra {teslim-suresi} içinde kargoya verilir. Teslimat yasal azami süre olan 30 günü aşmaz.

            ## Cayma hakkı
            Tüketiciler ürünü teslim aldıktan sonra 14 gün içinde gerekçe göstermeden cayabilir. Cayma bildirimi {eposta} adresine ya da {telefon} numarasına yapılabilir.

            ## Uyuşmazlık
            Şikâyet ve itirazlar için Tüketici Hakem Heyetlerine ve Tüketici Mahkemelerine başvurulabilir.
            """),
        ("mesafeli-satis-sozlesmesi", "Mesafeli Satış Sözleşmesi", true, """
            ## 1. Taraflar
            Satıcı: {unvan}, {adres}, {telefon}, {eposta}
            Alıcı: Sipariş formunda bilgileri yazılı kişi ya da kurum.

            ## 2. Konu
            Bu sözleşme, alıcının {site} üzerinden sipariş ettiği ürün ve hizmetlerin satışı ile teslimine ilişkin hak ve yükümlülükleri düzenler.

            ## 3. Bedel ve ödeme
            Bedel, sipariş özetindeki KDV dahil toplam tutardır. Ödeme banka havalesi ya da EFT ile, {odeme-suresi} içinde yapılır.

            ## 4. Teslimat
            Ürün, ödeme onaylandıktan sonra {teslim-suresi} içinde kargoya verilir. Teslim süresi 30 günü geçemez.

            ## 5. Montaj
            Montaj bedeli ödenen siparişlerde montaj tarihi alıcıyla birlikte belirlenir. Hizmet bölgesi: {bolge}

            ## 6. Cayma hakkı
            Tüketici, ürünü teslim aldığı tarihten itibaren 14 gün içinde cayma hakkını kullanabilir. Alıcının isteğine göre hazırlanan ürünler ile onayıyla ifasına başlanan hizmetlerde mevzuattaki istisnalar geçerlidir.

            ## 7. Uyuşmazlık
            Uyuşmazlıklarda Tüketici Hakem Heyetleri ve Tüketici Mahkemeleri yetkilidir.
            """),
        ("iptal-ve-iade", "İptal ve İade", true, """
            ## İptal
            Kargoya verilmeyen siparişinizi {telefon} numarasını arayarak iptal edebilirsiniz.

            ## İade
            Ürünü teslim aldıktan sonra 14 gün içinde iade talebinde bulunabilirsiniz. Talebinizi {eposta} adresine sipariş numaranızla yazın.

            ## Geri ödeme
            Ödemeniz, yasal süresi içinde bildirdiğiniz IBAN'a havale edilir.
            """),
        ("kvkk", "KVKK Aydınlatma Metni", true, """
            Veri sorumlusu {unvan} olarak kişisel verilerinizi 6698 sayılı Kanun kapsamında işleriz.

            ## İşlenen veriler
            Ad soyad, telefon, e-posta, adres, fatura bilgileri, sipariş ve talep içeriği, yüklediğiniz dekont ve fotoğraflar.

            ## Amaç ve hukuki sebep
            Siparişi hazırlamak, teslim etmek, montaj ve servis vermek, fatura düzenlemek ve yasal yükümlülükleri yerine getirmek. İşleme; sözleşmenin kurulması ve ifası ile hukuki yükümlülük sebeplerine dayanır.

            ## Aktarım
            Veriler; teslimat için kargo firmasıyla, yasal zorunluluk halinde yetkili kurumlarla paylaşılır.

            ## Haklarınız
            Kanunun 11. maddesindeki haklarınız için {eposta} adresine yazabilirsiniz.
            """),
        ("cerezler", "Gizlilik ve Çerezler", true, """
            Bu site yalnızca çalışması için gereken çerezleri kullanır. Reklam ya da izleme çerezi yoktur.

            ## Kullanılan çerezler
            - sepet: Sepetinizdeki ürünleri 30 gün hatırlar.
            - Güvenlik çerezi: Formların sizin tarafınızdan gönderildiğini doğrular.
            """),
    ];
}
