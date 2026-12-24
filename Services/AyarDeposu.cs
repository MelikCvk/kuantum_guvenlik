using System.Text.Json;
using Dapper;
using Guvenlik.Models;
using Microsoft.AspNetCore.DataProtection;

namespace Guvenlik.Services;

public sealed class AyarDeposu(Veritabani db, IDataProtectionProvider koruma)
{
    private readonly IDataProtector _k = koruma.CreateProtector("smtp-sifre");
    private volatile string? _json;

    /// <summary>Her çağrıda yeni kopya döner; değiştirmek kayıtlı ayarı etkilemez.</summary>
    public SiteAyari Oku()
    {
        if (_json is null) { using var b = db.Ac(); _json = b.ExecuteScalar<string?>("SELECT Deger FROM Ayar WHERE Anahtar = 'site'") ?? "{}"; }
        return JsonSerializer.Deserialize<SiteAyari>(_json)!;
    }

    public void Yaz(SiteAyari a)
    {
        var j = JsonSerializer.Serialize(a);
        using var b = db.Ac();
        b.Execute("INSERT INTO Ayar VALUES('site', @j) ON CONFLICT(Anahtar) DO UPDATE SET Deger = @j", new { j });
        _json = j;
    }

    public string Sifrele(string s) => _k.Protect(s);
    public string? SmtpSifresi(SiteAyari a)
    {
        try { return a.SmtpSifre.Length == 0 ? null : _k.Unprotect(a.SmtpSifre); }
        catch (System.Security.Cryptography.CryptographicException) { return null; }
    }
}
