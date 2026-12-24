using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class TakipModel(SiparisDeposu siparisler, TakipSiniri sinir) : PageModel
{
    [BindProperty] public string No { get; set; } = "";
    [BindProperty] public string Telefon { get; set; } = "";
    public void OnGet() { }

    public IActionResult OnPost()
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { ModelState.AddModelError("", "Çok fazla hatalı deneme yapıldı. 15 dakika sonra tekrar deneyin."); return Page(); }
        if (siparisler.NoIle(No.Trim()) is { } s && Anahtar.EsitMi(s.Telefon, Bicim.Telefon(Telefon))) { sinir.Sinir.Temizle(ip); return Redirect($"/siparis/{s.No}?a={s.Anahtar}"); }
        sinir.Sinir.Hata(ip);
        ModelState.AddModelError("", "Bu numara ve telefonla eşleşen sipariş bulunamadı.");
        return Page();
    }
}
