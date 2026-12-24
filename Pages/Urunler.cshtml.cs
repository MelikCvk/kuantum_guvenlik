using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class UrunlerModel(Katalog katalog) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Ara { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string Marka { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string EnAz { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string EnCok { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string Sirala { get; set; } = "";
    [BindProperty(SupportsGet = true)] public bool Stokta { get; set; }
    [BindProperty(SupportsGet = true)] public bool Indirimli { get; set; }
    [BindProperty(SupportsGet = true)] public int Sayfa { get; set; } = 1;
    public string? Slug { get; private set; }
    public Kategori? Kategori { get; private set; }
    public List<Urun> Liste { get; private set; } = [];
    public List<string> Markalar { get; private set; } = [];
    public int Toplam { get; private set; }
    public int SayfaSayisi { get; private set; }
    public string Baslik => Kategori?.Ad ?? (Ara.Trim().Length > 0 ? $"“{Ara.Trim()}” için sonuçlar" : "Ürünler");

    public IActionResult OnGet(string? kategori)
    {
        if (kategori is not null && (Kategori = katalog.Kategoriler().Find(k => k.Slug == kategori)) is null) return NotFound();
        Slug = Kategori?.Slug;
        Markalar = katalog.Markalar(Slug);
        Sayfa = Math.Clamp(Sayfa, 1, 10_000);
        (Liste, Toplam) = katalog.Listele(new(Ara, Slug, Marka, Bicim.Kurus(EnAz), Bicim.Kurus(EnCok), Stokta, Indirimli, false, Sirala, Sayfa));
        SayfaSayisi = (Toplam + 23) / 24;
        return Page();
    }
}
