using Dapper;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Guvenlik.Testler;

public sealed class Ortam : IDisposable
{
    public readonly VeriYollari Yollar = new(Path.Combine(Path.GetTempPath(), "guvenlik-test-" + Guid.NewGuid().ToString("N")));
    public readonly FakeTimeProvider Zaman = new(new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero));
    public readonly Veritabani Db; public readonly Katalog Katalog; public readonly SiparisDeposu Siparisler;
    public readonly SiteAyari Ayar = new() { KargoUcreti = 100_00, UcretsizKargo = 5000_00 };
    public readonly long Kat;

    public Ortam()
    {
        Db = new(Yollar, Zaman); Db.Hazirla(); Katalog = new(Db); Siparisler = new(Db, Katalog, Zaman);
        Katalog.KategoriKaydet(new() { Ad = "Kameralar" }); Kat = Katalog.Kategoriler(true)[0].Id;
    }

    public Urun Urun(long fiyat = 1000_00, int stok = 5, long? montaj = null) { var u = new Urun { KategoriId = Kat, Ad = "IŞIKLI Şahin Kamera", Marka = "Örnek", Fiyat = fiyat, Stok = stok, MontajFiyat = montaj }; Katalog.Kaydet(u); return u; }
    public int Stok(long id) => Katalog.Bul(id)!.Stok;
    public (Siparis? Siparis, string? Hata, bool Yeni) Ver(long urun, int adet, long gorulen, string kod = "kod", bool montaj = false) =>
        Siparisler.Olustur(new() { AdSoyad = "Deneme Kişi", Telefon = "05321234567", Eposta = "a@b.co", Il = "Ankara", Ilce = "Çankaya", Adres = "Deneme adresi" }, [new(urun, adet, montaj)], gorulen, kod, Ayar);
    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Directory.Delete(Yollar.Kok, true); }
}

public class SiparisTestleri : IDisposable
{
    private readonly Ortam _o = new();
    public void Dispose() => _o.Dispose();

    [Fact]
    public void Siparis_stogu_ayirir_ve_tutari_sunucuda_hesaplar()
    {
        var u = _o.Urun(montaj: 250_00);
        var (s, hata, yeni) = _o.Ver(u.Id, 2, 2600_00, montaj: true);
        Assert.Null(hata); Assert.True(yeni);
        Assert.Equal((2000_00, 500_00, 100_00, 2600_00), (s!.AraToplam, s.MontajToplam, s.Kargo, s.Toplam));
        Assert.Equal(3, _o.Stok(u.Id));
    }

    [Fact]
    public void Yanlis_tutar_ya_da_yetersiz_stok_hicbir_sey_yazmaz()
    {
        var u = _o.Urun();
        Assert.Contains("fiyat değişti", _o.Ver(u.Id, 1, 1_00).Hata);
        Assert.Contains("yeterli stok", _o.Ver(u.Id, 6, 6000_00).Hata);
        Assert.Equal(5, _o.Stok(u.Id)); Assert.Empty(_o.Siparisler.Listele(null, null, 1));
    }

    [Fact]
    public void Ornek_ve_gizli_urun_siparis_edilemez()
    {
        var u = _o.Urun(); u.Ornek = true; _o.Katalog.Kaydet(u, 5);
        Assert.NotNull(_o.Ver(u.Id, 1, 1100_00).Hata);
        u.Ornek = false; u.Aktif = false; _o.Katalog.Kaydet(u, 5);
        Assert.NotNull(_o.Ver(u.Id, 1, 1100_00).Hata);
    }

    [Fact]
    public void Cift_tiklama_tek_siparis_olusturur()
    {
        var u = _o.Urun();
        var a = _o.Ver(u.Id, 1, 1100_00); var b = _o.Ver(u.Id, 1, 1100_00);
        Assert.Equal(a.Siparis!.No, b.Siparis!.No); Assert.False(b.Yeni); Assert.Equal(4, _o.Stok(u.Id));
    }

    [Fact]
    public async Task Son_urunu_ayni_anda_isteyenlerden_yalniz_biri_alir()
    {
        var u = _o.Urun(stok: 1);
        var l = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => Task.Run(() => _o.Ver(u.Id, 1, 1100_00, "k" + i))));
        Assert.Single(l, x => x.Siparis is not null); Assert.Equal(0, _o.Stok(u.Id));
    }

    [Fact]
    public void Suresi_dolan_siparis_iptal_olur_stok_bir_kez_doner()
    {
        var u = _o.Urun(); var s = _o.Ver(u.Id, 2, 2100_00).Siparis!;
        _o.Zaman.Advance(TimeSpan.FromHours(47)); Assert.Empty(_o.Siparisler.SuresiDolanlariIptalEt());
        _o.Zaman.Advance(TimeSpan.FromHours(2)); Assert.Single(_o.Siparisler.SuresiDolanlariIptalEt());
        Assert.Empty(_o.Siparisler.SuresiDolanlariIptalEt());
        Assert.False(_o.Siparisler.DurumDegistir(s.Id, Durumlar.Iptal, "x"));
        Assert.Equal(5, _o.Stok(u.Id)); Assert.Equal(Durumlar.Iptal, _o.Siparisler.Bul(s.Id)!.Durum);
    }

    [Fact]
    public void Dekontlu_siparis_kendiliginden_iptal_olmaz_ve_onaylanmis_sayilmaz()
    {
        var u = _o.Urun(); var s = _o.Ver(u.Id, 1, 1100_00).Siparis!;
        Assert.True(_o.Siparisler.DekontEkle(s.Id, "a.pdf").Oldu);
        _o.Zaman.Advance(TimeSpan.FromDays(30)); Assert.Empty(_o.Siparisler.SuresiDolanlariIptalEt());
        Assert.Equal(Durumlar.Dekont, _o.Siparisler.Bul(s.Id)!.Durum); Assert.Equal(0, _o.Siparisler.Ozetle(3).BuAy);
        // Geçersiz dekont: müşteriye yeni süre tanınır
        Assert.True(_o.Siparisler.DurumDegistir(s.Id, Durumlar.Bekliyor, "x")); Assert.Empty(_o.Siparisler.SuresiDolanlariIptalEt());
        Assert.True(_o.Siparisler.DurumDegistir(s.Id, Durumlar.Onaylandi, "x")); Assert.False(_o.Siparisler.DekontEkle(s.Id, "b.pdf").Oldu);
        Assert.False(_o.Siparisler.DurumDegistir(s.Id, Durumlar.Bekliyor, "x"));
    }

    [Fact]
    public void Urun_kaydi_arada_satilan_stogu_ezmez()
    {
        var u = _o.Urun(); _o.Ver(u.Id, 2, 2100_00);
        u.Stok = 15; _o.Katalog.Kaydet(u, eskiStok: 5); // panelde 5 görünürken 10 eklendi
        Assert.Equal(13, _o.Stok(u.Id));
    }

    [Fact]
    public void Ucretsiz_kargo_siniri_ve_toplu_fiyat()
    {
        var u = _o.Urun(); Assert.Equal(5000_00, _o.Ver(u.Id, 5, 5000_00).Siparis!.Toplam);
        Assert.Equal(1, _o.Katalog.TopluFiyat(null, "", 12.5m, new())); Assert.Equal(1125_00, _o.Katalog.Bul(u.Id)!.Fiyat);
    }

    [Theory, InlineData("ışıklı"), InlineData("ISIKLI sahin"), InlineData("ŞAHİN")]
    public void Arama_turkce_harfe_takilmaz(string ara) { _o.Urun(); Assert.Equal(1, _o.Katalog.Listele(new(ara)).Toplam); }
}

public class BicimTestleri
{
    [Theory, InlineData("1.250,50", 125050), InlineData("1250.5", 125050), InlineData("1.250", 125000), InlineData("1 250 TL", 125000), InlineData("12,5", 1250), InlineData("1.250.000", 125000000), InlineData("0", 0)]
    public void Kurus_okur(string s, long k) => Assert.Equal(k, Bicim.Kurus(s));
    [Theory, InlineData(""), InlineData("-5"), InlineData("abc"), InlineData("1,2,3"), InlineData("12.34.5")]
    public void Bozuk_tutari_reddeder(string s) => Assert.Null(Bicim.Kurus(s));
    [Fact] public void Kutu_ve_kurus_birbirini_tutar() { foreach (var k in new long[] { 100, 99999, 125050, 123456700 }) Assert.Equal(k, Bicim.Kurus(Bicim.Kutu(k))); }
    [Fact] public void Iban() { Assert.Equal("TR330006100519786457841326", Bicim.Iban("tr33 0006 1005 1978 6457 8413 26")); Assert.Null(Bicim.Iban("TR330006100519786457841327")); }
    [Theory, InlineData("0532 123 45 67"), InlineData("+90 532 123 45 67"), InlineData("5321234567")] public void Telefon(string s) => Assert.Equal("05321234567", Bicim.Telefon(s));
    [Fact] public void Metin_html_calistirmaz() => Assert.DoesNotContain("<script", Bicim.Html("## <script>x</script>\n- <script>\n<script>"));
    [Fact] public void Slug() => Assert.Equal("isikli-dis-mekan-kamerasi", Bicim.Slug("IŞIKLI Dış Mekân Kamerası!"));
    [Fact] public void Bozuk_sepet_cerezi() => Assert.Equal([new SepetKalemi(3, 2, true)], SepetCerezi.Coz("3-2-1.x-1-1.4-0-0.5--1-0.3-9-0"));
}
