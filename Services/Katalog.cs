using Dapper;
using Guvenlik.Models;
using Microsoft.Data.Sqlite;

namespace Guvenlik.Services;

public sealed record UrunSuzgeci(string? Ara = null, string? Kategori = null, string? Marka = null, long? EnAz = null, long? EnCok = null,
    bool Stokta = false, bool Indirimli = false, bool OneCikan = false, string? Sirala = null, int Sayfa = 1, int Adet = 24);

public sealed class Katalog(Veritabani db)
{
    private const string Sec = "SELECT u.*, k.Ad KategoriAd, k.Slug KategoriSlug, k.Ikon FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId ";

    public List<Kategori> Kategoriler(bool hepsi = false)
    {
        using var b = db.Ac();
        return b.Query<Kategori>("SELECT k.*, (SELECT COUNT(*) FROM Urun u WHERE u.KategoriId = k.Id AND (u.Aktif = 1 OR @hepsi)) UrunSayisi FROM Kategori k WHERE k.Aktif = 1 OR @hepsi ORDER BY k.Sira, k.Id", new { hepsi }).ToList();
    }

    public (List<Urun> Urunler, int Toplam) Listele(UrunSuzgeci s)
    {
        var w = "WHERE u.Aktif = 1 AND k.Aktif = 1";
        var p = new DynamicParameters();
        var i = 0;
        foreach (var kelime in Bicim.Sade(s.Ara ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6))
        { w += $" AND instr(u.Arama, @a{i}) > 0"; p.Add("a" + i++, kelime); }
        if (!string.IsNullOrEmpty(s.Kategori)) { w += " AND k.Slug = @k"; p.Add("k", s.Kategori); }
        if (!string.IsNullOrEmpty(s.Marka)) { w += " AND u.Marka = @m"; p.Add("m", s.Marka); }
        if (s.EnAz is { } a) { w += " AND u.Fiyat >= @ea"; p.Add("ea", a); }
        if (s.EnCok is { } c) { w += " AND u.Fiyat <= @ec"; p.Add("ec", c); }
        if (s.Stokta) w += " AND u.Stok > 0";
        if (s.Indirimli) w += " AND u.EskiFiyat > u.Fiyat";
        if (s.OneCikan) w += " AND u.OneCikan = 1";
        var sira = s.Sirala switch { "ucuz" => "u.Fiyat, u.Id", "pahali" => "u.Fiyat DESC, u.Id", "yeni" => "u.Id DESC", _ => "(u.Stok > 0) DESC, u.OneCikan DESC, u.Id DESC" };
        p.Add("adet", s.Adet); p.Add("atla", (long)(Math.Clamp(s.Sayfa, 1, 10_000) - 1) * s.Adet);
        using var b = db.Ac();
        var toplam = b.ExecuteScalar<int>("SELECT COUNT(*) FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId " + w, p);
        return (b.Query<Urun>($"{Sec}{w} ORDER BY {sira} LIMIT @adet OFFSET @atla", p).ToList(), toplam);
    }

    public List<string> Markalar(string? kategori = null)
    {
        using var b = db.Ac();
        return b.Query<string>("SELECT DISTINCT u.Marka FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId WHERE u.Aktif = 1 AND k.Aktif = 1 AND u.Marka <> '' AND (@kategori IS NULL OR k.Slug = @kategori) ORDER BY 1", new { kategori }).ToList();
    }

    public Urun? Slugla(string slug) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.Slug = @slug AND u.Aktif = 1 AND k.Aktif = 1", new { slug }); }
    public Urun? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.Id = @id", new { id }); }

    /// <summary>Sepetteki ürünler; yayından kalkanlar gelmez.</summary>
    public Dictionary<long, Urun> Bul(IEnumerable<long> idler, SqliteConnection? acik = null, SqliteTransaction? t = null)
    {
        var b = acik ?? db.Ac();
        try { return b.Query<Urun>(Sec + "WHERE u.Id IN @idler AND u.Aktif = 1 AND k.Aktif = 1", new { idler }, t).ToDictionary(u => u.Id); }
        finally { if (acik is null) b.Dispose(); }
    }

    public List<Urun> PanelListesi(string? ara, long? kategori, bool azalan, int azStok)
    {
        using var b = db.Ac();
        return b.Query<Urun>(Sec + "WHERE (@ara = '' OR instr(u.Arama, @ara) > 0) AND (@kategori IS NULL OR u.KategoriId = @kategori) AND (NOT @azalan OR (u.Stok <= @azStok AND u.Ornek = 0)) ORDER BY u.Id DESC LIMIT 500",
            new { ara = Bicim.Sade(ara ?? "").Trim(), kategori, azalan, azStok }).ToList();
    }

    /// <summary>
    /// Ürünü ekler ya da günceller. Stok fark olarak işlenir: sayfa açıkken gelen siparişin düştüğü stok ezilmez.
    /// </summary>
    public long Kaydet(Urun u, int eskiStok = 0)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        u.Slug = BosSlug(b, t, "Urun", Bicim.Slug(u.Slug.Length > 0 ? u.Slug : u.Ad), u.Id);
        var arama = Bicim.Sade($"{u.Ad} {u.Marka} {u.StokKodu}");
        var p = new DynamicParameters(u);
        p.Add("arama", arama); p.Add("fark", u.Stok - eskiStok);
        if (u.Id == 0)
            u.Id = b.ExecuteScalar<long>("""
                INSERT INTO Urun(KategoriId, Ad, Slug, Marka, StokKodu, KisaAciklama, Aciklama, Ozellikler, Fiyat, EskiFiyat, KdvOrani, MontajFiyat, Stok, Gorseller, OneCikan, Aktif, Ornek, Arama)
                VALUES(@KategoriId, @Ad, @Slug, @Marka, @StokKodu, @KisaAciklama, @Aciklama, @Ozellikler, @Fiyat, @EskiFiyat, @KdvOrani, @MontajFiyat, @Stok, @Gorseller, @OneCikan, @Aktif, @Ornek, @arama) RETURNING Id
                """, p, t);
        else
            b.Execute("""
                UPDATE Urun SET KategoriId=@KategoriId, Ad=@Ad, Slug=@Slug, Marka=@Marka, StokKodu=@StokKodu, KisaAciklama=@KisaAciklama, Aciklama=@Aciklama, Ozellikler=@Ozellikler, Fiyat=@Fiyat,
                EskiFiyat=@EskiFiyat, KdvOrani=@KdvOrani, MontajFiyat=@MontajFiyat, Stok=MAX(0, Stok+@fark), Gorseller=@Gorseller, OneCikan=@OneCikan, Aktif=@Aktif, Ornek=@Ornek, Arama=@arama WHERE Id=@Id
                """, p, t);
        t.Commit();
        return u.Id;
    }

    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Urun WHERE Id = @id", new { id }); }
    public int OrnekleriSil() { using var b = db.Ac(); return b.Execute("DELETE FROM Urun WHERE Ornek = 1"); }

    /// <summary>Seçilen ürünlere yüzde zam/indirim; tam liraya yuvarlar. Eski fiyat alanına dokunmaz.</summary>
    public int TopluFiyat(long? kategori, string? marka, decimal yuzde)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        var liste = b.Query<(long Id, long Fiyat)>("SELECT Id, Fiyat FROM Urun WHERE Ornek = 0 AND (@kategori IS NULL OR KategoriId = @kategori) AND (@marka = '' OR Marka = @marka)", new { kategori, marka = marka ?? "" }, t).ToList();
        foreach (var (id, fiyat) in liste)
            b.Execute("UPDATE Urun SET Fiyat = @f WHERE Id = @id", new { id, f = Math.Max(100, (long)Math.Round(fiyat * (100 + yuzde) / 10000m, MidpointRounding.AwayFromZero) * 100) }, t);
        t.Commit();
        return liste.Count;
    }

    public void KategoriKaydet(Kategori k)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        k.Slug = BosSlug(b, t, "Kategori", Bicim.Slug(k.Ad), k.Id);
        b.Execute(k.Id == 0 ? "INSERT INTO Kategori(Ad, Slug, Aciklama, Ikon, Sira, Aktif) VALUES(@Ad, @Slug, @Aciklama, @Ikon, @Sira, @Aktif)"
            : "UPDATE Kategori SET Ad=@Ad, Aciklama=@Aciklama, Ikon=@Ikon, Sira=@Sira, Aktif=@Aktif WHERE Id=@Id", k, t);
        t.Commit();
    }

    /// <summary>İçinde ürün olan kategori silinmez.</summary>
    public bool KategoriSil(long id) { using var b = db.Ac(); return b.Execute("DELETE FROM Kategori WHERE Id = @id AND NOT EXISTS(SELECT 1 FROM Urun WHERE KategoriId = @id)", new { id }) > 0; }

    private static string BosSlug(SqliteConnection b, SqliteTransaction t, string tablo, string taban, long id)
    {
        for (var i = 1; ; i++)
        {
            var s = i == 1 ? taban : $"{taban}-{i}";
            if (b.ExecuteScalar<int>($"SELECT COUNT(*) FROM {tablo} WHERE Slug = @s AND Id <> @id", new { s, id }, t) == 0) return s;
        }
    }
}
