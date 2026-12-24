using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class YaziModel(YaziDeposu yazilar) : PageModel
{
    public Yazi Y { get; private set; } = new();
    public IActionResult OnGet(string slug) { if (yazilar.Slugla(slug) is not { } y) return NotFound(); Y = y; return Page(); }
}
