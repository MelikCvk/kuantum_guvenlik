using Guvenlik.Models;

namespace Guvenlik.Services;

public sealed record SepetKalemi(long UrunId, int Adet, bool Montaj);
public sealed record SepetSatiri(Urun Urun, int Adet, bool Montaj)
{
    public long UrunTutari => Urun.Fiyat * Adet;
    public long MontajTutari => Montaj ? Urun.MontajFiyat.GetValueOrDefault() * Adet : 0;
    public bool StokYetersiz => !Urun.Alinabilir || Adet > Urun.Stok;
}

/// <summary>Bütün tutarlar burada, veritabanındaki fiyattan hesaplanır; tarayıcıdan gelen tutar kullanılmaz.</summary>
public sealed record SepetOzeti(List<SepetSatiri> Satirlar, long AraToplam, long Montaj, long Kargo, long Toplam)
{
    public bool Sorunlu => Satirlar.Any(s => s.StokYetersiz);

    public static SepetOzeti Hesapla(IEnumerable<SepetKalemi> kalemler, IReadOnlyDictionary<long, Urun> urunler, SiteAyari ayar)
    {
        var s = kalemler.Where(k => urunler.ContainsKey(k.UrunId))
            .Select(k => new SepetSatiri(urunler[k.UrunId], k.Adet, k.Montaj && urunler[k.UrunId].MontajFiyat is not null)).ToList();
        var ara = s.Sum(x => x.UrunTutari);
        var montaj = s.Sum(x => x.MontajTutari);
        var kargo = s.Count == 0 || ayar.UcretsizKargo > 0 && ara >= ayar.UcretsizKargo ? 0 : ayar.KargoUcreti;
        return new(s, ara, montaj, kargo, ara + montaj + kargo);
    }
}

/// <summary>Sepet çerezde yalnızca "ürün-adet-montaj" olarak durur; fiyat içermez.</summary>
public static class SepetCerezi
{
    public const string Ad = "sepet";
    public const int AzamiAdet = 99, AzamiKalem = 40;

    public static List<SepetKalemi> Coz(string? c)
    {
        var l = new List<SepetKalemi>();
        foreach (var p in (c ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries).Take(AzamiKalem))
        {
            var x = p.Split('-');
            if (x.Length == 3 && long.TryParse(x[0], out var id) && int.TryParse(x[1], out var a) && a is > 0 and <= AzamiAdet && l.All(k => k.UrunId != id))
                l.Add(new(id, a, x[2] == "1"));
        }
        return l;
    }

    public static List<SepetKalemi> Oku(HttpContext h) => Coz(h.Request.Cookies[Ad]);

    public static void Yaz(HttpContext h, List<SepetKalemi> l)
    {
        if (l.Count == 0) { h.Response.Cookies.Delete(Ad); return; }
        h.Response.Cookies.Append(Ad, string.Join('.', l.Select(k => $"{k.UrunId}-{k.Adet}-{(k.Montaj ? 1 : 0)}")), new CookieOptions
        { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = h.Request.IsHttps, MaxAge = TimeSpan.FromDays(30), IsEssential = true });
    }
}
