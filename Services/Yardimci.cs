using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Guvenlik.Services;

public static class Anahtar
{
    private const string Harfler = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static string Uret(int uzunluk) => RandomNumberGenerator.GetString(Harfler, uzunluk);
    public static bool EsitMi(string? a, string? b) => a is not null && b is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
}

/// <summary>Zaman: veritabanında UTC milisaniye, ekranda Türkiye saati.</summary>
public static class Saat
{
    private static readonly TimeZoneInfo Turkiye =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Istanbul", out var tz) ? tz
        : TimeZoneInfo.TryFindSystemTimeZoneById("Turkey Standard Time", out tz) ? tz
        : TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "TRT", "TRT");

    public static long Ms(this TimeProvider z) => z.GetUtcNow().ToUnixTimeMilliseconds();
    public static DateTime Yerel(long ms) => TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeMilliseconds(ms), Turkiye).DateTime;
    /// <summary>Türkiye takvim günü: yyyy-MM-dd.</summary>
    public static string Gun(long ms) => Yerel(ms).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Yaz(long ms) => Yerel(ms).ToString("d MMMM yyyy HH:mm", Bicim.Tr);
    /// <summary>Türkiye gününün / ayının başlangıcı (UTC ms).</summary>
    public static long GunBasi(long ms) => Utc(Yerel(ms).Date);
    public static long AyBasi(long ms) { var y = Yerel(ms); return Utc(new DateTime(y.Year, y.Month, 1)); }
    private static long Utc(DateTime yerel) => new DateTimeOffset(yerel, Turkiye.GetUtcOffset(yerel)).ToUnixTimeMilliseconds();
}

public static partial class Bicim
{
    public static readonly CultureInfo Tr = new("tr-TR");

    public static string Tl(long kurus) => (kurus / 100m).ToString(kurus % 100 == 0 ? "N0" : "N2", Tr) + " TL";
    /// <summary>Form kutusu için: 1250,5 → "1250,50".</summary>
    public static string Kutu(long? kurus) => kurus is { } k ? (k / 100m).ToString(k % 100 == 0 ? "0" : "0.00", Tr) : "";

    /// <summary>
    /// "1.250,50", "1250.5", "1 250" → kuruş. Tek ayırıcıdan sonra üç hane varsa binliktir (1.250 = 1250 TL).
    /// Boş, eksi ya da okunamayan değer null.
    /// </summary>
    public static long? Kurus(string? s)
    {
        s = (s ?? "").Replace("TL", "", StringComparison.OrdinalIgnoreCase).Replace("₺", "").Replace(" ", "").Trim();
        if (!ParaDeseni().IsMatch(s)) return null;
        var son = s.LastIndexOfAny([',', '.']);
        var ondalik = son >= 0 && s.Length - son - 1 <= 2;
        var tam = (ondalik ? s[..son] : s).Replace(".", "").Replace(",", "");
        var kesir = ondalik ? s[(son + 1)..].PadRight(2, '0') : "00";
        return long.TryParse(tam + kesir, out var k) && k <= 10_000_000_00 ? k : null;
    }

    public static string Sade(string s)
    {
        var b = new StringBuilder();
        foreach (var c in s.ToLower(Tr).Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c == 'ı' ? 'i' : c);
        return b.ToString();
    }

    public static string Slug(string s)
    {
        var y = SlugDisi().Replace(Sade(s), "-").Trim('-');
        return y.Length == 0 ? "urun" : y.Length > 80 ? y[..80].Trim('-') : y;
    }

    /// <summary>Geçerli Türkiye cep/sabit numarası → "05321234567"; değilse null.</summary>
    public static string? Telefon(string? s)
    {
        var n = new string((s ?? "").Where(char.IsAsciiDigit).ToArray());
        if (n.StartsWith("0090")) n = n[4..]; else if (n.StartsWith("90") && n.Length == 12) n = n[2..]; else if (n.StartsWith('0')) n = n[1..];
        return n.Length == 10 && n[0] is >= '2' and <= '5' ? "0" + n : null;
    }

    public static bool Eposta(string? s) => s is { Length: <= 120 } && EpostaDeseni().IsMatch(s);

    /// <summary>TR IBAN (26 karakter, mod 97) → boşluksuz; değilse null.</summary>
    public static string? Iban(string? s)
    {
        var i = new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (i.Length != 26 || !i.StartsWith("TR") || !i[2..].All(char.IsAsciiDigit)) return null;
        var kalan = 0;
        foreach (var c in i[4..] + "2927" + i[2..4]) kalan = (kalan * 10 + (c - '0')) % 97;
        return kalan == 1 ? i : null;
    }

    public static string IbanYaz(string i) => string.Join(' ', i.Chunk(4).Select(c => new string(c)));

    /// <summary>Panelde yazılan düz metni güvenli HTML'e çevirir: "## Başlık", "- madde", boş satır = yeni paragraf.</summary>
    public static string Html(string metin)
    {
        var b = new StringBuilder(); var liste = false; var p = new List<string>();
        void Bitir()
        {
            if (p.Count > 0) { b.Append("<p>").AppendJoin("<br>", p).Append("</p>"); p.Clear(); }
            if (liste) { b.Append("</ul>"); liste = false; }
        }
        foreach (var ham in metin.ReplaceLineEndings("\n").Split('\n'))
        {
            var s = ham.Trim(); var e = WebUtility.HtmlEncode(s);
            if (s.Length == 0) Bitir();
            else if (s.StartsWith("## ")) { Bitir(); b.Append("<h2>").Append(WebUtility.HtmlEncode(s[3..])).Append("</h2>"); }
            else if (s.StartsWith("- "))
            {
                if (!liste) { Bitir(); b.Append("<ul>"); liste = true; }
                b.Append("<li>").Append(WebUtility.HtmlEncode(s[2..])).Append("</li>");
            }
            else { if (liste) Bitir(); p.Add(e); }
        }
        Bitir();
        return b.ToString();
    }

    /// <summary>Zemin renginin üzerinde okunabilen yazı rengi.</summary>
    public static string YaziRengi(string hex)
    {
        double K(int i) { var v = Convert.ToInt32(hex.Substring(i, 2), 16) / 255d; return v <= .03928 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); }
        var l = .2126 * K(1) + .7152 * K(3) + .0722 * K(5);
        return 1.05 / (l + .05) >= (l + .05) / .0605 ? "#ffffff" : "#101a20";
    }

    public static string Ip(HttpContext h) => h.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor";
    public static string Donus(string? a, string varsayilan) =>
        !string.IsNullOrEmpty(a) && a.StartsWith('/') && !a.StartsWith("//") && !a.StartsWith("/\\") ? a : varsayilan;

    [GeneratedRegex(@"^\d{1,3}([.,]\d{3})+([.,]\d{1,2})?$|^\d+([.,]\d{1,2})?$")] private static partial Regex ParaDeseni();
    [GeneratedRegex(@"[^a-z0-9]+")] private static partial Regex SlugDisi();
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s.]+$")] private static partial Regex EpostaDeseni();
}
