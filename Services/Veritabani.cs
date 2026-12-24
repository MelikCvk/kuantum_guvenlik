using Dapper;
using Microsoft.Data.Sqlite;

namespace Guvenlik.Services;

public sealed class VeriYollari
{
    public VeriYollari(string kok) { Kok = kok; Directory.CreateDirectory(kok); }
    public string Kok { get; }
    public string VeritabaniDosyasi => Path.Combine(Kok, "site.db");
    public string KurulumKoduDosyasi => Path.Combine(Kok, "kurulum-kodu.txt");
    public string AnahtarKlasoru => Path.Combine(Kok, "anahtarlar");
    public string GorselKlasoru => Path.Combine(Kok, "gorseller");
    public string OzelKlasoru => Path.Combine(Kok, "ozel");

    /// <summary>Sunucuda App_Data yazma izni yoksa burada hata verir.</summary>
    public void YazmaDene()
    {
        var d = Path.Combine(Kok, ".yazma-denemesi");
        File.WriteAllText(d, "x");
        File.Delete(d);
    }
}

public sealed class Veritabani(VeriYollari yollar, TimeProvider zaman)
{
    private readonly string _baglanti = new SqliteConnectionStringBuilder { DataSource = yollar.VeritabaniDosyasi, DefaultTimeout = 5, ForeignKeys = true }.ToString();

    public SqliteConnection Ac() { var b = new SqliteConnection(_baglanti); b.Open(); return b; }

    public static void Calistir(SqliteConnection b, string sql, params (string Ad, object Deger)[] p)
    {
        using var k = b.CreateCommand();
        k.CommandText = sql;
        foreach (var (a, d) in p) k.Parameters.AddWithValue(a, d);
        k.ExecuteNonQuery();
    }

    public void Kaydet(string kim, string ne) { using var b = Ac(); b.Execute("INSERT INTO Kayit(Kim, Ne, Zaman) VALUES(@kim, @ne, @z)", new { kim, ne, z = zaman.Ms() }); }

    /// <summary>Şema adımları sırayla uygulanır; yayındaki adım değiştirilmez, sona yenisi eklenir.</summary>
    public void Hazirla()
    {
        using var b = Ac();
        b.Execute("PRAGMA journal_mode = WAL");
        for (var s = b.ExecuteScalar<int>("PRAGMA user_version"); s < Adimlar.Length; s++)
        {
            using var t = b.BeginTransaction();
            b.Execute(Adimlar[s], transaction: t);
            b.Execute($"PRAGMA user_version = {s + 1}", transaction: t);
            t.Commit();
        }
    }

    private static readonly string[] Adimlar =
    [
        """
        CREATE TABLE Ayar(Anahtar TEXT PRIMARY KEY, Deger TEXT NOT NULL);
        CREATE TABLE Yonetici(Id INTEGER PRIMARY KEY, KullaniciAdi TEXT NOT NULL UNIQUE, SifreOzeti TEXT NOT NULL, Damga TEXT NOT NULL);
        CREATE TABLE Kategori(Id INTEGER PRIMARY KEY, Ad TEXT NOT NULL, Slug TEXT NOT NULL UNIQUE, Aciklama TEXT NOT NULL DEFAULT '', Ikon TEXT NOT NULL, Sira INTEGER NOT NULL DEFAULT 0, Aktif INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE Urun(Id INTEGER PRIMARY KEY, KategoriId INTEGER NOT NULL REFERENCES Kategori(Id), Ad TEXT NOT NULL, Slug TEXT NOT NULL UNIQUE,
            Marka TEXT NOT NULL DEFAULT '', StokKodu TEXT NOT NULL DEFAULT '', KisaAciklama TEXT NOT NULL DEFAULT '', Aciklama TEXT NOT NULL DEFAULT '', Ozellikler TEXT NOT NULL DEFAULT '',
            Fiyat INTEGER NOT NULL CHECK(Fiyat > 0), EskiFiyat INTEGER, KdvOrani INTEGER NOT NULL DEFAULT 20, MontajFiyat INTEGER CHECK(MontajFiyat >= 0), Stok INTEGER NOT NULL CHECK(Stok >= 0),
            Gorseller TEXT NOT NULL DEFAULT '', OneCikan INTEGER NOT NULL DEFAULT 0, Aktif INTEGER NOT NULL DEFAULT 1, Ornek INTEGER NOT NULL DEFAULT 0, Arama TEXT NOT NULL DEFAULT '');
        CREATE INDEX IX_Urun_Kategori ON Urun(KategoriId, Aktif);
        CREATE TABLE Banka(Id INTEGER PRIMARY KEY, BankaAdi TEXT NOT NULL, Sahip TEXT NOT NULL, Iban TEXT NOT NULL, Aktif INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE Siparis(Id INTEGER PRIMARY KEY, No TEXT NOT NULL UNIQUE, Anahtar TEXT NOT NULL, IstekKodu TEXT NOT NULL UNIQUE, Durum TEXT NOT NULL,
            AdSoyad TEXT NOT NULL, Telefon TEXT NOT NULL, Eposta TEXT NOT NULL, Il TEXT NOT NULL, Ilce TEXT NOT NULL, Adres TEXT NOT NULL,
            Kurumsal INTEGER NOT NULL, Unvan TEXT NOT NULL, VergiDairesi TEXT NOT NULL, VergiNo TEXT NOT NULL, MusteriNotu TEXT NOT NULL, IcNot TEXT NOT NULL DEFAULT '',
            AraToplam INTEGER NOT NULL, MontajToplam INTEGER NOT NULL, Kargo INTEGER NOT NULL, Toplam INTEGER NOT NULL,
            KargoFirma TEXT NOT NULL DEFAULT '', TakipNo TEXT NOT NULL DEFAULT '', Dekont TEXT, Sozlesme TEXT NOT NULL, Olusturma INTEGER NOT NULL, SonOdeme INTEGER NOT NULL);
        CREATE INDEX IX_Siparis_Durum ON Siparis(Durum, SonOdeme);
        CREATE TABLE SiparisSatiri(Id INTEGER PRIMARY KEY, SiparisId INTEGER NOT NULL REFERENCES Siparis(Id), UrunId INTEGER NOT NULL, Ad TEXT NOT NULL, StokKodu TEXT NOT NULL,
            Fiyat INTEGER NOT NULL, KdvOrani INTEGER NOT NULL, Adet INTEGER NOT NULL, MontajFiyat INTEGER);
        CREATE INDEX IX_Satir_Siparis ON SiparisSatiri(SiparisId);
        CREATE TABLE SiparisOlayi(Id INTEGER PRIMARY KEY, SiparisId INTEGER NOT NULL REFERENCES Siparis(Id), Durum TEXT NOT NULL, Kim TEXT NOT NULL, Zaman INTEGER NOT NULL);
        CREATE INDEX IX_Olay_Siparis ON SiparisOlayi(SiparisId);
        CREATE TABLE Talep(Id INTEGER PRIMARY KEY, No TEXT NOT NULL UNIQUE, Tur TEXT NOT NULL, AdSoyad TEXT NOT NULL, Telefon TEXT NOT NULL, Il TEXT NOT NULL, Ilce TEXT NOT NULL, Adres TEXT NOT NULL,
            TercihTarihi TEXT NOT NULL, Mesaj TEXT NOT NULL, Foto TEXT, Durum TEXT NOT NULL, Randevu TEXT NOT NULL DEFAULT '', IcNot TEXT NOT NULL DEFAULT '', Olusturma INTEGER NOT NULL);
        CREATE TABLE Sayfa(Slug TEXT PRIMARY KEY, Baslik TEXT NOT NULL, Icerik TEXT NOT NULL, Gorunur INTEGER NOT NULL DEFAULT 1, Sira INTEGER NOT NULL DEFAULT 0, Zorunlu INTEGER NOT NULL DEFAULT 0, Guncelleme INTEGER NOT NULL);
        CREATE TABLE Kayit(Id INTEGER PRIMARY KEY, Kim TEXT NOT NULL, Ne TEXT NOT NULL, Zaman INTEGER NOT NULL);
        """,
    ];
}
