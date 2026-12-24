using Dapper;
using Guvenlik.Models;

namespace Guvenlik.Services;

/// <summary>İlk açılışta kategoriler, rehber yazıları ve yasal metin taslakları. Bir kez çalışır.</summary>
public static class Baslangic
{
    /// <summary>İçinde ürün olmayan kategori sitede görünmez.</summary>
    internal static readonly (string Ad, string Ikon, string Aciklama)[] Kategoriler =
    [
        ("IP Dome Kamera", "dome", "Tavana ve duvara takılan, ağ kablosuyla çalışan kameralar"),
        ("IP Bullet Kamera", "kamera", "Dış cephe ve uzun mesafe için ağ kameraları"),
        ("HDCVI Kamera", "ikili", "Koaksiyel kabloyla çalışan kameralar"),
        ("Kayıt Cihazları", "kayit", "IP ve HDCVI kameralar için kayıt cihazları"),
        ("Speed Dome Kamera", "ptz", "Uzaktan dönen ve yakınlaştıran kameralar"),
        ("Alarm Sistemleri", "alarm", "Panel, dedektör, siren ve kumandalar"),
        ("Wi-Fi Kamera", "wifi", "Kablo çekmeden kurulan kameralar"),
        ("Solar ve 4G Kamera", "solar", "Elektrik ve internet olmayan yerler için"),
        ("Özel Kameralar", "ozel", "Fisheye, box, kişi sayma ve plaka okuma"),
        ("Switch ve Ağ", "switch", "PoE switch, uzatıcı ve aktarım cihazları"),
        ("Monitör ve Video Wall", "monitor", "İzleme ekranları ve ekran duvarı sistemleri"),
        ("Montaj ve Aksesuar", "montaj", "Braket, bağlantı kutusu, lens ve muhafaza"),
        ("Sunucular", "sunucu", "Çok kameralı sistemler için kayıt ve yönetim sunucuları"),
        ("Bebek Kamerası", "bebek", "Odayı telefondan izleyin ve dinleyin"),
        ("Hazır Paketler", "paket", "Kamera, kayıt cihazı ve kablo bir arada"),
        ("Kablo ve Yedek Parça", "kablo", "Kablo, adaptör ve konnektör"),
    ];

    public static void Ekle(Veritabani db, Katalog katalog, TimeProvider zaman)
    {
        using var b = db.Ac();
        if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Ayar WHERE Anahtar = 'baslangic'") > 0) return;

        foreach (var (k, i) in Kategoriler.Select((k, i) => (k, i)))
            katalog.KategoriKaydet(new() { Ad = k.Ad, Ikon = k.Ikon, Aciklama = k.Aciklama, Sira = i + 1 });

        var z = zaman.Ms();
        var sira = 0;
        foreach (var (slug, baslik, zorunlu, icerik) in Sayfalar)
            b.Execute("INSERT INTO Sayfa(Slug, Baslik, Icerik, Gorunur, Sira, Zorunlu, Guncelleme) VALUES(@slug, @baslik, @icerik, 1, @sira, @zorunlu, @z)", new { slug, baslik, icerik, sira = ++sira, zorunlu, z });
        foreach (var ((baslik, cizim, ozet, icerik), i) in Yazilar.Select((x, i) => (x, i)))
            b.Execute("INSERT INTO Yazi(Slug, Baslik, Ozet, Icerik, Cizim, Tarih) VALUES(@slug, @baslik, @ozet, @icerik, @cizim, @z)", new { slug = Bicim.Slug(baslik), baslik, ozet, icerik, cizim, z = z + i });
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

    private static readonly (string, string, string, string)[] Yazilar =
    [
        ("Kamerayı nereye takmalı?", "kamera", "Giriş, kasa ve depo için doğru yükseklik ve açı; komşuyu ve sokağı kayda almamak için dikkat edilecekler.", """
            Kameranın yeri, çoğu zaman çözünürlüğünden daha önemlidir. Yanlış yere takılan yüksek çözünürlüklü kamera yalnızca kafaların üstünü gösterir.

            ## Önce geçiş noktaları
            - Ana giriş ve arka kapı
            - Kasa ve ödeme alanı
            - Depo kapısı ve yükleme alanı
            - Otopark girişi

            ## Yükseklik ve ışık
            Yüz görmek istediğiniz yerde kamerayı çok yükseğe takmayın; 2,5 metre civarı hem yüzü gösterir hem de elle ulaşmayı zorlaştırır. Kamerayı doğrudan güneşe ya da vitrin ışığına çevirmeyin, görüntü karanlık çıkar.

            ## Başkalarının alanını çekmeyin
            Kamera yalnızca kendi alanınızı görmeli. Komşunun kapısını, penceresini ya da sokağın tamamını kaydetmek hukuki sorun doğurabilir. İş yerinde kamera olduğunu görünür bir yazıyla duyurun; soyunma odası ve tuvalet gibi yerlere kamera takılamaz.
            """),
        ("Kaç günlük kayıt için ne kadar disk gerekir?", "kayit", "Kamera sayısı ve görüntü ayarına göre disk hesabını kendiniz yapabilirsiniz.", """
            Kayıt süresi üç şeye bağlıdır: kamera sayısı, her kameranın saniyede ürettiği veri ve diskin boyutu.

            ## Kabaca hesap
            Saniyede 1 megabit veri üreten bir kamera, kesintisiz kayıtta günde yaklaşık 10,8 GB yer kaplar.

            - Saniyede 4 megabit üreten bir kamera günde yaklaşık 43 GB yazar.
            - Aynı ayarda dört kamera günde yaklaşık 173 GB yazar.
            - 2 TB disk bu dört kamerada yaklaşık 11 gün kayıt tutar.

            ## Süreyi uzatmanın yolları
            - Kesintisiz yerine hareket algılayınca kayıt yapın.
            - H.265 sıkıştırmasını destekleyen cihaz seçin.
            - Güvenlik kamerası için üretilmiş, sürekli yazmaya dayanıklı disk kullanın.

            Disk dolunca kayıt cihazı en eski görüntünün üzerine yazar. Bir olay yaşadıysanız görüntüyü beklemeden dışarı aktarın.
            """),
        ("IP kamera mı, AHD kamera mı?", "dome", "İki sistemin farkı, hangisinin size uygun olduğu ve mevcut kablonuzu kullanıp kullanamayacağınız.", """
            İki sistem de iyi görüntü verir. Seçimi genellikle binadaki kablo ve kamera sayısı belirler.

            ## IP kamera
            - Ağ kablosuyla çalışır. PoE destekleyen sistemde elektrik de aynı kablodan gider.
            - Daha yüksek çözünürlük ve gelişmiş hareket algılama seçenekleri bulunur.
            - Sonradan kamera eklemek kolaydır.

            ## AHD kamera
            - Koaksiyel kabloyla çalışır. Binada eski analog sistemin kablosu sağlamsa çoğu zaman yeniden kullanılabilir.
            - Az kameralı sistemlerde genellikle daha ekonomiktir.
            - Kameranın görüntü ve elektrik kablosu ayrıdır.

            ## Hangisini seçmeli?
            Yeni kablo çekilecekse IP sistem daha uzun ömürlü bir tercihtir. Eski kablolar duruyorsa önce sağlam olup olmadığına bakın; sağlamsa AHD bütçenizi korur. Emin değilseniz keşifte kablonuzu birlikte kontrol edelim.
            """),
    ];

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
            Ad soyad, telefon, e-posta, adres, fatura bilgileri, sipariş, teklif ve talep içeriği, yüklediğiniz dekont ve fotoğraflar, üye olduysanız hesap bilgileri, bildirimleri açtıysanız cihazınızın bildirim adresi.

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
            - kupon: Yazdığınız kupon kodunu 30 gün hatırlar.
            - Üyelik çerezi: Giriş yaptıysanız oturumunuzu 60 gün açık tutar.
            - Güvenlik çerezi: Formların sizin tarafınızdan gönderildiğini doğrular.
            """),
    ];
}
