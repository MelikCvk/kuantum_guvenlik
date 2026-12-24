using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

/// <summary>Sipariş sayfası adresteki gizli anahtarla açılır; yalnızca numarayı bilmek yetmez.</summary>
public sealed class SiparisModel(SiparisDeposu siparisler, BankaDeposu bankalar, DosyaDeposu dosyalar, FormSiniri sinir, Postaci posta, Bildirici bildirici, AyarDeposu ayarlar) : PageModel
{
    public Siparis S { get; private set; } = new();
    public List<Banka> Bankalar { get; private set; } = [];

    public string AcikAnahtar => bildirici.AcikAnahtar;

    public IActionResult OnPostAbone(string no, string? a, string? uc, string? p256dh, string? auth) =>
        Yukle(no, a) && sinir.HakVar(Bicim.Ip(HttpContext), "abone") && bildirici.Ekle(new(uc ?? "", p256dh ?? "", auth ?? ""), null, S.Id) ? new OkResult() : BadRequest();

    private bool Yukle(string no, string? a)
    {
        if (siparisler.NoIle(no) is not { } s || !Anahtar.EsitMi(s.Anahtar, a)) return false;
        S = s; Bankalar = bankalar.Liste();
        return true;
    }

    public IActionResult OnGet(string no, string? a) => Yukle(no, a) ? Page() : RedirectToPage("/Takip");

    public async Task<IActionResult> OnPostDekontAsync(string no, string? a, IFormFile? dosya)
    {
        if (!Yukle(no, a)) return NotFound();
        if (dosya is null) TempData["Mesaj"] = "Önce dekont dosyasını seçin.";
        else if (!sinir.HakVar(Bicim.Ip(HttpContext), "dekont")) TempData["Mesaj"] = "Çok fazla dosya yüklendi. Biraz sonra tekrar deneyin.";
        else
        {
            var (ad, hata) = await dosyalar.Kaydet(dosya, ozel: true, pdf: true);
            if (ad is null) TempData["Mesaj"] = hata;
            else
            {
                var (oldu, eski) = siparisler.DekontEkle(S.Id, ad);
                dosyalar.Sil(oldu ? eski : ad, true);
                TempData["Mesaj"] = oldu ? "Dekontunuz bize ulaştı. Ödemeyi kontrol edip siparişi onaylayacağız." : "Bu siparişe artık dekont yüklenemiyor.";
                if (oldu) bildirici.Panele("Dekont geldi", $"{S.AdSoyad}, {Bicim.Tl(S.Toplam)}", $"/yonetim/siparis/{S.Id}");
                if (oldu) posta.Yoneticiye($"Dekont geldi: {S.No}, {Bicim.Tl(S.Toplam)}", $"{S.AdSoyad} dekont yükledi. Hesabınızı kontrol edip onaylayın.\n\n{Adres.Kok(HttpContext, ayarlar.Oku())}/yonetim/siparis/{S.Id}");
            }
        }
        return Redirect($"/siparis/{S.No}?a={S.Anahtar}");
    }
}
