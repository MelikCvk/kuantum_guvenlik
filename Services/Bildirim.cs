using System.Text.Json;
using System.Threading.Channels;
using Dapper;
using Microsoft.AspNetCore.DataProtection;
using WebPush;

namespace Guvenlik.Services;

/// <summary>
/// Telefona ve bilgisayara anlık bildirim (Web Push). Yöneticiler rolüne göre, müşteri yalnızca kendi siparişi için abone olur.
/// Gönderim arka plandadır; bildirim gitmezse sipariş etkilenmez.
/// </summary>
public sealed class Bildirici(Veritabani db, AyarDeposu ayarlar, IDataProtectionProvider koruma, TimeProvider zaman, ILogger<Bildirici> log) : BackgroundService
{
    public sealed record Abone(string Uc, string P256dh, string Auth);
    private sealed record Paket(Abone Kime, string Govde);

    // Sunucu yalnızca bilinen tarayıcı bildirim servislerine istek atar
    private static readonly string[] Servisler = [".googleapis.com", ".push.services.mozilla.com", ".notify.windows.com", ".push.apple.com"];
    private readonly Channel<Paket> _kuyruk = Channel.CreateBounded<Paket>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropWrite });
    private readonly IDataProtector _k = koruma.CreateProtector("vapid");
    private readonly Lock _kilit = new();
    private (string Acik, string Gizli)? _anahtar;

    private (string Acik, string Gizli) Anahtarlar()
    {
        lock (_kilit)
        {
            if (_anahtar is { } a) return a;
            using var b = db.Ac();
            if (b.ExecuteScalar<string?>("SELECT Deger FROM Ayar WHERE Anahtar = 'vapid'") is { } kayit && kayit.Split('|') is [var acik, var gizli])
                try { return (_anahtar = (acik, _k.Unprotect(gizli))).Value; }
                catch (System.Security.Cryptography.CryptographicException) { b.Execute("DELETE FROM Abonelik"); }   // anahtar kaybolduysa eski abonelikler çalışmaz
            var y = VapidHelper.GenerateVapidKeys();
            b.Execute("INSERT INTO Ayar VALUES('vapid', @d) ON CONFLICT(Anahtar) DO UPDATE SET Deger = @d", new { d = y.PublicKey + "|" + _k.Protect(y.PrivateKey) });
            return (_anahtar = (y.PublicKey, y.PrivateKey)).Value;
        }
    }
    public string AcikAnahtar => Anahtarlar().Acik;

    public static bool Gecerli(Abone a) =>
        a.Uc.Length < 1000 && a.P256dh.Length is > 60 and < 120 && a.Auth.Length is > 10 and < 60
        && Uri.TryCreate(a.Uc, UriKind.Absolute, out var u) && u.Scheme == "https" && u.IsDefaultPort && Servisler.Any(s => ("." + u.Host).EndsWith(s, StringComparison.OrdinalIgnoreCase));

    public bool Ekle(Abone a, long? yonetici, long? siparis)
    {
        if (!Gecerli(a)) return false;
        using var b = db.Ac();
        // Aynı cihaz hem yönetici hem müşteri olabilir: yönetici aboneliği müşteri kaydıyla ezilmez
        b.Execute("""
            INSERT INTO Abonelik(Uc, P256dh, Auth, YoneticiId, SiparisId, Olusturma) VALUES(@Uc, @P256dh, @Auth, @yonetici, @siparis, @z)
            ON CONFLICT(Uc) DO UPDATE SET P256dh = @P256dh, Auth = @Auth, YoneticiId = COALESCE(@yonetici, YoneticiId), SiparisId = COALESCE(@siparis, SiparisId)
            """, new { a.Uc, a.P256dh, a.Auth, yonetici, siparis, z = zaman.Ms() });
        return true;
    }

    public void Cikar(string uc, long yonetici) { using var b = db.Ac(); b.Execute("DELETE FROM Abonelik WHERE Uc = @uc AND YoneticiId = @yonetici", new { uc, yonetici }); }
    public int Sayi(long yonetici) { using var b = db.Ac(); return b.ExecuteScalar<int>("SELECT COUNT(*) FROM Abonelik WHERE YoneticiId = @yonetici", new { yonetici }); }

    private void Birak(IEnumerable<Abone> kime, string baslik, string metin, string yol)
    {
        var g = JsonSerializer.Serialize(new { baslik, metin, yol });
        foreach (var a in kime) _kuyruk.Writer.TryWrite(new(a, g));
    }

    /// <summary>Sayfayı görme yetkisi olan yöneticilere gider.</summary>
    public void Panele(string baslik, string metin, string yol)
    {
        using var b = db.Ac();
        Birak(b.Query<(string Uc, string P, string A, string Rol)>("SELECT a.Uc, a.P256dh, a.Auth, y.Rol FROM Abonelik a JOIN Yonetici y ON y.Id = a.YoneticiId")
            .Where(x => Roller.Izinli(x.Rol, yol)).Select(x => new Abone(x.Uc, x.P, x.A)).ToList(), baslik, metin, yol);
    }

    public void Kisiye(long yonetici, string baslik, string metin, string yol)
    { using var b = db.Ac(); Birak(b.Query<Abone>("SELECT Uc, P256dh, Auth FROM Abonelik WHERE YoneticiId = @yonetici", new { yonetici }).ToList(), baslik, metin, yol); }

    public void Siparise(Models.Siparis s)
    { using var b = db.Ac(); Birak(b.Query<Abone>("SELECT Uc, P256dh, Auth FROM Abonelik WHERE SiparisId = @Id", new { s.Id }).ToList(), $"Sipariş {s.No}", Models.Durumlar.Adlar[s.Durum], $"/siparis/{s.No}?a={s.Anahtar}"); }

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        using var http = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(20) };
        using var istemci = new WebPushClient(http);
        try
        {
            await foreach (var p in _kuyruk.Reader.ReadAllAsync(iptal))
            {
                try
                {
                    var (acik, gizli) = Anahtarlar();
                    var a = ayarlar.Oku();
                    var kim = a.SiteAdresi.StartsWith("https://") ? a.SiteAdresi : Bicim.Eposta(a.Eposta) ? "mailto:" + a.Eposta : "https://localhost";
                    await istemci.SendNotificationAsync(new PushSubscription(p.Kime.Uc, p.Kime.P256dh, p.Kime.Auth), p.Govde, new VapidDetails(kim, acik, gizli), iptal);
                }
                catch (WebPushException e) when (e.StatusCode is System.Net.HttpStatusCode.Gone or System.Net.HttpStatusCode.NotFound)
                { using var b = db.Ac(); b.Execute("DELETE FROM Abonelik WHERE Uc = @Uc", p.Kime); }
                catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested) { log.LogWarning("Bildirim gönderilemedi: {Neden}", e.Message); }
            }
        }
        catch (OperationCanceledException) { }
    }
}
