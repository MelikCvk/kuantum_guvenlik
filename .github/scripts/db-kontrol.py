"""Yedekteki veritabanını denetler: python3 .github/scripts/db-kontrol.py <App_Data klasörü> [--duzelt]

Gece yedeği site çalışırken alındığı için site.db / -wal / -shm farklı anlarda kopyalanmış olabilir.
Asıl kopya sağlamsa olduğu gibi bırakılır. Değilse ve uygulamanın saatlik tutarlı kopyası
(yedek-anlik/site.db) sağlamsa, --duzelt ile asıl kopyanın yerine o konur.
Çıkış kodu: 0 kullanılabilir bir veritabanı var, 1 yok.
"""
import os, shutil, sqlite3, sys, tempfile

def denetle(yol, ekler):
    if not os.path.exists(yol):
        return False, "dosya yok"
    gecici = tempfile.mkdtemp()
    try:
        for ek in ekler:
            if os.path.exists(yol + ek):
                shutil.copy(yol + ek, os.path.join(gecici, "v.db" + ek))
        c = sqlite3.connect(os.path.join(gecici, "v.db"))
        sonuc = c.execute("PRAGMA integrity_check").fetchone()[0]
        adet = c.execute("SELECT COUNT(*) FROM Urun").fetchone()[0]
        c.close()
        return sonuc == "ok", f"{sonuc}, {adet} ürün"
    except Exception as e:
        return False, str(e)
    finally:
        shutil.rmtree(gecici, ignore_errors=True)

kok = sys.argv[1]
duzelt = "--duzelt" in sys.argv
asil = os.path.join(kok, "site.db")
anlik = os.path.join(kok, "yedek-anlik", "site.db")
a_ok, a_bilgi = denetle(asil, ["", "-wal", "-shm"])
n_ok, n_bilgi = denetle(anlik, [""])
print(f"Asıl veritabanı: {'sağlam' if a_ok else 'SORUNLU'} ({a_bilgi})")
print(f"Saatlik tutarlı kopya: {'sağlam' if n_ok else 'yok/sorunlu'} ({n_bilgi})")
if a_ok:
    sys.exit(0)
if n_ok:
    if duzelt:
        shutil.copy(anlik, asil)
        for ek in ("-wal", "-shm"):
            if os.path.exists(asil + ek):
                os.remove(asil + ek)
        print("Asıl kopya sorunlu: yerine saatlik tutarlı kopya kondu.")
    sys.exit(0)
print("Kullanılabilir veritabanı yok.")
sys.exit(1)
