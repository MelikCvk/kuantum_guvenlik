using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class UrunModel(Katalog katalog) : PageModel
{
    public Urun Urun { get; private set; } = new();
    public List<Urun> Benzerler { get; private set; } = [];

    public IActionResult OnGet(string slug)
    {
        if (katalog.Slugla(slug) is not { } u) return NotFound();
        Urun = u;
        Benzerler = katalog.Listele(new(Kategori: u.KategoriSlug, Adet: 5)).Urunler.Where(x => x.Id != u.Id).Take(4).ToList();
        return Page();
    }
}
