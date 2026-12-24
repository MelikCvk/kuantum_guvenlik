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
        await Oturum.Ac(HttpContext, ad.Trim(), hesap.Damga()!);
        return Redirect("/yonetim");
    }
}

public sealed class GirisModel(HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PageModel
{
    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true ? Redirect("/yonetim") : Page();

    public async Task<IActionResult> OnPostAsync(string ad, string sifre, string? donus)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { ModelState.AddModelError("", "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."); return Page(); }
        if (hesap.Dogrula(ad, sifre) is not { } damga) { sinir.Sinir.Hata(ip); ModelState.AddModelError("", "Kullanıcı adı ya da şifre yanlış."); return Page(); }
        sinir.Sinir.Temizle(ip);
        await Oturum.Ac(HttpContext, ad.Trim(), damga);
        db.Kaydet(ad.Trim(), "Giriş yaptı");
        return Redirect(Bicim.Donus(donus, "/yonetim"));
    }
}

public sealed class HesapModel(HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PageModel
{
    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string eski, string yeni, string tekrar)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) TempData["Hata"] = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin.";
        else if (!hesap.SifreDogruMu(eski)) { sinir.Sinir.Hata(ip); TempData["Hata"] = "Şu anki şifre yanlış."; }
        else if (Sifre.Kontrol(yeni) is { } h) TempData["Hata"] = h;
        else if (yeni != tekrar) TempData["Hata"] = "Yeni şifreler birbirini tutmuyor.";
        else
        {
            var ad = User.Identity!.Name!;
            await Oturum.Ac(HttpContext, ad, hesap.SifreDegistir(yeni));
            db.Kaydet(ad, "Şifreyi değiştirdi");
            TempData["Mesaj"] = "Şifre değişti. Diğer cihazlardaki oturumlar kapandı.";
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCikisAsync() { await HttpContext.SignOutAsync(); return Redirect("/yonetim/giris"); }
}
