namespace Guvenlik.Models;

// Para: kuruş (long). Zaman: UTC milisaniye (long).

public sealed class Kategori
{
    public long Id { get; set; }
    public string Ad { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Aciklama { get; set; } = "";
    /// <summary>Google başlığı; boşsa addan üretilir.</summary>
    public string SeoBaslik { get; set; } = "";
    /// <summary>Ürünlerin altında görünen yazı ("## Başlık", "- madde").</summary>
    public string Metin { get; set; } = "";
    public string Ikon { get; set; } = "kamera";
    public int Sira { get; set; }
    public bool Aktif { get; set; } = true;
    public int UrunSayisi { get; set; }
}

public sealed class Urun
{
    public long Id { get; set; }
    public long KategoriId { get; set; }
    public string KategoriAd { get; set; } = "";
    public string KategoriSlug { get; set; } = "";
    public string Ikon { get; set; } = "kamera";
    public string Ad { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Marka { get; set; } = "";
    public string StokKodu { get; set; } = "";
    public string KisaAciklama { get; set; } = "";
    public string Aciklama { get; set; } = "";
    /// <summary>Her satır "Özellik: Değer".</summary>
    public string Ozellikler { get; set; } = "";
    public long Fiyat { get; set; }
    public long? EskiFiyat { get; set; }
    /// <summary>KDV hariç liste fiyatı, sent. Doluysa Fiyat bundan kur ve kâr oranıyla hesaplanır.</summary>
    public long? DolarFiyat { get; set; }
    /// <summary>"Fiyat sorunuz": Fiyat alanı anlamsızdır, hiçbir yerde gösterilmez; ürün sepete eklenemez.</summary>
    public bool FiyatSor { get; set; }
    public int KdvOrani { get; set; } = 20;
    /// <summary>Birim montaj bedeli; null ise bu ürün için montaj sunulmaz.</summary>
    public long? MontajFiyat { get; set; }
    public int Stok { get; set; }
    /// <summary>Virgülle ayrılmış dosya adları; ilki kapak.</summary>
    public string Gorseller { get; set; } = "";
    public bool OneCikan { get; set; }
    public bool Aktif { get; set; } = true;
    /// <summary>Kurulumla gelen örnek; siparişe kapalıdır, panelde kaydedilince gerçek ürüne döner.</summary>
    public bool Ornek { get; set; }

    public List<Secenek> Secenekler { get; set; } = [];

    public string[] GorselListesi => Gorseller.Split(',', StringSplitOptions.RemoveEmptyEntries);
    public string? Kapak => GorselListesi.FirstOrDefault();
    public bool Indirimli => !FiyatSor && EskiFiyat > Fiyat;
    public bool Alinabilir => Aktif && !Ornek && !FiyatSor && Stok > 0;
    public IEnumerable<(string Ad, string Deger)> OzellikListesi =>
        Ozellikler.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.Split(':', 2, StringSplitOptions.TrimEntries)).Where(p => p.Length == 2).Select(p => (p[0], p[1]));
}

/// <summary>Ürünün satın alınabilen çeşidi (2 MP, 4 MP gibi). Seçenekli üründe ürünün fiyatı en ucuz seçeneğin fiyatı, stoğu seçeneklerin toplamıdır.</summary>
public sealed class Secenek
{
    public long Id { get; set; }
    public long UrunId { get; set; }
    public string Ad { get; set; } = "";
    public long Fiyat { get; set; }
    public int Stok { get; set; }
    public int Sira { get; set; }
}

public sealed class Kupon
{
    public long Id { get; set; }
    public string Kod { get; set; } = "";
    /// <summary>Yüzde ya da Tutar'dan biri doludur.</summary>
    public int Yuzde { get; set; }
    public long Tutar { get; set; }
    public long EnAz { get; set; }
    /// <summary>yyyy-MM-dd, bu gün dahil; boşsa süresiz.</summary>
    public string SonGun { get; set; } = "";
    /// <summary>0 ise sınırsız.</summary>
    public int Azami { get; set; }
    public int Kullanilan { get; set; }
    public bool Aktif { get; set; } = true;

    public string? Engel(long araToplam, string bugun) =>
        !Aktif ? "Bu kupon geçerli değil."
        : SonGun.Length > 0 && string.CompareOrdinal(bugun, SonGun) > 0 ? "Bu kuponun süresi dolmuş."
        : Azami > 0 && Kullanilan >= Azami ? "Bu kuponun kullanım hakkı dolmuş."
        : araToplam < EnAz ? $"Bu kupon {Services.Bicim.Tl(EnAz)} ve üzeri ürün alışverişinde geçerli." : null;

    public long Indirim(long araToplam) => Math.Min(araToplam, Yuzde > 0 ? araToplam * Yuzde / 100 : Tutar);
}

public sealed class Musteri
{
    public long Id { get; set; }
    public string Eposta { get; set; } = "";
    public string SifreOzeti { get; set; } = "";
    public string Damga { get; set; } = "";
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Il { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string Adres { get; set; } = "";
    public long Olusturma { get; set; }
}

public sealed class Yazi
{
    public long Id { get; set; }
    public string Slug { get; set; } = "";
    public string Baslik { get; set; } = "";
    public string Ozet { get; set; } = "";
    public string Icerik { get; set; } = "";
    public string Kapak { get; set; } = "";
    public string Cizim { get; set; } = "kamera";
    public bool Yayinda { get; set; } = true;
    public long Tarih { get; set; }
}

public sealed class Kampanya
{
    public long Id { get; set; }
    public string Baslik { get; set; } = "";
    public string Metin { get; set; } = "";
    public string Dugme { get; set; } = "";
    public string Baglanti { get; set; } = "/urunler";
    public string Gorsel { get; set; } = "";
    public string IlkGun { get; set; } = "";
    public string SonGun { get; set; } = "";
    public int Sira { get; set; }
    public bool Aktif { get; set; } = true;
}

public sealed record TeklifKalemi(string Ad, int Adet, long Fiyat);

public sealed class Teklif
{
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string Anahtar { get; set; } = "";
    public string Durum { get; set; } = "taslak";
    public string AdSoyad { get; set; } = "";
    public string Unvan { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Baslik { get; set; } = "Kamera sistemi teklifi";
    public string Kalemler { get; set; } = "[]";
    public long Iskonto { get; set; }
    public long Toplam { get; set; }
    public string Notlar { get; set; } = "";
    public string SonGun { get; set; } = "";
    public long? TalepId { get; set; }
    public long Olusturma { get; set; }
    public long? Yanit { get; set; }

    public List<TeklifKalemi> KalemListesi => System.Text.Json.JsonSerializer.Deserialize<List<TeklifKalemi>>(Kalemler)!;
    public static readonly IReadOnlyDictionary<string, string> Adlar = new Dictionary<string, string>
        { ["taslak"] = "Taslak", ["gonderildi"] = "Yanıt bekliyor", ["kabul"] = "Kabul edildi", ["red"] = "Reddedildi" };
    public static string Renk(string d) => d switch { "kabul" => "iyi", "red" => "kotu", "gonderildi" => "bilgi", _ => "notr" };
}

public sealed class Banka
{
    public long Id { get; set; }
    public string BankaAdi { get; set; } = "";
    public string Sahip { get; set; } = "";
    public string Iban { get; set; } = "";
    public bool Aktif { get; set; } = true;
}

public sealed class Siparis
{
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string Anahtar { get; set; } = "";
    public string Durum { get; set; } = Durumlar.Bekliyor;
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Il { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string Adres { get; set; } = "";
    public bool Kurumsal { get; set; }
    public string Unvan { get; set; } = "";
    public string VergiDairesi { get; set; } = "";
    public string VergiNo { get; set; } = "";
    public string MusteriNotu { get; set; } = "";
    public string IcNot { get; set; } = "";
    public long AraToplam { get; set; }
    public long Indirim { get; set; }
    public string KuponKod { get; set; } = "";
    public long? MusteriId { get; set; }
    /// <summary>Montaj randevusu: yyyy-MM-ddTHH:mm (Türkiye saati) ya da boş.</summary>
    public string Randevu { get; set; } = "";
    public long? TeknisyenId { get; set; }
    public long MontajToplam { get; set; }
    public long Kargo { get; set; }
    public long Toplam { get; set; }
    public string KargoFirma { get; set; } = "";
    public string TakipNo { get; set; } = "";
    public string? Dekont { get; set; }
    /// <summary>Müşterinin onayladığı ön bilgilendirme ve sözleşme metninin o anki kopyası.</summary>
    public string Sozlesme { get; set; } = "";
    public long Olusturma { get; set; }
    public long SonOdeme { get; set; }
    public List<SiparisSatiri> Satirlar { get; set; } = [];
    public List<SiparisOlayi> Olaylar { get; set; } = [];
}

public sealed class SiparisSatiri
{
    public long UrunId { get; set; }
    public string Ad { get; set; } = "";
    public string StokKodu { get; set; } = "";
    public long? SecenekId { get; set; }
    public string SecenekAd { get; set; } = "";
    public string TamAd => SecenekAd.Length > 0 ? $"{Ad}, {SecenekAd}" : Ad;
    public long Fiyat { get; set; }
    public int KdvOrani { get; set; }
    public int Adet { get; set; }
    public long? MontajFiyat { get; set; }
}

public sealed class SiparisOlayi
{
    public string Durum { get; set; } = "";
    public string Kim { get; set; } = "";
    public long Zaman { get; set; }
}

public static class Durumlar
{
    public const string Bekliyor = "bekliyor", Dekont = "dekont", Onaylandi = "onaylandi", Hazirlaniyor = "hazirlaniyor",
        Kargoda = "kargoda", Montaj = "montaj", Tamamlandi = "tamamlandi", Iptal = "iptal", Iade = "iade";

    public static readonly IReadOnlyDictionary<string, string> Adlar = new Dictionary<string, string>
    {
        [Bekliyor] = "Ödeme bekliyor", [Dekont] = "Dekont yüklendi", [Onaylandi] = "Ödeme onaylandı",
        [Hazirlaniyor] = "Hazırlanıyor", [Kargoda] = "Kargoda", [Montaj] = "Montaj planlandı",
        [Tamamlandi] = "Tamamlandı", [Iptal] = "İptal edildi", [Iade] = "İade edildi",
    };

    /// <summary>İzin verilen geçişler. İptal ve iade son durumdur. Yola çıkan sipariş iptal değil iade edilir.</summary>
    private static readonly Dictionary<string, string[]> Gecisler = new()
    {
        [Bekliyor] = [Onaylandi, Iptal],
        [Dekont] = [Onaylandi, Bekliyor, Iptal],
        [Onaylandi] = [Hazirlaniyor, Kargoda, Montaj, Tamamlandi, Iptal],
        [Hazirlaniyor] = [Kargoda, Montaj, Tamamlandi, Iptal],
        [Kargoda] = [Montaj, Tamamlandi, Iade],
        [Montaj] = [Tamamlandi, Iade],
        [Tamamlandi] = [Iade],
        [Iptal] = [], [Iade] = [],
    };

    public static string[] Sonrakiler(string durum) => Gecisler.GetValueOrDefault(durum) ?? [];
    public static bool Odendi(string d) => d is Onaylandi or Hazirlaniyor or Kargoda or Montaj or Tamamlandi;
    public static string Renk(string d) => d switch
    {
        Dekont or "yeni" => "dikkat", Bekliyor or "arandi" => "notr", Iptal or Iade => "kotu", Tamamlandi => "iyi", _ => "bilgi",
    };
}

public sealed class Talep
{
    public long Id { get; set; }
    public string No { get; set; } = "";
    public string Tur { get; set; } = "kesif";
    public string AdSoyad { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Il { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string Adres { get; set; } = "";
    public string TercihTarihi { get; set; } = "";
    public string Mesaj { get; set; } = "";
    public string? Foto { get; set; }
    public string Durum { get; set; } = "yeni";
    public string Randevu { get; set; } = "";
    public string IcNot { get; set; } = "";
    public long? TeknisyenId { get; set; }
    public long Olusturma { get; set; }

    public static readonly IReadOnlyDictionary<string, string> Turler = new Dictionary<string, string>
        { ["kesif"] = "Ücretsiz keşif", ["montaj"] = "Montaj", ["ariza"] = "Arıza / servis", ["bakim"] = "Periyodik bakım" };
    public static readonly IReadOnlyDictionary<string, string> TalepDurumlari = new Dictionary<string, string>
        { ["yeni"] = "Yeni", ["arandi"] = "Arandı", ["planlandi"] = "Randevu verildi", ["tamamlandi"] = "Tamamlandı", ["iptal"] = "İptal" };
}

public sealed class Sayfa
{
    public string Slug { get; set; } = "";
    public string Baslik { get; set; } = "";
    public string Icerik { get; set; } = "";
    public bool Gorunur { get; set; } = true;
    public int Sira { get; set; }
    public bool Zorunlu { get; set; }
    public long Guncelleme { get; set; }
}

public sealed class Kayit { public string Kim { get; set; } = ""; public string Ne { get; set; } = ""; public long Zaman { get; set; } }
