using System.Text.Json;
using Dapper;
using Guvenlik.Models;
using Microsoft.Data.Sqlite;

namespace Guvenlik.Services;

public sealed record UrunSuzgeci(string? Ara = null, string? Kategori = null, string? Marka = null, long? EnAz = null, long? EnCok = null,
    bool Stokta = false, bool Indirimli = false, bool OneCikan = false, string? Sirala = null, int Sayfa = 1, int Adet = 24);

public sealed class Katalog(Veritabani db)
{
    private const string Sec = "SELECT u.*, k.Ad KategoriAd, k.Slug KategoriSlug, k.Ikon FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId ";

    /// <param name="hepsi">false ise yalnızca sitede görünenler: açık ve içinde yayında ürün olan kategoriler.</param>
    public List<Kategori> Kategoriler(bool hepsi = false)
    {
        using var b = db.Ac();
        return b.Query<Kategori>("SELECT k.*, (SELECT COUNT(*) FROM Urun u WHERE u.KategoriId = k.Id AND (u.Aktif = 1 OR @hepsi)) UrunSayisi FROM Kategori k WHERE @hepsi OR k.Aktif = 1 AND EXISTS(SELECT 1 FROM Urun u WHERE u.KategoriId = k.Id AND u.Aktif = 1) ORDER BY k.Sira, k.Id", new { hepsi }).ToList();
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
        if (s.EnAz is not null || s.EnCok is not null) w += " AND u.FiyatSor = 0";
        if (s.EnAz is { } a) { w += " AND u.Fiyat >= @ea"; p.Add("ea", a); }
        if (s.EnCok is { } c) { w += " AND u.Fiyat <= @ec"; p.Add("ec", c); }
        if (s.Stokta) w += " AND u.Stok > 0";
        if (s.Indirimli) w += " AND u.FiyatSor = 0 AND u.EskiFiyat > u.Fiyat";
        if (s.OneCikan) w += " AND u.OneCikan = 1";
        var sira = s.Sirala switch { "ucuz" => "u.FiyatSor, u.Fiyat, u.Id", "pahali" => "u.FiyatSor, u.Fiyat DESC, u.Id", "yeni" => "u.Id DESC", _ => "(u.Stok > 0) DESC, u.OneCikan DESC, u.FiyatSor, u.Id DESC" };
        p.Add("adet", s.Adet); p.Add("atla", (long)(Math.Clamp(s.Sayfa, 1, 10_000) - 1) * s.Adet);
        using var b = db.Ac();
        var toplam = b.ExecuteScalar<int>("SELECT COUNT(*) FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId " + w, p);
        return (Secenekli(b, null, b.Query<Urun>($"{Sec}{w} ORDER BY {sira} LIMIT @adet OFFSET @atla", p).ToList()), toplam);
    }

    public List<string> Markalar(string? kategori = null)
    {
        using var b = db.Ac();
        return b.Query<string>("SELECT DISTINCT u.Marka FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId WHERE u.Aktif = 1 AND k.Aktif = 1 AND u.Marka <> '' AND (@kategori IS NULL OR k.Slug = @kategori) ORDER BY 1", new { kategori }).ToList();
    }

    public Urun? Slugla(string slug) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.Slug = @slug AND u.Aktif = 1 AND k.Aktif = 1", new { slug }) is { } u ? Secenekli(b, null, [u])[0] : null; }
    public Urun? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.Id = @id", new { id }) is { } u ? Secenekli(b, null, [u])[0] : null; }

    private static List<Urun> Secenekli(SqliteConnection b, SqliteTransaction? t, List<Urun> l)
    {
        var s = b.Query<Secenek>("SELECT * FROM Secenek WHERE UrunId IN @idler ORDER BY Sira, Id", new { idler = l.Select(u => u.Id) }, t).ToLookup(x => x.UrunId);
        foreach (var u in l) u.Secenekler = s[u.Id].ToList();
        return l;
    }

    /// <summary>Sepetteki ürünler; yayından kalkanlar gelmez.</summary>
    public Dictionary<long, Urun> Bul(IEnumerable<long> idler, SqliteConnection? acik = null, SqliteTransaction? t = null)
    {
        var b = acik ?? db.Ac();
        try { return Secenekli(b, t, b.Query<Urun>(Sec + "WHERE u.Id IN @idler AND u.Aktif = 1 AND k.Aktif = 1", new { idler }, t).ToList()).ToDictionary(u => u.Id); }
        finally { if (acik is null) b.Dispose(); }
    }

    public List<Urun> PanelListesi(string? ara, long? kategori, bool azalan, int azStok, int azami = 500)
    {
        using var b = db.Ac();
        return b.Query<Urun>(Sec + "WHERE (@ara = '' OR instr(u.Arama, @ara) > 0) AND (@kategori IS NULL OR u.KategoriId = @kategori) AND (NOT @azalan OR (u.Stok <= @azStok AND u.Ornek = 0)) ORDER BY u.Id DESC LIMIT @azami",
            new { ara = Bicim.Sade(ara ?? "").Trim(), kategori, azalan, azStok, azami }).ToList();
    }

    /// <summary>Panel süzgeçleri; “azalan” hiç stok girilmemiş ürünleri saymaz.</summary>
    internal const string AzalanKosulu = "Ornek = 0 AND Aktif = 1 AND Stok <= @azStok AND (Stok > 0 OR EXISTS(SELECT 1 FROM SiparisSatiri WHERE UrunId = Urun.Id))";
    public static readonly IReadOnlyDictionary<string, (string Ad, string Kosul)> Suzgecler = new Dictionary<string, (string, string)>
    {
        [""] = ("Hepsi", "1"),
        ["stokta"] = ("Stokta", "Stok > 0"),
        ["stoksuz"] = ("Stoğu 0", "Stok = 0 AND Ornek = 0"),
        ["azalan"] = ("Stoku azalan", AzalanKosulu),
        ["sor"] = ("Fiyatı yok", "FiyatSor = 1"),
        ["gizli"] = ("Gizli", "Aktif = 0"),
    };

    public (List<Urun> Liste, int Toplam) PanelSayfasi(string? ara, long? kategori, string suzgec, int azStok, int sayfa, int adet)
    {
        using var b = db.Ac();
        var w = "WHERE (@ara = '' OR instr(u.Arama, @ara) > 0) AND (@kategori IS NULL OR u.KategoriId = @kategori) AND u.Id IN (SELECT Id FROM Urun WHERE " + Suzgecler.GetValueOrDefault(suzgec, Suzgecler[""]).Kosul + ")";
        var p = new { ara = Bicim.Sade(ara ?? "").Trim(), kategori, azStok, adet, atla = (sayfa - 1) * adet };
        return (Secenekli(b, null, b.Query<Urun>($"{Sec}{w} ORDER BY u.Id DESC LIMIT @adet OFFSET @atla", p).ToList()), b.ExecuteScalar<int>("SELECT COUNT(*) FROM Urun u " + w, p));
    }

    public (int Gercek, int Ornek, int Stoklu) Sayilar()
    { using var b = db.Ac(); return b.QuerySingle<(int, int, int)>("SELECT COUNT(CASE WHEN Ornek = 0 THEN 1 END), COUNT(CASE WHEN Ornek = 1 THEN 1 END), COUNT(CASE WHEN Ornek = 0 AND Stok > 0 THEN 1 END) FROM Urun"); }

    /// <summary>
    /// Ürünü ekler ya da günceller. Stok fark olarak işlenir: sayfa açıkken gelen siparişin düştüğü stok ezilmez.
    /// </summary>
    public long Kaydet(Urun u, int eskiStok = 0)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        Kaydet(b, t, u, eskiStok);
        t.Commit();
        return u.Id;
    }

    /// <summary>Ya hepsi kaydedilir ya hiçbiri.</summary>
    /// <param name="isaret">Verilirse aynı işlemde Ayar tablosuna yazılır (bir kez çalışan aktarımlar için).</param>
    public void HepsiniKaydet(IEnumerable<(Urun U, int EskiStok)> liste, string? isaret = null)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        foreach (var (u, eski) in liste) Kaydet(b, t, u, eski);
        if (isaret is not null) b.Execute("INSERT INTO Ayar VALUES(@isaret, '1')", new { isaret }, t);
        t.Commit();
    }

    private static void Kaydet(SqliteConnection b, SqliteTransaction t, Urun u, int eskiStok)
    {
        u.Slug = BosSlug(b, t, "Urun", Bicim.Slug(u.Slug.Length > 0 ? u.Slug : u.Ad), u.Id);
        var arama = Bicim.Sade($"{u.Ad} {u.Marka} {u.StokKodu}");
        var p = new DynamicParameters(u);
        p.Add("arama", arama); p.Add("fark", u.Stok - eskiStok);
        if (u.Id == 0)
            u.Id = b.ExecuteScalar<long>("""
                INSERT INTO Urun(KategoriId, Ad, Slug, Marka, StokKodu, KisaAciklama, Aciklama, Ozellikler, Fiyat, DolarFiyat, FiyatSor, EskiFiyat, KdvOrani, MontajFiyat, Stok, Gorseller, OneCikan, Aktif, Ornek, Arama)
                VALUES(@KategoriId, @Ad, @Slug, @Marka, @StokKodu, @KisaAciklama, @Aciklama, @Ozellikler, @Fiyat, @DolarFiyat, @FiyatSor, @EskiFiyat, @KdvOrani, @MontajFiyat, @Stok, @Gorseller, @OneCikan, @Aktif, @Ornek, @arama) RETURNING Id
                """, p, t);
        else
            b.Execute("""
                UPDATE Urun SET KategoriId=@KategoriId, Ad=@Ad, Slug=@Slug, Marka=@Marka, StokKodu=@StokKodu, KisaAciklama=@KisaAciklama, Aciklama=@Aciklama, Ozellikler=@Ozellikler, Fiyat=@Fiyat, DolarFiyat=@DolarFiyat, FiyatSor=@FiyatSor,
                EskiFiyat=@EskiFiyat, KdvOrani=@KdvOrani, MontajFiyat=@MontajFiyat, Stok=MAX(0, Stok+@fark), Gorseller=@Gorseller, OneCikan=@OneCikan, Aktif=@Aktif, Ornek=@Ornek, Arama=@arama WHERE Id=@Id
                """, p, t);
        SecenekToplami(b, t, u.Id);
    }

    /// <summary>
    /// Ürünün seçeneklerini verilen listeyle eşitler (Id 0 = yeni, listede olmayan silinir). Stok, ürünle aynı nedenle fark olarak işlenir.
    /// </summary>
    public void SecenekleriKaydet(long urunId, IReadOnlyList<(Secenek S, int EskiStok)> liste)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        b.Execute("DELETE FROM Secenek WHERE UrunId = @urunId AND Id NOT IN @kalan", new { urunId, kalan = liste.Select(x => x.S.Id) }, t);
        foreach (var ((s, eski), sira) in liste.Select((x, i) => (x, i)))
            b.Execute(s.Id == 0 ? "INSERT INTO Secenek(UrunId, Ad, Fiyat, Stok, Sira) VALUES(@urunId, @Ad, @Fiyat, @Stok, @sira)"
                : "UPDATE Secenek SET Ad = @Ad, Fiyat = @Fiyat, Stok = MAX(0, Stok + @fark), Sira = @sira WHERE Id = @Id AND UrunId = @urunId",
                new { urunId, s.Id, s.Ad, s.Fiyat, s.Stok, sira, fark = s.Stok - eski }, t);
        SecenekToplami(b, t, urunId);
        t.Commit();
    }

    /// <summary>Seçenekli üründe ürün fiyatı ve stoğu seçeneklerden türetilir; seçeneksiz ürüne dokunmaz.</summary>
    internal static void SecenekToplami(SqliteConnection b, SqliteTransaction t, long urunId) =>
        b.Execute("UPDATE Urun SET Stok = (SELECT SUM(Stok) FROM Secenek WHERE UrunId = @urunId), Fiyat = (SELECT MIN(Fiyat) FROM Secenek WHERE UrunId = @urunId) WHERE Id = @urunId AND EXISTS(SELECT 1 FROM Secenek WHERE UrunId = @urunId)", new { urunId }, t);

    public Urun? KoduIle(string kod) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.StokKodu = @kod ORDER BY u.Id", new { kod }) is { } u ? Secenekli(b, null, [u])[0] : null; }
    public Urun? AdiIle(string ad) { using var b = db.Ac(); return b.QueryFirstOrDefault<Urun>(Sec + "WHERE u.Ad = @ad ORDER BY u.Id", new { ad }) is { } u ? Secenekli(b, null, [u])[0] : null; }

    public void Sil(long id) { using var b = db.Ac(); b.Execute("DELETE FROM Urun WHERE Id = @id", new { id }); }
    public int OrnekleriSil() { using var b = db.Ac(); return b.Execute("DELETE FROM Urun WHERE Ornek = 1"); }

    private static List<FiyatDegisimi> FiyatHesapla(SqliteConnection b, SqliteTransaction? t, long? kategori, string? marka, decimal yuzde, SiteAyari ayar)
    {
        long Yeni(long f) => Math.Max(100, (long)Math.Round(f * (100 + yuzde) / 10000m, MidpointRounding.AwayFromZero) * 100);
        var secenekler = b.Query<(long UrunId, long Id, long Fiyat)>("SELECT UrunId, Id, Fiyat FROM Secenek", transaction: t).ToLookup(x => x.UrunId);
        return b.Query<(long Id, string Ad, long Fiyat, long? Dolar, int Kdv)>("SELECT Id, Ad, Fiyat, DolarFiyat, KdvOrani FROM Urun WHERE Ornek = 0 AND FiyatSor = 0 AND (@kategori IS NULL OR KategoriId = @kategori) AND (@marka = '' OR Marka = @marka) ORDER BY Fiyat, Id", new { kategori, marka = marka ?? "" }, t)
            .Select(u =>
            {
                // Dolar fiyatlı üründe liste fiyatı değişir; yoksa sonraki kur güncellemesi zammı silerdi
                var yd = u.Dolar is { } d ? Math.Max(1, (long)Math.Round(d * (100 + yuzde) / 100, MidpointRounding.AwayFromZero)) : (long?)null;
                var sec = secenekler[u.Id].Select(x => new SecenekDegisimi(x.Id, x.Fiyat, Yeni(x.Fiyat))).ToList();
                return new FiyatDegisimi(u.Id, u.Ad, u.Fiyat, u.Dolar, sec.Count > 0 ? sec.Min(x => x.Yeni) : yd is { } y ? TlFiyat(y, u.Kdv, ayar) : Yeni(u.Fiyat), yd, sec);
            }).ToList();
    }

    /// <summary>Toplu fiyat işleminin sonucu; hiçbir şey yazılmaz. Fiyata göre sıralı döner.</summary>
    public List<FiyatDegisimi> TopluFiyatOnizle(long? kategori, string? marka, decimal yuzde, SiteAyari ayar) { using var b = db.Ac(); return FiyatHesapla(b, null, kategori, marka, yuzde, ayar); }

    /// <summary>Seçilen ürünlere yüzde zam/indirim; tam liraya yuvarlar, geri alınabilsin diye eski fiyatları saklar. Eski fiyat alanına dokunmaz.</summary>
    /// <param name="sonIslem">Önizleme açılırken son işlem numarası. Arada başka toplu işlem yapıldıysa (çift dokunma dahil) uygulanmaz ve -1 döner.</param>
    public int TopluFiyat(long? kategori, string? marka, decimal yuzde, SiteAyari ayar, string kim = "", string ozet = "", long? sonIslem = null)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        if (sonIslem is not null && b.ExecuteScalar<long>("SELECT COALESCE(MAX(Id), 0) FROM TopluFiyat", transaction: t) != sonIslem) return -1;
        var liste = FiyatHesapla(b, t, kategori, marka, yuzde, ayar);
        if (liste.Count == 0) return 0;
        foreach (var x in liste)
        {
            b.Execute("UPDATE Urun SET Fiyat = @YeniFiyat, DolarFiyat = @YeniDolar WHERE Id = @Id", x, t);
            foreach (var s in x.Secenekler) b.Execute("UPDATE Secenek SET Fiyat = @Yeni WHERE Id = @Id", s, t);
        }
        b.Execute("INSERT INTO TopluFiyat(Ozet, Kim, Adet, Degisim, Zaman) VALUES(@ozet, @kim, @adet, @degisim, @z)", new { ozet, kim, adet = liste.Count, degisim = JsonSerializer.Serialize(liste), z = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }, t);
        b.Execute("DELETE FROM TopluFiyat WHERE Id <= (SELECT MAX(Id) FROM TopluFiyat) - 20", transaction: t);
        t.Commit();
        return liste.Count;
    }

    public List<TopluFiyatIslemi> TopluFiyatlar() { using var b = db.Ac(); return b.Query<TopluFiyatIslemi>("SELECT Id, Ozet, Kim, Adet, Zaman, GeriAlindi FROM TopluFiyat ORDER BY Id DESC LIMIT 10").ToList(); }

    /// <summary>Geri alınmamış son toplu işlemi geri alır. Sonradan elle fiyatı değiştirilen ürüne dokunmaz. Sırası değilse null döner.</summary>
    public (int Donen, int Kalan)? TopluFiyatGeriAl(long id, SiteAyari ayar)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        var (son, json) = b.QueryFirstOrDefault<(long, string)>("SELECT Id, Degisim FROM TopluFiyat WHERE GeriAlindi = 0 ORDER BY Id DESC LIMIT 1", transaction: t);
        if (son == 0 || son != id) return null;
        var (donen, kalan) = (0, 0);
        foreach (var x in JsonSerializer.Deserialize<List<FiyatDegisimi>>(json)!)
        {
            var oldu = false;
            foreach (var s in x.Secenekler) oldu |= b.Execute("UPDATE Secenek SET Fiyat = @Eski WHERE Id = @Id AND Fiyat = @Yeni", s, t) > 0;
            if (x.Dolar is { } d)
            {
                // Kur ya da kâr arada değişmiş olabilir: TL fiyatı bugünkü ayarla hesaplanır
                if (b.ExecuteScalar<int?>("SELECT KdvOrani FROM Urun WHERE Id = @Id AND DolarFiyat = @YeniDolar", x, t) is { } kdv)
                    oldu |= b.Execute("UPDATE Urun SET DolarFiyat = @d, Fiyat = @f WHERE Id = @Id", new { x.Id, d, f = TlFiyat(d, kdv, ayar) }, t) > 0;
            }
            else if (x.Secenekler.Count == 0) oldu = b.Execute("UPDATE Urun SET Fiyat = @Fiyat WHERE Id = @Id AND Fiyat = @YeniFiyat AND DolarFiyat IS NULL AND FiyatSor = 0", x, t) > 0;
            SecenekToplami(b, t, x.Id);
            if (oldu) donen++; else kalan++;
        }
        b.Execute("UPDATE TopluFiyat SET GeriAlindi = 1 WHERE Id = @id", new { id }, t);
        t.Commit();
        return (donen, kalan);
    }

    /// <summary>KDV hariç dolar liste fiyatından (sent) KDV dahil satış fiyatı (kuruş): kur, kâr oranı ve KDV uygulanır, tam liraya yuvarlanır.</summary>
    public static long TlFiyat(long sent, int kdv, SiteAyari a) =>
        Math.Max(100, (long)Math.Round(sent / 100m * (a.DolarKuru / 100m) * (100 + a.KarOrani) / 100m * (100 + kdv) / 100m, MidpointRounding.AwayFromZero) * 100);

    /// <summary>Kur ya da kâr oranı değişince dolar fiyatlı ürünlerin TL fiyatını yeniden hesaplar.</summary>
    public int KuruUygula(SiteAyari a)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        var l = b.Query<(long Id, long Dolar, int Kdv)>("SELECT Id, DolarFiyat, KdvOrani FROM Urun WHERE DolarFiyat IS NOT NULL", transaction: t).ToList();
        foreach (var (id, dolar, kdv) in l) b.Execute("UPDATE Urun SET Fiyat = @f WHERE Id = @id", new { id, f = TlFiyat(dolar, kdv, a) }, t);
        t.Commit();
        return l.Count;
    }

    /// <summary>Seçeneksiz ürünlerin stoğunu verilen sayıya eşitler.</summary>
    public int TopluStok(long? kategori, string? marka, int stok)
    {
        using var b = db.Ac();
        return b.Execute("UPDATE Urun SET Stok = @stok WHERE Ornek = 0 AND (@kategori IS NULL OR KategoriId = @kategori) AND (@marka = '' OR Marka = @marka) AND NOT EXISTS(SELECT 1 FROM Secenek WHERE UrunId = Urun.Id)", new { kategori, marka = marka ?? "", stok });
    }

    public void KategoriKaydet(Kategori k)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        k.Slug = BosSlug(b, t, "Kategori", Bicim.Slug(k.Ad), k.Id);
        b.Execute(k.Id == 0 ? "INSERT INTO Kategori(Ad, Slug, Aciklama, SeoBaslik, Metin, Ikon, Sira, Aktif) VALUES(@Ad, @Slug, @Aciklama, @SeoBaslik, @Metin, @Ikon, @Sira, @Aktif)"
            : "UPDATE Kategori SET Ad=@Ad, Aciklama=@Aciklama, SeoBaslik=@SeoBaslik, Metin=@Metin, Ikon=@Ikon, Sira=@Sira, Aktif=@Aktif WHERE Id=@Id", k, t);
        t.Commit();
    }

    /// <summary>İçinde ürün olan kategori silinmez.</summary>
    public bool KategoriSil(long id) { using var b = db.Ac(); return b.Execute("DELETE FROM Kategori WHERE Id = @id AND NOT EXISTS(SELECT 1 FROM Urun WHERE KategoriId = @id)", new { id }) > 0; }

    internal static string BosSlug(SqliteConnection b, SqliteTransaction t, string tablo, string taban, long id)
    {
        for (var i = 1; ; i++)
        {
            var s = i == 1 ? taban : $"{taban}-{i}";
            if (b.ExecuteScalar<int>($"SELECT COUNT(*) FROM {tablo} WHERE Slug = @s AND Id <> @id", new { s, id }, t) == 0) return s;
        }
    }
}

public sealed record SecenekDegisimi(long Id, long Eski, long Yeni);
public sealed record FiyatDegisimi(long Id, string Ad, long Fiyat, long? Dolar, long YeniFiyat, long? YeniDolar, List<SecenekDegisimi> Secenekler);
public sealed class TopluFiyatIslemi { public long Id { get; set; } public string Ozet { get; set; } = ""; public string Kim { get; set; } = ""; public int Adet { get; set; } public long Zaman { get; set; } public bool GeriAlindi { get; set; } }
