using Dapper;
using Guvenlik.Models;

namespace Guvenlik.Services;

public sealed class SayfaDeposu(Veritabani db, TimeProvider zaman)
{
    private volatile List<Sayfa>? _menu;
    public List<Sayfa> Menu() { if (_menu is { } m) return m; using var b = db.Ac(); return _menu = b.Query<Sayfa>("SELECT Slug, Baslik FROM Sayfa WHERE Gorunur = 1 ORDER BY Sira, Baslik").ToList(); }
    public List<Sayfa> Hepsi() { using var b = db.Ac(); return b.Query<Sayfa>("SELECT * FROM Sayfa ORDER BY Sira, Baslik").ToList(); }
    public Sayfa? Bul(string slug) { using var b = db.Ac(); return b.QueryFirstOrDefault<Sayfa>("SELECT * FROM Sayfa WHERE Slug = @slug", new { slug }); }

    public void Kaydet(Sayfa s)
    {
        s.Guncelleme = zaman.Ms();
        using var b = db.Ac();
        b.Execute("""
            INSERT INTO Sayfa(Slug, Baslik, Icerik, Gorunur, Sira, Zorunlu, Guncelleme) VALUES(@Slug, @Baslik, @Icerik, @Gorunur, @Sira, 0, @Guncelleme)
            ON CONFLICT(Slug) DO UPDATE SET Baslik=@Baslik, Icerik=@Icerik, Gorunur=(@Gorunur OR Zorunlu), Sira=@Sira, Guncelleme=@Guncelleme
            """, s);
        _menu = null;
    }

    public void Sil(string slug) { using var b = db.Ac(); b.Execute("DELETE FROM Sayfa WHERE Slug = @slug AND Zorunlu = 0", new { slug }); _menu = null; }
}

public sealed class BankaDeposu(Veritabani db)
{
    public List<Banka> Liste(bool hepsi = false) { using var b = db.Ac(); return b.Query<Banka>("SELECT * FROM Banka WHERE Aktif = 1 OR @hepsi ORDER BY Id", new { hepsi }).ToList(); }
    public void Kaydet(Banka k)
    {
        using var b = db.Ac();
        b.Execute(k.Id == 0 ? "INSERT INTO Banka(BankaAdi, Sahip, Iban, Aktif) VALUES(@BankaAdi, @Sahip, @Iban, @Aktif)" : "UPDATE Banka SET BankaAdi=@BankaAdi, Sahip=@Sahip, Iban=@Iban, Aktif=@Aktif WHERE Id=@Id", k);
    }
    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Banka WHERE Id = @id", new { id }); }
}

public sealed class TalepDeposu(Veritabani db, TimeProvider zaman)
{
    public string Ekle(Talep t)
    {
        t.Olusturma = zaman.Ms();
        using var b = db.Ac();
        do t.No = "T" + Saat.Yerel(t.Olusturma).ToString("yyMMdd") + System.Security.Cryptography.RandomNumberGenerator.GetInt32(1000, 10000);
        while (b.Execute("INSERT INTO Talep(No, Tur, AdSoyad, Telefon, Il, Ilce, Adres, TercihTarihi, Mesaj, Foto, Durum, Olusturma) VALUES(@No, @Tur, @AdSoyad, @Telefon, @Il, @Ilce, @Adres, @TercihTarihi, @Mesaj, @Foto, 'yeni', @Olusturma) ON CONFLICT(No) DO NOTHING", t) == 0);
        return t.No;
    }

    /// <summary>Randevusu olanlar tarih sırasıyla, sonra diğerleri yeniden eskiye.</summary>
    public List<Talep> Liste(string? durum)
    {
        using var b = db.Ac();
        return b.Query<Talep>("SELECT * FROM Talep WHERE (@d = 'acik' AND Durum IN ('yeni','arandi','planlandi')) OR Durum = @d ORDER BY CASE WHEN Durum = 'planlandi' THEN 1 ELSE 0 END, CASE WHEN Durum = 'planlandi' THEN Randevu END, Id DESC LIMIT 300", new { d = durum ?? "acik" }).ToList();
    }

    public Talep? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Talep>("SELECT * FROM Talep WHERE Id = @id", new { id }); }
    public void Guncelle(long id, string durum, string randevu, string icNot, long? teknisyen) { using var b = db.Ac(); b.Execute("UPDATE Talep SET Durum=@durum, Randevu=@randevu, IcNot=@icNot, TeknisyenId=@teknisyen WHERE Id=@id", new { id, durum, randevu, icNot, teknisyen }); }
}
