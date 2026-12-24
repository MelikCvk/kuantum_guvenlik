using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class SepetModel(Katalog katalog, AyarDeposu ayarlar, BankaDeposu bankalar) : PageModel
{
    public SepetOzeti Ozet { get; private set; } = null!;
    public bool SiparisAlinabilir { get; private set; }

    public void OnGet()
    {
        var a = ayarlar.Oku();
        var k = SepetCerezi.Oku(HttpContext);
        Ozet = SepetOzeti.Hesapla(k, katalog.Bul(k.Select(x => x.UrunId)), a);
        // Satıştan kalkan ürün sepette asılı kalmasın
        if (Ozet.Satirlar.Count != k.Count) SepetCerezi.Yaz(HttpContext, k.Where(x => Ozet.Satirlar.Any(s => s.Urun.Id == x.UrunId)).ToList());
        SiparisAlinabilir = a.SiparisAcik && bankalar.Liste().Count > 0;
    }

    public IActionResult OnPostEkle(long id, int adet, bool montaj)
    {
        if (katalog.Bul(id) is not { Alinabilir: true } u) { TempData["Mesaj"] = "Bu ürün şu an satın alınamıyor."; return RedirectToPage(); }
        var l = SepetCerezi.Oku(HttpContext);
        var eski = l.Find(x => x.UrunId == id);
        if (eski is null && l.Count >= SepetCerezi.AzamiKalem) { TempData["Mesaj"] = "Sepete en fazla 40 farklı ürün eklenebilir."; return RedirectToPage(); }
        var yeni = new SepetKalemi(id, Math.Clamp((eski?.Adet ?? 0) + Math.Clamp(adet, 1, 99), 1, Math.Min(u.Stok, SepetCerezi.AzamiAdet)), montaj || eski?.Montaj == true);
        if (eski is null) l.Add(yeni); else l[l.IndexOf(eski)] = yeni;
        SepetCerezi.Yaz(HttpContext, l);
        TempData["Mesaj"] = $"{u.Ad} sepete eklendi.";
        return RedirectToPage();
    }

    public IActionResult OnPostGuncelle(long id, int adet, bool montaj)
    {
        SepetCerezi.Yaz(HttpContext, SepetCerezi.Oku(HttpContext).Select(x => x.UrunId == id ? new(id, Math.Clamp(adet, 1, 99), montaj) : x).ToList());
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id)
    {
        SepetCerezi.Yaz(HttpContext, SepetCerezi.Oku(HttpContext).Where(x => x.UrunId != id).ToList());
        return RedirectToPage();
    }
}
