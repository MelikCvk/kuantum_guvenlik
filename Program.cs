using Dapper;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

var builder = WebApplication.CreateBuilder(args);

VeriYollari yollar;
try
{
    yollar = new VeriYollari(builder.Configuration["VeriKlasoru"] ?? Path.Combine(builder.Environment.ContentRootPath, "App_Data"));
    yollar.YazmaDene();
}
catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
{
    // Sunucuda App_Data'ya yazma izni yoksa çökmek yerine açıklayıcı bir sayfa göster
    var bakim = builder.Build();
    bakim.Logger.LogCritical(ex, "App_Data klasörüne yazılamıyor. Uygulama havuzu kullanıcısına yazma izni verin.");
    bakim.Run(async c =>
    {
        c.Response.StatusCode = 503;
        c.Response.ContentType = "text/html; charset=utf-8";
        await c.Response.WriteAsync("<!DOCTYPE html><html lang=\"tr\"><meta charset=\"utf-8\"><title>Kurulum sürüyor</title><h1>Site kuruluyor</h1><p>Sunucuda App_Data klasörüne yazma izni verilmesi gerekiyor (Plesk → Dosya Yöneticisi → App_Data → İzinler).</p></html>");
    });
    bakim.Run();
    return;
}

var s = builder.Services;
s.AddSingleton(yollar);
s.AddSingleton(TimeProvider.System);
s.AddSingleton<Veritabani>();
s.AddSingleton<AyarDeposu>();
s.AddSingleton<HesapDeposu>();
s.AddSingleton<Katalog>();
s.AddSingleton<SiparisDeposu>();
s.AddSingleton<DosyaDeposu>();
s.AddSingleton<SayfaDeposu>();
s.AddSingleton<BankaDeposu>();
s.AddSingleton<TalepDeposu>();
s.AddSingleton<MusteriDeposu>();
s.AddSingleton<KuponDeposu>();
s.AddSingleton<YaziDeposu>();
s.AddSingleton<KampanyaDeposu>();
s.AddSingleton<TeklifDeposu>();
s.AddSingleton<TakvimDeposu>();
s.AddSingleton<UyeSiniri>();
s.AddSingleton<Bildirici>();
s.AddHostedService(p => p.GetRequiredService<Bildirici>());
s.AddSingleton<GirisSiniri>();
s.AddSingleton<TakipSiniri>();
s.AddSingleton<FormSiniri>();
s.AddSingleton<Postaci>();
s.AddHostedService(p => p.GetRequiredService<Postaci>());
s.AddHostedService<Bekci>();
s.AddHostedService<YedekAnligi>();
s.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(yollar.AnahtarKlasoru)).SetApplicationName("kuantum-guvenlik");
Oturum.Ekle(s);
s.AddRazorPages(o =>
    {
        o.Conventions.AddPageRoute("/Urunler", "/kategori/{kategori}");
        o.Conventions.AuthorizeFolder("/Yonetim");
        o.Conventions.AllowAnonymousToPage("/Yonetim/Giris");
        o.Conventions.AllowAnonymousToPage("/Yonetim/Kurulum");
    })
    .AddMvcOptions(o =>
    {
        o.ModelMetadataDetailsProviders.Add(new BosMetinSaglayici());
        TurkceDogrulama.Ekle(o);
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    });
s.Configure<RouteOptions>(o => o.LowercaseUrls = true);
s.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
s.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 28_000_000);

var app = builder.Build();

app.Services.GetRequiredService<Veritabani>().Hazirla();
Baslangic.Ekle(app.Services.GetRequiredService<Veritabani>(), app.Services.GetRequiredService<Katalog>(), TimeProvider.System);
UrunPaketi.Ekle(app.Services.GetRequiredService<Veritabani>(), app.Services.GetRequiredService<Katalog>(), app.Services.GetRequiredService<VeriYollari>(), app.Services.GetRequiredService<AyarDeposu>().Oku());
UrunPaketi.StokAc(app.Services.GetRequiredService<Veritabani>(), app.Services.GetRequiredService<Katalog>());
Seo.MetinleriEkle(app.Services.GetRequiredService<Veritabani>());
Seo.BolgeEkle(app.Services.GetRequiredService<Veritabani>(), app.Services.GetRequiredService<AyarDeposu>());
app.Services.GetRequiredService<HesapDeposu>().KurulumKoduHazirla();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/hata");
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStatusCodePagesWithReExecute("/hata", "?kod={0}");

app.Use(async (c, next) =>
{
    var h = c.Response.Headers;
    var yol = c.Request.Path;
    h.XContentTypeOptions = "nosniff";
    h.XFrameOptions = "DENY";
    // Sipariş adresindeki anahtar başka sitelere sızmasın
    h["Referrer-Policy"] = "same-origin";
    h.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data: blob:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'self'";
    if (yol.StartsWithSegments("/yonetim") || yol.StartsWithSegments("/siparis") || yol.StartsWithSegments("/siparis-ver") || yol.StartsWithSegments("/sepet") || yol.StartsWithSegments("/uyelik") || yol.StartsWithSegments("/teklif"))
    {
        h.CacheControl = "no-store";
        h["X-Robots-Tag"] = "noindex, nofollow";
    }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl =
        c.File.Name == "sw.js" ? "no-cache" : c.Context.Request.Query.ContainsKey("v") ? "public, max-age=31536000, immutable" : "public, max-age=3600",
});
app.UseRouting();
app.UseAuthentication();

app.Use(async (c, next) =>
{
    var yol = c.Request.Path;
    if (yol.StartsWithSegments("/yonetim"))
    {
        if (!yol.StartsWithSegments("/yonetim/kurulum") && !c.RequestServices.GetRequiredService<HesapDeposu>().KurulduMu) { c.Response.Redirect("/yonetim/kurulum"); return; }
        var rol = c.User.Rol();
        if (c.User.Identity?.IsAuthenticated == true && !yol.StartsWithSegments("/yonetim/giris") && !yol.StartsWithSegments("/yonetim/kurulum") && !Roller.Izinli(rol, yol))
        {
            if (yol.Value!.TrimEnd('/').Equals("/yonetim", StringComparison.OrdinalIgnoreCase)) c.Response.Redirect(Roller.AnaSayfa(rol)); else c.Response.StatusCode = 403;
            return;
        }
    }
    else if (c.User.Identity?.IsAuthenticated != true && c.GetEndpoint()?.Metadata.GetMetadata<BakimdaAcik>() is null && c.RequestServices.GetRequiredService<AyarDeposu>().Oku().BakimModu)
    {
        c.Response.StatusCode = 503;
        c.Response.Headers.RetryAfter = "3600";
        c.Response.ContentType = "text/html; charset=utf-8";
        var a = c.RequestServices.GetRequiredService<AyarDeposu>().Oku();
        var ad = System.Net.WebUtility.HtmlEncode(a.SiteAdi);
        await c.Response.WriteAsync($"<!DOCTYPE html><html lang=\"tr\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><meta name=\"robots\" content=\"noindex\"><title>{ad}</title><link rel=\"stylesheet\" href=\"/tema.css\"><link rel=\"stylesheet\" href=\"/css/site.css\"></head><body class=\"kapali\"><main><img src=\"/gorsel/kamera-06.webp\" alt=\"\"><h1>{ad}</h1><p>Sitemiz hazırlanıyor, çok yakında açılıyoruz.</p><p>{System.Net.WebUtility.HtmlEncode(a.Telefon)}</p></main></body></html>");
        return;
    }
    await next();
});
app.UseAuthorization();
app.MapRazorPages();

app.MapGet("/saglik", () => "tamam").WithMetadata(new BakimdaAcik());

app.MapGet("/g/{ad}", (string ad, DosyaDeposu d, HttpContext h) =>
{
    if (d.Bul(ad, false) is not var (yol, tur)) return Results.NotFound();
    h.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    return Results.File(yol, tur);
}).WithMetadata(new BakimdaAcik());

// Dekont ve talep fotoğrafı: yönetici ve satış; teknisyen yalnızca kendi işinin fotoğrafını görür
app.MapGet("/yonetim/dosya/{ad}", (string ad, DosyaDeposu d, TakvimDeposu takvim, HttpContext h) =>
    (h.User.Rol() != Roller.Teknisyen || takvim.FotoTeknisyenin(ad, HesapDeposu.KimlikId(h.User))) && d.Bul(ad, true) is var (yol, tur) ? Results.File(yol, tur) : Results.NotFound()).RequireAuthorization();

// Müşteri numara ve gizli anahtarla, panelde yetkili kişi numarayla açar
app.MapGet("/teklif/{no}/pdf", (string no, string? a, TeklifDeposu teklifler, AyarDeposu ayar, BankaDeposu bankalar, DosyaDeposu dosyalar, IWebHostEnvironment ortam, HttpContext h) =>
{
    var t = Roller.Izinli(h.User.Rol(), "/yonetim/teklif") ? teklifler.NoIle(no) : teklifler.Ac(no, a);
    if (t is null) return Results.NotFound();
    var s = ayar.Oku();
    // PDF kütüphanesi WebP okumaz
    var logo = dosyalar.Bul(s.Logo, false) is var (yol, tur) ? tur == "image/webp" ? null : yol : ortam.WebRootFileProvider.GetFileInfo("uygulama/logo.png").PhysicalPath;
    return Results.File(TeklifPdf.Olustur(t, s, bankalar.Liste(), logo), "application/pdf", $"teklif-{t.No}.pdf");
});

app.MapGet("/tema.css", (AyarDeposu ayar, HttpContext h) =>
{
    var a = ayar.Oku();
    h.Response.Headers.CacheControl = h.Request.Query.ContainsKey("v") ? "public, max-age=31536000, immutable" : "no-cache";
    return Results.Text($":root{{--ana:{a.AnaRenk};--ana-yazi:{Bicim.YaziRengi(a.AnaRenk)};--vurgu:{a.VurguRenk};--vurgu-yazi:{Bicim.YaziRengi(a.VurguRenk)}}}", "text/css; charset=utf-8");
}).WithMetadata(new BakimdaAcik());

app.MapGet("/uygulama.webmanifest", (AyarDeposu ayar, string? panel) =>
{
    var a = ayar.Oku();
    var y = panel == "1";
    var simge = a.Simge.Length > 0
        ? new[] { new { src = "/g/" + a.Simge, sizes = "512x512", type = "image/png", purpose = "any" } }
        : [new { src = "/uygulama/192.png", sizes = "192x192", type = "image/png", purpose = "any" }, new { src = "/uygulama/512.png", sizes = "512x512", type = "image/png", purpose = "any" }, new { src = "/uygulama/maske.png", sizes = "512x512", type = "image/png", purpose = "maskable" }];
    return Results.Json(new
    {
        id = y ? "/yonetim" : "/", name = y ? a.SiteAdi + " Yönetim" : a.SiteAdi, short_name = a.SiteAdi, lang = "tr",
        start_url = y ? "/yonetim" : "/", scope = "/", display = "standalone", background_color = a.AnaRenk, theme_color = a.AnaRenk, icons = simge,
    }, contentType: "application/manifest+json");
}).WithMetadata(new BakimdaAcik());

app.MapGet("/simge.png", (AyarDeposu ayar, DosyaDeposu d, IWebHostEnvironment ortam) => d.Bul(ayar.Oku().Simge, false) is var (yol, tur) ? Results.File(yol, tur) : Results.File(ortam.WebRootFileProvider.GetFileInfo("uygulama/180.png").PhysicalPath!, "image/png")).WithMetadata(new BakimdaAcik());
app.MapGet("/favicon.ico", () => Results.Redirect("/simge.png")).WithMetadata(new BakimdaAcik());

app.MapGet("/robots.txt", (HttpContext h, AyarDeposu a) => $"User-agent: *\nDisallow: /yonetim\nDisallow: /sepet\nDisallow: /siparis\n\nSitemap: {Adres.Kok(h, a.Oku())}/sitemap.xml\n");
app.MapGet("/sitemap.xml", (HttpContext h, AyarDeposu a, Veritabani db, Katalog kat) =>
{
    var kok = Adres.Kok(h, a.Oku());
    using var b = db.Ac();
    var l = new List<string> { "/", "/urunler", "/hizmet-talebi", "/rehber", "/iletisim" };
    l.AddRange(kat.Kategoriler().Where(k => k.UrunSayisi > 0).Select(k => "/kategori/" + k.Slug));
    l.AddRange(b.Query<string>("SELECT u.Slug FROM Urun u JOIN Kategori k ON k.Id = u.KategoriId WHERE u.Aktif = 1 AND k.Aktif = 1 AND u.Ornek = 0").Select(x => "/urun/" + x));
    l.AddRange(b.Query<string>("SELECT Slug FROM Sayfa WHERE Gorunur = 1").Select(x => "/sayfa/" + x));
    l.AddRange(b.Query<string>("SELECT Slug FROM Yazi WHERE Yayinda = 1").Select(x => "/rehber/" + x));
    return Results.Text("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n"
        + string.Concat(l.Select(x => $"<url><loc>{System.Security.SecurityElement.Escape(kok + x)}</loc></url>\n")) + "</urlset>", "application/xml; charset=utf-8");
});

app.Run();

/// <summary>Site ziyaretçilere kapalıyken de yanıt veren uçlar.</summary>
sealed class BakimdaAcik;

public static class Adres
{
    public static string Kok(HttpContext h, SiteAyari a) => a.SiteAdresi.Length > 0 ? a.SiteAdresi : $"{h.Request.Scheme}://{h.Request.Host}";
}

public partial class Program;

/// <summary>Formdaki boş metin kutularını null yerine "" olarak bağlar.</summary>
sealed class BosMetinSaglayici : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext c) { if (c.Key.ModelType == typeof(string)) c.DisplayMetadata.ConvertEmptyStringToNull = false; }
}
