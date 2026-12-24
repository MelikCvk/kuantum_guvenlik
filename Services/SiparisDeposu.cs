using System.Security.Cryptography;
using Dapper;
using Guvenlik.Models;
using Microsoft.Data.Sqlite;

namespace Guvenlik.Services;

public sealed class SiparisDeposu(Veritabani db, Katalog katalog, TimeProvider zaman)
{
    /// <summary>
    /// Siparişi tek işlemde oluşturur ve stoğu ayırır. Müşterinin gördüğü tutar değiştiyse ya da stok yetmiyorsa
    /// hiçbir şey yazılmaz. Aynı istek kodu ikinci kez gelirse (çift tıklama) ilk sipariş döner.
    /// </summary>
    public (Siparis? Siparis, string? Hata, bool Yeni) Olustur(Siparis s, List<SepetKalemi> kalemler, long gorulenToplam, string istekKodu, SiteAyari ayar, string kuponKod = "")
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        if (b.QueryFirstOrDefault<Siparis>("SELECT * FROM Siparis WHERE IstekKodu = @istekKodu", new { istekKodu }, t) is { } var) return (var, null, false);

        var urunler = katalog.Bul(kalemler.Select(k => k.UrunId), b, t);
        var o = SepetOzeti.Hesapla(kalemler, urunler, ayar);
        if (kuponKod.Length > 0)
        {
            var kupon = b.QueryFirstOrDefault<Kupon>("SELECT * FROM Kupon WHERE Kod = @kuponKod", new { kuponKod }, t);
            if ((kupon is null ? "Bu kupon geçerli değil." : kupon.Engel(o.AraToplam, Saat.Gun(zaman.Ms()))) is { } engel) return (null, engel + " Sepetten kaldırıp devam edin.", false);
            o = SepetOzeti.Hesapla(kalemler, urunler, ayar, kupon);
            b.Execute("UPDATE Kupon SET Kullanilan = Kullanilan + 1 WHERE Id = @Id", kupon, t);
        }
        if (o.Satirlar.Count == 0) return (null, "Sepetiniz boş.", false);
        if (o.Satirlar.Count != kalemler.Count) return (null, "Sepetinizdeki bir ürün satıştan kaldırıldı. Sepetinizi kontrol edin.", false);
        if (o.Satirlar.FirstOrDefault(x => x.StokYetersiz) is { } y) return (null, $"“{y.Ad}” için yeterli stok kalmadı. Sepetinizi güncelleyin.", false);
        if (o.Toplam != gorulenToplam) return (null, $"Siz formu doldururken fiyat değişti. Yeni toplam {Bicim.Tl(o.Toplam)}. Kontrol edip yeniden onaylayın.", false);

        s.Olusturma = zaman.Ms();
        s.SonOdeme = s.Olusturma + ayar.OdemeSaati * 3_600_000L;
        s.Durum = Durumlar.Bekliyor;
        s.Anahtar = Anahtar.Uret(24);
        (s.AraToplam, s.Indirim, s.KuponKod, s.MontajToplam, s.Kargo, s.Toplam) = (o.AraToplam, o.Indirim, kuponKod, o.Montaj, o.Kargo, o.Toplam);
        do s.No = Saat.Yerel(s.Olusturma).ToString("yyMMdd") + RandomNumberGenerator.GetInt32(1000, 10000);
        while (b.ExecuteScalar<int>("SELECT COUNT(*) FROM Siparis WHERE No = @No", s, t) > 0);

        var p = new DynamicParameters(s);
        p.Add("istekKodu", istekKodu);
        s.Id = b.ExecuteScalar<long>("""
            INSERT INTO Siparis(No, Anahtar, IstekKodu, Durum, AdSoyad, Telefon, Eposta, Il, Ilce, Adres, Kurumsal, Unvan, VergiDairesi, VergiNo, MusteriNotu, AraToplam, MontajToplam, Kargo, Toplam, Sozlesme, Olusturma, SonOdeme, Indirim, KuponKod, MusteriId)
            VALUES(@No, @Anahtar, @istekKodu, @Durum, @AdSoyad, @Telefon, @Eposta, @Il, @Ilce, @Adres, @Kurumsal, @Unvan, @VergiDairesi, @VergiNo, @MusteriNotu, @AraToplam, @MontajToplam, @Kargo, @Toplam, @Sozlesme, @Olusturma, @SonOdeme, @Indirim, @KuponKod, @MusteriId) RETURNING Id
            """, p, t);
        foreach (var x in o.Satirlar)
        {
            if (b.Execute($"UPDATE {(x.Secenek is null ? "Urun" : "Secenek")} SET Stok = Stok - @Adet WHERE Id = @id AND Stok >= @Adet", new { x.Adet, id = x.Secenek?.Id ?? x.Urun.Id }, t) == 0)
                return (null, $"“{x.Ad}” için yeterli stok kalmadı.", false);
            Katalog.SecenekToplami(b, t, x.Urun.Id);
            b.Execute("INSERT INTO SiparisSatiri(SiparisId, UrunId, Ad, StokKodu, Fiyat, KdvOrani, Adet, MontajFiyat, SecenekId, SecenekAd) VALUES(@sid, @Id, @Ad, @StokKodu, @Fiyat, @KdvOrani, @Adet, @m, @secId, @secAd)",
                new { sid = s.Id, x.Urun.Id, x.Urun.Ad, x.Urun.StokKodu, x.Fiyat, x.Urun.KdvOrani, x.Adet, m = x.Montaj ? x.Urun.MontajFiyat : null, secId = x.Secenek?.Id, secAd = x.Secenek?.Ad ?? "" }, t);
        }
        Olay(b, t, s.Id, s.Durum, "Müşteri");
        t.Commit();
        return (s, null, true);
    }

    private void Olay(SqliteConnection b, SqliteTransaction t, long id, string durum, string kim) =>
        b.Execute("INSERT INTO SiparisOlayi(SiparisId, Durum, Kim, Zaman) VALUES(@id, @durum, @kim, @z)", new { id, durum, kim, z = zaman.Ms() }, t);

    /// <summary>Durumu izin verilen geçişle değiştirir. İptalde ayrılan stok bir kez geri döner.</summary>
    public bool DurumDegistir(long id, string yeni, string kim)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        var eski = b.ExecuteScalar<string?>("SELECT Durum FROM Siparis WHERE Id = @id", new { id }, t);
        if (eski is null || !Durumlar.Sonrakiler(eski).Contains(yeni)) return false;
        // Dekont reddedilip ödeme yeniden beklenirse müşteriye en az bir gün daha tanınır
        b.Execute("UPDATE Siparis SET Durum = @yeni, SonOdeme = CASE WHEN @yeni = 'bekliyor' THEN MAX(SonOdeme, @ek) ELSE SonOdeme END WHERE Id = @id", new { id, yeni, ek = zaman.Ms() + 86_400_000L }, t);
        if (yeni == Durumlar.Iptal) StokIade(b, t, id);
        Olay(b, t, id, yeni, kim);
        t.Commit();
        return true;
    }

    /// <summary>Ayrılan stoğu ve kupon hakkını geri verir. Seçenek bu arada silindiyse o satırın stoğu eklenmez.</summary>
    private static void StokIade(SqliteConnection b, SqliteTransaction t, long id)
    {
        foreach (var x in b.Query<SiparisSatiri>("SELECT * FROM SiparisSatiri WHERE SiparisId = @id", new { id }, t).ToList())
        {
            b.Execute($"UPDATE {(x.SecenekId is null ? "Urun" : "Secenek")} SET Stok = Stok + @Adet WHERE Id = @hedef", new { x.Adet, hedef = x.SecenekId ?? x.UrunId }, t);
            Katalog.SecenekToplami(b, t, x.UrunId);
        }
        b.Execute("UPDATE Kupon SET Kullanilan = MAX(0, Kullanilan - 1) WHERE Kod = (SELECT KuponKod FROM Siparis WHERE Id = @id)", new { id }, t);
    }

    /// <summary>Süresi dolan ve dekontu gelmeyen siparişleri iptal eder, stoğu geri verir.</summary>
    public List<long> SuresiDolanlariIptalEt()
    {
        using var b = db.Ac();
        var l = b.Query<long>("SELECT Id FROM Siparis WHERE Durum = 'bekliyor' AND SonOdeme < @z", new { z = zaman.Ms() }).ToList();
        return l.Where(id =>
        {
            using var t = b.BeginTransaction();
            // Arada dekont yüklendiyse ya da onaylandıysa dokunma
            if (b.Execute("UPDATE Siparis SET Durum = 'iptal' WHERE Id = @id AND Durum = 'bekliyor' AND SonOdeme < @z", new { id, z = zaman.Ms() }, t) == 0) return false;
            StokIade(b, t, id);
            Olay(b, t, id, Durumlar.Iptal, "Süre doldu");
            t.Commit();
            return true;
        }).ToList();
    }

    /// <summary>Dekontu kaydeder; ödeme onaylanmış sayılmaz. Önceki dekontun adını döndürür.</summary>
    public (bool Oldu, string? Eski) DekontEkle(long id, string dosya)
    {
        using var b = db.Ac();
        using var t = b.BeginTransaction();
        var s = b.QueryFirstOrDefault<Siparis>("SELECT * FROM Siparis WHERE Id = @id", new { id }, t);
        if (s is null || s.Durum is not (Durumlar.Bekliyor or Durumlar.Dekont)) return (false, null);
        b.Execute("UPDATE Siparis SET Dekont = @dosya, Durum = 'dekont' WHERE Id = @id", new { id, dosya }, t);
        Olay(b, t, id, Durumlar.Dekont, "Müşteri");
        t.Commit();
        return (true, s.Dekont);
    }

    public void NotKaydet(long id, string icNot, string kargoFirma, string takipNo)
    { using var b = db.Ac(); b.Execute("UPDATE Siparis SET IcNot=@icNot, KargoFirma=@kargoFirma, TakipNo=@takipNo WHERE Id=@id", new { id, icNot, kargoFirma, takipNo }); }

    public void RandevuVer(long id, string randevu, long? teknisyen) { using var b = db.Ac(); b.Execute("UPDATE Siparis SET Randevu=@randevu, TeknisyenId=@teknisyen WHERE Id=@id", new { id, randevu, teknisyen }); }
    public List<Siparis> Musterinin(long musteri) { using var b = db.Ac(); return b.Query<Siparis>("SELECT * FROM Siparis WHERE MusteriId = @musteri ORDER BY Id DESC LIMIT 200", new { musteri }).ToList(); }

    /// <summary>Son günlerin onaylanan satışı; satış olmayan gün 0 gelir.</summary>
    public List<(DateTime Gun, long Tutar, int Adet)> GunlukSatis(int gun)
    {
        var bas = Saat.GunBasi(zaman.Ms()) - (gun - 1) * 86_400_000L;
        using var b = db.Ac();
        var l = b.Query<(long Olusturma, long Toplam)>("SELECT Olusturma, Toplam FROM Siparis WHERE Olusturma >= @bas AND Durum IN ('onaylandi','hazirlaniyor','kargoda','montaj','tamamlandi')", new { bas }).ToLookup(x => Saat.Yerel(x.Olusturma).Date);
        return Enumerable.Range(0, gun).Select(i => Saat.Yerel(bas).Date.AddDays(i)).Select(g => (g, l[g].Sum(x => x.Toplam), l[g].Count())).ToList();
    }

    public Siparis? Bul(long id) => Getir("Id = @d", id);
    public Siparis? NoIle(string no) => Getir("No = @d", no);

    private Siparis? Getir(string kosul, object d)
    {
        using var b = db.Ac();
        if (b.QueryFirstOrDefault<Siparis>("SELECT * FROM Siparis WHERE " + kosul, new { d }) is not { } s) return null;
        s.Satirlar = b.Query<SiparisSatiri>("SELECT * FROM SiparisSatiri WHERE SiparisId = @Id ORDER BY Id", s).ToList();
        s.Olaylar = b.Query<SiparisOlayi>("SELECT * FROM SiparisOlayi WHERE SiparisId = @Id ORDER BY Id", s).ToList();
        return s;
    }

    public List<Siparis> Listele(string? durum, string? ara, int sayfa)
    {
        using var b = db.Ac();
        return b.Query<Siparis>("SELECT * FROM Siparis WHERE (@durum = '' OR Durum = @durum) AND (@ara = '' OR No LIKE @l OR Telefon LIKE @l OR AdSoyad LIKE @l OR Unvan LIKE @l) ORDER BY Id DESC LIMIT 51 OFFSET @atla",
            new { durum = durum ?? "", ara = ara ?? "", l = $"%{ara?.Trim()}%", atla = (Math.Clamp(sayfa, 1, 10_000) - 1) * 50 }).ToList();
    }

    public Ozet Ozetle(int azStok)
    {
        var z = zaman.Ms();
        using var b = db.Ac();
        return b.QuerySingle<Ozet>("""
            SELECT (SELECT COUNT(*) FROM Siparis WHERE Durum = 'dekont') OnayBekleyen,
                   (SELECT COUNT(*) FROM Siparis WHERE Durum = 'bekliyor') OdemeBekleyen,
                   (SELECT COUNT(*) FROM Siparis WHERE Durum IN ('onaylandi', 'hazirlaniyor')) Hazirlanacak,
                   (SELECT COUNT(*) FROM Talep WHERE Durum = 'yeni') YeniTalep,
                   (SELECT COUNT(*) FROM Urun WHERE Aktif = 1 AND Ornek = 0 AND Stok <= @azStok) AzalanStok,
                   (SELECT COALESCE(SUM(Toplam), 0) FROM Siparis WHERE Olusturma >= @gun AND Durum IN ('onaylandi','hazirlaniyor','kargoda','montaj','tamamlandi')) Bugun,
                   (SELECT COALESCE(SUM(Toplam), 0) FROM Siparis WHERE Olusturma >= @ay AND Durum IN ('onaylandi','hazirlaniyor','kargoda','montaj','tamamlandi')) BuAy
            """, new { azStok, gun = Saat.GunBasi(z), ay = Saat.AyBasi(z) });
    }
}

public sealed class Ozet
{
    public int OnayBekleyen { get; set; } public int OdemeBekleyen { get; set; } public int Hazirlanacak { get; set; }
    public int YeniTalep { get; set; } public int AzalanStok { get; set; } public long Bugun { get; set; } public long BuAy { get; set; }
}
