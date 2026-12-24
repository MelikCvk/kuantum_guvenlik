using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class SepetModel(Katalog katalog, AyarDeposu ayarlar, BankaDeposu bankalar, KuponDeposu kuponlar) : PageModel
{
    public SepetOzeti Ozet { get; private set; } = null!;
    public bool SiparisAlinabilir { get; private set; }
    public string Kupon { get; private set; } = "";
    public string? KuponHatasi { get; private set; }

    public void OnGet()
    {
        var a = ayarlar.Oku();
        var k = SepetCerezi.Oku(HttpContext);
        var urunler = katalog.Bul(k.Select(x => x.UrunId));
        Ozet = SepetOzeti.Hesapla(k, urunler, a);
        Kupon = SepetCerezi.Kupon(HttpContext);
        (var kupon, KuponHatasi) = kuponlar.Dene(Kupon, Ozet.AraToplam);
        if (kupon is not null) Ozet = SepetOzeti.Hesapla(k, urunler, a, kupon);
        // Satıştan kalkan ürün sepette asılı kalmasın
        if (Ozet.Satirlar.Count != k.Count) SepetCerezi.Yaz(HttpContext, k.Where(x => Ozet.Satirlar.Any(s => x.Ayni(s.Urun.Id, s.Secenek?.Id ?? 0))).ToList());
        SiparisAlinabilir = a.SiparisAcik && bankalar.Liste().Count > 0;
    }

    public IActionResult OnPostEkle(long id, int adet, bool montaj, long secenek)
    {
        if (katalog.Bul(id) is not { Alinabilir: true } u) { TempData["Mesaj"] = "Bu ürün şu an satın alınamıyor."; return RedirectToPage(); }
        var sec = u.Secenekler.Find(x => x.Id == secenek);
        if (sec is null && u.Secenekler.Count > 0) return Redirect("/urun/" + u.Slug);
        if (sec is { Stok: <= 0 }) { TempData["Mesaj"] = "Bu seçenek stokta yok."; return RedirectToPage(); }
        secenek = sec?.Id ?? 0;
        var l = SepetCerezi.Oku(HttpContext);
        var eski = l.Find(x => x.Ayni(id, secenek));
        if (eski is null && l.Count >= SepetCerezi.AzamiKalem) { TempData["Mesaj"] = "Sepete en fazla 40 farklı ürün eklenebilir."; return RedirectToPage(); }
        var yeni = new SepetKalemi(id, Math.Clamp((eski?.Adet ?? 0) + Math.Clamp(adet, 1, 99), 1, Math.Min(sec?.Stok ?? u.Stok, SepetCerezi.AzamiAdet)), montaj || eski?.Montaj == true, secenek);
        if (eski is null) l.Add(yeni); else l[l.IndexOf(eski)] = yeni;
        SepetCerezi.Yaz(HttpContext, l);
        TempData["Mesaj"] = $"{u.Ad} sepete eklendi.";
        return RedirectToPage();
    }

    public IActionResult OnPostGuncelle(long id, int adet, bool montaj, long secenek)
    {
        SepetCerezi.Yaz(HttpContext, SepetCerezi.Oku(HttpContext).Select(x => x.Ayni(id, secenek) ? new(id, Math.Clamp(adet, 1, 99), montaj, secenek) : x).ToList());
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id, long secenek)
    {
        SepetCerezi.Yaz(HttpContext, SepetCerezi.Oku(HttpContext).Where(x => !x.Ayni(id, secenek)).ToList());
        return RedirectToPage();
    }

    public IActionResult OnPostKupon(string? kod) { SepetCerezi.KuponYaz(HttpContext, KuponDeposu.Normal(kod)); return RedirectToPage(); }
}
