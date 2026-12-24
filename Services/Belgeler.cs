using ClosedXML.Excel;
using Guvenlik.Models;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace Guvenlik.Services;

/// <summary>Ürün listesini Excel'e yazar ve Excel'den alır.</summary>
public static class UrunExcel
{
    public static readonly string[] Basliklar = ["Ürün kodu", "Ürün adı", "Kategori", "Marka", "Fiyat (TL)", "Liste fiyatı ($)", "İndirim öncesi (TL)", "KDV %", "Montaj (TL)", "Stok", "Kısa açıklama", "Teknik özellikler", "Açıklama", "Sitede görünsün"];
    public const int AzamiSatir = 3000;

    public static byte[] Yaz(IEnumerable<Urun> urunler, IEnumerable<Kategori> kategoriler)
    {
        using var k = new XLWorkbook();
        var s = k.AddWorksheet("Ürünler");
        for (var i = 0; i < Basliklar.Length; i++) s.Cell(1, i + 1).Value = Basliklar[i];
        var r = 1;
        foreach (var u in urunler)
        {
            r++;
            s.Cell(r, 1).Value = u.StokKodu; s.Cell(r, 2).Value = u.Ad; s.Cell(r, 3).Value = u.KategoriAd; s.Cell(r, 4).Value = u.Marka;
            if (u.FiyatSor) s.Cell(r, 5).Value = "sorunuz"; else if (u.DolarFiyat is { } d) s.Cell(r, 6).Value = d / 100m; else s.Cell(r, 5).Value = u.Fiyat / 100m; if (u.EskiFiyat is { } e) s.Cell(r, 7).Value = e / 100m; s.Cell(r, 8).Value = u.KdvOrani; if (u.MontajFiyat is { } m) s.Cell(r, 9).Value = m / 100m;
            s.Cell(r, 10).Value = u.Stok; s.Cell(r, 11).Value = u.KisaAciklama; s.Cell(r, 12).Value = u.Ozellikler; s.Cell(r, 13).Value = u.Aciklama; s.Cell(r, 14).Value = u.Aktif ? "evet" : "hayır";
        }
        var b = s.Range(1, 1, 1, Basliklar.Length); b.Style.Font.Bold = true; b.Style.Fill.BackgroundColor = XLColor.FromHtml("#e3120b"); b.Style.Font.FontColor = XLColor.White;
        s.Column(1).Style.NumberFormat.Format = "@"; s.Column(5).Style.NumberFormat.Format = s.Column(6).Style.NumberFormat.Format = s.Column(7).Style.NumberFormat.Format = s.Column(9).Style.NumberFormat.Format = "#,##0.00";
        double[] en = [16, 38, 20, 16, 13, 15, 18, 8, 13, 8, 38, 38, 44, 16];
        for (var i = 0; i < en.Length; i++) s.Column(i + 1).Width = en[i];
        s.SheetView.FreezeRows(1);
        var l = k.AddWorksheet("Kategoriler"); l.Cell(1, 1).Value = "Kategori sütununa yazılabilecek adlar"; l.Cell(1, 1).Style.Font.Bold = true; l.Column(1).Width = 42;
        foreach (var (x, i) in kategoriler.Select((x, i) => (x, i))) l.Cell(i + 2, 1).Value = x.Ad;
        using var a = new MemoryStream(); k.SaveAs(a);
        return a.ToArray();
    }

    /// <summary>
    /// Önce bütün satırlar denetlenir; tek hata bile varsa hiçbir ürün değişmez. Ürün koduyla, kod boşsa adıyla eşleşir.
    /// Seçenekli ürünlerin fiyat ve stoğu Excel'den değişmez.
    /// </summary>
    public static (int Yeni, int Guncel, List<string> Hatalar) Al(Stream dosya, Katalog katalog, SiteAyari ayar)
    {
        var hatalar = new List<string>(); var liste = new List<(Urun U, int EskiStok)>();
        XLWorkbook k;
        try { k = new XLWorkbook(dosya); } catch (Exception) { return (0, 0, ["Dosya açılamadı. Excel'den .xlsx olarak kaydedip yeniden deneyin."]); }
        using var _ = k;
        var s = k.Worksheets.First();
        var sutun = Basliklar.Select(b => s.Row(1).CellsUsed().FirstOrDefault(h => string.Equals(h.GetString().Trim(), b, StringComparison.OrdinalIgnoreCase))?.Address.ColumnNumber ?? 0).ToArray();
        foreach (var z in new[] { 1, 2, 4, 9 }) if (sutun[z] == 0) hatalar.Add($"“{Basliklar[z]}” sütunu bulunamadı.");
        if (hatalar.Count > 0) return (0, 0, hatalar);
        var son = s.LastRowUsed()?.RowNumber() ?? 1;
        if (son > AzamiSatir + 1) return (0, 0, [$"Tek seferde en fazla {AzamiSatir} ürün yüklenebilir."]);
        var kategoriler = katalog.Kategoriler(true).ToLookup(x => Bicim.Sade(x.Ad).Trim(), x => x.Id);
        var gorulen = new HashSet<string>();

        for (var r = 2; r <= son; r++)
        {
            string M(int i) => sutun[i] == 0 ? "" : s.Cell(r, sutun[i]).CachedValue.ToString(Bicim.Tr).Trim();
            long? Para(int i, bool zorunlu)
            {
                if (M(i) == "" && !zorunlu) return null;
                var v = s.Cell(r, sutun[i]).CachedValue;
                var x = v.IsNumber ? v.GetNumber() is > 0 and < 10_000_000 and var n ? (long)Math.Round((decimal)n * 100) : i == 8 && v.GetNumber() == 0 ? 0 : null : Bicim.Kurus(M(i));
                if (x is null || x == 0 && i != 8) { hatalar.Add($"Satır {r}: {Basliklar[i]} okunamadı."); return null; }
                return x;
            }
            if (Enumerable.Range(0, Basliklar.Length).All(i => M(i) == "")) continue;
            var (kod, ad) = (M(0), M(1));
            if (ad.Length is < 2 or > 160) { hatalar.Add($"Satır {r}: Ürün adı 2-160 karakter olmalı."); continue; }
            if (!gorulen.Add(kod.Length > 0 ? "k:" + kod : "a:" + ad)) { hatalar.Add($"Satır {r}: Bu ürün dosyada iki kez var."); continue; }
            var u = kod.Length > 0 ? katalog.KoduIle(kod) : katalog.AdiIle(ad);
            var eskiStok = u?.Stok ?? 0;
            u ??= new Urun { StokKodu = kod };
            if (!kategoriler.Contains(Bicim.Sade(M(2)).Trim())) { hatalar.Add($"Satır {r}: “{M(2)}” adında kategori yok."); continue; }
            u.KategoriId = kategoriler[Bicim.Sade(M(2)).Trim()].First();
            u.Ad = ad;
            var sor = Bicim.Sade(M(4)).StartsWith("sor"); var dolar = Para(5, false); var eski = Para(6, false);
            var fiyat = sor || dolar is not null ? null : Para(4, true);
            if (dolar is not null && M(4) != "") hatalar.Add($"Satır {r}: TL fiyatı ile dolar liste fiyatından yalnızca birini yazın.");
            if (!int.TryParse(M(9), out var stok) || stok is < 0 or > 1_000_000) hatalar.Add($"Satır {r}: Stok 0 ya da daha büyük tam sayı olmalı.");
            if (M(7) != "") { if (int.TryParse(M(7), out var kdv) && kdv is >= 0 and <= 50) u.KdvOrani = kdv; else hatalar.Add($"Satır {r}: KDV 0-50 arasında olmalı."); }
            u.FiyatSor = sor;
            if (u.Secenekler.Count == 0) { u.DolarFiyat = dolar; u.Fiyat = dolar is { } d ? Katalog.TlFiyat(d, u.KdvOrani, ayar) : fiyat ?? Math.Max(u.Fiyat, 100); u.Stok = stok; }
            if (sutun[6] > 0) u.EskiFiyat = eski;
            if (!sor && u.EskiFiyat is { } e && e <= u.Fiyat) hatalar.Add($"Satır {r}: İndirim öncesi fiyat, satış fiyatından yüksek olmalı.");
            if (sutun[8] > 0) u.MontajFiyat = Para(8, false);
            if (sutun[3] > 0) u.Marka = M(3); if (sutun[10] > 0) u.KisaAciklama = M(10); if (sutun[11] > 0) u.Ozellikler = M(11); if (sutun[12] > 0) u.Aciklama = M(12);
            if (sutun[13] > 0) u.Aktif = Bicim.Sade(M(13)) is not ("hayir" or "0" or "false" or "yanlis");
            u.Ornek = false;
            liste.Add((u, eskiStok));
        }
        if (hatalar.Count > 0) return (0, 0, hatalar);
        var yeni = liste.Count(x => x.U.Id == 0);
        katalog.HepsiniKaydet(liste);
        return (yeni, liste.Count - yeni, []);
    }
}

/// <summary>PDF fiyat teklifi. Yazı tipi uygulamanın içindedir; sunucuda kurulu olması gerekmez.</summary>
public static class TeklifPdf
{
    private sealed class YaziTipi : IFontResolver
    {
        public byte[] GetFont(string ad)
        {
            using var s = typeof(TeklifPdf).Assembly.GetManifestResourceStream(ad)!; using var m = new MemoryStream(); s.CopyTo(m); return m.ToArray();
        }
        public FontResolverInfo ResolveTypeface(string aile, bool kalin, bool egik) => new(kalin ? "Archivo-700.ttf" : "Archivo-400.ttf", false, egik);
    }
    private static readonly Lock Kilit = new();
    private static bool _hazir;

    public static byte[] Olustur(Teklif t, SiteAyari a, IReadOnlyList<Banka> bankalar, string? logo)
    {
        lock (Kilit)   // PDF kütüphanesi aynı anda iki belge çizmeye uygun değil
        {
            if (!_hazir) { GlobalFontSettings.FontResolver = new YaziTipi(); _hazir = true; }
            var vurgu = Color.FromRgb(0xe3, 0x12, 0x0b); var gri = Color.FromRgb(0x5b, 0x5b, 0x64); var cizgi = Color.FromRgb(0xd9, 0xd9, 0xde);
            var d = new Document(); d.Info.Title = $"Teklif {t.No}"; d.Info.Author = a.SiteAdi;
            var n = d.Styles["Normal"]!; n.Font.Name = "Archivo"; n.Font.Size = 9.5; n.ParagraphFormat.SpaceAfter = 3;
            var s = d.AddSection(); s.PageSetup.PageFormat = PageFormat.A4;
            s.PageSetup.LeftMargin = s.PageSetup.RightMargin = "2cm"; s.PageSetup.TopMargin = "1.6cm"; s.PageSetup.BottomMargin = "2cm";

            var ust = s.AddTable(); ust.AddColumn("8.5cm"); ust.AddColumn("8.5cm"); var r = ust.AddRow();
            if (logo is not null && File.Exists(logo)) { var kutu = r.Cells[0]; kutu.Shading.Color = Color.FromRgb(10, 10, 11); var g = kutu.AddParagraph().AddImage(logo); g.LockAspectRatio = true; g.Height = "1.7cm"; }
            else { var p0 = r.Cells[0].AddParagraph(a.SiteAdi); p0.Format.Font.Size = 17; p0.Format.Font.Bold = true; }
            var sag = r.Cells[1]; sag.Format.Alignment = ParagraphAlignment.Right;
            var tb = sag.AddParagraph("FİYAT TEKLİFİ"); tb.Format.Font.Size = 15; tb.Format.Font.Bold = true; tb.Format.Font.Color = vurgu;
            sag.AddParagraph($"No: {t.No}"); sag.AddParagraph($"Tarih: {Saat.Yerel(t.Olusturma).ToString("d MMMM yyyy", Bicim.Tr)}");
            if (DateOnly.TryParse(t.SonGun, out var son)) sag.AddParagraph($"Geçerlilik: {son.ToString("d MMMM yyyy", Bicim.Tr)}");

            void Bosluk(double mm) { var p = s.AddParagraph(); p.Format.SpaceAfter = Unit.FromMillimeter(mm); p.Format.Font.Size = 1; }
            Bosluk(5);
            var kim = s.AddTable(); kim.AddColumn("8.5cm"); kim.AddColumn("8.5cm"); r = kim.AddRow();
            void Kisi(Cell c, string baslik, params string[] satirlar) { var p = c.AddParagraph(baslik); p.Format.Font.Bold = true; p.Format.Font.Color = gri; p.Format.Font.Size = 8.5; foreach (var x in satirlar.Where(x => x.Trim().Length > 0)) c.AddParagraph(x); }
            Kisi(r.Cells[0], "Müşteri", t.AdSoyad, t.Unvan, t.Telefon, t.Eposta, t.Adres);
            Kisi(r.Cells[1], "Teklifi veren", a.Unvan.Length > 0 ? a.Unvan : a.SiteAdi, a.Telefon, a.Eposta, a.Adres.ReplaceLineEndings(" "), a.Vergi);
            Bosluk(4);
            var bs = s.AddParagraph(t.Baslik); bs.Format.Font.Size = 13; bs.Format.Font.Bold = true; bs.Format.SpaceAfter = 6;

            var tablo = s.AddTable(); tablo.TopPadding = tablo.BottomPadding = 4; tablo.Borders.Bottom.Color = cizgi; tablo.Borders.Bottom.Width = .5;
            foreach (var e in new[] { "8.8cm", "1.6cm", "3.3cm", "3.3cm" }) tablo.AddColumn(e);
            void Satir(bool kalin, Color? zemin, params string[] h)
            {
                var q = tablo.AddRow(); q.Format.Font.Bold = kalin; if (zemin is { } z) { q.Shading.Color = z; q.Format.Font.Color = Colors.White; }
                for (var i = 0; i < 4; i++) { q.Cells[i].AddParagraph(h[i]).Format.SpaceAfter = 0; if (i > 0) q.Cells[i].Format.Alignment = ParagraphAlignment.Right; }
                if (zemin is not null) q.HeadingFormat = true;
            }
            Satir(true, Color.FromRgb(10, 10, 11), "Ürün / hizmet", "Adet", "Birim fiyat", "Tutar");
            var kalemler = t.KalemListesi;
            foreach (var k in kalemler) Satir(false, null, k.Ad, k.Adet.ToString(), Bicim.Tl(k.Fiyat), Bicim.Tl(k.Fiyat * k.Adet));
            if (t.Iskonto > 0) { Satir(false, null, "Ara toplam", "", "", Bicim.Tl(t.Toplam + t.Iskonto)); Satir(false, null, "İskonto", "", "", "-" + Bicim.Tl(t.Iskonto)); }
            Satir(true, vurgu, "Toplam (KDV dahil)", "", "", Bicim.Tl(t.Toplam)); tablo.Rows[^1].HeadingFormat = false;
            Bosluk(5);
            if (t.Notlar.Trim().Length > 0) { var p = s.AddParagraph("Notlar"); p.Format.Font.Bold = true; foreach (var x in t.Notlar.ReplaceLineEndings("\n").Split('\n')) s.AddParagraph(x); Bosluk(3); }
            if (bankalar.Count > 0) { var p = s.AddParagraph("Ödeme: havale / EFT"); p.Format.Font.Bold = true; foreach (var b in bankalar) s.AddParagraph($"{b.BankaAdi}, {b.Sahip}: {Bicim.IbanYaz(b.Iban)}"); s.AddParagraph($"Açıklamaya teklif numarasını yazın: {t.No}"); }
            var alt = s.Footers.Primary.AddParagraph($"{a.SiteAdi}   {a.Telefon}   "); alt.Format.Font.Size = 8; alt.Format.Font.Color = gri; alt.AddPageField(); alt.AddText(" / "); alt.AddNumPagesField();

            var cizer = new PdfDocumentRenderer { Document = d }; cizer.RenderDocument();
            using var m = new MemoryStream(); cizer.PdfDocument.Save(m, false);
            return m.ToArray();
        }
    }
}
