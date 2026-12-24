using Guvenlik.Models;

namespace Guvenlik.Services;

/// <param name="Secenek">0 ise seçeneksiz.</param>
public sealed record SepetKalemi(long UrunId, int Adet, bool Montaj, long Secenek = 0)
{
    public bool Ayni(long urun, long secenek) => UrunId == urun && Secenek == secenek;
}

public sealed record SepetSatiri(Urun Urun, int Adet, bool Montaj, Secenek? Secenek = null)
{
    public string Ad => Secenek is null ? Urun.Ad : $"{Urun.Ad}, {Secenek.Ad}";
    public long Fiyat => Urun.FiyatSor ? 0 : Secenek?.Fiyat ?? Urun.Fiyat;
    public int Stok => Secenek?.Stok ?? Urun.Stok;
    public long UrunTutari => Fiyat * Adet;
    public long MontajTutari => Montaj ? Urun.MontajFiyat.GetValueOrDefault() * Adet : 0;
    public bool StokYetersiz => !Urun.Alinabilir || Adet > Stok;
}

/// <summary>Bütün tutarlar burada, veritabanındaki fiyattan hesaplanır; tarayıcıdan gelen tutar kullanılmaz.</summary>
public sealed record SepetOzeti(List<SepetSatiri> Satirlar, long AraToplam, long Indirim, long Montaj, long Kargo, long Toplam)
{
    public bool Sorunlu => Satirlar.Any(s => s.StokYetersiz);
    public static SepetOzeti Siparisten(Siparis s) => new([], s.AraToplam, s.Indirim, s.MontajToplam, s.Kargo, s.Toplam);

    /// <summary>Kupon yalnızca ürün tutarından düşer; montaj ve kargoya uygulanmaz.</summary>
    public static SepetOzeti Hesapla(IEnumerable<SepetKalemi> kalemler, IReadOnlyDictionary<long, Urun> urunler, SiteAyari ayar, Kupon? kupon = null)
    {
        var s = new List<SepetSatiri>();
        foreach (var k in kalemler)
        {
            if (!urunler.TryGetValue(k.UrunId, out var u)) continue;
            var secenek = u.Secenekler.Find(x => x.Id == k.Secenek);
            // Seçenek sonradan eklenmiş ya da kaldırılmışsa satır geçersizdir
            if (secenek is null != (k.Secenek == 0) || secenek is null && u.Secenekler.Count > 0) continue;
            s.Add(new(u, k.Adet, k.Montaj && u.MontajFiyat is not null, secenek));
        }
        var ara = s.Sum(x => x.UrunTutari);
        var indirim = kupon?.Indirim(ara) ?? 0;
        var montaj = s.Sum(x => x.MontajTutari);
        var kargo = s.Count == 0 || ayar.UcretsizKargo > 0 && ara - indirim >= ayar.UcretsizKargo ? 0 : ayar.KargoUcreti;
        return new(s, ara, indirim, montaj, kargo, ara - indirim + montaj + kargo);
    }
}

/// <summary>Sepet çerezde yalnızca "ürün-adet-montaj[-seçenek]" olarak durur; fiyat içermez.</summary>
public static class SepetCerezi
{
    public const string Ad = "sepet", KuponAd = "kupon";
    public const int AzamiAdet = 99, AzamiKalem = 40;

    public static List<SepetKalemi> Coz(string? c)
    {
        var l = new List<SepetKalemi>();
        foreach (var p in (c ?? "").Split('.', StringSplitOptions.RemoveEmptyEntries).Take(AzamiKalem))
        {
            var x = p.Split('-');
            long secenek = 0;
            if (x.Length is 3 or 4 && long.TryParse(x[0], out var id) && int.TryParse(x[1], out var a) && a is > 0 and <= AzamiAdet
                && (x.Length == 3 || long.TryParse(x[3], out secenek)) && l.All(k => !k.Ayni(id, secenek)))
                l.Add(new(id, a, x[2] == "1", secenek));
        }
        return l;
    }

    public static List<SepetKalemi> Oku(HttpContext h) => Coz(h.Request.Cookies[Ad]);
    public static string Kupon(HttpContext h) => h.Request.Cookies[KuponAd] is { Length: <= 30 } k ? k : "";

    private static CookieOptions Secenekler(HttpContext h) => new() { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = h.Request.IsHttps, MaxAge = TimeSpan.FromDays(30), IsEssential = true };

    public static void Yaz(HttpContext h, List<SepetKalemi> l)
    {
        if (l.Count == 0) { h.Response.Cookies.Delete(Ad); h.Response.Cookies.Delete(KuponAd); return; }
        h.Response.Cookies.Append(Ad, string.Join('.', l.Select(k => $"{k.UrunId}-{k.Adet}-{(k.Montaj ? 1 : 0)}" + (k.Secenek > 0 ? "-" + k.Secenek : ""))), Secenekler(h));
    }

    public static void KuponYaz(HttpContext h, string kod)
    {
        if (kod.Length == 0) h.Response.Cookies.Delete(KuponAd); else h.Response.Cookies.Append(KuponAd, kod, Secenekler(h));
    }
}
