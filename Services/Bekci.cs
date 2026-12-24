using Guvenlik.Models;

namespace Guvenlik.Services;

/// <summary>Dakikada bir süresi dolan siparişleri iptal eder; dört dakikada bir siteye istek atıp IIS'in uygulamayı uyutmasını önler.</summary>
public sealed class Bekci(SiparisDeposu siparisler, AyarDeposu ayarlar, Postaci posta, Bildirici bildirici, IHostEnvironment ortam, ILogger<Bekci> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        using var saat = new PeriodicTimer(TimeSpan.FromMinutes(1));
        try
        {
            for (var tur = 0; ; tur++)
            {
                try
                {
                    var adres = ayarlar.Oku().SiteAdresi;
                    foreach (var id in siparisler.SuresiDolanlariIptalEt())
                        if (siparisler.Bul(id) is { } s)
                        {
                            bildirici.Siparise(s);
                            if (adres.Length > 0) posta.Musteriye(s, $"{adres}/siparis/{s.No}?a={s.Anahtar}", "Ödeme süresi dolduğu için siparişiniz iptal edildi. Ödeme yaptıysanız lütfen bize ulaşın.");
                        }
                    if (ortam.IsProduction() && tur % 4 == 1 && adres.Length > 0) using (await http.GetAsync(adres + "/saglik", iptal)) { }
                }
                catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested) { log.LogWarning(e, "Zamanlı iş tamamlanamadı"); }
                await saat.WaitForNextTickAsync(iptal);
            }
        }
        catch (OperationCanceledException) { }
    }
}
