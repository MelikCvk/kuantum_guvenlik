using System.ComponentModel.DataAnnotations;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class HizmetModel(TalepDeposu talepler, DosyaDeposu dosyalar, FormSiniri sinir, Postaci posta, Bildirici bildirici, AyarDeposu ayarlar) : PageModel
{
    public sealed class Form
    {
        public string Tur { get; set; } = "kesif";
        [Display(Name = "Ad soyad"), Required, StringLength(100, MinimumLength = 3)] public string AdSoyad { get; set; } = "";
        [Display(Name = "Telefon"), Required, StringLength(30)] public string Telefon { get; set; } = "";
        [Display(Name = "İl"), Required, StringLength(40)] public string Il { get; set; } = "";
        [Display(Name = "İlçe"), Required, StringLength(40)] public string Ilce { get; set; } = "";
        [Display(Name = "Adres"), StringLength(400)] public string Adres { get; set; } = "";
        [StringLength(10)] public string TercihTarihi { get; set; } = "";
        [Display(Name = "Açıklama"), Required, StringLength(2000, MinimumLength = 5)] public string Mesaj { get; set; } = "";
    }

    [BindProperty] public Form F { get; set; } = new();
    public string? TalepNo { get; private set; }

    public async Task OnGetAsync()
    {
        TalepNo = TempData["TalepNo"] as string;
        if (await HttpContext.Musteri() is { } m) (F.AdSoyad, F.Telefon, F.Il, F.Ilce, F.Adres) = (m.AdSoyad, m.Telefon, m.Il, m.Ilce, m.Adres);
    }

    public async Task<IActionResult> OnPostAsync(IFormFile? foto)
    {
        var tel = Bicim.Telefon(F.Telefon);
        if (tel is null) ModelState.AddModelError("F.Telefon", "Telefonu 05xx xxx xx xx biçiminde yazın.");
        if (!Talep.Turler.ContainsKey(F.Tur)) ModelState.AddModelError("", "Hizmet türünü seçin.");
        if (ModelState.IsValid && !sinir.HakVar(Bicim.Ip(HttpContext), "talep")) ModelState.AddModelError("", "Kısa sürede çok fazla talep gönderildi. Biraz sonra tekrar deneyin.");
        if (!ModelState.IsValid) return Page();
        string? ad = null;
        if (foto is { Length: > 0 })
        {
            (ad, var hata) = await dosyalar.Kaydet(foto, ozel: true);
            if (ad is null) { ModelState.AddModelError("", hata!); return Page(); }
        }
        var t = new Talep { Tur = F.Tur, AdSoyad = F.AdSoyad.Trim(), Telefon = tel!, Il = F.Il.Trim(), Ilce = F.Ilce.Trim(), Adres = F.Adres.Trim(), TercihTarihi = DateOnly.TryParseExact(F.TercihTarihi, "yyyy-MM-dd", out _) ? F.TercihTarihi : "", Mesaj = F.Mesaj.Trim(), Foto = ad };
        TempData["TalepNo"] = talepler.Ekle(t);
        posta.Yoneticiye($"Yeni talep: {Talep.Turler[t.Tur]}, {t.Ilce}", $"{t.AdSoyad}, {t.Telefon}\n{t.Ilce}/{t.Il} {t.Adres}\n\n{t.Mesaj}\n\n{Adres.Kok(HttpContext, ayarlar.Oku())}/yonetim/talepler");
        bildirici.Panele("Yeni talep", $"{Talep.Turler[t.Tur]}: {t.AdSoyad}, {t.Ilce}", "/yonetim/talepler?durum=yeni");
        return RedirectToPage();
    }
}
