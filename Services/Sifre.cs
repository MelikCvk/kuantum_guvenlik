using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Guvenlik.Services;

/// <summary>Şifre özeti: "pbkdf2-sha256$yineleme$tuz$özet" (PBKDF2-SHA256, 600.000 yineleme).</summary>
public static class Sifre
{
    private const int Yineleme = 600_000;

    public static string Ozetle(string sifre)
    {
        var tuz = RandomNumberGenerator.GetBytes(16);
        var ozet = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(sifre), tuz, Yineleme, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Yineleme}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(ozet)}";
    }

    public static bool DogruMu(string kayitli, string sifre)
    {
        var p = kayitli.Split('$');
        if (p.Length != 4 || p[0] != "pbkdf2-sha256" || !int.TryParse(p[1], out var yineleme)) return false;
        var beklenen = Convert.FromBase64String(p[3]);
        var gelen = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(sifre), Convert.FromBase64String(p[2]), yineleme, HashAlgorithmName.SHA256, beklenen.Length);
        return CryptographicOperations.FixedTimeEquals(beklenen, gelen);
    }

    public static string? Kontrol(string? sifre) =>
        string.IsNullOrEmpty(sifre) || sifre.Length < 10 ? "Şifre en az 10 karakter olmalı." :
        sifre.Length > 128 ? "Şifre en fazla 128 karakter olabilir." : null;

    /// <summary>Kayıt anahtarı gibi yüksek entropili kodlar için hızlı özet (PBKDF2 gerekmez).</summary>
    public static string KodOzeti(string kod) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(KodNormalle(kod))));

    /// <summary>"qrm-8f2a k9pq…" → "QRM8F2AK9PQ…": tire, boşluk ve harf büyüklüğü önemsiz.</summary>
    public static string KodNormalle(string kod) =>
        new string(kod.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}

/// <summary>
/// Kaba kuvvet koruması: bir IP'den 15 dk içinde 5 hatalı deneme olursa 15 dk kilit.
/// Giriş ve kayıt sayfaları ayrı örnek kullanır.
/// </summary>
public sealed class DenemeSiniri(TimeProvider zaman)
{
    private const int AzamiHata = 5;
    private static readonly TimeSpan Sure = TimeSpan.FromMinutes(15);
    private readonly ConcurrentDictionary<string, Kayit> _kayitlar = new();

    public bool KilitliMi(string ip) =>
        _kayitlar.TryGetValue(ip, out var k) && k.KilitBitis > zaman.GetUtcNow();

    public void Hata(string ip)
    {
        var simdi = zaman.GetUtcNow();
        var k = _kayitlar.GetOrAdd(ip, _ => new Kayit { IlkHata = simdi });
        lock (k)
        {
            if (simdi - k.IlkHata > Sure) { k.Sayi = 0; k.IlkHata = simdi; }
            if (++k.Sayi >= AzamiHata) k.KilitBitis = simdi + Sure;
        }
        // Eski kayıtları ara ara temizle
        if (_kayitlar.Count > 10_000)
            foreach (var (anahtar, eski) in _kayitlar)
                if (simdi - eski.IlkHata > Sure && eski.KilitBitis < simdi) _kayitlar.TryRemove(anahtar, out _);
    }

    public void Temizle(string ip) => _kayitlar.TryRemove(ip, out _);

    private sealed class Kayit
    {
        public int Sayi;
        public DateTimeOffset IlkHata;
        public DateTimeOffset KilitBitis;
    }
}

public sealed class GirisSiniri(TimeProvider zaman) { public DenemeSiniri Sinir { get; } = new(zaman); }
public sealed class UyeSiniri(TimeProvider zaman) { public DenemeSiniri Sinir { get; } = new(zaman); }
public sealed class TakipSiniri(TimeProvider zaman) { public DenemeSiniri Sinir { get; } = new(zaman); }

/// <summary>Herkese açık formlar: bir IP'den saatte en çok bu kadar gönderim.</summary>
public sealed class FormSiniri(TimeProvider zaman)
{
    public const int Saatlik = 20;
    private readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> _gonderimler = new();

    public bool HakVar(string ip, string form)
    {
        var simdi = zaman.GetUtcNow();
        if (_gonderimler.Count > 10_000) _gonderimler.Clear();
        var q = _gonderimler.GetOrAdd(form + "|" + ip, _ => new());
        lock (q)
        {
            while (q.Count > 0 && simdi - q.Peek() >= TimeSpan.FromHours(1)) q.Dequeue();
            if (q.Count >= Saatlik) return false;
            q.Enqueue(simdi);
            return true;
        }
    }
}
