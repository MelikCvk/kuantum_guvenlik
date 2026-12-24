using System.IO.Compression;
using System.Text.Json;
using Dapper;
using Guvenlik.Models;

namespace Guvenlik.Services;

/// <summary>
/// Uygulamanın içindeki Dahua fiyat listesini (366 ürün ve fotoğraf) ilk açılışta bir kez içe aktarır.
/// Aktarılan ürünler panelden eklenmiş gibidir; sonradan değişen ya da silinen ürüne bir daha dokunulmaz.
/// </summary>
public static class UrunPaketi
{
    public const string Isaret = "dahua-2023", StokIsareti = "stok-1000";
    /// <summary>Stok tek tek sayılmadığı için ürünler bu adetle satışa açılır.</summary>
    public const int AcilisStogu = 1000;

    /// <summary>Bir kez çalışır: bütün ürünlerin stoğunu açılış adedine getirir. Sonrası panelden yönetilir.</summary>
    public static int StokAc(Veritabani db, Katalog katalog)
    {
        using var b = db.Ac();
        if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Ayar WHERE Anahtar = @StokIsareti", new { StokIsareti }) > 0) return 0;
        var n = katalog.TopluStok(null, null, AcilisStogu);
        b.Execute("INSERT INTO Ayar VALUES(@StokIsareti, '1')", new { StokIsareti });
        return n;
    }

    private sealed record Kalem(int No, string Kod, string Ad, string Kategori, long? Dolar, string Kisa, string Ozellikler, string Aciklama, bool One);

    public static int Ekle(Veritabani db, Katalog katalog, VeriYollari yollar, SiteAyari ayar)
    {
        using (var b = db.Ac()) if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Ayar WHERE Anahtar = @Isaret", new { Isaret }) > 0) return 0;
        using var zip = new ZipArchive(typeof(UrunPaketi).Assembly.GetManifestResourceStream("dahua-2023.zip")!);
        List<Kalem> kalemler;
        using (var s = zip.GetEntry("urunler.json")!.Open()) kalemler = JsonSerializer.Deserialize<List<Kalem>>(s)!;
        // Eski sürümle açılmış veritabanında yeni kategoriler yoktur
        var eksik = kalemler.Select(k => k.Kategori).Distinct().Except(katalog.Kategoriler(true).Select(k => k.Ad)).ToHashSet();
        foreach (var (k, i) in Baslangic.Kategoriler.Select((k, i) => (k, i)).Where(x => eksik.Contains(x.k.Ad)))
            katalog.KategoriKaydet(new() { Ad = k.Ad, Ikon = k.Ikon, Aciklama = k.Aciklama, Sira = i + 1 });
        katalog.OrnekleriSil();
        var kategoriler = katalog.Kategoriler(true).DistinctBy(k => k.Ad).ToDictionary(k => k.Ad, k => k.Id);
        Directory.CreateDirectory(yollar.GorselKlasoru);

        var liste = new List<(Urun, int)>();
        // Sitede yeni kayıt önde durur; listedeki sıra korunsun diye sondan başa eklenir
        foreach (var k in kalemler.OrderByDescending(k => k.No))
        {
            if (katalog.KoduIle(k.Kod) is not null) continue;
            // Ad sabit olduğu için yarıda kalan aktarım yeniden çalışınca artık dosya bırakmaz
            var gorsel = $"dahua2023q4urun{k.No:D9}.webp";
            zip.GetEntry($"{k.No}.webp")!.ExtractToFile(Path.Combine(yollar.GorselKlasoru, gorsel), true);
            liste.Add((new()
            {
                KategoriId = kategoriler[k.Kategori], Ad = k.Ad, Marka = "Dahua", StokKodu = k.Kod, KisaAciklama = k.Kisa, Ozellikler = k.Ozellikler, Aciklama = k.Aciklama, OneCikan = k.One, Gorseller = gorsel,
                DolarFiyat = k.Dolar, FiyatSor = k.Dolar is null, Fiyat = k.Dolar is { } d ? Katalog.TlFiyat(d, 20, ayar) : 100,
            }, 0));
        }
        katalog.HepsiniKaydet(liste, Isaret);
        return liste.Count;
    }
}
