using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Guvenlik.Models;
using Guvenlik.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Guvenlik.Pages.Yonetim;

public abstract class PanelModel(Veritabani db) : PageModel
{
    protected string Kim => User.Identity?.Name ?? "?";
    protected void Kaydet(string ne, string? mesaj = null) { db.Kaydet(Kim, ne); TempData["Mesaj"] = mesaj ?? ne + "."; }
}

public sealed class PanelOzetModel(AyarDeposu ayarlar, BankaDeposu bankalar, Veritabani db) : PanelModel(db)
{
    public void OnGet() { }

    /// <summary>Kurulum listesinden tek dokunuşla biten adımlar.</summary>
    public IActionResult OnPostAdim(string adim)
    {
        if (User.Rol() != Roller.Yonetici) return Forbid();
        var a = ayarlar.Oku(); string mesaj;
        switch (adim)
        {
            case "siparis":
                if (bankalar.Liste().Count == 0) { TempData["Hata"] = "Müşteri parayı nereye göndereceğini görmeli. Önce banka hesabı ekleyin."; return Redirect("/yonetim/bankalar"); }
                a.SiparisAcik = true; mesaj = "Sipariş alımı açıldı"; break;
            case "site":
                a.BakimModu = false; mesaj = "Site ziyaretçilere açıldı";
                if (a.SiteAdresi.Length == 0) a.SiteAdresi = $"{Request.Scheme}://{Request.Host}";
                break;
            case "kur" or "kargo" or "eposta" or "metin":
                if (!a.Gecildi(adim)) a.GecilenAdimlar = $"{a.GecilenAdimlar},{adim}".Trim(',');
                mesaj = "Kurulum adımı tamamlandı"; break;
            default: return BadRequest();
        }
        ayarlar.Yaz(a); Kaydet(mesaj);
        return Redirect("/yonetim");
    }
}

/// <summary>Bütün ürünlere ya da bir kategoriye/markaya yüzdeyle indirim ve zam: önce önizleme, sonra uygulama; son işlem geri alınabilir.</summary>
public sealed class FiyatlarModel(Katalog katalog, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true)] public string Yon { get; set; } = "indirim";
    [BindProperty(SupportsGet = true)] public string? Yuzde { get; set; }
    [BindProperty(SupportsGet = true)] public long? Kat { get; set; }
    [BindProperty(SupportsGet = true)] public string? Marka { get; set; }
    public List<FiyatDegisimi>? Onizleme { get; private set; }
    public List<TopluFiyatIslemi> Islemler { get; private set; } = [];
    public string? Hata { get; private set; }
    public bool Zam => Yon == "zam";
    /// <summary>"%67 indirim, IP Dome Kamera, Dahua"</summary>
    public string Ozet { get; private set; } = "";

    private decimal? Oran()
    {
        if (!decimal.TryParse((Yuzde ?? "").Replace('.', ',').Trim('%', ' '), NumberStyles.AllowDecimalPoint, Bicim.Tr, out var y) || y <= 0 || y > (Zam ? 500 : 95)) return null;
        Ozet = string.Join(", ", new[] { $"%{y.ToString("0.##", Bicim.Tr)} {(Zam ? "zam" : "indirim")}", katalog.Kategoriler(true).Find(k => k.Id == Kat)?.Ad, Marka }.Where(x => !string.IsNullOrEmpty(x)));
        return Zam ? y : -y;
    }

    public void OnGet()
    {
        Islemler = katalog.TopluFiyatlar();
        if (Yuzde is null) return;
        if (Oran() is { } y) Onizleme = katalog.TopluFiyatOnizle(Kat, Marka, y, ayarlar.Oku());
        else Hata = Zam ? "Zam yüzdesi 0 ile 500 arasında olmalı." : "İndirim yüzdesi 0 ile 95 arasında olmalı.";
    }

    public IActionResult OnPost(long son)
    {
        if (Oran() is not { } y) { TempData["Hata"] = "Yüzdeyi kontrol edin."; return Redirect("/yonetim/fiyatlar"); }
        switch (katalog.TopluFiyat(Kat, Marka, y, ayarlar.Oku(), Kim, Ozet, son))
        {
            case -1: TempData["Hata"] = "Bu işlem uygulanmadı, çünkü önizlemeden sonra başka bir toplu işlem yapıldı. Aşağıdaki son işlemlere bakın."; break;
            case 0: TempData["Hata"] = "Fiyatı olan ürün bulunamadı."; break;
            case var n: Kaydet($"Toplu fiyat: {Ozet}, {n} ürün", $"{n} ürünün fiyatı değişti: {Ozet}."); break;
        }
        return Redirect("/yonetim/fiyatlar");
    }

    public IActionResult OnPostGeri(long id)
    {
        if (katalog.TopluFiyatGeriAl(id, ayarlar.Oku()) is not { } g) TempData["Hata"] = "Bu işlem zaten geri alınmış ya da sırası değil.";
        else Kaydet($"Toplu fiyat geri alındı: {g.Donen} ürün", $"{g.Donen} ürün önceki fiyatına döndü." + (g.Kalan > 0 ? $" Sonradan elle değiştirdiğiniz {g.Kalan} ürüne dokunulmadı." : ""));
        return Redirect("/yonetim/fiyatlar");
    }
}

public sealed class PanelUrunlerModel(Katalog katalog, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true)] public string Ara { get; set; } = "";
    [BindProperty(SupportsGet = true)] public long? Kategori { get; set; }
    [BindProperty(SupportsGet = true)] public string Durum { get; set; } = "";
    /// <summary>Listede doğrudan stok ve fiyat yazılır.</summary>
    [BindProperty(SupportsGet = true)] public bool Hizli { get; set; }
    [BindProperty(SupportsGet = true)] public int Sayfa { get; set; } = 1;
    public const int Adet = 30;
    public (List<Urun> Liste, int Toplam) L { get; private set; }
    public int SayfaSayisi => Math.Max(1, (L.Toplam + Adet - 1) / Adet);

    public void OnGet()
    {
        if (!Katalog.Suzgecler.ContainsKey(Durum)) Durum = "";
        Sayfa = Math.Clamp(Sayfa, 1, 10_000); L = Getir();
        if (Sayfa > SayfaSayisi) { Sayfa = SayfaSayisi; L = Getir(); }
    }
    private (List<Urun>, int) Getir() => katalog.PanelSayfasi(Ara, Kategori, Durum, ayarlar.Oku().AzStok, Sayfa, Adet);

    /// <summary>Aynı süzgeçle liste adresi.</summary>
    public string Adres(string? durum = null, bool? hizli = null, int sayfa = 1)
    {
        var q = new List<string>();
        if (Ara is { Length: > 0 }) q.Add("ara=" + Uri.EscapeDataString(Ara));
        if (Kategori is { } k) q.Add("kategori=" + k);
        if ((durum ?? Durum) is { Length: > 0 } d) q.Add("durum=" + Uri.EscapeDataString(d));
        if (hizli ?? Hizli) q.Add("hizli=true");
        if (sayfa > 1) q.Add("sayfa=" + sayfa);
        return "/yonetim/urunler" + (q.Count > 0 ? "?" + string.Join('&', q) : "");
    }

    /// <summary>Yalnızca kutusu değişen ürünler yazılır; anlaşılmayan satır diğerlerini engellemez.</summary>
    public IActionResult OnPostHizli(long[] id, bool ileri)
    {
        var a = ayarlar.Oku(); var degisen = new List<(Urun, int)>(); var hatali = new List<string>();
        foreach (var i in id.Take(Adet))
        {
            if (katalog.Bul(i) is not { } u || u.Secenekler.Count > 0) continue;
            string F(string ad) => Request.Form[ad + i].ToString().Trim();
            var fiyatDegisti = F("f_") != F("fe_"); var stokDegisti = F("s_") != F("se_");
            if (!fiyatDegisti && !stokDegisti) continue;
            int.TryParse(F("se_"), out var eskiStok); u.Stok = eskiStok;
            if (stokDegisti) { if (int.TryParse(F("s_"), out var s) && s is >= 0 and <= 1_000_000) u.Stok = s; else { hatali.Add(u.Ad); continue; } }
            if (fiyatDegisti)
            {
                if (Bicim.Kurus(F("f_")) is not (> 0 and var f)) { hatali.Add(u.Ad); continue; }
                if (F("t_") == "dolar") { u.DolarFiyat = f; u.Fiyat = Katalog.TlFiyat(f, u.KdvOrani, a); } else { u.DolarFiyat = null; u.Fiyat = f; }
                u.FiyatSor = false; if (u.EskiFiyat <= u.Fiyat) u.EskiFiyat = null;
            }
            u.Ornek = false; degisen.Add((u, eskiStok));
        }
        if (degisen.Count > 0) { katalog.HepsiniKaydet(degisen); Kaydet($"{degisen.Count} ürünün stoğu ya da fiyatı kaydedildi"); }
        else if (hatali.Count == 0) TempData["Mesaj"] = "Değişen ürün yok.";
        if (hatali.Count > 0) { TempData["Hata"] = "Bu ürünler kaydedilmedi, sayıyı kontrol edin: " + string.Join(", ", hatali); ileri = false; }
        return Redirect(Adres(sayfa: Math.Clamp(Sayfa, 1, 10_000) + (ileri ? 1 : 0)));
    }

    public IActionResult OnPostOrnekler() { Kaydet($"{katalog.OrnekleriSil()} örnek ürün silindi"); return Redirect("/yonetim/urunler"); }

    public IActionResult OnPostStok(long? kat, string? marka, int? stok)
    {
        if (stok is not (>= 0 and <= 1_000_000)) TempData["Hata"] = "Stok 0 ya da daha büyük olmalı.";
        else Kaydet($"{katalog.TopluStok(kat, marka, stok.Value)} ürünün stoğu {stok} oldu");
        return Redirect("/yonetim/urunler");
    }
}

public sealed class PanelUrunModel(Katalog katalog, DosyaDeposu dosyalar, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Urun U { get; set; } = new() { Stok = UrunPaketi.AcilisStogu };
    [BindProperty] public string Fiyat { get; set; } = "";
    [BindProperty] public string Dolar { get; set; } = "";
    /// <summary>tl, dolar ya da sor</summary>
    [BindProperty] public string FiyatTuru { get; set; } = "tl";
    [BindProperty] public string EskiFiyat { get; set; } = "";
    [BindProperty] public string MontajFiyat { get; set; } = "";
    [BindProperty] public int EskiStok { get; set; }

    public IActionResult OnGet(long? id)
    {
        if (id is not { } i) return Page();
        if (katalog.Bul(i) is not { } u) return NotFound();
        FiyatTuru = u.FiyatSor ? "sor" : u.DolarFiyat is null ? "tl" : "dolar";
        (U, Fiyat, Dolar, EskiFiyat, MontajFiyat, EskiStok) = (u, u.FiyatSor ? "" : Bicim.Kutu(u.Fiyat), Bicim.Kutu(u.DolarFiyat), Bicim.Kutu(u.EskiFiyat), Bicim.Kutu(u.MontajFiyat), u.Stok);
        return Page();
    }

    /// <summary>Formdaki seçenek satırları; adı boş olan satır yok sayılır.</summary>
    private List<(Secenek S, int EskiStok)> Secenekler()
    {
        string[] D(string ad) => Request.Form[ad].Select(x => x ?? "").ToArray();
        var (idler, adlar, fiyatlar, stoklar, eskiler) = (D("sId"), D("sAd"), D("sFiyat"), D("sStok"), D("sEski"));
        var l = new List<(Secenek, int)>();
        for (var i = 0; i < Math.Min(adlar.Length, 30); i++)
        {
            var ad = adlar[i].Trim();
            if (ad.Length == 0) continue;
            if (ad.Length > 60 || Bicim.Kurus(fiyatlar.ElementAtOrDefault(i)) is not { } f || f <= 0 || !int.TryParse(stoklar.ElementAtOrDefault(i), out var st) || st is < 0 or > 1_000_000)
            { ModelState.AddModelError("", $"“{ad}” seçeneğinin fiyatını ve stoğunu kontrol edin."); continue; }
            l.Add((new() { Id = long.TryParse(idler.ElementAtOrDefault(i), out var id) ? id : 0, Ad = ad, Fiyat = f, Stok = st }, int.TryParse(eskiler.ElementAtOrDefault(i), out var e) ? e : 0));
        }
        return l;
    }

    public async Task<IActionResult> OnPostAsync(long? id, List<IFormFile> fotolar, List<string> silinecek)
    {
        var eski = id is { } i ? katalog.Bul(i) : null;
        if (id is not null && eski is null) return NotFound();
        // Formdan gelmemesi gereken alanlar kayıttan alınır
        (U.Id, U.Slug, U.Gorseller, U.Ornek) = (eski?.Id ?? 0, eski?.Slug ?? "", eski?.Gorseller ?? "", false);
        U.Ad = U.Ad.Trim(); U.Marka = U.Marka.Trim(); U.StokKodu = U.StokKodu.Trim();
        if (U.Ad.Length is < 2 or > 160) ModelState.AddModelError("", "Ürün adı 2-160 karakter olmalı.");
        if (katalog.Kategoriler(true).All(k => k.Id != U.KategoriId)) ModelState.AddModelError("", "Kategori seçin.");
        var secenekler = Secenekler();
        U.Secenekler = secenekler.Select(x => x.S).ToList();
        (U.DolarFiyat, U.FiyatSor) = (null, FiyatTuru == "sor");
        if (U.KdvOrani is < 0 or > 50) ModelState.AddModelError("", "KDV oranı 0-50 arasında olmalı.");
        if (secenekler.Count > 0) { U.Fiyat = secenekler.Min(x => x.S.Fiyat); U.Stok = eski?.Stok ?? 0; EskiStok = U.Stok; }
        else if (U.FiyatSor) U.Fiyat = eski?.Fiyat ?? 100;
        else if (FiyatTuru == "dolar")
        {
            if (Bicim.Kurus(Dolar) is { } c and > 0) { U.DolarFiyat = c; U.Fiyat = Katalog.TlFiyat(c, U.KdvOrani, ayarlar.Oku()); }
            else ModelState.AddModelError("", "Liste fiyatını 97 ya da 97,50 biçiminde yazın.");
        }
        else if (Bicim.Kurus(Fiyat) is { } f and > 0) U.Fiyat = f; else ModelState.AddModelError("", "Fiyatı 1.250 ya da 1.250,50 biçiminde yazın.");
        U.EskiFiyat = Bos(EskiFiyat, "İndirim öncesi fiyat"); U.MontajFiyat = Bos(MontajFiyat, "Montaj bedeli");
        if (!U.FiyatSor && U.EskiFiyat is { } e && e <= U.Fiyat) ModelState.AddModelError("", "İndirim öncesi fiyat, satış fiyatından yüksek olmalı.");
        if (U.Stok is < 0 or > 1_000_000) ModelState.AddModelError("", "Stok 0 ya da daha büyük olmalı.");
        var liste = U.GorselListesi.ToList();
        if (liste.Count - silinecek.Count + fotolar.Count > 12) ModelState.AddModelError("", "Bir üründe en fazla 12 fotoğraf olabilir.");
        if (!ModelState.IsValid) return Page();

        var hatalar = new List<string>();
        liste = liste.Except(silinecek).OrderBy(g => int.TryParse(Request.Form["sira_" + g], out var s) ? s : 99).ToList();
        foreach (var d in fotolar)
        {
            var (ad, hata) = await dosyalar.Kaydet(d, ozel: false);
            if (ad is null) hatalar.Add($"{d.FileName}: {hata}"); else liste.Add(ad);
        }
        U.Gorseller = string.Join(',', liste);
        var kayitId = katalog.Kaydet(U, EskiStok);
        katalog.SecenekleriKaydet(kayitId, secenekler);
        foreach (var g in silinecek.Where(g => eski!.GorselListesi.Contains(g))) dosyalar.Sil(g, false);
        Kaydet($"Ürün kaydedildi: {U.Ad}, {(U.FiyatSor ? "fiyat sorunuz" : Bicim.Tl(U.Fiyat))}", "Kaydedildi.");
        if (hatalar.Count > 0) TempData["Hata"] = string.Join(" ", hatalar);
        return Redirect("/yonetim/urun/" + kayitId);
    }

    private long? Bos(string s, string ad)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (Bicim.Kurus(s) is { } k) return k;
        ModelState.AddModelError("", ad + " için geçerli bir tutar yazın.");
        return null;
    }

    public IActionResult OnPostSil(long id)
    {
        if (katalog.Bul(id) is not { } u) return NotFound();
        katalog.Sil(id);
        foreach (var g in u.GorselListesi) dosyalar.Sil(g, false);
        Kaydet($"Ürün silindi: {u.Ad}");
        return Redirect("/yonetim/urunler");
    }
}

public sealed class KategorilerModel(Katalog katalog, Veritabani db) : PanelModel(db)
{
    public static readonly IReadOnlyDictionary<string, string> Cizimler = new Dictionary<string, string> { ["kamera"] = "Bullet kamera", ["dome"] = "Dome kamera", ["wifi"] = "Wi-Fi kamera", ["bebek"] = "Bebek kamerası", ["solar"] = "Solar kamera", ["kayit"] = "Kayıt cihazı", ["paket"] = "Paket", ["ikili"] = "Dome ve bullet kamera", ["ptz"] = "Speed dome kamera", ["ozel"] = "Fisheye kamera", ["switch"] = "Switch", ["monitor"] = "Monitör", ["montaj"] = "Montaj braketi", ["sunucu"] = "Sunucu", ["alarm"] = "Alarm", ["gecis"] = "Geçiş kontrol", ["kablo"] = "Kablo" };
    public void OnGet() { }

    public IActionResult OnPost(long id, string ad, string ikon, int sira, string aciklama, string seoBaslik, string metin, bool aktif)
    {
        ad = ad.Trim();
        if (ad.Length is < 2 or > 60 || !Cizimler.ContainsKey(ikon)) TempData["Hata"] = "Kategori adı 2-60 karakter olmalı.";
        else { katalog.KategoriKaydet(new() { Id = id, Ad = ad, Ikon = ikon, Sira = sira, Aciklama = aciklama.Trim(), SeoBaslik = Kirp(seoBaslik, 65), Metin = Kirp(metin, 4000), Aktif = aktif }); Kaydet($"Kategori kaydedildi: {ad}"); }
        return RedirectToPage();
    }

    private static string Kirp(string? s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s[..n] : s; }

    public IActionResult OnPostSil(long id)
    {
        if (katalog.KategoriSil(id)) Kaydet("Kategori silindi"); else TempData["Hata"] = "İçinde ürün olan kategori silinemez. Önce ürünleri taşıyın ya da kategoriyi gizleyin.";
        return RedirectToPage();
    }
}

public sealed class BankalarModel(BankaDeposu bankalar, HesapDeposu hesap, GirisSiniri sinir, Veritabani db) : PanelModel(db)
{
    public void OnGet() { }

    private bool SifreTamam(string? sifre)
    {
        var ip = Bicim.Ip(HttpContext);
        if (sinir.Sinir.KilitliMi(ip)) { TempData["Hata"] = "Çok fazla hatalı deneme. 15 dakika sonra tekrar deneyin."; return false; }
        if (hesap.SifreDogruMu(HesapDeposu.KimlikId(User), sifre ?? "")) return true;
        sinir.Sinir.Hata(ip); TempData["Hata"] = "Şifre yanlış. Hesap değiştirilmedi."; return false;
    }

    public IActionResult OnPost(Banka k, string? sifre)
    {
        if (!SifreTamam(sifre)) return RedirectToPage();
        if (Bicim.Iban(k.Iban) is not { } iban) TempData["Hata"] = "IBAN hatalı. TR ile başlayan 26 karakteri kontrol edin.";
        else if (k.BankaAdi.Trim().Length < 2 || k.Sahip.Trim().Length < 3) TempData["Hata"] = "Banka adını ve hesap sahibini yazın.";
        else { bankalar.Kaydet(new() { Id = k.Id, BankaAdi = k.BankaAdi.Trim(), Sahip = k.Sahip.Trim(), Iban = iban, Aktif = k.Aktif }); Kaydet($"Banka hesabı kaydedildi: {k.BankaAdi}, {iban}"); }
        return RedirectToPage();
    }

    public IActionResult OnPostSil(long id, string? sifre) { if (SifreTamam(sifre)) { bankalar.Sil(id); Kaydet("Banka hesabı silindi"); } return RedirectToPage(); }
}

public sealed class PanelSiparisModel(SiparisDeposu siparisler, Postaci posta, Bildirici bildirici, AyarDeposu ayarlar, Veritabani db) : PanelModel(db)
{
    public Siparis S { get; private set; } = new();
    public IActionResult OnGet(long id) { if (siparisler.Bul(id) is not { } s) return NotFound(); S = s; return Page(); }

    public IActionResult OnPostDurum(long id, string yeni)
    {
        if (!siparisler.DurumDegistir(id, yeni, Kim)) TempData["Hata"] = "Siparişin durumu bu arada değişmiş. Güncel haline bakıp tekrar deneyin.";
        else if (siparisler.Bul(id) is { } s)
        {
            Kaydet($"Sipariş {s.No}: {Durumlar.Adlar[yeni]}");
            bildirici.Siparise(s);
            posta.Musteriye(s, $"{Adres.Kok(HttpContext, ayarlar.Oku())}/siparis/{s.No}?a={s.Anahtar}", yeni switch
            {
                Durumlar.Kargoda when s.TakipNo.Length > 0 => $"Kargo: {s.KargoFirma}, takip numarası {s.TakipNo}",
                Durumlar.Bekliyor => $"Dekontunuzla ödemenizi eşleştiremedik. Lütfen kontrol edip yeniden yükleyin. Son ödeme: {Saat.Yaz(s.SonOdeme)}", _ => "",
            });
        }
        return RedirectToPage(new { id });
    }

    public IActionResult OnPostRandevu(long id, string? randevu, long? teknisyen)
    {
        if (siparisler.Bul(id) is not { } s) return NotFound();
        if (!string.IsNullOrEmpty(randevu) && !TaleplerModel.Randevu(randevu, out randevu)) { TempData["Hata"] = "Randevu için tarih ve saat seçin."; return RedirectToPage(new { id }); }
        siparisler.RandevuVer(id, randevu ?? "", teknisyen);
        Kaydet($"Sipariş {s.No}: montaj randevusu {(string.IsNullOrEmpty(randevu) ? "kaldırıldı" : "kaydedildi")}");
        if (teknisyen is { } t && !string.IsNullOrEmpty(randevu) && (s.TeknisyenId != t || s.Randevu != randevu)) bildirici.Kisiye(t, "Montaj işi", $"{s.AdSoyad}, {s.Ilce}: {TaleplerModel.Oku(randevu)}", "/yonetim/takvim?gun=" + randevu[..10]);
        return RedirectToPage(new { id });
    }

    public IActionResult OnPostNot(long id, string icNot, string kargoFirma, string takipNo)
    { siparisler.NotKaydet(id, icNot, kargoFirma.Trim(), takipNo.Trim()); TempData["Mesaj"] = "Kaydedildi."; return RedirectToPage(new { id }); }
}

public sealed class TaleplerModel(TalepDeposu talepler, Bildirici bildirici, Veritabani db) : PanelModel(db)
{
    public void OnGet() { }

    /// <summary>Tarayıcının gönderdiği tarih-saati veritabanı biçimine (yyyy-MM-ddTHH:mm) çevirir.</summary>
    public static bool Randevu(string? s, out string sonuc)
    { var oldu = DateTime.TryParse(s, CultureInfo.InvariantCulture, out var d); sonuc = oldu ? d.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture) : ""; return oldu; }
    public static string Oku(string? randevu) => DateTime.TryParse(randevu, CultureInfo.InvariantCulture, out var d) ? d.ToString("d MMMM dddd HH:mm", Bicim.Tr) : "";

    public IActionResult OnPost(long id, string durum, string randevu, string icNot, string liste, long? teknisyen)
    {
        if (!Talep.TalepDurumlari.ContainsKey(durum) || talepler.Bul(id) is not { } eski) return BadRequest();
        if (!Randevu(randevu, out var r) && durum == "planlandi") TempData["Hata"] = "Randevu vermek için tarih ve saat seçin.";
        else
        {
            talepler.Guncelle(id, durum, r, icNot, teknisyen); Kaydet($"Talep {eski.No}: {Talep.TalepDurumlari[durum]}");
            if (teknisyen is { } t && durum == "planlandi" && (eski.TeknisyenId != t || eski.Randevu != r)) bildirici.Kisiye(t, Talep.Turler[eski.Tur], $"{eski.AdSoyad}, {eski.Ilce}: {Oku(r)}", "/yonetim/takvim?gun=" + r[..10]);
        }
        return Redirect("/yonetim/talepler?durum=" + Uri.EscapeDataString(liste));
    }
}

public sealed class PanelSayfaModel(SayfaDeposu sayfalar, Veritabani db) : PanelModel(db)
{
    [BindProperty] public Sayfa S { get; set; } = new() { Sira = 50 };
    public IActionResult OnGet(string? slug) { if (slug is null) return Page(); if (sayfalar.Bul(slug) is not { } s) return NotFound(); S = s; return Page(); }

    public IActionResult OnPost(string? slug)
    {
        var eski = slug is null ? null : sayfalar.Bul(slug);
        if (slug is not null && eski is null) return NotFound();
        S.Baslik = S.Baslik.Trim(); S.Slug = slug ?? ""; S.Zorunlu = eski?.Zorunlu ?? false;
        if (S.Baslik.Length is < 2 or > 120) ModelState.AddModelError("", "Başlık 2-120 karakter olmalı.");
        if (S.Zorunlu && S.Icerik.Trim().Length < 50) ModelState.AddModelError("", "Bu metin sipariş için gereklidir, boş bırakılamaz.");
        if (slug is null && sayfalar.Bul(Bicim.Slug(S.Baslik)) is not null) ModelState.AddModelError("", "Bu başlıkta bir sayfa zaten var.");
        if (!ModelState.IsValid) return Page();
        if (slug is null) S.Slug = Bicim.Slug(S.Baslik);
        sayfalar.Kaydet(S);
        Kaydet($"Sayfa kaydedildi: {S.Baslik}");
        return Redirect("/yonetim/sayfa/" + S.Slug);
    }

    public IActionResult OnPostSil(string slug) { sayfalar.Sil(slug); Kaydet($"Sayfa silindi: {slug}"); return Redirect("/yonetim/sayfalar"); }
}

public sealed class AyarlarModel(AyarDeposu ayarlar, Katalog katalog, DosyaDeposu dosyalar, Postaci posta, Veritabani db) : PanelModel(db)
{
    [BindProperty(SupportsGet = true, Name = "bolum")] public string Bolum { get; set; } = "";
    public SiteAyari A { get; private set; } = new();

    public static IEnumerable<(PropertyInfo Ozellik, DisplayAttribute Gorunum, string? Ipucu, DataType? Tur)> Alanlar(string bolum) =>
        from o in typeof(SiteAyari).GetProperties()
        let g = o.GetCustomAttribute<DisplayAttribute>()
        where g?.GroupName == bolum
        select (o, g, o.GetCustomAttribute<UIHintAttribute>()?.UIHint, o.GetCustomAttribute<DataTypeAttribute>()?.DataType);

    public void OnGet() { if (!SiteAyari.Bolumler.Contains(Bolum)) Bolum = ""; A = ayarlar.Oku(); if (A.SiteAdresi.Length == 0) A.SiteAdresi = $"{Request.Scheme}://{Request.Host}"; }

    public async Task<IActionResult> OnPostAsync(List<string> kaldir)
    {
        if (!SiteAyari.Bolumler.Contains(Bolum)) return BadRequest();
        A = ayarlar.Oku();
        var (kur, kar) = (A.DolarKuru, A.KarOrani);
        var silinecek = new List<string>();
        foreach (var (o, g, ipucu, tur) in Alanlar(Bolum))
        {
            var s = Request.Form[o.Name].ToString().Trim();
            if (ipucu is "gorsel" or "simge")
            {
                var eski = (string)o.GetValue(A)!;
                var dosya = Request.Form.Files[o.Name];
                if (dosya is { Length: > 0 })
                {
                    var (ad, hata) = await dosyalar.Kaydet(dosya, false);
                    if (ad is null || ipucu == "simge" && !ad.EndsWith(".png")) { dosyalar.Sil(ad, false); ModelState.AddModelError("", $"{g.Name}: {hata ?? "PNG yükleyin."}"); continue; }
                    o.SetValue(A, ad); silinecek.Add(eski);
                }
                else if (kaldir.Contains(o.Name)) { o.SetValue(A, ""); silinecek.Add(eski); }
                continue;
            }
            if (ipucu == "bolumler") s = string.Join('\n', Request.Form[o.Name].Where(x => x is not null && SiteAyari.AnaBolumler.ContainsKey(x)));
            if (ipucu == "satirlar")
            {
                static string T(string? x) => string.Join(' ', (x ?? "").Replace('|', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                s = string.Join('\n', Request.Form[o.Name].Zip(Request.Form[o.Name + "_2"], (x, y) => (B: T(x), M: T(y))).Where(x => x.B.Length > 0).Select(x => x.M.Length > 0 ? $"{x.B} | {x.M}" : x.B));
            }
            if (tur == DataType.Password) { if (s.Length > 0) o.SetValue(A, ayarlar.Sifrele(s)); continue; }
            if (o.PropertyType == typeof(bool)) o.SetValue(A, s == "true");
            else if (ipucu == "para") { if (Bicim.Kurus(s.Length == 0 ? "0" : s) is { } k) o.SetValue(A, k); else ModelState.AddModelError("", g.Name + " için geçerli bir tutar yazın."); }
            else if (o.PropertyType == typeof(int)) { if (int.TryParse(s, out var n)) o.SetValue(A, n); else ModelState.AddModelError("", g.Name + " bir sayı olmalı."); }
            else o.SetValue(A, s);
            foreach (var kural in o.GetCustomAttributes<ValidationAttribute>())
                if (kural.GetValidationResult(o.GetValue(A), new ValidationContext(A) { DisplayName = g.Name!, MemberName = o.Name }) is { } h && !(kural is RegularExpressionAttribute && s.Length == 0))
                    ModelState.AddModelError("", kural.ErrorMessage ?? (kural is StringLengthAttribute u ? $"{g.Name} en fazla {u.MaximumLength} karakter olabilir." : kural is RangeAttribute r ? $"{g.Name} {r.Minimum}-{r.Maximum} arasında olmalı." : $"{g.Name} boş olamaz."));
        }
        // Renk boş gelirse site renksiz kalmasın
        if (A.AnaRenk.Length != 7 || A.VurguRenk.Length != 7) ModelState.AddModelError("", "Renk seçin.");
        if (!ModelState.IsValid) return Page();
        ayarlar.Yaz(A);
        foreach (var d in silinecek) dosyalar.Sil(d, false);
        var fiyat = (kur, kar) == (A.DolarKuru, A.KarOrani) ? "" : $" {katalog.KuruUygula(A)} ürünün TL fiyatı yeni kura göre güncellendi.";
        Kaydet($"Ayarlar kaydedildi: {Bolum}{(fiyat.Length > 0 ? $", kur {Bicim.Kutu(A.DolarKuru)}, kâr %{A.KarOrani}" : "")}", "Ayarlar kaydedildi." + fiyat);
        return RedirectToPage(new { bolum = Bolum });
    }

    public async Task<IActionResult> OnPostDenemeAsync(CancellationToken iptal)
    {
        var a = ayarlar.Oku();
        if (!Bicim.Eposta(a.BildirimEposta)) TempData["Hata"] = "Önce bildirim adresini kaydedin.";
        else
            try { await posta.Gonder(new(a.BildirimEposta, "Deneme e-postası", "E-posta ayarlarınız çalışıyor."), iptal); TempData["Mesaj"] = $"{a.BildirimEposta} adresine gönderildi."; }
            catch (Exception e) when (e is not OperationCanceledException) { TempData["Hata"] = "Gönderilemedi: " + e.Message; }
        return RedirectToPage(new { bolum = SiteAyari.E });
    }
}
