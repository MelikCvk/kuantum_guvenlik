using System.ComponentModel.DataAnnotations;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages;

public sealed class SiparisVerModel(Katalog katalog, AyarDeposu ayarlar, BankaDeposu bankalar, SayfaDeposu sayfalar, SiparisDeposu siparisler, FormSiniri sinir, Postaci posta, Bildirici bildirici, KuponDeposu kuponlar, MusteriDeposu musteriler) : PageModel
{
    public sealed class Form
    {
        [Display(Name = "Ad soyad"), Required, StringLength(100, MinimumLength = 3)] public string AdSoyad { get; set; } = "";
        [Display(Name = "Telefon"), Required, StringLength(30)] public string Telefon { get; set; } = "";
        [Display(Name = "E-posta"), Required, StringLength(120)] public string Eposta { get; set; } = "";
        [Display(Name = "İl"), Required, StringLength(40)] public string Il { get; set; } = "";
        [Display(Name = "İlçe"), Required, StringLength(40)] public string Ilce { get; set; } = "";
        [Display(Name = "Adres"), Required, StringLength(400, MinimumLength = 10)] public string Adres { get; set; } = "";
        public bool Kurumsal { get; set; }
        [Display(Name = "Şirket unvanı"), StringLength(200)] public string Unvan { get; set; } = "";
        [Display(Name = "Vergi dairesi"), StringLength(80)] public string VergiDairesi { get; set; } = "";
        [Display(Name = "Vergi numarası"), StringLength(11)] public string VergiNo { get; set; } = "";
        [Display(Name = "Sipariş notu"), StringLength(500)] public string MusteriNotu { get; set; } = "";
    }

    [BindProperty] public Form F { get; set; } = new();
    [BindProperty] public string IstekKodu { get; set; } = "";
    [BindProperty] public long GorulenToplam { get; set; }
    [BindProperty] public bool Onay { get; set; }
    public SepetOzeti Ozet { get; private set; } = null!;
    public bool Uyeli { get; private set; }
    private List<SepetKalemi> _kalemler = [];
    private string _kupon = "";

    private bool Hazirla(SiteAyari a)
    {
        _kalemler = SepetCerezi.Oku(HttpContext);
        var urunler = katalog.Bul(_kalemler.Select(x => x.UrunId));
        Ozet = SepetOzeti.Hesapla(_kalemler, urunler, a);
        _kupon = SepetCerezi.Kupon(HttpContext);
        var (kupon, hata) = kuponlar.Dene(_kupon, Ozet.AraToplam);
        if (hata is not null) return false;   // sepet sayfası nedenini gösterir
        if (kupon is not null) Ozet = SepetOzeti.Hesapla(_kalemler, urunler, a, kupon);
        return a.SiparisAcik && bankalar.Liste().Count > 0 && Ozet.Satirlar.Count > 0 && !Ozet.Sorunlu;
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!Hazirla(ayarlar.Oku())) return RedirectToPage("/Sepet");
        if (await HttpContext.Musteri() is { } m) { Uyeli = true; F = new() { AdSoyad = m.AdSoyad, Eposta = m.Eposta, Telefon = m.Telefon, Il = m.Il, Ilce = m.Ilce, Adres = m.Adres }; }
        IstekKodu = Anahtar.Uret(24);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var a = ayarlar.Oku();
        var uye = await HttpContext.Musteri(); Uyeli = uye is not null;
        if (!Hazirla(a)) return RedirectToPage("/Sepet");
        var tel = Bicim.Telefon(F.Telefon);
        if (tel is null) ModelState.AddModelError("F.Telefon", "Telefonu 05xx xxx xx xx biçiminde yazın.");
        if (!Bicim.Eposta(F.Eposta.Trim())) ModelState.AddModelError("F.Eposta", "Geçerli bir e-posta adresi yazın.");
        if (F.Kurumsal)
        {
            if (F.Unvan.Trim().Length < 3) ModelState.AddModelError("F.Unvan", "Şirket unvanını yazın.");
            if (F.VergiDairesi.Trim().Length < 2) ModelState.AddModelError("F.VergiDairesi", "Vergi dairesini yazın.");
            if (F.VergiNo.Trim() is var v && (v.Length is not (10 or 11) || !v.All(char.IsAsciiDigit))) ModelState.AddModelError("F.VergiNo", "Vergi numarası 10, TC kimlik numarası 11 hanelidir.");
        }
        if (!Onay) ModelState.AddModelError("Onay", "Devam etmek için sözleşmeleri onaylayın.");
        if (IstekKodu.Length != 24) ModelState.AddModelError("", "Sayfayı yenileyip tekrar deneyin.");
        if (!ModelState.IsValid) return Tekrar();
        if (!sinir.HakVar(Bicim.Ip(HttpContext), "siparis")) { ModelState.AddModelError("", "Kısa sürede çok fazla sipariş denemesi yapıldı. Biraz sonra tekrar deneyin."); return Tekrar(); }

        string Metin(string slug) => sayfalar.Bul(slug) is { } p ? p.Baslik + "\n\n" + Baslangic.Doldur(p.Icerik, a) : "";
        var (s, hata, yeni) = siparisler.Olustur(new Siparis
        {
            AdSoyad = F.AdSoyad.Trim(), Telefon = tel!, Eposta = F.Eposta.Trim(), Il = F.Il.Trim(), Ilce = F.Ilce.Trim(), Adres = F.Adres.Trim(), MusteriNotu = F.MusteriNotu.Trim(),
            Kurumsal = F.Kurumsal, Unvan = F.Kurumsal ? F.Unvan.Trim() : "", VergiDairesi = F.Kurumsal ? F.VergiDairesi.Trim() : "", VergiNo = F.Kurumsal ? F.VergiNo.Trim() : "",
            Sozlesme = Metin("on-bilgilendirme") + "\n\n----------\n\n" + Metin("mesafeli-satis-sozlesmesi"),
            MusteriId = uye?.Id,
        }, _kalemler, GorulenToplam, IstekKodu, a, _kupon);
        if (s is null)
        {
            Hazirla(a);
            ModelState.AddModelError("", hata!);
            return Tekrar();
        }
        SepetCerezi.Yaz(HttpContext, []);
        // İlk siparişteki adres sonraki siparişte hazır gelsin
        if (uye is { Adres: "" }) { (uye.Telefon, uye.Il, uye.Ilce, uye.Adres) = (s.Telefon, s.Il, s.Ilce, s.Adres); musteriler.Kaydet(uye); }
        if (yeni)
        {
            var kok = Adres.Kok(HttpContext, a);
            posta.Musteriye(s, $"{kok}/siparis/{s.No}?a={s.Anahtar}", $"Toplam: {Bicim.Tl(s.Toplam)}\nHavale açıklamasına yalnızca sipariş numaranızı yazın: {s.No}\nSon ödeme: {Saat.Yaz(s.SonOdeme)}\n\n"
                + string.Join("\n", bankalar.Liste().Select(b => $"{b.BankaAdi}, {b.Sahip}\n{Bicim.IbanYaz(b.Iban)}")) + "\n\nOnayladığınız metinler:\n\n" + s.Sozlesme);
            posta.Yoneticiye($"Yeni sipariş {s.No}: {Bicim.Tl(s.Toplam)}", $"{s.AdSoyad}, {s.Telefon}\n{s.Ilce}/{s.Il}\n{Bicim.Tl(s.Toplam)}\n\n{kok}/yonetim/siparis/{s.Id}");
            bildirici.Panele("Yeni sipariş", $"{s.AdSoyad}, {Bicim.Tl(s.Toplam)}", $"/yonetim/siparis/{s.Id}");
        }
        return Redirect($"/siparis/{s.No}?a={s.Anahtar}");
    }

    private PageResult Tekrar() { ModelState.Remove(nameof(GorulenToplam)); return Page(); }
}
