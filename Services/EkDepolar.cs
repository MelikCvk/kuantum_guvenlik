using System.Security.Cryptography;
using System.Text.Json;
using Dapper;
using Guvenlik.Models;

namespace Guvenlik.Services;

public sealed class KuponDeposu(Veritabani db, TimeProvider zaman)
{
    public static string Normal(string? kod) => new((kod ?? "").Trim().ToUpperInvariant().Where(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9').Take(30).ToArray());

    public List<Kupon> Liste() { using var b = db.Ac(); return b.Query<Kupon>("SELECT * FROM Kupon ORDER BY Aktif DESC, Id DESC").ToList(); }
    public Kupon? Kodla(string kod) { using var b = db.Ac(); return b.QueryFirstOrDefault<Kupon>("SELECT * FROM Kupon WHERE Kod = @kod", new { kod }); }

    /// <summary>Kupon bu sepette geçerliyse kendisi, değilse nedeni.</summary>
    public (Kupon? Kupon, string? Hata) Dene(string kod, long araToplam)
    {
        if (kod.Length == 0) return (null, null);
        var k = Kodla(kod);
        var hata = k is null ? "Bu kupon geçerli değil." : k.Engel(araToplam, Saat.Gun(zaman.Ms()));
        return hata is null ? (k, null) : (null, hata);
    }

    /// <summary>Kod başka kuponda varsa false.</summary>
    public bool Kaydet(Kupon k)
    {
        using var b = db.Ac();
        if (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Kupon WHERE Kod = @Kod AND Id <> @Id", k) > 0) return false;
        b.Execute(k.Id == 0 ? "INSERT INTO Kupon(Kod, Yuzde, Tutar, EnAz, SonGun, Azami, Aktif) VALUES(@Kod, @Yuzde, @Tutar, @EnAz, @SonGun, @Azami, @Aktif)"
            : "UPDATE Kupon SET Kod=@Kod, Yuzde=@Yuzde, Tutar=@Tutar, EnAz=@EnAz, SonGun=@SonGun, Azami=@Azami, Aktif=@Aktif WHERE Id=@Id", k);
        return true;
    }
    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Kupon WHERE Id = @id", new { id }); }
}

public sealed class YaziDeposu(Veritabani db, TimeProvider zaman)
{
    public List<Yazi> Liste(bool hepsi = false, int adet = 200) { using var b = db.Ac(); return b.Query<Yazi>("SELECT * FROM Yazi WHERE Yayinda = 1 OR @hepsi ORDER BY Tarih DESC, Id DESC LIMIT @adet", new { hepsi, adet }).ToList(); }
    public Yazi? Slugla(string slug) { using var b = db.Ac(); return b.QueryFirstOrDefault<Yazi>("SELECT * FROM Yazi WHERE Slug = @slug AND Yayinda = 1", new { slug }); }
    public Yazi? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Yazi>("SELECT * FROM Yazi WHERE Id = @id", new { id }); }

    public long Kaydet(Yazi y)
    {
        using var b = db.Ac(); using var t = b.BeginTransaction();
        if (y.Tarih == 0) y.Tarih = zaman.Ms();
        // Yayınlanmış yazının adresi başlık değişse de aynı kalır
        if (y.Slug.Length == 0) y.Slug = Katalog.BosSlug(b, t, "Yazi", Bicim.Slug(y.Baslik), y.Id);
        if (y.Id == 0) y.Id = b.ExecuteScalar<long>("INSERT INTO Yazi(Slug, Baslik, Ozet, Icerik, Kapak, Cizim, Yayinda, Tarih) VALUES(@Slug, @Baslik, @Ozet, @Icerik, @Kapak, @Cizim, @Yayinda, @Tarih) RETURNING Id", y, t);
        else b.Execute("UPDATE Yazi SET Baslik=@Baslik, Ozet=@Ozet, Icerik=@Icerik, Kapak=@Kapak, Cizim=@Cizim, Yayinda=@Yayinda WHERE Id=@Id", y, t);
        t.Commit();
        return y.Id;
    }
    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Yazi WHERE Id = @id", new { id }); }
}

public sealed class KampanyaDeposu(Veritabani db, TimeProvider zaman)
{
    public List<Kampanya> Hepsi() { using var b = db.Ac(); return b.Query<Kampanya>("SELECT * FROM Kampanya ORDER BY Sira, Id").ToList(); }
    public List<Kampanya> Gorunenler() { var g = Saat.Gun(zaman.Ms()); return Hepsi().Where(k => k.Aktif && (k.IlkGun == "" || string.CompareOrdinal(k.IlkGun, g) <= 0) && (k.SonGun == "" || string.CompareOrdinal(g, k.SonGun) <= 0)).ToList(); }
    public Kampanya? Bul(long id) => Hepsi().Find(k => k.Id == id);
    public void Kaydet(Kampanya k)
    {
        using var b = db.Ac();
        b.Execute(k.Id == 0 ? "INSERT INTO Kampanya(Baslik, Metin, Dugme, Baglanti, Gorsel, IlkGun, SonGun, Sira, Aktif) VALUES(@Baslik, @Metin, @Dugme, @Baglanti, @Gorsel, @IlkGun, @SonGun, @Sira, @Aktif)"
            : "UPDATE Kampanya SET Baslik=@Baslik, Metin=@Metin, Dugme=@Dugme, Baglanti=@Baglanti, Gorsel=@Gorsel, IlkGun=@IlkGun, SonGun=@SonGun, Sira=@Sira, Aktif=@Aktif WHERE Id=@Id", k);
    }
    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Kampanya WHERE Id = @id", new { id }); }
}

public sealed class TeklifDeposu(Veritabani db, TimeProvider zaman)
{
    public List<Teklif> Liste() { using var b = db.Ac(); return b.Query<Teklif>("SELECT * FROM Teklif ORDER BY Id DESC LIMIT 300").ToList(); }
    public Teklif? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Teklif>("SELECT * FROM Teklif WHERE Id = @id", new { id }); }
    public Teklif? NoIle(string no) { using var b = db.Ac(); return b.QueryFirstOrDefault<Teklif>("SELECT * FROM Teklif WHERE No = @no COLLATE NOCASE", new { no }); }
    /// <summary>Müşteri tarafı: taslak görünmez, numara yanında gizli anahtar gerekir.</summary>
    public Teklif? Ac(string no, string? anahtar)
    {
        using var b = db.Ac();
        return b.QueryFirstOrDefault<Teklif>("SELECT * FROM Teklif WHERE No = @no COLLATE NOCASE AND Durum <> 'taslak'", new { no }) is { } t && Anahtar.EsitMi(t.Anahtar, anahtar) ? t : null;
    }

    public long Kaydet(Teklif t, List<TeklifKalemi> kalemler)
    {
        t.Kalemler = JsonSerializer.Serialize(kalemler);
        t.Toplam = kalemler.Sum(k => k.Fiyat * k.Adet) - t.Iskonto;
        using var b = db.Ac();
        if (t.Id > 0)
        {
            // Yanıtlanmış teklif değişmez; müşterinin gördüğü tutar kayıtta kalır
            b.Execute("UPDATE Teklif SET AdSoyad=@AdSoyad, Unvan=@Unvan, Telefon=@Telefon, Eposta=@Eposta, Adres=@Adres, Baslik=@Baslik, Kalemler=@Kalemler, Iskonto=@Iskonto, Toplam=@Toplam, Notlar=@Notlar, SonGun=@SonGun WHERE Id=@Id AND Durum IN ('taslak','gonderildi')", t);
            return t.Id;
        }
        t.Olusturma = zaman.Ms(); t.Anahtar = Anahtar.Uret(24);
        do t.No = "K" + Saat.Yerel(t.Olusturma).ToString("yyMMdd") + RandomNumberGenerator.GetInt32(1000, 10000);
        while (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Teklif WHERE No = @No", t) > 0);
        return b.ExecuteScalar<long>("""
            INSERT INTO Teklif(No, Anahtar, Durum, AdSoyad, Unvan, Telefon, Eposta, Adres, Baslik, Kalemler, Iskonto, Toplam, Notlar, SonGun, TalepId, Olusturma)
            VALUES(@No, @Anahtar, 'taslak', @AdSoyad, @Unvan, @Telefon, @Eposta, @Adres, @Baslik, @Kalemler, @Iskonto, @Toplam, @Notlar, @SonGun, @TalepId, @Olusturma) RETURNING Id
            """, t);
    }

    public void Gonderildi(long id) { using var b = db.Ac(); b.Execute("UPDATE Teklif SET Durum = 'gonderildi' WHERE Id = @id AND Durum = 'taslak'", new { id }); }
    public bool SuresiGecti(Teklif t) => string.CompareOrdinal(Saat.Gun(zaman.Ms()), t.SonGun) > 0;
    /// <summary>Müşterinin gördüğü toplam bu arada değiştiyse kabul edilmez.</summary>
    public bool Yanitla(long id, bool kabul, long gorulenToplam)
    {
        using var b = db.Ac();
        return b.Execute("UPDATE Teklif SET Durum = @d, Yanit = @z WHERE Id = @id AND Durum = 'gonderildi' AND Toplam = @gorulenToplam AND SonGun >= @bugun",
            new { id, d = kabul ? "kabul" : "red", z = zaman.Ms(), gorulenToplam, bugun = Saat.Gun(zaman.Ms()) }) > 0;
    }
    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Teklif WHERE Id = @id", new { id }); }
}

/// <summary>Takvimde tek listede görünen iş: hizmet talebi randevusu ya da sipariş montajı.</summary>
public sealed class Is
{
    public string Tur { get; set; } = "";
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string? Foto { get; set; }
    public string Randevu { get; set; } = "";
    public long? TeknisyenId { get; set; }
    public string Durum { get; set; } = "";
    public string IcNot { get; set; } = "";
    public DateTime Zaman => DateTime.Parse(Randevu, System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class TakvimDeposu(Veritabani db)
{
    private const string Sorgu = """
        SELECT * FROM (
        SELECT 'talep' Tur, Id, No, AdSoyad, Telefon, Adres || ' ' || Ilce || ' / ' || Il Adres, Tur || '|' || Mesaj Aciklama, Foto, Randevu, TeknisyenId, Durum, IcNot FROM Talep WHERE Randevu <> '' AND Durum IN ('planlandi','tamamlandi')
        UNION ALL
        SELECT 'siparis', Id, No, AdSoyad, Telefon, Adres || ' ' || Ilce || ' / ' || Il, 'siparis|' || (SELECT group_concat(Adet || ' × ' || Ad || CASE WHEN SecenekAd <> '' THEN ', ' || SecenekAd ELSE '' END, char(10)) FROM SiparisSatiri WHERE SiparisId = Siparis.Id), NULL, Randevu, TeknisyenId, Durum, IcNot
            FROM Siparis WHERE Randevu <> '' AND Durum NOT IN ('iptal','iade')) WHERE (@teknisyen IS NULL OR TeknisyenId = @teknisyen)
        """;

    /// <param name="teknisyen">Doluysa yalnızca o kişinin işleri.</param>
    public List<Is> Isler(DateTime bas, DateTime son, long? teknisyen)
    {
        using var b = db.Ac();
        return b.Query<Is>(Sorgu + " AND Randevu >= @bas AND Randevu < @son ORDER BY Randevu", new { teknisyen, bas = bas.ToString("yyyy-MM-ddTHH:mm"), son = son.ToString("yyyy-MM-ddTHH:mm") }).ToList();
    }

    public Is? Bul(string tur, long id, long? teknisyen) { using var b = db.Ac(); return b.QueryFirstOrDefault<Is>(Sorgu + " AND Tur = @tur AND Id = @id", new { teknisyen, tur, id }); }
    public bool FotoTeknisyenin(string foto, long teknisyen) { using var b = db.Ac(); return b.ExecuteScalar<int>("SELECT COUNT(*) FROM Talep WHERE Foto = @foto AND TeknisyenId = @teknisyen", new { foto, teknisyen }) > 0; }

    /// <summary>Teknisyenin iş notu: tamamlandı bilgisi ve açıklama. Önceki not silinmez.</summary>
    public void NotEkle(string tur, long id, string satir, bool bitti)
    {
        var tablo = tur == "talep" ? "Talep" : "Siparis";
        using var b = db.Ac();
        b.Execute($"UPDATE {tablo} SET IcNot = trim(IcNot || char(10) || @satir, char(10)) WHERE Id = @id", new { id, satir });
        if (bitti && tur == "talep") b.Execute("UPDATE Talep SET Durum = 'tamamlandi' WHERE Id = @id AND Durum = 'planlandi'", new { id });
    }
}
