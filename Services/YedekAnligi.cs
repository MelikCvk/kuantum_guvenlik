namespace Guvenlik.Services;

/// <summary>
/// Gece yedeği App_Data'yı site çalışırken FTP ile indirir; o sırada site.db, -wal ve -shm farklı anlarda
/// kopyalanabildiği için tutarsız olabilir. Bu servis saatte bir veritabanının tutarlı bir kopyasını
/// (VACUUM INTO) App_Data/yedek-anlik/site.db olarak yazar; yedek bunu da taşır, geri yükleme
/// asıl kopya bozuksa bunu kullanır.
/// </summary>
public sealed class YedekAnligi(Veritabani db, VeriYollari yollar, ILogger<YedekAnligi> log) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromHours(1);

    public string Dosya => Path.Combine(yollar.Kok, "yedek-anlik", "site.db");

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(2), iptal); // açılışı yavaşlatmasın
            while (!iptal.IsCancellationRequested)
            {
                Al();
                await Task.Delay(Aralik, iptal);
            }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Tutarlı kopyayı önce geçici dosyaya yazar, sonra eskisinin yerine koyar (yarım dosya kalmaz).</summary>
    public bool Al()
    {
        var gecici = Dosya + ".yeni";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Dosya)!);
            File.Delete(gecici);
            using (var b = db.Ac())
                Veritabani.Calistir(b, "VACUUM INTO $d", ("$d", gecici));
            File.Move(gecici, Dosya, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
        {
            log.LogWarning(e, "Veritabanının yedek anlık kopyası alınamadı");
            try { File.Delete(gecici); } catch (IOException) { }
            return false;
        }
    }
}
