using System.Globalization;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;

namespace Guvenlik.Pages.Yonetim;

public sealed class KuponlarModel(KuponDeposu kuponlar, Veritabani db) : PanelModel(db)
{
    public List<Kupon> Liste { get; private set; } = [];
    public void OnGet() => Liste = kuponlar.Liste();

    public IActionResult OnPost(long id, string? kod, string? tur, string? deger, string? enAz, string? sonGun, int azami, bool aktif)
    {
        var k = new Kupon { Id = id, Kod = KuponDeposu.Normal(kod), SonGun = DateOnly.TryParseExact(sonGun, "yyyy-MM-dd", out _) ? sonGun! : "", Azami = Math.Max(0, azami), Aktif = aktif };
        var hata = k.Kod.Length < 3 ? "Kupon kodu en az 3 harf ya da rakam olmalı (Türkçe harf kullanmayın)." : null;
        if (tur == "yuzde") { if (int.TryParse(deger, out var y) && y is > 0 and <= 90) k.Yuzde = y; else hata ??= "Yüzde 1-90 arasında olmalı."; }
        else if (Bicim.Kurus(deger) is { } t and > 0) k.Tutar = t; else hata ??= "İndirim tutarını yazın.";
        if (string.IsNullOrWhiteSpace(enAz)) k.EnAz = 0; else if (Bicim.Kurus(enAz) is { } e) k.EnAz = e; else hata ??= "Alt sınırı 1.000 biçiminde yazın.";
        if (hata is null && !kuponlar.Kaydet(k)) hata = "Bu kod başka bir kuponda kullanılıyor.";
        if (hata is null) Kaydet($"Kupon kaydedildi: {k.Kod}"); else TempData["Hata"] = hata;
        return RedirectToPage();
    }
    public IActionResult OnPostSil(long id) { kuponlar.Sil(id); Kaydet("Kupon silindi"); return RedirectToPage(); }
}

public sealed class KampanyalarModel(KampanyaDeposu kampanyalar, DosyaDeposu dosyalar, Veritabani db) : PanelModel(db)
{
    public List<Kampanya> Liste { get; private set; } = [];
    public void OnGet() => Liste = kampanyalar.Hepsi();

    public async Task<IActionResult> OnPostAsync(Kampanya k, IFormFile? dosya, bool gorselSil)
    {
        var eski = k.Id > 0 ? kampanyalar.Bul(k.Id) : null;
        if (k.Id > 0 && eski is null) return NotFound();
        k.Gorsel = eski?.Gorsel ?? ""; k.Baslik = k.Baslik.Trim(); k.Metin = k.Metin.Trim(); k.Dugme = k.Dugme.Trim(); k.Baglanti = k.Baglanti.Trim();
        var hata = k.Baslik.Length is < 2 or > 80 ? "Başlık 2-80 karakter olmalı." : k.Metin.Length > 200 ? "Metin en fazla 200 karakter olabilir."
            : Bicim.Donus(k.Baglanti, "") == "" && !k.Baglanti.StartsWith("https://") ? "Bağlantı / ya da https:// ile başlamalı. Örnek: /kategori/ip-kamera" : null;
        foreach (var g in new[] { k.IlkGun, k.SonGun }) if (g != "" && !DateOnly.TryParseExact(g, "yyyy-MM-dd", out _)) hata ??= "Tarihi takvimden seçin.";
        string? yeni = null;
        if (hata is null && dosya is { Length: > 0 }) (yeni, hata) = await dosyalar.Kaydet(dosya, false);
        if (hata is not null) { TempData["Hata"] = hata; return RedirectToPage(); }
        if (yeni is not null || gorselSil) { dosyalar.Sil(k.Gorsel, false); k.Gorsel = yeni ?? ""; }
        kampanyalar.Kaydet(k); Kaydet($"Kampanya kaydedildi: {k.Baslik}");
        return RedirectToPage();
    }
    public IActionResult OnPostSil(long id) { if (kampanyalar.Bul(id) is { } k) { dosyalar.Sil(k.Gorsel, false); kampanyalar.Sil(id); Kaydet($"Kampanya silindi: {k.Baslik}"); } return RedirectToPage(); }
}

public sealed class PanelYaziModel(YaziDeposu yazilar, DosyaDeposu dosyalar, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Yazi Y { get; set; } = new();
    public IActionResult OnGet(long? id) { if (id is not { } i) return Page(); if (yazilar.Bul(i) is not { } y) return NotFound(); Y = y; return Page(); }

    public async Task<IActionResult> OnPostAsync(long? id, IFormFile? dosya, bool kapakSil)
    {
        var eski = id is { } i ? yazilar.Bul(i) : null;
        if (id is not null && eski is null) return NotFound();
        (Y.Id, Y.Slug, Y.Kapak, Y.Tarih) = (eski?.Id ?? 0, eski?.Slug ?? "", eski?.Kapak ?? "", eski?.Tarih ?? 0);
        Y.Baslik = Y.Baslik.Trim(); Y.Ozet = Y.Ozet.Trim();
        if (Y.Baslik.Length is < 3 or > 140) ModelState.AddModelError("", "Başlık 3-140 karakter olmalı.");
        if (Y.Ozet.Length is < 10 or > 300) ModelState.AddModelError("", "Özet 10-300 karakter olmalı.");
        if (Y.Icerik.Trim().Length < 50) ModelState.AddModelError("", "Yazı çok kısa.");
        if (!ModelState.IsValid) return Page();
        string? yeni = null;
        if (dosya is { Length: > 0 }) { (yeni, var hata) = await dosyalar.Kaydet(dosya, false); if (yeni is null) { ModelState.AddModelError("", hata!); return Page(); } }
        if (yeni is not null || kapakSil) { dosyalar.Sil(Y.Kapak, false); Y.Kapak = yeni ?? ""; }
        var no = yazilar.Kaydet(Y); Kaydet($"Yazı kaydedildi: {Y.Baslik}");
        return Redirect("/yonetim/yazi/" + no);
    }
    public IActionResult OnPostSil(long id) { if (yazilar.Bul(id) is { } y) { dosyalar.Sil(y.Kapak, false); yazilar.Sil(id); Kaydet($"Yazı silindi: {y.Baslik}"); } return Redirect("/yonetim/yazilar"); }
}

public sealed class ExcelModel(Katalog katalog, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    public List<string> Hatalar { get; private set; } = [];
    public void OnGet() { }

    public IActionResult OnGetIndir() =>
        File(UrunExcel.Yaz(katalog.PanelListesi(null, null, false, 0, UrunExcel.AzamiSatir).Where(u => !u.Ornek).OrderBy(u => u.Id), katalog.Kategoriler(true)), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "urunler.xlsx");

    public IActionResult OnPost(IFormFile? dosya)
    {
        if (dosya is not { Length: > 0 }) { Hatalar = ["Önce Excel dosyasını seçin."]; return Page(); }
        if (dosya.Length > 10_000_000) { Hatalar = ["Dosya en fazla 10 MB olabilir."]; return Page(); }
        using var s = dosya.OpenReadStream();
        var (yeni, guncel, hatalar) = UrunExcel.Al(s, katalog, ayarlar.Oku());
        if (hatalar.Count > 0) { Hatalar = hatalar; return Page(); }
        Kaydet($"Excel yüklendi: {yeni} yeni, {guncel} güncellenen ürün");
        return Redirect("/yonetim/urunler");
    }
}

public sealed class TakvimModel(TakvimDeposu takvim, HesapDeposu hesap, Bildirici bildirici, TimeProvider zaman, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true)] public string? Gun { get; set; }
    public DateTime Bas { get; private set; }
    public DateTime Bugun { get; private set; }
    public List<Is> Isler { get; private set; } = [];
    public Dictionary<long, string> Ekip { get; private set; } = [];
    public bool Teknisyen => User.Rol() == Roller.Teknisyen;
    private long? Sinir => Teknisyen ? HesapDeposu.KimlikId(User) : null;

    public void OnGet()
    {
        Bugun = Saat.Yerel(zaman.Ms()).Date;
        var g = DateTime.TryParseExact(Gun, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) && d.Year is > 2000 and < 2200 ? d : Bugun;
        Bas = g.AddDays(-(((int)g.DayOfWeek + 6) % 7));
        Isler = takvim.Isler(Bas, Bas.AddDays(7), Sinir);
        Ekip = hesap.Liste().ToDictionary(y => y.Id, y => y.Gorunen);
    }

    public IActionResult OnPost(string tur, long id, string? not, bool bitti)
    {
        if (takvim.Bul(tur, id, Sinir) is not { } i) return NotFound();
        not = (not ?? "").Trim();
        if (not.Length > 1000) not = not[..1000];
        if (not.Length == 0 && !bitti) TempData["Hata"] = "Not yazın ya da işi bitti olarak işaretleyin.";
        else
        {
            takvim.NotEkle(tur, id, $"{Saat.Yaz(zaman.Ms())}, {Kim}: {(bitti ? "İş bitti. " : "")}{not}", bitti);
            Kaydet($"{(tur == "talep" ? "Talep" : "Sipariş")} {i.No}: {(bitti ? "iş bitti" : "not eklendi")}");
            if (bitti && Teknisyen) bildirici.Panele("İş bitti", $"{i.AdSoyad}, {i.No}", tur == "talep" ? "/yonetim/talepler?durum=tamamlandi" : "/yonetim/siparis/" + i.Id);
        }
        return RedirectToPage(new { gun = i.Randevu[..10] });
    }
}

public sealed class PanelTeklifModel(TeklifDeposu teklifler, TalepDeposu talepler, Postaci posta, AyarDeposu ayarlar, TimeProvider zaman, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Teklif T { get; set; } = new();
    [BindProperty] public string Iskonto { get; set; } = "";
    public List<(string Ad, string Adet, string Fiyat)> Kalemler { get; private set; } = [];
    public string Baglanti => $"{Adres.Kok(HttpContext, ayarlar.Oku())}/teklif/{T.No}?a={T.Anahtar}";
    public bool Duzenlenebilir => T.Durum is "taslak" or "gonderildi";

    public IActionResult OnGet(long? id, long? talep)
    {
        if (id is { } i)
        {
            if (teklifler.Bul(i) is not { } t) return NotFound();
            T = t; Iskonto = t.Iskonto > 0 ? Bicim.Kutu(t.Iskonto) : "";
            Kalemler = t.KalemListesi.Select(k => (k.Ad, k.Adet.ToString(), Bicim.Kutu(k.Fiyat))).ToList();
            return Page();
        }
        T.SonGun = Saat.Gun(zaman.Ms() + 15 * 86_400_000L);
        T.Notlar = "Fiyatlara KDV dahildir.\nÖdeme havale ya da EFT ile yapılır.";
        if (talep is { } n && talepler.Bul(n) is { } x) (T.AdSoyad, T.Telefon, T.Adres, T.TalepId) = (x.AdSoyad, x.Telefon, $"{x.Adres} {x.Ilce} / {x.Il}".Trim(), x.Id);
        return Page();
    }

    public IActionResult OnPost(long? id, string? eylem)
    {
        var eski = id is { } i ? teklifler.Bul(i) : null;
        if (id is not null && eski is null) return NotFound();
        if (eski is { Durum: "kabul" or "red" }) { TempData["Hata"] = "Yanıtlanmış teklif değiştirilemez. Yeni teklif hazırlayın."; return Redirect("/yonetim/teklif/" + eski.Id); }
        (T.Id, T.No, T.Anahtar, T.Durum) = (eski?.Id ?? 0, eski?.No ?? "", eski?.Anahtar ?? "", eski?.Durum ?? "taslak");
        if (eski is not null) T.TalepId = eski.TalepId;
        string[] D(string ad) => Request.Form[ad].Select(x => (x ?? "").Trim()).ToArray();
        var (adlar, adetler, fiyatlar) = (D("kAd"), D("kAdet"), D("kFiyat"));
        var liste = new List<TeklifKalemi>();
        for (var k = 0; k < Math.Min(adlar.Length, 60); k++)
        {
            var (ad, adet, fiyat) = (adlar[k], adetler.ElementAtOrDefault(k) ?? "", fiyatlar.ElementAtOrDefault(k) ?? "");
            if (ad == "" && fiyat == "") continue;
            Kalemler.Add((ad, adet, fiyat));
            if (ad.Length is < 2 or > 160 || !int.TryParse(adet, out var a) || a is < 1 or > 9999 || Bicim.Kurus(fiyat) is not { } f) ModelState.AddModelError("", $"“{(ad == "" ? "Adsız satır" : ad)}”: ad, adet ve fiyatı kontrol edin.");
            else liste.Add(new(ad, a, f));
        }
        if (Kalemler.Count == 0) ModelState.AddModelError("", "En az bir ürün ya da hizmet ekleyin.");
        if (T.AdSoyad.Trim().Length < 2) ModelState.AddModelError("", "Müşterinin adını yazın.");
        if (T.Eposta.Trim() != "" && !Bicim.Eposta(T.Eposta.Trim())) ModelState.AddModelError("", "E-posta adresini kontrol edin.");
        if (!DateOnly.TryParseExact(T.SonGun, "yyyy-MM-dd", out _)) ModelState.AddModelError("", "Geçerlilik tarihini seçin.");
        if (Iskonto.Trim() == "") T.Iskonto = 0; else if (Bicim.Kurus(Iskonto) is { } s) T.Iskonto = s; else ModelState.AddModelError("", "İskontoyu 500 ya da 500,50 biçiminde yazın.");
        if (ModelState.IsValid && T.Iskonto >= liste.Sum(k => k.Fiyat * k.Adet)) ModelState.AddModelError("", "İskonto toplamdan küçük olmalı.");
        if (!ModelState.IsValid) return Page();
        (T.AdSoyad, T.Eposta, T.Baslik) = (T.AdSoyad.Trim(), T.Eposta.Trim(), T.Baslik.Trim() is { Length: > 0 } b ? b : "Teklif");
        T.Telefon = Bicim.Telefon(T.Telefon) ?? T.Telefon.Trim();
        var no = teklifler.Kaydet(T, liste); T = teklifler.Bul(no)!;
        if (eylem == "gonder")
        {
            teklifler.Gonderildi(no);
            var a = ayarlar.Oku();
            if (T.Eposta != "") posta.Birak(T.Eposta, $"{a.SiteAdi} teklifi: {T.No}", $"Merhaba {T.AdSoyad},\n\n{T.Baslik} hazır. Toplam: {Bicim.Tl(T.Toplam)}\n\nTeklifi buradan inceleyip onaylayabilirsiniz:\n{Baglanti}\n\n{a.SiteAdi}\n{a.Telefon}");
            Kaydet($"Teklif gönderime açıldı: {T.No}, {Bicim.Tl(T.Toplam)}", T.Eposta != "" && a.SmtpSunucu != "" ? "Teklif e-postayla gönderildi. İsterseniz bağlantıyı WhatsApp'tan da yollayın." : "Teklif hazır. Bağlantıyı WhatsApp'tan yollayın.");
        }
        else Kaydet($"Teklif kaydedildi: {T.No}");
        return Redirect("/yonetim/teklif/" + no);
    }
    public IActionResult OnPostSil(long id) { if (teklifler.Bul(id) is { } t) { teklifler.Sil(id); Kaydet($"Teklif silindi: {t.No}"); } return Redirect("/yonetim/teklifler"); }
}
