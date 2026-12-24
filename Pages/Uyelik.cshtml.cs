using System.ComponentModel.DataAnnotations;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public abstract class UyelikTaban(UyeSiniri sinir) : PageModel
{
    protected bool Kilitli()
    {
        if (!sinir.Sinir.KilitliMi(Bicim.Ip(HttpContext))) return false;
        ModelState.AddModelError("", "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."); return true;
    }
    protected void HataSay() => sinir.Sinir.Hata(Bicim.Ip(HttpContext));
    protected void Temizle() => sinir.Sinir.Temizle(Bicim.Ip(HttpContext));
}

public sealed class UyelikModel(MusteriDeposu musteriler, SiparisDeposu siparisler, UyeSiniri sinir) : UyelikTaban(sinir)
{
    public sealed class Form
    {
        [Display(Name = "Ad soyad"), Required, StringLength(100, MinimumLength = 3)] public string AdSoyad { get; set; } = "";
        [Display(Name = "Telefon"), StringLength(30)] public string Telefon { get; set; } = "";
        [Display(Name = "İl"), StringLength(40)] public string Il { get; set; } = "";
        [Display(Name = "İlçe"), StringLength(40)] public string Ilce { get; set; } = "";
        [Display(Name = "Adres"), StringLength(400)] public string Adres { get; set; } = "";
    }
    public Form F { get; private set; } = new();
    public Musteri M { get; private set; } = new();
    public List<Siparis> Siparisler { get; private set; } = [];

    private async Task<bool> Yukle()
    {
        if (await HttpContext.Musteri() is not { } m) return false;
        M = m; Siparisler = siparisler.Musterinin(m.Id);
        F = new() { AdSoyad = m.AdSoyad, Telefon = m.Telefon, Il = m.Il, Ilce = m.Ilce, Adres = m.Adres };
        return true;
    }

    public async Task<IActionResult> OnGetAsync() => await Yukle() ? Page() : Redirect("/uyelik/giris");

    public async Task<IActionResult> OnPostBilgiAsync(Form f)
    {
        if (!await Yukle()) return Redirect("/uyelik/giris");
        F = f;
        var tel = Bicim.Telefon(f.Telefon);
        if (f.Telefon.Trim() != "" && tel is null) ModelState.AddModelError("F.Telefon", "Telefonu 05xx xxx xx xx biçiminde yazın.");
        if (!ModelState.IsValid) return Page();
        (M.AdSoyad, M.Telefon, M.Il, M.Ilce, M.Adres) = (f.AdSoyad.Trim(), tel ?? "", f.Il.Trim(), f.Ilce.Trim(), f.Adres.Trim());
        musteriler.Kaydet(M); TempData["Mesaj"] = "Bilgileriniz kaydedildi.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSifreAsync(string? eski, string? yeni)
    {
        if (!await Yukle()) return Redirect("/uyelik/giris");
        if (Kilitli()) return Page();
        if (musteriler.Dogrula(M.Eposta, eski ?? "") is null) { HataSay(); ModelState.AddModelError("", "Şu anki şifre yanlış."); return Page(); }
        if (Sifre.Kontrol(yeni) is { } h) { ModelState.AddModelError("", h); return Page(); }
        await Oturum.Ac(HttpContext, musteriler.SifreDegistir(M.Id, yeni!));
        TempData["Mesaj"] = "Şifreniz değişti. Diğer cihazlardaki oturumlar kapandı.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSilAsync(string? sifre)
    {
        if (!await Yukle()) return Redirect("/uyelik/giris");
        if (Kilitli()) return Page();
        if (musteriler.Dogrula(M.Eposta, sifre ?? "") is null) { HataSay(); ModelState.AddModelError("", "Şifre yanlış. Hesabınız silinmedi."); return Page(); }
        musteriler.Sil(M.Id); await HttpContext.SignOutAsync(Oturum.Uye);
        return Redirect("/");
    }

    public async Task<IActionResult> OnPostCikisAsync() { await HttpContext.SignOutAsync(Oturum.Uye); return Redirect("/"); }
}

public sealed class UyeGirisModel(MusteriDeposu musteriler, UyeSiniri sinir) : UyelikTaban(sinir)
{
    [BindProperty(SupportsGet = true)] public string? Donus { get; set; }
    [BindProperty] public string Eposta { get; set; } = "";
    public async Task<IActionResult> OnGetAsync() => await HttpContext.Musteri() is null ? Page() : Redirect("/uyelik");

    public async Task<IActionResult> OnPostAsync(string? sifre)
    {
        if (Kilitli()) return Page();
        if (musteriler.Dogrula(Eposta, sifre ?? "") is not { } m) { HataSay(); ModelState.AddModelError("", "E-posta ya da şifre yanlış."); return Page(); }
        Temizle(); await Oturum.Ac(HttpContext, m);
        return Redirect(Bicim.Donus(Donus, "/uyelik"));
    }
}

public sealed class UyeKayitModel(MusteriDeposu musteriler, FormSiniri form, UyeSiniri sinir) : UyelikTaban(sinir)
{
    [BindProperty(SupportsGet = true)] public string? Donus { get; set; }
    [BindProperty] public string AdSoyad { get; set; } = "";
    [BindProperty] public string Eposta { get; set; } = "";
    public async Task<IActionResult> OnGetAsync() => await HttpContext.Musteri() is null ? Page() : Redirect("/uyelik");

    public async Task<IActionResult> OnPostAsync(string? sifre)
    {
        if (AdSoyad.Trim().Length is < 3 or > 100) ModelState.AddModelError("", "Adınızı ve soyadınızı yazın.");
        if (!Bicim.Eposta(Eposta.Trim())) ModelState.AddModelError("", "Geçerli bir e-posta adresi yazın.");
        if (Sifre.Kontrol(sifre) is { } h) ModelState.AddModelError("", h);
        if (ModelState.IsValid && !form.HakVar(Bicim.Ip(HttpContext), "kayit")) ModelState.AddModelError("", "Kısa sürede çok fazla deneme yapıldı. Biraz sonra tekrar deneyin.");
        if (!ModelState.IsValid) return Page();
        if (musteriler.Ekle(AdSoyad, Eposta, sifre!) is not { } m) { ModelState.AddModelError("", "Bu e-postayla hesap var. Giriş yapın ya da şifrenizi yenileyin."); return Page(); }
        await Oturum.Ac(HttpContext, m);
        return Redirect(Bicim.Donus(Donus, "/uyelik"));
    }
}

public sealed class UyeSifreModel(MusteriDeposu musteriler, Postaci posta, AyarDeposu ayarlar, FormSiniri form, UyeSiniri sinir) : UyelikTaban(sinir)
{
    [BindProperty(SupportsGet = true)] public string? Kod { get; set; }
    public bool Gonderildi { get; private set; }
    public bool KodGecerli { get; private set; }
    public void OnGet() => KodGecerli = Kod is not null && musteriler.KoduIle(Kod) is not null;

    public IActionResult OnPostIste(string? eposta)
    {
        if (!form.HakVar(Bicim.Ip(HttpContext), "sifre")) { ModelState.AddModelError("", "Kısa sürede çok fazla istek yapıldı. Biraz sonra tekrar deneyin."); return Page(); }
        // E-postanın kayıtlı olup olmadığı söylenmez. Bağlantı yalnızca ayarlardaki site adresiyle kurulur, istekteki adresle değil
        var a = ayarlar.Oku();
        if (a.SiteAdresi.Length > 0 && Bicim.Eposta(eposta?.Trim()) && musteriler.Epostayla(eposta!) is { } m)
            posta.Birak(m.Eposta, $"{a.SiteAdi}: şifrenizi yenileyin", $"Merhaba {m.AdSoyad},\n\nYeni şifre belirlemek için bir saat içinde bu bağlantıyı açın:\n{a.SiteAdresi}/uyelik/sifre?kod={musteriler.SifirlamaKodu(m.Id)}\n\nBu isteği siz yapmadıysanız bir şey yapmanız gerekmez.\n\n{a.SiteAdi}");
        Gonderildi = true;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? sifre)
    {
        if (Kilitli()) return Page();
        if (musteriler.KoduIle(Kod) is not { } m) { HataSay(); ModelState.AddModelError("", "Bağlantının süresi dolmuş. Yeniden isteyin."); return Page(); }
        KodGecerli = true;
        if (Sifre.Kontrol(sifre) is { } h) { ModelState.AddModelError("", h); return Page(); }
        await Oturum.Ac(HttpContext, musteriler.SifreDegistir(m.Id, sifre!));
        TempData["Mesaj"] = "Yeni şifreniz kaydedildi.";
        return Redirect("/uyelik");
    }
}

/// <summary>Müşterinin teklifi inceleyip yanıtladığı sayfa; adresteki gizli anahtarla açılır.</summary>
public sealed class TeklifModel(TeklifDeposu teklifler, BankaDeposu bankalar, Postaci posta, Bildirici bildirici, AyarDeposu ayarlar, FormSiniri form) : PageModel
{
    public Teklif T { get; private set; } = new();
    public List<Banka> Bankalar { get; private set; } = [];
    public bool SuresiGecti { get; private set; }
    private bool Yukle(string no, string? a) { if (teklifler.Ac(no, a) is not { } t) return false; T = t; Bankalar = bankalar.Liste(); SuresiGecti = teklifler.SuresiGecti(t); return true; }
    public IActionResult OnGet(string no, string? a) => Yukle(no, a) ? Page() : NotFound();

    public IActionResult OnPost(string no, string? a, bool kabul, long gorulen)
    {
        if (!Yukle(no, a)) return NotFound();
        if (!form.HakVar(Bicim.Ip(HttpContext), "teklif") || !teklifler.Yanitla(T.Id, kabul, gorulen)) TempData["Mesaj"] = "Teklif bu arada değişti ya da süresi doldu. Güncel haline bakıp tekrar deneyin.";
        else
        {
            var ne = kabul ? "Teklif kabul edildi" : "Teklif reddedildi";
            bildirici.Panele(ne, $"{T.AdSoyad}, {Bicim.Tl(T.Toplam)}", $"/yonetim/teklif/{T.Id}");
            posta.Yoneticiye($"{ne}: {T.No}", $"{T.AdSoyad}, {T.Telefon}\n{Bicim.Tl(T.Toplam)}\n\n{Adres.Kok(HttpContext, ayarlar.Oku())}/yonetim/teklif/{T.Id}");
        }
        return Redirect($"/teklif/{T.No}?a={T.Anahtar}");
    }
}
