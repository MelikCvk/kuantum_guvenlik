using System.IO.Compression;
using System.Text.Json;
using Dapper;
using Guvenlik.Models;
using Guvenlik.Services;
using Xunit;

namespace Guvenlik.Testler;

/// <summary>Aktarım pahalı olduğu için sınıfta bir kez yapılır; denemeler farklı ürünleri değiştirir.</summary>
public sealed class PaketOrtami : IDisposable
{
    public readonly Ortam O = new(); public readonly int Eklenen;
    public PaketOrtami() => Eklenen = Aktar();
    public int Aktar() => UrunPaketi.Ekle(O.Db, O.Katalog, O.Yollar, O.Ayar);
    public Urun U(string kod) => O.Katalog.KoduIle(kod)!;
    public void Dispose() => O.Dispose();
}

public class UrunPaketiTestleri(PaketOrtami p) : IClassFixture<PaketOrtami>
{
    [Fact]
    public void Butun_urunler_kendi_fotografiyla_gelir_ve_ikinci_kez_eklenmez()
    {
        Assert.Equal(366, p.Eklenen); Assert.Equal(0, p.Aktar());
        using var zip = new ZipArchive(typeof(UrunPaketi).Assembly.GetManifestResourceStream("dahua-2023.zip")!);
        using var j = JsonDocument.Parse(zip.GetEntry("urunler.json")!.Open());
        foreach (var k in j.RootElement.EnumerateArray())
        {
            var u = p.U(k.GetProperty("Kod").GetString()!); Assert.Equal(k.GetProperty("Kategori").GetString(), u.KategoriAd); Assert.Contains(u.Ikon, Pages.Yonetim.KategorilerModel.Cizimler.Keys);
            using var z = zip.GetEntry(k.GetProperty("No").GetInt32() + ".webp")!.Open(); using var m = new MemoryStream(); z.CopyTo(m);
            var (yol, tur) = new DosyaDeposu(p.O.Yollar).Bul(Assert.Single(u.GorselListesi), false)!.Value;
            Assert.Equal("image/webp", tur); Assert.Equal(m.ToArray(), File.ReadAllBytes(yol));
        }
    }

    [Theory, InlineData("IPC-HDW1230T-AS-S4", 97_00, 5993_00), InlineData("SD4E425GB-HNR-A-PV1", 1026_00, 63394_00), InlineData("PFA12A", 3_00, 185_00), InlineData("ARD323-W2 Standart", 36_00, 2224_00)]
    public void Dolar_fiyati_kur_ve_kdv_ile_tl_olur(string kod, long dolar, long tl) => Assert.Equal((dolar, tl, false), (p.U(kod).DolarFiyat!.Value, Katalog.TlFiyat(dolar, 20, new()), p.U(kod).FiyatSor));

    [Fact]
    public void Fiyat_sorunuz_urunu_siparis_edilemez_ve_fiyat_suzgecine_girmez()
    {
        var u = p.U("NVR608H-32-XI"); u.Stok = 5; p.O.Katalog.Kaydet(u); Assert.True(p.O.Katalog.Bul(u.Id)!.FiyatSor);
        Assert.NotNull(p.O.Ver(u.Id, 1, u.Fiyat + 100_00).Hata); Assert.NotNull(p.O.Ver(u.Id, 1, 100_00).Hata); Assert.Equal(5, p.O.Stok(u.Id));
        Assert.Equal(1, p.O.Katalog.Listele(new("NVR608H-32-XI")).Toplam); Assert.Equal(0, p.O.Katalog.Listele(new("NVR608H-32-XI", EnCok: 1_000_000_00)).Toplam); Assert.Equal(0, p.O.Katalog.Listele(new("NVR608H-32-XI", EnAz: 0)).Toplam);
        Assert.False(p.O.Katalog.Listele(new(Sirala: "ucuz")).Urunler[0].FiyatSor);
    }

    [Fact]
    public void Site_bos_kategoriyi_gostermez()
    {
        p.O.Katalog.KategoriKaydet(new() { Ad = "Boş" });
        Assert.Contains(p.O.Katalog.Kategoriler(true), k => k.Ad == "Boş"); Assert.DoesNotContain(p.O.Katalog.Kategoriler(), k => k.UrunSayisi == 0);
    }
}

public class FiyatTestleri : IDisposable
{
    private readonly Ortam _o = new();
    public void Dispose() => _o.Dispose();
    private Urun Dolarli(string kod, long sent) { var u = new Urun { KategoriId = _o.Kat, Ad = kod, StokKodu = kod, DolarFiyat = sent, Fiyat = Katalog.TlFiyat(sent, 20, _o.Ayar), Stok = 3 }; _o.Katalog.Kaydet(u); return u; }

    [Fact]
    public void Kur_ve_kar_degisince_yalniz_dolar_fiyatlilar_degisir()
    {
        var d = Dolarli("A", 100_00); var tl = _o.Urun(1000_00); _o.Ayar.DolarKuru = 60_00; _o.Ayar.KarOrani = 25;
        Assert.Equal(1, _o.Katalog.KuruUygula(_o.Ayar)); Assert.Equal((9000_00, 1000_00), (_o.Katalog.Bul(d.Id)!.Fiyat, _o.Katalog.Bul(tl.Id)!.Fiyat));
    }

    [Fact]
    public void Toplu_zam_kur_guncellenince_kaybolmaz()
    {
        var d = Dolarli("A", 100_00); _o.Ayar.DolarKuru = 50_00;
        Assert.Equal(1, _o.Katalog.TopluFiyat(null, "", 10, _o.Ayar)); Assert.Equal((110_00, 6600_00), (_o.Katalog.Bul(d.Id)!.DolarFiyat, _o.Katalog.Bul(d.Id)!.Fiyat));
        _o.Katalog.KuruUygula(_o.Ayar); Assert.Equal(6600_00, _o.Katalog.Bul(d.Id)!.Fiyat);
    }

    [Fact]
    public void Toplu_indirim_onizlemeyle_ayni_cift_uygulanmaz_ve_geri_alinir()
    {
        var d = Dolarli("A", 97_50); var tl = _o.Urun(1000_00); var elle = _o.Urun(500_00); var sec = _o.Urun(); var sor = _o.Urun(); sor.FiyatSor = true; _o.Katalog.Kaydet(sor, 5);
        _o.Katalog.SecenekleriKaydet(sec.Id, [(new() { Ad = "2 MP", Fiyat = 900_00, Stok = 1 }, 0), (new() { Ad = "4 MP", Fiyat = 1500_00, Stok = 1 }, 0)]);
        string Hal() => JsonSerializer.Serialize(new[] { d.Id, tl.Id, sec.Id, sor.Id }.Select(i => _o.Katalog.Bul(i)));
        long F(long id) => _o.Katalog.Bul(id)!.Fiyat;
        var once = Hal(); var on = _o.Katalog.TopluFiyatOnizle(null, "", -67, _o.Ayar); Assert.Equal(once, Hal()); Assert.Equal(4, on.Count);
        Assert.Equal(4, _o.Katalog.TopluFiyat(null, "", -67, _o.Ayar, "x", "%67 indirim", 0));
        Assert.All(on, x => Assert.Equal((x.YeniFiyat, x.YeniDolar), (F(x.Id), _o.Katalog.Bul(x.Id)!.DolarFiyat)));
        Assert.Equal((330_00, 297_00, 32_18), (F(tl.Id), F(sec.Id), _o.Katalog.Bul(d.Id)!.DolarFiyat));
        Assert.Equal(-1, _o.Katalog.TopluFiyat(null, "", -67, _o.Ayar, "x", "%67 indirim", 0)); Assert.Equal(330_00, F(tl.Id)); // çift dokunma

        var islem = Assert.Single(_o.Katalog.TopluFiyatlar()); var e = _o.Katalog.Bul(elle.Id)!; e.Fiyat = 200_00; _o.Katalog.Kaydet(e, e.Stok);
        Assert.Equal((3, 1), _o.Katalog.TopluFiyatGeriAl(islem.Id, _o.Ayar)); Assert.Equal((once, 200_00), (Hal(), F(elle.Id)));
        Assert.Null(_o.Katalog.TopluFiyatGeriAl(islem.Id, _o.Ayar)); Assert.True(_o.Katalog.TopluFiyatlar()[0].GeriAlindi);
        Assert.Equal(-1, _o.Katalog.TopluFiyat(null, "", -67, _o.Ayar, "x", "", 0)); Assert.Equal(once, Hal());
    }

    [Fact]
    public void Toplu_islemler_sondan_basa_geri_alinir_kur_degisse_de_dogru_doner()
    {
        var d = Dolarli("A", 100_00); _o.Ayar.DolarKuru = 50_00;
        _o.Katalog.TopluFiyat(null, "", -50, _o.Ayar); _o.Katalog.TopluFiyat(null, "", 20, _o.Ayar); var l = _o.Katalog.TopluFiyatlar();
        Assert.Null(_o.Katalog.TopluFiyatGeriAl(l[1].Id, _o.Ayar)); Assert.Equal(60_00, _o.Katalog.Bul(d.Id)!.DolarFiyat);
        _o.Ayar.DolarKuru = 60_00; _o.Katalog.KuruUygula(_o.Ayar);
        Assert.Equal((1, 0), _o.Katalog.TopluFiyatGeriAl(l[0].Id, _o.Ayar)); Assert.Equal((1, 0), _o.Katalog.TopluFiyatGeriAl(l[1].Id, _o.Ayar));
        Assert.Equal((100_00, 7200_00), (_o.Katalog.Bul(d.Id)!.DolarFiyat, _o.Katalog.Bul(d.Id)!.Fiyat));
    }

    [Fact]
    public void Toplu_stok_secenekli_urune_dokunmaz()
    {
        var a = _o.Urun(); var b = _o.Urun(); _o.Katalog.SecenekleriKaydet(b.Id, [(new() { Ad = "2 MP", Fiyat = 1000_00, Stok = 2 }, 0)]);
        Assert.Equal(1, _o.Katalog.TopluStok(_o.Kat, "", 9)); Assert.Equal((9, 2), (_o.Stok(a.Id), _o.Stok(b.Id)));
    }

    [Fact]
    public void Excel_dolar_ve_sorunuz_fiyati_korur_ikisini_birden_kabul_etmez()
    {
        var d = Dolarli("A1", 97_50); var s = _o.Urun(); s.StokKodu = "B"; s.FiyatSor = true; _o.Katalog.Kaydet(s, 5); var t = _o.Urun(1234_00); t.StokKodu = "C"; _o.Katalog.Kaydet(t, 5);
        string Hal() => JsonSerializer.Serialize(new[] { d.Id, s.Id, t.Id }.Select(i => _o.Katalog.Bul(i)));
        var once = Hal(); var dosya = UrunExcel.Yaz(new[] { d.Id, s.Id, t.Id }.Select(i => _o.Katalog.Bul(i)!), _o.Katalog.Kategoriler(true));
        var (yeni, guncel, hata) = UrunExcel.Al(new MemoryStream(dosya), _o.Katalog, _o.Ayar); Assert.Empty(hata); Assert.Equal((0, 3), (yeni, guncel)); Assert.Equal(once, Hal());

        byte[] Degis(Action<ClosedXML.Excel.IXLWorksheet> f) { using var k = new ClosedXML.Excel.XLWorkbook(new MemoryStream(dosya)); f(k.Worksheets.First()); using var m = new MemoryStream(); k.SaveAs(m); return m.ToArray(); }
        Assert.Contains("yalnızca birini", Assert.Single(UrunExcel.Al(new MemoryStream(Degis(x => x.Cell(2, 5).Value = 5000)), _o.Katalog, _o.Ayar).Hatalar)); Assert.Equal(once, Hal());
        Assert.Empty(UrunExcel.Al(new MemoryStream(Degis(x => { x.Cell(2, 5).Value = 5000; x.Cell(2, 6).Value = ClosedXML.Excel.Blank.Value; x.Cell(3, 5).Value = 750; })), _o.Katalog, _o.Ayar).Hatalar);
        Assert.Equal((5000_00, null), (_o.Katalog.Bul(d.Id)!.Fiyat, _o.Katalog.Bul(d.Id)!.DolarFiyat)); Assert.Equal((750_00, false), (_o.Katalog.Bul(s.Id)!.Fiyat, _o.Katalog.Bul(s.Id)!.FiyatSor));
    }
}
