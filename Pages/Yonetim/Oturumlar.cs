using Dapper;
using Guvenlik.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages.Yonetim;

public sealed class KurulumModel(HesapDeposu hesap, GirisSiniri sinir) : PageModel
{
    public IActionResult OnGet() => hesap.KurulduMu ? Redirect("/yonetim") : Page();

    public async Task<IActionResult> OnPostAsync(string kod, string ad, string sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { ModelState.AddModelError("", "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."); return Page(); }
        if (hesap.Kur(kod, ad, sifre) is { } h) { sinir.Sinir.Hata(ip); ModelState.AddModelError("", h); return Page(); }
        await Oturum.Ac(HttpContext, hesap.Bul(1)!);
        return Redirect("/yonetim");
    }
}

public sealed class GirisModel(HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PageModel
{
    /// <summary>Doluysa şifre doğrudur, kod beklenir.</summary>
    public string? Bilet { get; private set; }
    [BindProperty(SupportsGet = true)] public string? Donus { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? Redirect(Roller.AnaSayfa(User.Rol())) : Page();

    private bool Kilitli(string anahtar)
    {
        if (!sinir.Sinir.KilitliMi(anahtar)) return false;
        ModelState.AddModelError("", "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."); return true;
    }

    public async Task<IActionResult> OnPostAsync(string ad, string sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (Kilitli(ip)) return Page();
        if (hesap.Dogrula(ad, sifre) is not { } y) { sinir.Sinir.Hata(ip); ModelState.AddModelError("", "Kullanıcı adı ya da şifre yanlış."); return Page(); }
        if (y.Totp.Length > 0) { Bilet = hesap.BiletVer(y); return Page(); }
        return await Tamam(y, ip);
    }

    public async Task<IActionResult> OnPostKodAsync(string bilet, string kod)
    {
        var ip = Bicim.Ip(HttpContext);
        if (Kilitli(ip)) return Page();
        if (hesap.BiletOku(bilet) is not { } y) { ModelState.AddModelError("", "Süre doldu. Yeniden giriş yapın."); return Page(); }
        // Kod denemesi hesap başına da sınırlıdır: farklı adreslerden deneme yapılamaz
        if (Kilitli("kod:" + y.Id)) return Page();
        if (!hesap.KodDogrula(y, kod ?? "")) { sinir.Sinir.Hata(ip); sinir.Sinir.Hata("kod:" + y.Id); ModelState.AddModelError("", "Kod yanlış ya da daha önce kullanılmış."); Bilet = bilet; return Page(); }
        return await Tamam(y, ip);
    }

    private async Task<IActionResult> Tamam(Yonetici y, string ip)
    {
        sinir.Sinir.Temizle(ip); sinir.Sinir.Temizle("kod:" + y.Id);
        await Oturum.Ac(HttpContext, y);
        db.Kaydet(y.KullaniciAdi, "Giriş yaptı");
        return Redirect(Bicim.Donus(Donus, Roller.AnaSayfa(y.Rol)));
    }
}

public sealed class HesapModel(HesapDeposu hesap, Bildirici bildirici, GirisSiniri sinir, AyarDeposu ayarlar, Veritabani db) : PageModel
{
    public Yonetici Y { get; private set; } = new();
    public int CihazSayisi { get; private set; }
    public string AcikAnahtar { get; private set; } = "";
    public string? Taslak { get; private set; }
    public string GizliMetin { get; private set; } = "";
    public string Karekod { get; private set; } = "";
    public string[]? KurtarmaKodlari { get; private set; }
    public List<Models.Kayit> Kayitlar { get; private set; } = [];

    private void Yukle()
    {
        Y = hesap.Bul(User)!; CihazSayisi = bildirici.Sayi(Y.Id); AcikAnahtar = bildirici.AcikAnahtar;
        if (Y.Rol != Roller.Yonetici) return;
        using var b = db.Ac(); Kayitlar = b.Query<Models.Kayit>("SELECT * FROM Kayit ORDER BY Id DESC LIMIT 60").ToList();
    }
    public void OnGet() => Yukle();

    private bool SifreTamam(string? sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) TempData["Hata"] = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin.";
        else if (hesap.SifreDogruMu(HesapDeposu.KimlikId(User), sifre ?? "")) return true;
        else { sinir.Sinir.Hata(ip); TempData["Hata"] = "Şu anki şifre yanlış."; }
        return false;
    }

    public async Task<IActionResult> OnPostAsync(string eski, string yeni, string tekrar)
    {
        if (!SifreTamam(eski)) return RedirectToPage();
        if (Sifre.Kontrol(yeni) is { } h) TempData["Hata"] = h;
        else if (yeni != tekrar) TempData["Hata"] = "Yeni şifreler birbirini tutmuyor.";
        else
        {
            await Oturum.Ac(HttpContext, hesap.SifreDegistir(HesapDeposu.KimlikId(User), yeni));
            db.Kaydet(User.Identity!.Name!, "Şifreyi değiştirdi");
            TempData["Mesaj"] = "Şifre değişti. Diğer cihazlardaki oturumlar kapandı.";
        }
        return RedirectToPage();
    }

    public IActionResult OnPostTotpBasla(string? sifre)
    {
        if (!SifreTamam(sifre)) return RedirectToPage();
        Yukle(); TaslakGoster(hesap.TotpTaslagi());
        return Page();
    }

    private void TaslakGoster(string taslak)
    {
        if (hesap.TotpAnahtari(taslak) is not { } a) return;
        Taslak = taslak; GizliMetin = Totp.Base32(a);
        var kim = Uri.EscapeDataString(ayarlar.Oku().SiteAdi);
        using var u = new QRCoder.QRCodeGenerator();
        using var d = u.CreateQrCode($"otpauth://totp/{kim}:{Uri.EscapeDataString(Y.KullaniciAdi)}?secret={GizliMetin}&issuer={kim}", QRCoder.QRCodeGenerator.ECCLevel.M);
        using var p = new QRCoder.PngByteQRCode(d);
        Karekod = "data:image/png;base64," + Convert.ToBase64String(p.GetGraphic(6));
    }

    public IActionResult OnPostTotpAc(string taslak, string? kod)
    {
        var id = HesapDeposu.KimlikId(User);
        KurtarmaKodlari = hesap.TotpAc(id, taslak, kod ?? "");
        Yukle();
        if (KurtarmaKodlari is null) { TaslakGoster(taslak); ModelState.AddModelError("", "Kod yanlış. Uygulamadaki güncel kodu yazın."); }
        else db.Kaydet(User.Identity!.Name!, "İki aşamalı girişi açtı");
        return Page();
    }

    public IActionResult OnPostTotpKapat(string? sifre)
    {
        if (SifreTamam(sifre)) { hesap.TotpKapat(HesapDeposu.KimlikId(User)); db.Kaydet(User.Identity!.Name!, "İki aşamalı girişi kapattı"); TempData["Mesaj"] = "İki aşamalı giriş kapandı."; }
        return RedirectToPage();
    }

    public IActionResult OnPostAbone(string uc, string p256dh, string auth) =>
        bildirici.Ekle(new(uc ?? "", p256dh ?? "", auth ?? ""), HesapDeposu.KimlikId(User), null) ? new OkResult() : BadRequest();
    public IActionResult OnPostAboneSil(string uc) { bildirici.Cikar(uc ?? "", HesapDeposu.KimlikId(User)); return new OkResult(); }
    public IActionResult OnPostDene() { bildirici.Kisiye(HesapDeposu.KimlikId(User), "Deneme bildirimi", "Bildirimler bu cihazda çalışıyor.", "/yonetim/hesap"); TempData["Mesaj"] = "Deneme bildirimi gönderildi."; return RedirectToPage(); }

    public async Task<IActionResult> OnPostCikisAsync() { await HttpContext.SignOutAsync(); return Redirect("/yonetim/giris"); }
}

public sealed class EkipModel(HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PanelModel(db)
{
    public List<Yonetici> Liste { get; private set; } = [];
    public long Ben => HesapDeposu.KimlikId(User);
    public void OnGet() => Liste = hesap.Liste();

    private bool SifreTamam(string? sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) TempData["Hata"] = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin.";
        else if (hesap.SifreDogruMu(Ben, sifre ?? "")) return true;
        else { sinir.Sinir.Hata(ip); TempData["Hata"] = "Kendi şifrenizi yanlış yazdınız. Hiçbir şey değişmedi."; }
        return false;
    }

    private IActionResult Bitir(string? hata, string ne) { if (hata is null) Kaydet(ne); else TempData["Hata"] = hata; return RedirectToPage(); }

    public IActionResult OnPostEkle(string kullanici, string adSoyad, string rol, string yeniSifre, string? sifre) =>
        SifreTamam(sifre) ? Bitir(hesap.Ekle(kullanici, adSoyad, rol, yeniSifre), $"Ekibe eklendi: {kullanici.Trim()}, {Roller.Hepsi.GetValueOrDefault(rol).Ad}") : RedirectToPage();

    public IActionResult OnPostRol(long id, string rol, string? sifre) =>
        id == Ben ? Bitir("Kendi rolünüzü değiştiremezsiniz.", "") : SifreTamam(sifre) ? Bitir(hesap.RolVer(id, rol), $"Rol değişti: {hesap.Bul(id)?.KullaniciAdi}, {Roller.Hepsi.GetValueOrDefault(rol).Ad}") : RedirectToPage();

    public IActionResult OnPostSifre(long id, string yeniSifre, string? sifre)
    {
        if (!SifreTamam(sifre)) return RedirectToPage();
        if (hesap.Bul(id) is not { } y) return NotFound();
        if (Sifre.Kontrol(yeniSifre) is { } h) return Bitir(h, "");
        hesap.SifreDegistir(id, yeniSifre); hesap.TotpKapat(id);
        return Bitir(null, $"Şifre yenilendi: {y.KullaniciAdi}");
    }

    public IActionResult OnPostSil(long id, string? sifre)
    {
        if (id == Ben) return Bitir("Kendi hesabınızı silemezsiniz.", "");
        if (!SifreTamam(sifre)) return RedirectToPage();
        var ad = hesap.Bul(id)?.KullaniciAdi;
        return Bitir(hesap.Sil(id), $"Ekipten çıkarıldı: {ad}");
    }
}
