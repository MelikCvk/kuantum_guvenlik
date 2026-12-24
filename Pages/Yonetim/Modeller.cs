using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages.Yonetim;

public abstract class PanelModel(Veritabani db) : PageModel
{
    protected string Kim => User.Identity?.Name ?? "?";
    protected void Kaydet(string ne, string? mesaj = null) { db.Kaydet(Kim, ne); TempData["Mesaj"] = mesaj ?? ne + "."; }
}

public sealed class PanelUrunlerModel(Katalog katalog, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true)] public string Ara { get; set; } = "";
    [BindProperty(SupportsGet = true)] public long? Kategori { get; set; }
    [BindProperty(SupportsGet = true)] public bool Azalan { get; set; }
    public void OnGet() { }

    public IActionResult OnPostOrnekler() { Kaydet($"{katalog.OrnekleriSil()} örnek ürün silindi"); return Redirect("/yonetim/urunler"); }

    public IActionResult OnPostFiyat(long? kat, string? marka, string yuzde)
    {
        if (!decimal.TryParse((yuzde ?? "").Replace('.', ',').Trim('%', ' '), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Bicim.Tr, out var y) || y is < -90 or > 500 or 0)
            TempData["Hata"] = "Yüzde -90 ile 500 arasında bir sayı olmalı.";
        else Kaydet($"{katalog.TopluFiyat(kat, marka, y)} ürünün fiyatı %{y.ToString(Bicim.Tr)} değişti");
        return Redirect("/yonetim/urunler");
    }
}

public sealed class PanelUrunModel(Katalog katalog, DosyaDeposu dosyalar, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Urun U { get; set; } = new() { Stok = 1 };
    [BindProperty] public string Fiyat { get; set; } = "";
    [BindProperty] public string EskiFiyat { get; set; } = "";
    [BindProperty] public string MontajFiyat { get; set; } = "";
    [BindProperty] public int EskiStok { get; set; }

    public IActionResult OnGet(long? id)
    {
        if (id is not { } i) return Page();
        if (katalog.Bul(i) is not { } u) return NotFound();
        (U, Fiyat, EskiFiyat, MontajFiyat, EskiStok) = (u, Bicim.Kutu(u.Fiyat), Bicim.Kutu(u.EskiFiyat), Bicim.Kutu(u.MontajFiyat), u.Stok);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(long? id, List<IFormFile> fotolar, List<string> silinecek)
    {
        var eski = id is { } i ? katalog.Bul(i) : null;
        if (id is not null && eski is null) return NotFound();
        // Formdan gelmemesi gereken alanlar kayıttan alınır
        (U.Id, U.Slug, U.Gorseller, U.Ornek) = (eski?.Id ?? 0, eski?.Slug ?? "", eski?.Gorseller ?? "", false);
        U.Ad = U.Ad.Trim(); U.Marka = U.Marka.Trim(); U.StokKodu = U.StokKodu.Trim();
        if (U.Ad.Length is < 2 or > 160) ModelState.AddModelError("", "Ürün adı 2-160 karakter olmalı.");
        if (katalog.Kategoriler(true).All(k => k.Id != U.KategoriId)) ModelState.AddModelError("", "Kategori seçin.");
        if (Bicim.Kurus(Fiyat) is { } f and > 0) U.Fiyat = f; else ModelState.AddModelError("", "Fiyatı 1.250 ya da 1.250,50 biçiminde yazın.");
        U.EskiFiyat = Bos(EskiFiyat, "İndirim öncesi fiyat"); U.MontajFiyat = Bos(MontajFiyat, "Montaj bedeli");
        if (U.EskiFiyat is { } e && e <= U.Fiyat) ModelState.AddModelError("", "İndirim öncesi fiyat, satış fiyatından yüksek olmalı.");
        if (U.Stok is < 0 or > 1_000_000) ModelState.AddModelError("", "Stok 0 ya da daha büyük olmalı.");
        if (U.KdvOrani is < 0 or > 50) ModelState.AddModelError("", "KDV oranı 0-50 arasında olmalı.");
        var liste = U.GorselListesi.ToList();
        if (liste.Count - silinecek.Count + fotolar.Count > 12) ModelState.AddModelError("", "Bir üründe en fazla 12 fotoğraf olabilir.");
        if (!ModelState.IsValid) return Page();

        var hatalar = new List<string>();
        liste = liste.Except(silinecek).OrderBy(g => int.TryParse(Request.Form["sira_" + g], out var s) ? s : 99).ToList();
        foreach (var d in fotolar)
        {
            var (ad, hata) = await dosyalar.Kaydet(d, ozel: false);
            if (ad is null) hatalar.Add($"{d.FileName}: {hata}"); else liste.Add(ad);
        }
        U.Gorseller = string.Join(',', liste);
        var kayitId = katalog.Kaydet(U, EskiStok);
        foreach (var g in silinecek.Where(g => eski!.GorselListesi.Contains(g))) dosyalar.Sil(g, false);
        Kaydet($"Ürün kaydedildi: {U.Ad}, {Bicim.Tl(U.Fiyat)}", "Kaydedildi.");
        if (hatalar.Count > 0) TempData["Hata"] = string.Join(" ", hatalar);
        return Redirect("/yonetim/urun/" + kayitId);
    }

    private long? Bos(string s, string ad)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (Bicim.Kurus(s) is { } k) return k;
        ModelState.AddModelError("", ad + " için geçerli bir tutar yazın.");
        return null;
    }

    public IActionResult OnPostSil(long id)
    {
        if (katalog.Bul(id) is not { } u) return NotFound();
        katalog.Sil(id);
        foreach (var g in u.GorselListesi) dosyalar.Sil(g, false);
        Kaydet($"Ürün silindi: {u.Ad}");
        return Redirect("/yonetim/urunler");
    }
}

public sealed class KategorilerModel(Katalog katalog, Veritabani db) : PanelModel(db)
{
    private static readonly string[] Ikonlar = ["kamera", "dome", "wifi", "bebek", "solar", "kayit", "paket", "alarm", "gecis", "kablo"];
    public void OnGet() { }

    public IActionResult OnPost(long id, string ad, string ikon, int sira, string aciklama, bool aktif)
    {
        ad = ad.Trim();
        if (ad.Length is < 2 or > 60 || !Ikonlar.Contains(ikon)) TempData["Hata"] = "Kategori adı 2-60 karakter olmalı.";
        else { katalog.KategoriKaydet(new() { Id = id, Ad = ad, Ikon = ikon, Sira = sira, Aciklama = aciklama.Trim(), Aktif = aktif }); Kaydet($"Kategori kaydedildi: {ad}"); }
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id)
    {
        if (katalog.KategoriSil(id)) Kaydet("Kategori silindi"); else TempData["Hata"] = "İçinde ürün olan kategori silinemez. Önce ürünleri taşıyın ya da kategoriyi gizleyin.";
        return RedirectToPage();
    }
}

public sealed class BankalarModel(BankaDeposu bankalar, HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PanelModel(db)
{
    public void OnGet() { }

    private bool SifreTamam(string? sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { TempData["Hata"] = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return false; }
        if (hesap.SifreDogruMu(sifre ?? "")) return true;
        sinir.Sinir.Hata(ip); TempData["Hata"] = "Şifre yanlış. Hesap değiştirilmedi."; return false;
    }

    public IActionResult OnPost(Banka k, string? sifre)
    {
        if (!SifreTamam(sifre)) return RedirectToPage();
        if (Bicim.Iban(k.Iban) is not { } iban) TempData["Hata"] = "IBAN hatalı. TR ile başlayan 26 karakteri kontrol edin.";
        else if (k.BankaAdi.Trim().Length < 2 || k.Sahip.Trim().Length < 3) TempData["Hata"] = "Banka adını ve hesap sahibini yazın.";
        else { bankalar.Kaydet(new() { Id = k.Id, BankaAdi = k.BankaAdi.Trim(), Sahip = k.Sahip.Trim(), Iban = iban, Aktif = k.Aktif }); Kaydet($"Banka hesabı kaydedildi: {k.BankaAdi}, {iban}"); }
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id, string? sifre) { if (SifreTamam(sifre)) { bankalar.Sil(id); Kaydet("Banka hesabı silindi"); } return RedirectToPage(); }
}

public sealed class PanelSiparisModel(SiparisDeposu siparisler, Postaci posta, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    public Siparis S { get; private set; } = new();
    public IActionResult OnGet(long id) { if (siparisler.Bul(id) is not { } s) return NotFound(); S = s; return Page(); }

    public IActionResult OnPostDurum(long id, string yeni)
    {
        if (!siparisler.DurumDegistir(id, yeni, Kim)) TempData["Hata"] = "Siparişin durumu bu arada değişmiş. Güncel haline bakıp tekrar deneyin.";
        else if (siparisler.Bul(id) is { } s)
        {
            Kaydet($"Sipariş {s.No}: {Durumlar.Adlar[yeni]}");
            posta.Musteriye(s, $"{Adres.Kok(HttpContext, ayarlar.Oku())}/siparis/{s.No}?a={s.Anahtar}", yeni switch
            {
                Durumlar.Kargoda when s.TakipNo.Length > 0 => $"Kargo: {s.KargoFirma}, takip numarası {s.TakipNo}",
                Durumlar.Bekliyor => $"Dekontunuzla ödemenizi eşleştiremedik. Lütfen kontrol edip yeniden yükleyin. Son ödeme: {Saat.Yaz(s.SonOdeme)}", _ => "",
            });
        }
        return RedirectToPage(new { id });
    }

    public IActionResult OnPostNot(long id, string icNot, string kargoFirma, string takipNo)
    { siparisler.NotKaydet(id, icNot, kargoFirma.Trim(), takipNo.Trim()); TempData["Mesaj"] = "Kaydedildi."; return RedirectToPage(new { id }); }
}

public sealed class TaleplerModel(TalepDeposu talepler, Veritabani db) : PanelModel(db)
{
    public void OnGet() { }

    public IActionResult OnPost(long id, string durum, string randevu, string icNot, string liste)
    {
        if (!Talep.TalepDurumlari.ContainsKey(durum)) return BadRequest();
        if (durum == "planlandi" && !DateTime.TryParse(randevu, CultureInfo.InvariantCulture, out _)) TempData["Hata"] = "Randevu vermek için tarih ve saat seçin.";
        else { talepler.Guncelle(id, durum, randevu, icNot); Kaydet($"Talep güncellendi: {Talep.TalepDurumlari[durum]}"); }
        return Redirect("/yonetim/talepler?durum=" + Uri.EscapeDataString(liste));
    }
}

public sealed class PanelSayfaModel(SayfaDeposu sayfalar, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Sayfa S { get; set; } = new() { Sira = 50 };
    public IActionResult OnGet(string? slug) { if (slug is null) return Page(); if (sayfalar.Bul(slug) is not { } s) return NotFound(); S = s; return Page(); }

    public IActionResult OnPost(string? slug)
    {
        var eski = slug is null ? null : sayfalar.Bul(slug);
        if (slug is not null && eski is null) return NotFound();
        S.Baslik = S.Baslik.Trim(); S.Slug = slug ?? ""; S.Zorunlu = eski?.Zorunlu ?? false;
        if (S.Baslik.Length is < 2 or > 120) ModelState.AddModelError("", "Başlık 2-120 karakter olmalı.");
        if (S.Zorunlu && S.Icerik.Trim().Length < 50) ModelState.AddModelError("", "Bu metin sipariş için gereklidir, boş bırakılamaz.");
        if (slug is null && sayfalar.Bul(Bicim.Slug(S.Baslik)) is not null) ModelState.AddModelError("", "Bu başlıkta bir sayfa zaten var.");
        if (!ModelState.IsValid) return Page();
        if (slug is null) S.Slug = Bicim.Slug(S.Baslik);
        sayfalar.Kaydet(S);
        Kaydet($"Sayfa kaydedildi: {S.Baslik}");
        return Redirect("/yonetim/sayfa/" + S.Slug);
    }

    public IActionResult OnPostSil(string slug) { sayfalar.Sil(slug); Kaydet($"Sayfa silindi: {slug}"); return Redirect("/yonetim/sayfalar"); }
}

public sealed class AyarlarModel(AyarDeposu ayarlar, DosyaDeposu dosyalar, Postaci posta, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true, Name = "bolum")] public string Bolum { get; set; } = SiteAyari.F;
    public SiteAyari A { get; private set; } = new();

    public static IEnumerable<(PropertyInfo Ozellik, DisplayAttribute Gorunum, string? Ipucu, DataType? Tur)> Alanlar(string bolum) =>
        from o in typeof(SiteAyari).GetProperties()
        let g = o.GetCustomAttribute<DisplayAttribute>()
        where g?.GroupName == bolum
        select (o, g, o.GetCustomAttribute<UIHintAttribute>()?.UIHint, o.GetCustomAttribute<DataTypeAttribute>()?.DataType);

    public void OnGet() { if (!SiteAyari.Bolumler.Contains(Bolum)) Bolum = SiteAyari.F; A = ayarlar.Oku(); }

    public async Task<IActionResult> OnPostAsync(List<string> kaldir)
    {
        if (!SiteAyari.Bolumler.Contains(Bolum)) return BadRequest();
        A = ayarlar.Oku();
        var silinecek = new List<string>();
        foreach (var (o, g, ipucu, tur) in Alanlar(Bolum))
        {
            var s = Request.Form[o.Name].ToString().Trim();
            if (ipucu is "gorsel" or "simge")
            {
                var eski = (string)o.GetValue(A)!;
                var dosya = Request.Form.Files[o.Name];
                if (dosya is { Length: > 0 })
                {
                    var (ad, hata) = await dosyalar.Kaydet(dosya, false);
                    if (ad is null || ipucu == "simge" && !ad.EndsWith(".png")) { dosyalar.Sil(ad, false); ModelState.AddModelError("", $"{g.Name}: {hata ?? "PNG yükleyin."}"); continue; }
                    o.SetValue(A, ad); silinecek.Add(eski);
                }
                else if (kaldir.Contains(o.Name)) { o.SetValue(A, ""); silinecek.Add(eski); }
                continue;
            }
            if (tur == DataType.Password) { if (s.Length > 0) o.SetValue(A, ayarlar.Sifrele(s)); continue; }
            if (o.PropertyType == typeof(bool)) o.SetValue(A, s == "true");
            else if (ipucu == "para") { if (Bicim.Kurus(s.Length == 0 ? "0" : s) is { } k) o.SetValue(A, k); else ModelState.AddModelError("", g.Name + " için geçerli bir tutar yazın."); }
            else if (o.PropertyType == typeof(int)) { if (int.TryParse(s, out var n)) o.SetValue(A, n); else ModelState.AddModelError("", g.Name + " bir sayı olmalı."); }
            else o.SetValue(A, s);
            foreach (var kural in o.GetCustomAttributes<ValidationAttribute>())
                if (kural.GetValidationResult(o.GetValue(A), new ValidationContext(A) { DisplayName = g.Name!, MemberName = o.Name }) is { } h && !(kural is RegularExpressionAttribute && s.Length == 0))
                    ModelState.AddModelError("", kural.ErrorMessage ?? (kural is StringLengthAttribute u ? $"{g.Name} en fazla {u.MaximumLength} karakter olabilir." : kural is RangeAttribute r ? $"{g.Name} {r.Minimum}-{r.Maximum} arasında olmalı." : $"{g.Name} boş olamaz."));
        }
        // Renk boş gelirse site renksiz kalmasın
        if (A.AnaRenk.Length != 7 || A.VurguRenk.Length != 7) ModelState.AddModelError("", "Renk seçin.");
        if (!ModelState.IsValid) return Page();
        ayarlar.Yaz(A);
        foreach (var d in silinecek) dosyalar.Sil(d, false);
        Kaydet($"Ayarlar kaydedildi: {Bolum}", "Ayarlar kaydedildi.");
        return RedirectToPage(new { bolum = Bolum });
    }

    public async Task<IActionResult> OnPostDenemeAsync(CancellationToken iptal)
    {
        var a = ayarlar.Oku();
        if (!Bicim.Eposta(a.BildirimEposta)) TempData["Hata"] = "Önce bildirim adresini kaydedin.";
        else
            try { await posta.Gonder(new(a.BildirimEposta, "Deneme e-postası", "E-posta ayarlarınız çalışıyor."), iptal); TempData["Mesaj"] = $"{a.BildirimEposta} adresine gönderildi."; }
            catch (Exception e) when (e is not OperationCanceledException) { TempData["Hata"] = "Gönderilemedi: " + e.Message; }
        return RedirectToPage(new { bolum = SiteAyari.E });
    }
}
