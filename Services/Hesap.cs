using System.Security.Claims;
using System.Security.Cryptography;
using Dapper;
using Guvenlik.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;

namespace Guvenlik.Services;

public sealed class Yonetici
{
    public long Id { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string SifreOzeti { get; set; } = "";
    public string Damga { get; set; } = "";
    public string Rol { get; set; } = Roller.Yonetici;
    /// <summary>Data Protection ile şifreli TOTP anahtarı; boşsa iki aşamalı giriş kapalı.</summary>
    public string Totp { get; set; } = "";
    public long TotpAdim { get; set; }
    public string KurtarmaKodlari { get; set; } = "";
    public string Gorunen => AdSoyad.Length > 0 ? AdSoyad : KullaniciAdi;
}

/// <summary>Kimin panelde nereye girebildiği. Listede olmayan sayfa yalnızca yöneticiye açıktır.</summary>
public static class Roller
{
    public const string Yonetici = "yonetici", Satis = "satis", Icerik = "icerik", Teknisyen = "teknisyen";

    public static readonly IReadOnlyDictionary<string, (string Ad, string Aciklama)> Hepsi = new Dictionary<string, (string, string)>
    {
        [Yonetici] = ("Yönetici", "Her şeyi görür ve değiştirir"),
        [Satis] = ("Satış", "Siparişler, talepler, teklifler ve takvim"),
        [Icerik] = ("İçerik", "Ürünler, kategoriler, kuponlar, kampanyalar, yazılar ve sayfalar"),
        [Teknisyen] = ("Teknisyen", "Yalnızca kendisine verilen montaj ve servis işleri"),
    };

    private static readonly Dictionary<string, string[]> Yollar = new()
    {
        [Satis] = ["siparisler", "siparis", "talepler", "teklifler", "teklif", "takvim", "dosya"],
        [Icerik] = ["urunler", "urun", "fiyatlar", "excel", "kategoriler", "kuponlar", "kampanyalar", "yazilar", "yazi", "sayfalar", "sayfa"],
        [Teknisyen] = ["takvim", "dosya"],
    };

    public static bool Izinli(string? rol, PathString yol)
    {
        var p = (yol.Value ?? "").ToLowerInvariant().Split('/', StringSplitOptions.RemoveEmptyEntries);
        var bolum = p.Length > 1 ? p[1] : "";
        return rol == Yonetici || bolum is "hesap" or "bildirim" || rol == Satis && bolum == "" || rol is not null && Yollar.TryGetValue(rol, out var y) && y.Contains(bolum);
    }

    public static string AnaSayfa(string? rol) => rol switch { Icerik => "/yonetim/urunler", Teknisyen => "/yonetim/takvim", _ => "/yonetim" };
}

/// <summary>RFC 6238 (SHA-1, 30 sn, 6 hane): Google Authenticator ve benzerleriyle uyumlu.</summary>
public static class Totp
{
    private const string Abece = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Base32(byte[] v)
    {
        var s = new System.Text.StringBuilder(); int tampon = 0, bit = 0;
        foreach (var x in v)
        {
            tampon = tampon << 8 | x; bit += 8;
            while (bit >= 5) { s.Append(Abece[tampon >> bit - 5 & 31]); bit -= 5; tampon &= (1 << bit) - 1; }
        }
        if (bit > 0) s.Append(Abece[tampon << 5 - bit & 31]);
        return s.ToString();
    }

    public static string Kod(byte[] anahtar, long adim)
    {
        Span<byte> m = stackalloc byte[8]; System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(m, adim);
        Span<byte> h = stackalloc byte[20]; HMACSHA1.HashData(anahtar, m, h);
        var o = h[19] & 15;
        return (((h[o] & 127) << 24 | h[o + 1] << 16 | h[o + 2] << 8 | h[o + 3]) % 1_000_000).ToString("D6");
    }

    /// <summary>Kod doğruysa kullanılan zaman adımı. Saat kayması için bir önceki ve sonraki adım da geçerlidir; kullanılmış adım kabul edilmez.</summary>
    public static long? Dogrula(byte[] anahtar, string kod, long saniye, long sonAdim)
    {
        kod = new string(kod.Where(char.IsAsciiDigit).ToArray());
        for (var a = saniye / 30 - 1; a <= saniye / 30 + 1; a++)
            if (a > sonAdim && Anahtar.EsitMi(Kod(anahtar, a), kod)) return a;
        return null;
    }
}

public sealed class HesapDeposu(Veritabani db, VeriYollari yollar, IDataProtectionProvider koruma, TimeProvider zaman, ILogger<HesapDeposu> log)
{
    private readonly IDataProtector _totp = koruma.CreateProtector("yonetici-totp");
    private readonly ITimeLimitedDataProtector _bilet = koruma.CreateProtector("yonetici-giris-bileti").ToTimeLimitedDataProtector();

    public Yonetici? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Yonetici>("SELECT * FROM Yonetici WHERE Id = @id", new { id }); }
    public Yonetici? Bul(ClaimsPrincipal k) => Bul(KimlikId(k));
    public static long KimlikId(ClaimsPrincipal k) => long.TryParse(k.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public List<Yonetici> Liste() { using var b = db.Ac(); return b.Query<Yonetici>("SELECT * FROM Yonetici ORDER BY Id").ToList(); }

    private volatile bool _kuruldu;
    public bool KurulduMu => _kuruldu || (_kuruldu = Liste().Count > 0);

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
        // Aynı anda iki istek gelirse ikincisi eklenemez
        if (b.Execute("INSERT INTO Yonetici(Id, KullaniciAdi, SifreOzeti, Damga) VALUES(1, @ad, @o, @d) ON CONFLICT DO NOTHING", new { ad = ad.Trim(), o = Sifre.Ozetle(sifre), d = Anahtar.Uret(24) }) == 0) return "Yönetici hesabı zaten var.";
        File.Delete(yollar.KurulumKoduDosyasi);
        return null;
    }

    public string? Ekle(string kullanici, string adSoyad, string rol, string sifre)
    {
        if (kullanici.Trim().Length is < 3 or > 60) return "Kullanıcı adı 3-60 karakter olmalı.";
        if (!Roller.Hepsi.ContainsKey(rol)) return "Rol seçin.";
        if (Sifre.Kontrol(sifre) is { } h) return h;
        if (Liste().Any(y => string.Equals(y.KullaniciAdi, kullanici.Trim(), StringComparison.OrdinalIgnoreCase))) return "Bu kullanıcı adı zaten var.";
        using var b = db.Ac();
        b.Execute("INSERT INTO Yonetici(KullaniciAdi, AdSoyad, Rol, SifreOzeti, Damga) VALUES(@k, @a, @rol, @o, @d)", new { k = kullanici.Trim(), a = adSoyad.Trim(), rol, o = Sifre.Ozetle(sifre), d = Anahtar.Uret(24) });
        return null;
    }

    /// <summary>Rol değişince ya da hesap silinince açık oturumlar düşer. Son yöneticiye dokunulamaz.</summary>
    public string? RolVer(long id, string rol)
    {
        if (!Roller.Hepsi.ContainsKey(rol)) return "Rol seçin.";
        using var b = db.Ac();
        return b.Execute("UPDATE Yonetici SET Rol = @rol, Damga = @d WHERE Id = @id AND (@rol = 'yonetici' OR EXISTS(SELECT 1 FROM Yonetici WHERE Rol = 'yonetici' AND Id <> @id))", new { id, rol, d = Anahtar.Uret(24) }) > 0 ? null : "En az bir yönetici kalmalı.";
    }

    public string? Sil(long id)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        if (b.Execute("DELETE FROM Yonetici WHERE Id = @id AND (Rol <> 'yonetici' OR EXISTS(SELECT 1 FROM Yonetici WHERE Rol = 'yonetici' AND Id <> @id))", new { id }, t) == 0) return "En az bir yönetici kalmalı.";
        b.Execute("UPDATE Talep SET TeknisyenId = NULL WHERE TeknisyenId = @id; UPDATE Siparis SET TeknisyenId = NULL WHERE TeknisyenId = @id", new { id }, t);
        t.Commit();
        return null;
    }

    public Yonetici? Dogrula(string ad, string sifre) =>
        Liste().Find(y => string.Equals(y.KullaniciAdi, ad.Trim(), StringComparison.OrdinalIgnoreCase)) is { } y && Sifre.DogruMu(y.SifreOzeti, sifre) ? y : null;

    public bool SifreDogruMu(long id, string sifre) => Bul(id) is { } y && Sifre.DogruMu(y.SifreOzeti, sifre);

    /// <summary>Yeni damga: diğer cihazlardaki oturumlar kapanır.</summary>
    public Yonetici SifreDegistir(long id, string yeni)
    {
        using (var b = db.Ac()) b.Execute("UPDATE Yonetici SET SifreOzeti = @o, Damga = @d WHERE Id = @id", new { id, o = Sifre.Ozetle(yeni), d = Anahtar.Uret(24) });
        return Bul(id)!;
    }

    // --- İki aşamalı giriş
    /// <summary>Şifresi doğrulanan kişi için beş dakikalık bilet; kod adımı bununla yapılır.</summary>
    public string BiletVer(Yonetici y) => _bilet.Protect($"{y.Id}|{y.Damga}", TimeSpan.FromMinutes(5));
    public Yonetici? BiletOku(string? bilet)
    {
        try { return _bilet.Unprotect(bilet ?? "").Split('|') is [var id, var damga] && Bul(long.Parse(id)) is { } y && Anahtar.EsitMi(y.Damga, damga) ? y : null; }
        catch (CryptographicException) { return null; }
    }

    public string TotpTaslagi() => _totp.Protect(Convert.ToBase64String(RandomNumberGenerator.GetBytes(20)));
    public byte[]? TotpAnahtari(string korunan) { try { return Convert.FromBase64String(_totp.Unprotect(korunan)); } catch (CryptographicException) { return null; } }

    /// <summary>Kod taslak anahtarla eşleşirse açar ve bir kez gösterilecek kurtarma kodlarını döndürür.</summary>
    public string[]? TotpAc(long id, string taslak, string kod)
    {
        if (TotpAnahtari(taslak) is not { } a || Totp.Dogrula(a, kod, zaman.GetUtcNow().ToUnixTimeSeconds(), 0) is not { } adim) return null;
        var kodlar = Enumerable.Range(0, 8).Select(_ => { var k = Anahtar.Uret(10).ToUpperInvariant(); return k[..5] + "-" + k[5..]; }).ToArray();
        using var b = db.Ac();
        b.Execute("UPDATE Yonetici SET Totp = @taslak, TotpAdim = @adim, KurtarmaKodlari = @k WHERE Id = @id", new { id, taslak, adim, k = string.Join(',', kodlar.Select(Sifre.KodOzeti)) });
        return kodlar;
    }

    public void TotpKapat(long id) { using var b = db.Ac(); b.Execute("UPDATE Yonetici SET Totp = '', TotpAdim = 0, KurtarmaKodlari = '' WHERE Id = @id", new { id }); }

    /// <summary>Uygulamadaki 6 haneli kod ya da tek kullanımlık kurtarma kodu.</summary>
    public bool KodDogrula(Yonetici y, string kod)
    {
        using var b = db.Ac();
        // Koşullu güncelleme: aynı kod iki istekte birden kullanılamaz
        if (TotpAnahtari(y.Totp) is { } a && Totp.Dogrula(a, kod, zaman.GetUtcNow().ToUnixTimeSeconds(), y.TotpAdim) is { } adim)
            return b.Execute("UPDATE Yonetici SET TotpAdim = @adim WHERE Id = @Id AND TotpAdim < @adim", new { adim, y.Id }) > 0;
        var ozet = Sifre.KodOzeti(kod);
        var kalan = y.KurtarmaKodlari.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        return kalan.Remove(ozet) && b.Execute("UPDATE Yonetici SET KurtarmaKodlari = @yeni WHERE Id = @Id AND KurtarmaKodlari = @KurtarmaKodlari", new { yeni = string.Join(',', kalan), y.Id, y.KurtarmaKodlari }) > 0;
    }
}

/// <summary>Müşteri hesapları. Yönetici oturumundan tamamen ayrı bir çerez kullanır.</summary>
public sealed class MusteriDeposu(Veritabani db, TimeProvider zaman)
{
    public Musteri? Bul(long id) { using var b = db.Ac(); return b.QueryFirstOrDefault<Musteri>("SELECT * FROM Musteri WHERE Id = @id", new { id }); }
    public Musteri? Epostayla(string e) { using var b = db.Ac(); return b.QueryFirstOrDefault<Musteri>("SELECT * FROM Musteri WHERE Eposta = @e", new { e = e.Trim() }); }
    public int Sayi() { using var b = db.Ac(); return b.ExecuteScalar<int>("SELECT COUNT(*) FROM Musteri"); }

    /// <summary>E-posta kayıtlıysa null.</summary>
    public Musteri? Ekle(string adSoyad, string eposta, string sifre)
    {
        using var b = db.Ac();
        return b.Execute("INSERT INTO Musteri(Eposta, SifreOzeti, Damga, AdSoyad, Olusturma) VALUES(@e, @o, @d, @a, @z) ON CONFLICT DO NOTHING",
            new { e = eposta.Trim(), o = Sifre.Ozetle(sifre), d = Anahtar.Uret(24), a = adSoyad.Trim(), z = zaman.Ms() }) > 0 ? Epostayla(eposta) : null;
    }

    // Kayıtlı olmayan e-postada da aynı süre harcanır: yanıt süresinden üyelik anlaşılmasın
    private static readonly string BosOzet = Sifre.Ozetle("yok");
    public Musteri? Dogrula(string eposta, string sifre)
    {
        var m = Epostayla(eposta);
        return Sifre.DogruMu(m?.SifreOzeti ?? BosOzet, sifre) && m is not null ? m : null;
    }

    public void Kaydet(Musteri m) { using var b = db.Ac(); b.Execute("UPDATE Musteri SET AdSoyad=@AdSoyad, Telefon=@Telefon, Il=@Il, Ilce=@Ilce, Adres=@Adres WHERE Id=@Id", m); }

    public Musteri SifreDegistir(long id, string yeni)
    {
        using (var b = db.Ac()) b.Execute("UPDATE Musteri SET SifreOzeti=@o, Damga=@d WHERE Id=@id; DELETE FROM SifreIstegi WHERE MusteriId=@id", new { id, o = Sifre.Ozetle(yeni), d = Anahtar.Uret(24) });
        return Bul(id)!;
    }

    /// <summary>Bir saat geçerli, tek kullanımlık sıfırlama kodu; veritabanında yalnızca özeti durur.</summary>
    public string SifirlamaKodu(long id)
    {
        var kod = Anahtar.Uret(40);
        using var b = db.Ac();
        b.Execute("DELETE FROM SifreIstegi WHERE Son < @z OR MusteriId = @id; INSERT INTO SifreIstegi VALUES(@o, @id, @son)", new { z = zaman.Ms(), id, o = Ozet(kod), son = zaman.Ms() + 3_600_000 });
        return kod;
    }

    public Musteri? KoduIle(string? kod)
    {
        using var b = db.Ac();
        return b.ExecuteScalar<long?>("SELECT MusteriId FROM SifreIstegi WHERE KodOzeti = @o AND Son > @z", new { o = Ozet(kod ?? ""), z = zaman.Ms() }) is { } id ? Bul(id) : null;
    }
    // Büyük/küçük harf ayrımı korunur (KodOzeti harfleri eşitlerdi)
    private static string Ozet(string kod) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(kod)));

    /// <summary>Hesabı siler. Siparişler yasal saklama süresi nedeniyle kalır, hesapla bağı kopar.</summary>
    public void Sil(long id)
    {
        using var b = db.Ac(); using var t = b.BeginTransaction();
        b.Execute("UPDATE Siparis SET MusteriId = NULL WHERE MusteriId = @id; DELETE FROM Musteri WHERE Id = @id", new { id }, t);
        t.Commit();
    }
}

public static class Oturum
{
    public const string Uye = "uye";

    public static void Ekle(IServiceCollection s)
    {
        s.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
        {
            o.LoginPath = o.AccessDeniedPath = "/yonetim/giris";
            Ortak(o, "kuantum_yonetim", SameSiteMode.Strict, 7);
            o.Events.OnValidatePrincipal = c => Denetle(c, c.HttpContext.RequestServices.GetRequiredService<HesapDeposu>().Bul(c.Principal!)?.Damga, null);
        }).AddCookie(Uye, o =>
        {
            o.LoginPath = "/uyelik/giris";
            Ortak(o, "kuantum_uye", SameSiteMode.Lax, 60);
            o.Events.OnValidatePrincipal = c => Denetle(c, c.HttpContext.RequestServices.GetRequiredService<MusteriDeposu>().Bul(HesapDeposu.KimlikId(c.Principal!))?.Damga, Uye);
        });
        s.AddAuthorization();
    }

    private static void Ortak(CookieAuthenticationOptions o, string ad, SameSiteMode site, int gun)
    {
        o.ReturnUrlParameter = "donus";
        o.Cookie.Name = ad; o.Cookie.HttpOnly = true; o.Cookie.SameSite = site; o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = TimeSpan.FromDays(gun); o.SlidingExpiration = true;
    }

    private static async Task Denetle(CookieValidatePrincipalContext c, string? damga, string? sema)
    {
        if (Anahtar.EsitMi(damga, c.Principal?.FindFirstValue("damga"))) return;
        c.RejectPrincipal();
        await c.HttpContext.SignOutAsync(sema);
    }

    public static Task Ac(HttpContext h, Yonetici y) => h.SignInAsync(Kimlik(CookieAuthenticationDefaults.AuthenticationScheme, y.Id, y.KullaniciAdi, y.Damga, y.Rol), new AuthenticationProperties { IsPersistent = true });
    public static Task Ac(HttpContext h, Musteri m) => h.SignInAsync(Uye, Kimlik(Uye, m.Id, m.AdSoyad, m.Damga, ""), new AuthenticationProperties { IsPersistent = true });

    private static ClaimsPrincipal Kimlik(string sema, long id, string ad, string damga, string rol) =>
        new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString()), new(ClaimTypes.Name, ad), new("damga", damga), new("rol", rol)], sema));

    public static string? Rol(this ClaimsPrincipal k) => k.FindFirstValue("rol");

    /// <summary>Girişli müşteri; istek başına bir kez okunur.</summary>
    public static async Task<Musteri?> Musteri(this HttpContext h)
    {
        if (h.Items.TryGetValue("uye", out var v)) return (Musteri?)v;
        var r = await h.AuthenticateAsync(Uye);
        var m = r.Succeeded ? h.RequestServices.GetRequiredService<MusteriDeposu>().Bul(HesapDeposu.KimlikId(r.Principal)) : null;
        h.Items["uye"] = m;
        return m;
    }
}
