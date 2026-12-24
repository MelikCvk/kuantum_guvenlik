using System.Text.RegularExpressions;

namespace Guvenlik.Services;

/// <summary>
/// Açık görseller (ürün, logo) App_Data/gorseller'de ve /g/{ad} ile herkese; dekont ve talep fotoğrafları
/// App_Data/ozel'de ve yalnızca girişli yöneticiye açıktır. Tür, dosyanın ilk baytlarından anlaşılır.
/// </summary>
public sealed partial class DosyaDeposu(VeriYollari yollar)
{
    public const long Azami = 5 * 1024 * 1024;

    public async Task<(string? Ad, string? Hata)> Kaydet(IFormFile f, bool ozel, bool pdf = false)
    {
        if (f.Length == 0) return (null, "Dosya boş.");
        if (f.Length > Azami) return (null, "Dosya en fazla 5 MB olabilir.");
        using var m = new MemoryStream((int)f.Length);
        await f.CopyToAsync(m);
        var v = m.ToArray();
        var uz = Uzanti(v);
        if (uz is null || uz == ".pdf" && !pdf) return (null, pdf ? "JPG, PNG, WebP ya da PDF yükleyin." : "JPG, PNG ya da WebP yükleyin.");
        var klasor = ozel ? yollar.OzelKlasoru : yollar.GorselKlasoru;
        Directory.CreateDirectory(klasor);
        var ad = System.Security.Cryptography.RandomNumberGenerator.GetString("abcdefghijklmnopqrstuvwxyz0123456789", 24) + uz;
        await File.WriteAllBytesAsync(Path.Combine(klasor, ad), v);
        return (ad, null);
    }

    public (string Yol, string Tur)? Bul(string? ad, bool ozel)
    {
        if (ad is null || !Desen().IsMatch(ad)) return null;
        var yol = Path.Combine(ozel ? yollar.OzelKlasoru : yollar.GorselKlasoru, ad);
        return File.Exists(yol) ? (yol, Path.GetExtension(ad) switch { ".png" => "image/png", ".webp" => "image/webp", ".pdf" => "application/pdf", _ => "image/jpeg" }) : null;
    }

    public void Sil(string? ad, bool ozel) { if (Bul(ad, ozel) is { } d) try { File.Delete(d.Yol); } catch (IOException) { } }

    internal static string? Uzanti(ReadOnlySpan<byte> v) =>
        v.Length < 12 ? null
        : v[0] == 0xFF && v[1] == 0xD8 && v[2] == 0xFF ? ".jpg"
        : v[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }) ? ".png"
        : v[..4].SequenceEqual("RIFF"u8) && v[8..12].SequenceEqual("WEBP"u8) ? ".webp"
        : v[..5].SequenceEqual("%PDF-"u8) ? ".pdf" : null;

    [GeneratedRegex(@"^[a-z0-9]{24}\.(jpg|png|webp|pdf)$")] private static partial Regex Desen();
}
