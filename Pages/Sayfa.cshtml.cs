using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class BilgiSayfasiModel(SayfaDeposu sayfalar) : PageModel
{
    public Sayfa S { get; private set; } = new();
    public IActionResult OnGet(string slug) { if (sayfalar.Bul(slug) is not { Gorunur: true } s) return NotFound(); S = s; return Page(); }
}
