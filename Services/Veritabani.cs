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
        while (b.ExecuteScalar<int>("PRAGMA user_version") < Adimlar.Length)
        {
            using var t = b.BeginTransaction();
            // Diğer adresin süreci bu adımı az önce uygulamış olabilir; sürümü kilit altında yeniden oku
            var s = b.ExecuteScalar<int>("PRAGMA user_version", transaction: t);
            if (s >= Adimlar.Length) break;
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
        """
        ALTER TABLE Yonetici ADD COLUMN Rol TEXT NOT NULL DEFAULT 'yonetici';
        ALTER TABLE Yonetici ADD COLUMN AdSoyad TEXT NOT NULL DEFAULT '';
        ALTER TABLE Yonetici ADD COLUMN Totp TEXT NOT NULL DEFAULT '';
        ALTER TABLE Yonetici ADD COLUMN TotpAdim INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Yonetici ADD COLUMN KurtarmaKodlari TEXT NOT NULL DEFAULT '';
        CREATE TABLE Musteri(Id INTEGER PRIMARY KEY, Eposta TEXT NOT NULL UNIQUE COLLATE NOCASE, SifreOzeti TEXT NOT NULL, Damga TEXT NOT NULL, AdSoyad TEXT NOT NULL, Telefon TEXT NOT NULL DEFAULT '',
            Il TEXT NOT NULL DEFAULT '', Ilce TEXT NOT NULL DEFAULT '', Adres TEXT NOT NULL DEFAULT '', Olusturma INTEGER NOT NULL);
        CREATE TABLE SifreIstegi(KodOzeti TEXT PRIMARY KEY, MusteriId INTEGER NOT NULL REFERENCES Musteri(Id) ON DELETE CASCADE, Son INTEGER NOT NULL);
        CREATE TABLE Secenek(Id INTEGER PRIMARY KEY, UrunId INTEGER NOT NULL REFERENCES Urun(Id) ON DELETE CASCADE, Ad TEXT NOT NULL, Fiyat INTEGER NOT NULL CHECK(Fiyat > 0), Stok INTEGER NOT NULL CHECK(Stok >= 0), Sira INTEGER NOT NULL DEFAULT 0);
        CREATE INDEX IX_Secenek_Urun ON Secenek(UrunId);
        CREATE TABLE Kupon(Id INTEGER PRIMARY KEY, Kod TEXT NOT NULL UNIQUE, Yuzde INTEGER NOT NULL DEFAULT 0 CHECK(Yuzde BETWEEN 0 AND 90), Tutar INTEGER NOT NULL DEFAULT 0 CHECK(Tutar >= 0), EnAz INTEGER NOT NULL DEFAULT 0,
            SonGun TEXT NOT NULL DEFAULT '', Azami INTEGER NOT NULL DEFAULT 0, Kullanilan INTEGER NOT NULL DEFAULT 0, Aktif INTEGER NOT NULL DEFAULT 1);
        ALTER TABLE Siparis ADD COLUMN MusteriId INTEGER;
        ALTER TABLE Siparis ADD COLUMN Indirim INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE Siparis ADD COLUMN KuponKod TEXT NOT NULL DEFAULT '';
        ALTER TABLE Siparis ADD COLUMN Randevu TEXT NOT NULL DEFAULT '';
        ALTER TABLE Siparis ADD COLUMN TeknisyenId INTEGER;
        CREATE INDEX IX_Siparis_Musteri ON Siparis(MusteriId);
        ALTER TABLE SiparisSatiri ADD COLUMN SecenekId INTEGER;
        ALTER TABLE SiparisSatiri ADD COLUMN SecenekAd TEXT NOT NULL DEFAULT '';
        ALTER TABLE Talep ADD COLUMN TeknisyenId INTEGER;
        ALTER TABLE Urun ADD COLUMN DolarFiyat INTEGER CHECK(DolarFiyat > 0);
        ALTER TABLE Urun ADD COLUMN FiyatSor INTEGER NOT NULL DEFAULT 0;
        CREATE TABLE Yazi(Id INTEGER PRIMARY KEY, Slug TEXT NOT NULL UNIQUE, Baslik TEXT NOT NULL, Ozet TEXT NOT NULL, Icerik TEXT NOT NULL, Kapak TEXT NOT NULL DEFAULT '', Cizim TEXT NOT NULL DEFAULT 'kamera', Yayinda INTEGER NOT NULL DEFAULT 1, Tarih INTEGER NOT NULL);
        CREATE TABLE Kampanya(Id INTEGER PRIMARY KEY, Baslik TEXT NOT NULL, Metin TEXT NOT NULL, Dugme TEXT NOT NULL, Baglanti TEXT NOT NULL, Gorsel TEXT NOT NULL DEFAULT '', IlkGun TEXT NOT NULL DEFAULT '', SonGun TEXT NOT NULL DEFAULT '', Sira INTEGER NOT NULL DEFAULT 0, Aktif INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE Teklif(Id INTEGER PRIMARY KEY, No TEXT NOT NULL UNIQUE, Anahtar TEXT NOT NULL, Durum TEXT NOT NULL, AdSoyad TEXT NOT NULL, Unvan TEXT NOT NULL, Telefon TEXT NOT NULL, Eposta TEXT NOT NULL, Adres TEXT NOT NULL, Baslik TEXT NOT NULL,
            Kalemler TEXT NOT NULL, Iskonto INTEGER NOT NULL, Toplam INTEGER NOT NULL, Notlar TEXT NOT NULL, SonGun TEXT NOT NULL, TalepId INTEGER, Olusturma INTEGER NOT NULL, Yanit INTEGER);
        CREATE TABLE Abonelik(Uc TEXT PRIMARY KEY, P256dh TEXT NOT NULL, Auth TEXT NOT NULL, YoneticiId INTEGER REFERENCES Yonetici(Id) ON DELETE CASCADE, SiparisId INTEGER REFERENCES Siparis(Id) ON DELETE CASCADE, Olusturma INTEGER NOT NULL);
        """,
        """
        CREATE TABLE TopluFiyat(Id INTEGER PRIMARY KEY AUTOINCREMENT, Ozet TEXT NOT NULL, Kim TEXT NOT NULL, Adet INTEGER NOT NULL, Degisim TEXT NOT NULL, Zaman INTEGER NOT NULL, GeriAlindi INTEGER NOT NULL DEFAULT 0);
        """,
        """
        ALTER TABLE Kategori ADD COLUMN SeoBaslik TEXT NOT NULL DEFAULT '';
        ALTER TABLE Kategori ADD COLUMN Metin TEXT NOT NULL DEFAULT '';
        """,
    ];
}
