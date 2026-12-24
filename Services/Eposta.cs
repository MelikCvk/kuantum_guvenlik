using System.Threading.Channels;
using Guvenlik.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Guvenlik.Services;

public sealed record Mektup(string Kime, string Konu, string Metin);

/// <summary>E-postalar arka planda gider: posta sunucusu yavaş ya da kapalıysa müşteri beklemez, sipariş etkilenmez.</summary>
public sealed class Postaci(AyarDeposu ayarlar, ILogger<Postaci> log) : BackgroundService
{
    private readonly Channel<Mektup> _kuyruk = Channel.CreateBounded<Mektup>(new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Birak(string kime, string konu, string metin) { if (Bicim.Eposta(kime)) _kuyruk.Writer.TryWrite(new(kime, konu, metin)); }

    public void Yoneticiye(string konu, string metin) => Birak(ayarlar.Oku().BildirimEposta, konu, metin);

    public void Musteriye(Siparis s, string baglanti, string ek = "")
    {
        var a = ayarlar.Oku();
        Birak(s.Eposta, $"{s.No} numaralı siparişiniz: {Durumlar.Adlar[s.Durum]}",
            $"Merhaba {s.AdSoyad},\n\n{s.No} numaralı siparişinizin durumu: {Durumlar.Adlar[s.Durum]}.\n{(ek.Length > 0 ? "\n" + ek + "\n" : "")}\nSiparişinizi buradan takip edebilirsiniz:\n{baglanti}\n\n{a.SiteAdi}\n{a.Telefon}");
    }

    public async Task Gonder(Mektup m, CancellationToken iptal = default)
    {
        var a = ayarlar.Oku();
        if (a.SmtpSunucu.Length == 0 || a.SmtpKullanici.Length == 0) throw new InvalidOperationException("SMTP sunucusu ya da gönderen hesap girilmemiş.");
        var p = new MimeMessage { Subject = m.Konu, Body = new TextPart("plain") { Text = m.Metin } };
        p.From.Add(new MailboxAddress(a.SiteAdi, a.SmtpKullanici));
        p.To.Add(MailboxAddress.Parse(m.Kime));
        using var c = new SmtpClient { Timeout = 20_000 };
        await c.ConnectAsync(a.SmtpSunucu, a.SmtpPort, a.SmtpPort == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, iptal);
        await c.AuthenticateAsync(a.SmtpKullanici, ayarlar.SmtpSifresi(a) ?? "", iptal);
        await c.SendAsync(new MailKit.SendRequest(p), iptal);
        await c.DisconnectAsync(true, iptal);
    }

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        try
        {
            await foreach (var m in _kuyruk.Reader.ReadAllAsync(iptal))
            {
                if (ayarlar.Oku().SmtpSunucu.Length == 0) continue;
                try { await Gonder(m, iptal); }
                catch (Exception e) when (e is not OperationCanceledException || !iptal.IsCancellationRequested) { log.LogWarning(e, "E-posta gönderilemedi: {Konu}", m.Konu); }
            }
        }
        catch (OperationCanceledException) { }
    }
}
