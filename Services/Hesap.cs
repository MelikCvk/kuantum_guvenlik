using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Guvenlik.Services;

public sealed class HesapDeposu(Veritabani db, VeriYollari yollar, ILogger<HesapDeposu> log)
{
    private sealed class Yonetici { public long Id { get; set; } public string KullaniciAdi { get; set; } = ""; public string SifreOzeti { get; set; } = ""; public string Damga { get; set; } = ""; }

    private Yonetici? Oku() { using var b = db.Ac(); return b.QueryFirstOrDefault<Yonetici>("SELECT * FROM Yonetici LIMIT 1"); }
    private volatile bool _kuruldu;
    public bool KurulduMu => _kuruldu || (_kuruldu = Oku() is not null);
    public string? Damga() => Oku()?.Damga;

    /// <summary>İlk hesap yalnızca sunucudaki dosyayı okuyabilen kişi tarafından açılabilsin.</summary>
    public void KurulumKoduHazirla()
    {
        if (KurulduMu) { File.Delete(yollar.KurulumKoduDosyasi); return; }
        if (!File.Exists(yollar.KurulumKoduDosyasi)) File.WriteAllText(yollar.KurulumKoduDosyasi, Anahtar.Uret(20));
        log.LogWarning("Yönetici hesabı yok. /yonetim/kurulum sayfasında App_Data/kurulum-kodu.txt içindeki kodla hesap oluşturun.");
    }

    public string? Kur(string kod, string ad, string sifre)
    {
        if (KurulduMu) return "Yönetici hesabı zaten var.";
        if (!File.Exists(yollar.KurulumKoduDosyasi) || !Anahtar.EsitMi(File.ReadAllText(yollar.KurulumKoduDosyasi).Trim(), kod.Trim())) return "Kurulum kodu yanlış.";
        if (ad.Trim().Length is < 3 or > 60) return "Kullanıcı adı 3-60 karakter olmalı.";
        if (Sifre.Kontrol(sifre) is { } h) return h;
        using var b = db.Ac();
        // Tek yönetici: aynı anda iki istek gelirse ikincisi eklenemez
        if (b.Execute("INSERT INTO Yonetici(Id, KullaniciAdi, SifreOzeti, Damga) VALUES(1, @ad, @o, @d) ON CONFLICT DO NOTHING", new { ad = ad.Trim(), o = Sifre.Ozetle(sifre), d = Anahtar.Uret(24) }) == 0) return "Yönetici hesabı zaten var.";
        File.Delete(yollar.KurulumKoduDosyasi);
        return null;
    }

    /// <summary>Doğruysa oturum damgası, değilse null.</summary>
    public string? Dogrula(string ad, string sifre)
    {
        var y = Oku();
        return y is not null && Sifre.DogruMu(y.SifreOzeti, sifre) && string.Equals(y.KullaniciAdi, ad.Trim(), StringComparison.OrdinalIgnoreCase) ? y.Damga : null;
    }

    public bool SifreDogruMu(string sifre) => Oku() is { } y && Sifre.DogruMu(y.SifreOzeti, sifre);

    /// <summary>Yeni damga: diğer cihazlardaki oturumlar kapanır.</summary>
    public string SifreDegistir(string yeni)
    {
        var d = Anahtar.Uret(24);
        using var b = db.Ac();
        b.Execute("UPDATE Yonetici SET SifreOzeti = @o, Damga = @d WHERE Id = 1", new { o = Sifre.Ozetle(yeni), d });
        return d;
    }
}

public static class Oturum
{
    public static void Ekle(IServiceCollection s)
    {
        s.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
        {
            o.LoginPath = o.AccessDeniedPath = "/yonetim/giris";
            o.ReturnUrlParameter = "donus";
            o.Cookie.Name = "kuantum_yonetim";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Strict;
            o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            o.ExpireTimeSpan = TimeSpan.FromDays(7);
            o.SlidingExpiration = true;
            o.Events.OnValidatePrincipal = async c =>
            {
                if (Anahtar.EsitMi(c.HttpContext.RequestServices.GetRequiredService<HesapDeposu>().Damga(), c.Principal?.FindFirstValue("damga"))) return;
                c.RejectPrincipal();
                await c.HttpContext.SignOutAsync();
            };
        });
        s.AddAuthorization();
    }

    public static Task Ac(HttpContext h, string ad, string damga) => h.SignInAsync(
        new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.Name, ad), new("damga", damga)], CookieAuthenticationDefaults.AuthenticationScheme)),
        new AuthenticationProperties { IsPersistent = true });
}
