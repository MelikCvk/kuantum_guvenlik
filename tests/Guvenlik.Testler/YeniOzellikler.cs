using System.Text;
using Dapper;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Guvenlik.Testler;

public class SecenekVeKuponTestleri : IDisposable
{
    private readonly Ortam _o = new();
    private readonly KuponDeposu _k;
    public SecenekVeKuponTestleri() => _k = new(_o.Db, _o.Zaman);
    public void Dispose() => _o.Dispose();

    private (Siparis? Siparis, string? Hata, bool Yeni) Ver(List<SepetKalemi> k, long gorulen, string kod, string kupon = "") =>
        _o.Siparisler.Olustur(new() { AdSoyad = "Deneme Kişi", Telefon = "05321234567", Eposta = "a@b.co", Il = "Ankara", Ilce = "Çankaya", Adres = "Deneme adresi" }, k, gorulen, kod, _o.Ayar, kupon);

    private Urun Secenekli()
    {
        var u = _o.Urun();
        _o.Katalog.SecenekleriKaydet(u.Id, [(new Secenek { Ad = "2 MP", Fiyat = 900_00, Stok = 3 }, 0), (new Secenek { Ad = "4 MP", Fiyat = 1500_00, Stok = 1 }, 0)]);
        return _o.Katalog.Bul(u.Id)!;
    }

    [Fact]
    public void Secenek_kendi_fiyati_ve_stoguyla_satilir_iptalde_stogu_doner()
    {
        var u = Secenekli(); var dort = u.Secenekler.Single(x => x.Ad == "4 MP");
        Assert.NotNull(Ver([new(u.Id, 1, false)], 1000_00, "a").Hata);                 // seçenek seçilmeden alınamaz
        Assert.NotNull(Ver([new(u.Id, 2, false, dort.Id)], 3100_00, "b").Hata);        // seçeneğin stoğu 1
        var s = Ver([new(u.Id, 1, false, dort.Id)], 1600_00, "c").Siparis!;
        Assert.Equal((1500_00, "4 MP"), (s.AraToplam, _o.Siparisler.Bul(s.Id)!.Satirlar[0].SecenekAd));
        Assert.Equal([3, 0], _o.Katalog.Bul(u.Id)!.Secenekler.OrderBy(x => x.Fiyat).Select(x => x.Stok));
        _o.Siparisler.DurumDegistir(s.Id, Durumlar.Iptal, "x");
        Assert.Equal([3, 1], _o.Katalog.Bul(u.Id)!.Secenekler.OrderBy(x => x.Fiyat).Select(x => x.Stok));
    }

    [Fact]
    public void Hic_stok_girilmemis_urun_azalan_sayilmaz_satilip_biten_sayilir()
    {
        var bos = _o.Urun(stok: 0); var biten = _o.Urun(stok: 1); _o.Urun(stok: 50);
        Assert.Equal(1, _o.Siparisler.Ozetle(3).AzalanStok);
        Assert.NotNull(Ver([new(biten.Id, 1, false)], 1100_00, "a").Siparis);
        Assert.Equal(1, _o.Siparisler.Ozetle(3).AzalanStok);
        Assert.Equal(biten.Id, Assert.Single(_o.Katalog.PanelSayfasi("", null, "azalan", 3, 1, 30).Liste).Id);
        var (l, toplam) = _o.Katalog.PanelSayfasi("isikli", _o.Kat, "", 3, 2, 2);
        Assert.Equal((3, bos.Id), (toplam, Assert.Single(l).Id)); Assert.Equal((3, 0, 1), _o.Katalog.Sayilar());
    }

    [Fact]
    public void Acilis_stogu_bir_kez_verilir_sonra_panelde_girilen_ezilmez()
    {
        var u = _o.Urun(stok: 0);
        Assert.Equal(1, UrunPaketi.StokAc(_o.Db, _o.Katalog)); Assert.Equal(1000, _o.Stok(u.Id));
        _o.Katalog.TopluStok(null, null, 4);
        Assert.Equal(0, UrunPaketi.StokAc(_o.Db, _o.Katalog)); Assert.Equal(4, _o.Stok(u.Id));
    }

    [Fact]
    public void Ana_sayfa_bolumlerinin_hepsi_ayarda_secilebilir() =>
        Assert.Equal(new SiteAyari().BolumSirasi.Split('\n').Order(), SiteAyari.AnaBolumler.Keys.Order());

    [Fact]
    public void Baska_urunun_secenegi_kabul_edilmez()
    {
        var u = Secenekli(); var v = _o.Urun(fiyat: 9000_00);
        Assert.NotNull(Ver([new(v.Id, 1, false, u.Secenekler[0].Id)], 1000_00, "a").Hata);
    }

    [Fact]
    public void Kupon_yalniz_urunden_duser_hakki_biter_iptalde_geri_gelir()
    {
        var u = _o.Urun(montaj: 200_00); Assert.True(_k.Kaydet(new() { Kod = "YAZ10", Yuzde = 10, Azami = 1 })); Assert.False(_k.Kaydet(new() { Kod = "YAZ10", Yuzde = 5 }));
        var s = Ver([new(u.Id, 1, true)], 1200_00, "a", "YAZ10").Siparis!;   // 1000 - 100 + 200 montaj + 100 kargo
        Assert.Equal((100_00, 1200_00), (s.Indirim, s.Toplam)); Assert.Equal(1, _k.Kodla("YAZ10")!.Kullanilan);
        Assert.Contains("hakkı dolmuş", Ver([new(u.Id, 1, false)], 1000_00, "b", "YAZ10").Hata); Assert.Equal(4, _o.Stok(u.Id));
        _o.Siparisler.DurumDegistir(s.Id, Durumlar.Iptal, "x"); Assert.Equal(0, _k.Kodla("YAZ10")!.Kullanilan);
    }

    [Fact]
    public async Task Tek_kullanimlik_kuponu_ayni_anda_yalniz_bir_siparis_alir()
    {
        var u = _o.Urun(stok: 50); _k.Kaydet(new() { Kod = "TEK", Tutar = 50_00, Azami = 1 });
        var l = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(() => Ver([new(u.Id, 1, false)], 1050_00, "k" + i, "TEK"))));
        Assert.Single(l, x => x.Siparis is not null); Assert.Equal(49, _o.Stok(u.Id));
    }

    [Fact]
    public void Kupon_sinirlari()
    {
        _k.Kaydet(new() { Kod = "A", Tutar = 500_00, EnAz = 1000_00, SonGun = "2027-01-10" });
        Assert.NotNull(_k.Dene("A", 999_99).Hata); Assert.Null(_k.Dene("A", 1000_00).Hata); Assert.NotNull(_k.Dene("YOK", 1).Hata);
        _o.Zaman.Advance(TimeSpan.FromDays(1)); Assert.Contains("süresi", _k.Dene("A", 1000_00).Hata);
        Assert.Equal(300_00, new Kupon { Tutar = 500_00 }.Indirim(300_00));   // indirim ürün tutarını aşmaz
        Assert.Equal("YAZ10", KuponDeposu.Normal(" yaz-10 "));
    }

    [Fact]
    public void Kampanya_yalniz_tarihleri_arasinda_gorunur()
    {
        var d = new KampanyaDeposu(_o.Db, _o.Zaman);
        d.Kaydet(new() { Baslik = "Yılbaşı", Baglanti = "/urunler", IlkGun = "2027-01-11", SonGun = "2027-01-11" });
        Assert.Empty(d.Gorunenler()); _o.Zaman.Advance(TimeSpan.FromDays(1)); Assert.Single(d.Gorunenler()); _o.Zaman.Advance(TimeSpan.FromDays(1)); Assert.Empty(d.Gorunenler());
    }
}

public class HesapTestleri : IDisposable
{
    private readonly Ortam _o = new();
    private readonly HesapDeposu _h; private readonly MusteriDeposu _m;
    public HesapTestleri()
    {
        _h = new(_o.Db, _o.Yollar, new EphemeralDataProtectionProvider(), _o.Zaman, NullLogger<HesapDeposu>.Instance); _m = new(_o.Db, _o.Zaman);
        _h.KurulumKoduHazirla(); Assert.Null(_h.Kur(File.ReadAllText(_o.Yollar.KurulumKoduDosyasi), "patron", "uzun-sifre-1"));
    }
    public void Dispose() => _o.Dispose();

    // RFC 6238 ek B, SHA-1 (son 6 hane)
    [Theory, InlineData(59, "287082"), InlineData(1111111109, "081804"), InlineData(1111111111, "050471"), InlineData(1234567890, "005924"), InlineData(2000000000, "279037"), InlineData(20000000000, "353130")]
    public void Totp_standarda_uyar(long saniye, string kod) => Assert.Equal(kod, Totp.Kod(Encoding.ASCII.GetBytes("12345678901234567890"), saniye / 30));
    [Fact] public void Base32_standarda_uyar() => Assert.Equal("MZXW6YTBOI", Totp.Base32(Encoding.ASCII.GetBytes("foobar")));

    [Fact]
    public void Ikinci_adimda_kod_ve_kurtarma_kodu_bir_kez_gecer()
    {
        var t = _h.TotpTaslagi(); var a = _h.TotpAnahtari(t)!; long Adim() => _o.Zaman.GetUtcNow().ToUnixTimeSeconds() / 30;
        Assert.Null(_h.TotpAc(1, t, "000000x")); var kurtarma = _h.TotpAc(1, t, Totp.Kod(a, Adim()))!; Assert.Equal(8, kurtarma.Length);
        Assert.False(_h.KodDogrula(_h.Bul(1)!, Totp.Kod(a, Adim())));       // kurulumda kullanılan kod tekrar geçmez
        _o.Zaman.Advance(TimeSpan.FromSeconds(30));
        Assert.True(_h.KodDogrula(_h.Bul(1)!, Totp.Kod(a, Adim()))); Assert.False(_h.KodDogrula(_h.Bul(1)!, Totp.Kod(a, Adim())));
        Assert.True(_h.KodDogrula(_h.Bul(1)!, kurtarma[2].ToLowerInvariant())); Assert.False(_h.KodDogrula(_h.Bul(1)!, kurtarma[2]));
        Assert.False(_h.KodDogrula(_h.Bul(1)!, ""));
    }

    [Fact]
    public void Son_yonetici_silinemez_ve_yetkisi_alinamaz()
    {
        Assert.NotNull(_h.Sil(1)); Assert.NotNull(_h.RolVer(1, Roller.Satis));
        Assert.Null(_h.Ekle("ikinci", "İkinci Kişi", Roller.Yonetici, "uzun-sifre-2")); Assert.NotNull(_h.Ekle("IKINCI", "", Roller.Satis, "uzun-sifre-3"));
        Assert.Null(_h.RolVer(1, Roller.Satis)); Assert.NotNull(_h.Sil(_h.Liste().Single(y => y.Rol == Roller.Yonetici).Id));
    }

    [Theory]
    [InlineData(Roller.Satis, "/yonetim/siparisler", true), InlineData(Roller.Satis, "/yonetim/ayarlar", false), InlineData(Roller.Satis, "/yonetim/urunler", false), InlineData(Roller.Satis, "/yonetim/ekip", false)]
    [InlineData(Roller.Icerik, "/yonetim/urun/5", true), InlineData(Roller.Icerik, "/yonetim/siparis/5", false), InlineData(Roller.Icerik, "/yonetim/dosya/x", false), InlineData(Roller.Icerik, "/yonetim", false)]
    [InlineData(Roller.Teknisyen, "/yonetim/takvim", true), InlineData(Roller.Teknisyen, "/yonetim/TALEPLER", false), InlineData(Roller.Teknisyen, "/yonetim/bankalar", false), InlineData(Roller.Teknisyen, "/yonetim/hesap", true)]
    [InlineData(Roller.Yonetici, "/yonetim/ekip", true), InlineData(null, "/yonetim/takvim", false), InlineData("uydurma", "/yonetim", false)]
    public void Rol_yalniz_kendi_sayfalarini_acar(string? rol, string yol, bool izin) => Assert.Equal(izin, Roller.Izinli(rol, yol));

    [Fact]
    public void Musteri_sifre_sifirlama_bir_saat_ve_bir_kez_gecerli()
    {
        var m = _m.Ekle("Ayşe Işık", "Ayse@Example.com", "eski-sifre-1")!;
        Assert.Null(_m.Ekle("Başka", "ayse@example.com", "baska-sifre-1")); Assert.NotNull(_m.Dogrula("AYSE@example.com", "eski-sifre-1")); Assert.Null(_m.Dogrula("yok@example.com", "eski-sifre-1"));
        var eski = _m.SifirlamaKodu(m.Id); var kod = _m.SifirlamaKodu(m.Id);
        Assert.Null(_m.KoduIle(eski)); Assert.Equal(m.Id, _m.KoduIle(kod)!.Id); Assert.Null(_m.KoduIle(null));
        _m.SifreDegistir(m.Id, "yeni-sifre-1"); Assert.Null(_m.KoduIle(kod)); Assert.Null(_m.Dogrula("ayse@example.com", "eski-sifre-1"));
        var son = _m.SifirlamaKodu(m.Id); _o.Zaman.Advance(TimeSpan.FromMinutes(61)); Assert.Null(_m.KoduIle(son));
    }

    [Fact]
    public void Hesap_silinince_siparis_kalir_bagi_kopar()
    {
        var m = _m.Ekle("Ayşe Işık", "a@b.co", "eski-sifre-1")!; var u = _o.Urun();
        var s = _o.Siparisler.Olustur(new() { MusteriId = m.Id, AdSoyad = "Ayşe Işık", Telefon = "05321234567", Eposta = "a@b.co", Il = "A", Ilce = "B", Adres = "C" }, [new(u.Id, 1, false)], 1100_00, "k", _o.Ayar).Siparis!;
        Assert.Single(_o.Siparisler.Musterinin(m.Id)); _m.Sil(m.Id); Assert.NotNull(_o.Siparisler.Bul(s.Id)); Assert.Null(_o.Siparisler.Bul(s.Id)!.MusteriId);
    }

    [Theory, InlineData("https://fcm.googleapis.com/fcm/send/x", true), InlineData("https://web.push.apple.com/x", true), InlineData("https://127.0.0.1/x", false), InlineData("http://fcm.googleapis.com/x", false), InlineData("https://googleapis.com.kotu.co/x", false), InlineData("https://kotugoogleapis.com/x", false)]
    public void Bildirim_yalniz_bilinen_servislere_gider(string uc, bool gecerli) => Assert.Equal(gecerli, Bildirici.Gecerli(new(uc, new string('a', 87), new string('b', 22))));
}

public class BelgeTestleri : IDisposable
{
    private readonly Ortam _o = new();
    public void Dispose() => _o.Dispose();

    [Fact]
    public void Excel_indirilip_degismeden_yuklenince_urun_ayni_kalir()
    {
        var u = _o.Urun(1234_56, 7, 0); u.StokKodu = "007"; u.EskiFiyat = 1500_00; u.Ozellikler = "Çözünürlük: 4 MP\nGece görüşü: 30 m"; _o.Katalog.Kaydet(u, 7);
        var once = System.Text.Json.JsonSerializer.Serialize(_o.Katalog.Bul(u.Id));
        var (yeni, guncel, hata) = UrunExcel.Al(new MemoryStream(UrunExcel.Yaz([_o.Katalog.Bul(u.Id)!], _o.Katalog.Kategoriler(true))), _o.Katalog, new());
        Assert.Empty(hata); Assert.Equal((0, 1), (yeni, guncel)); Assert.Equal(once, System.Text.Json.JsonSerializer.Serialize(_o.Katalog.Bul(u.Id)));
    }

    [Fact]
    public void Excelde_tek_hata_varsa_hicbir_urun_degismez()
    {
        Urun Y(string ad, string kat, long fiyat) => new() { Ad = ad, KategoriAd = kat, Fiyat = fiyat, Stok = 4 };
        var bozuk = UrunExcel.Yaz([Y("Yeni kamera", "Kameralar", 100_00), Y("Bozuk", "Olmayan", 100_00)], []);
        var (_, _, hata) = UrunExcel.Al(new MemoryStream(bozuk), _o.Katalog, new()); Assert.Contains("Satır 3", Assert.Single(hata)); Assert.Null(_o.Katalog.AdiIle("Yeni kamera"));
        var iyi = UrunExcel.Yaz([Y("Yeni kamera", "KAMERALAR", 100_00)], []);
        Assert.Equal(1, UrunExcel.Al(new MemoryStream(iyi), _o.Katalog, new()).Yeni); Assert.Equal((100_00, 4), (_o.Katalog.AdiIle("Yeni kamera")!.Fiyat, _o.Katalog.AdiIle("Yeni kamera")!.Stok));
        Assert.Single(UrunExcel.Al(new MemoryStream([1, 2, 3]), _o.Katalog, new()).Hatalar);
    }

    [Fact]
    public void Teklif_yalniz_gorulen_tutarla_suresi_icinde_ve_bir_kez_yanitlanir()
    {
        var d = new TeklifDeposu(_o.Db, _o.Zaman); List<TeklifKalemi> k = [new("Kamera", 4, 1000_00), new("Montaj", 1, 500_00)];
        long Yeni() => d.Kaydet(new() { AdSoyad = "Ali", SonGun = "2027-01-12", Iskonto = 500_00 }, k);
        var t = d.Bul(Yeni())!; Assert.Equal(4000_00, t.Toplam); Assert.Null(d.Ac(t.No, t.Anahtar)); Assert.False(d.Yanitla(t.Id, true, 4000_00));
        d.Gonderildi(t.Id); Assert.Null(d.Ac(t.No, "yanlis")); Assert.Null(d.Ac(t.No, null)); Assert.NotNull(d.Ac(t.No.ToLowerInvariant(), t.Anahtar));   // form adresleri küçük harfe çevrilir
        Assert.False(d.Yanitla(t.Id, true, 3999_00)); Assert.True(d.Yanitla(t.Id, true, 4000_00)); Assert.False(d.Yanitla(t.Id, false, 4000_00));
        t = d.Bul(t.Id)!; t.Iskonto = 0; d.Kaydet(t, k); Assert.Equal(4000_00, d.Bul(t.Id)!.Toplam);   // kabul edilen teklif değişmez
        var g = Yeni(); d.Gonderildi(g); _o.Zaman.Advance(TimeSpan.FromDays(3)); Assert.True(d.SuresiGecti(d.Bul(g)!)); Assert.False(d.Yanitla(g, true, 4000_00));
    }

    [Fact]
    public void Teklif_pdf_olusur()
    {
        var kalem = Enumerable.Range(1, 60).Select(i => new TeklifKalemi($"Işıklı güvenlik kamerası {i}, ĞÜŞİÖÇ", i, 1000_00)).ToList();
        var pdf = TeklifPdf.Olustur(new() { No = "K1", AdSoyad = "Şükrü Çağ", Kalemler = System.Text.Json.JsonSerializer.Serialize(kalem), Toplam = 1, SonGun = "2027-02-01", Olusturma = _o.Zaman.GetUtcNow().ToUnixTimeMilliseconds() }, new(), [], null);
        Assert.StartsWith("%PDF", Encoding.ASCII.GetString(pdf, 0, 8)); Assert.True(pdf.Length > 10_000);
    }

    [Fact]
    public void Teknisyen_yalniz_kendi_isini_gorur()
    {
        var u = _o.Urun(montaj: 0); var s = _o.Ver(u.Id, 1, 1100_00, montaj: true).Siparis!; var d = new TakvimDeposu(_o.Db); var g = new DateTime(2027, 1, 12);
        using (var b = _o.Db.Ac()) b.Execute("INSERT INTO Yonetici(Id, KullaniciAdi, SifreOzeti, Damga, Rol) VALUES(7,'usta','x','x','teknisyen')");
        _o.Siparisler.RandevuVer(s.Id, "2027-01-12T10:30", 7);
        Assert.Single(d.Isler(g, g.AddDays(1), null)); Assert.Single(d.Isler(g, g.AddDays(1), 7)); Assert.Empty(d.Isler(g, g.AddDays(1), 8)); Assert.Empty(d.Isler(g.AddDays(1), g.AddDays(2), 7)); Assert.Null(d.Bul("siparis", s.Id, 8));
        d.NotEkle("siparis", s.Id, "bir", false); d.NotEkle("siparis", s.Id, "iki", false); Assert.Equal("bir\niki", _o.Siparisler.Bul(s.Id)!.IcNot);
    }
}

public class SeoTestleri : IDisposable
{
    private readonly Ortam _o = new();
    public void Dispose() => _o.Dispose();

    [Fact]
    public void Urun_aciklamasi_markayi_ve_kodu_tasir_sinira_sigar_yarim_kalmaz()
    {
        var u = new Urun { Ad = "2 MP Dome Kamera IPC-X1", Marka = "Dahua", KisaAciklama = "30 m gece görüşü", Ozellikler = "Çözünürlük: 2 MP\nGece görüşü: 30 m\nKoruma sınıfı: IP67" };
        Assert.Equal("Dahua 2 MP Dome Kamera IPC-X1. 30 m gece görüşü. Çözünürlük: 2 MP. Koruma sınıfı: IP67. Fiyatını görün, havale ya da EFT ile sipariş verin.", Seo.UrunAciklama(u));
        u.KisaAciklama = string.Join(' ', Enumerable.Repeat("uzun", 80)); Assert.InRange(Seo.UrunAciklama(u).Length, 30, 158);
        u.Marka = "ip"; Assert.Equal(u.Ad, Seo.UrunAdi(u));
        Assert.Null(Seo.Urun(new() { FiyatSor = true }, "https://a.b"));
    }

    [Fact]
    public void Kategori_metni_bir_kez_ve_yalniz_bos_olana_yazilir()
    {
        _o.Katalog.KategoriKaydet(new() { Ad = "IP Dome Kamera" }); _o.Katalog.KategoriKaydet(new() { Ad = "Sunucular", Metin = "Benim yazım" });
        Kategori K(string s) => _o.Katalog.Kategoriler(true).Single(k => k.Slug == s);
        Assert.Equal(1, Seo.MetinleriEkle(_o.Db)); Assert.Contains("PoE", K("ip-dome-kamera").Metin); Assert.Equal("Benim yazım", K("sunucular").Metin);
        var k = K("ip-dome-kamera"); k.Metin = ""; _o.Katalog.KategoriKaydet(k); Assert.Equal(0, Seo.MetinleriEkle(_o.Db)); Assert.Equal("", K("ip-dome-kamera").Metin);
    }

    [Fact]
    public void Bolge_yalniz_bosken_bir_kez_yazilir_ve_basliga_girer()
    {
        var ayarlar = new AyarDeposu(_o.Db, new EphemeralDataProtectionProvider());
        Assert.True(Seo.BolgeEkle(_o.Db, ayarlar)); var a = ayarlar.Oku(); Assert.Equal("İstanbul", a.HizmetBolgesi);
        a.SiteAdi = "Kuantum Güvenlik"; Assert.Equal("İstanbul Güvenlik Kamerası ve Alarm Sistemleri | Kuantum Güvenlik", Seo.AnaBaslik(a)); Assert.EndsWith("Hizmet bölgesi: İstanbul.", Seo.AnaAciklama(a));
        a.HizmetBolgesi = ""; ayarlar.Yaz(a); Assert.False(Seo.BolgeEkle(_o.Db, ayarlar)); Assert.Equal("", ayarlar.Oku().HizmetBolgesi); Assert.EndsWith("bize bırakın.", Seo.AnaAciklama(a));
        a.HizmetBolgesi = "Ankara ve ilçeleri"; Assert.StartsWith("Güvenlik", Seo.AnaBaslik(a));
    }

    [Fact]
    public void Veri_etiketi_kacis_yapar_ve_adres_yoksa_yerel_isletme_demez()
    {
        var a = new SiteAyari { Adres = "", SiteAdi = "</script><b>" };
        string M(SiteAyari x) { using var w = new StringWriter(); Seo.Veri(Seo.Firma(x, "https://a.b")).WriteTo(w, System.Text.Encodings.Web.HtmlEncoder.Default); return w.ToString(); }
        Assert.StartsWith("<script type=\"application/ld+json\">", M(a)); Assert.DoesNotContain("<b>", M(a)); Assert.Contains("\"Organization\"", M(a)); Assert.DoesNotContain("LocalBusiness", M(a));
        a.Adres = "Deneme Sokak 1"; Assert.Contains("LocalBusiness", M(a));
    }
}
