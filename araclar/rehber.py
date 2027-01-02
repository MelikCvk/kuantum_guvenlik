#!/usr/bin/env python3
"""README'deki satır numaralarını ve otomatik tabloları koddan yazar.

Kullanım:  python3 araclar/rehber.py            README'yi günceller
           python3 araclar/rehber.py --denetle  yalnızca denetler; eskiyse hata verir

Bağlantı yazımı: [[dosya|satırda aranan metin]]  ->  dosya ve satır bağlantısı olur, sonra hep tazelenir.
Otomatik bölüm:  <!-- otomatik:tür klasör ... --> ... <!-- /otomatik -->
Türler: sayfalar, denetleyiciler, gorunumler, adresler, veri, sema, siniflar, stil, betik, metinler
Yalnızca Python gerekir, ek paket gerekmez.
"""
import html, re, subprocess, sys
from pathlib import Path

KOK = Path(__file__).resolve().parent.parent
README = KOK / "README.md"
HATALAR = []
_onbellek = {}


def satirlar(f):
    if f not in _onbellek:
        _onbellek[f] = (KOK / f).read_text(encoding="utf-8-sig", errors="replace").splitlines()
    return _onbellek[f]


def dosyalar(yerler, uzanti, haric=r"(^|/)(lib|node_modules|Migrations|Gocler|bin|obj)/|\.min\.|\.Designer\."):
    liste = subprocess.run(["git", "-c", "core.quotepath=off", "ls-files", "-co", "--exclude-standard"], cwd=KOK, capture_output=True, text=True, check=True).stdout.split("\n")
    return sorted(f for f in set(liste) if f.endswith(uzanti) and not re.search(haric, f) and (KOK / f).exists()
                  and any(f == y or f.startswith(y.rstrip("/") + "/") or y == "." for y in yerler))


def bag(f, n, yazi=None):
    return f"[{yazi or Path(f).name + ':' + str(n)}]({f.replace(' ', '%20')}#L{n})"


def hucre(s):
    return re.sub(r"\s+", " ", s).replace("|", "\\|").strip()


def _razor(s):
    """@ifade ve @(ifade) yerine … koyar; iç içe parantezleri sayar."""
    out, i = [], 0
    while i < len(s):
        if s[i] == "@" and i + 1 < len(s) and (s[i + 1] == "(" or s[i + 1].isalpha()) and (i == 0 or not s[i - 1].isalnum()):
            j = i + 1
            while j < len(s):
                if s[j] in "([":
                    d, t = 0, None
                    while j < len(s):
                        c = s[j]
                        if t:
                            t = None if c == t else t
                        elif c == '"':
                            t = c
                        elif c in "([{":
                            d += 1
                        elif c in ")]}":
                            d -= 1
                        j += 1
                        if d == 0 and not t:
                            break
                elif s[j].isalnum() or s[j] in "_!?" or (s[j] == "." and j + 1 < len(s) and s[j + 1].isalpha()):
                    j += 1
                else:
                    break
            out.append("…")
            i = j
        else:
            out.append(s[i])
            i += 1
    return "".join(out)


def duz(s):
    """Görünen yazı: etiketler atılır, değişkenler … olur."""
    s = re.sub(r"<(svg|script|style|select|textarea)\b.*?</\1>", "", s, flags=re.S)
    s = re.sub(r"(?<![=\w])\basp-\S+", "", _razor(s))
    s = re.sub(r"<[^>]*>", " ", s)
    s = re.sub(r"\$?\{\{?[^}]*\}\}?", "…", s)
    s = re.sub(r"\s+", " ", html.unescape(s)).strip(" :·-…|")
    return s.replace("<", "&lt;").replace("[", "(").replace("]", ")").replace("*", "∗").replace("`", "'")


def tablo(baslik, satir):
    if not satir:
        return "_Kayıt yok._"
    return "\n".join(["| " + " | ".join(baslik) + " |", "|" + "---|" * len(baslik)] + ["| " + " | ".join(hucre(h) for h in s) + " |" for s in satir])


def aciklama(ls, i):
    """i. satırın üstündeki /// açıklamasının ilk cümleleri."""
    al = []
    j = i - 1
    while j >= 0 and re.match(r"\s*(\[|///)", ls[j]):
        if "///" in ls[j]:
            al.insert(0, ls[j].split("///", 1)[1].strip())
        j -= 1
    t = " ".join(al)
    m = re.search(r"<summary>(.*?)</summary>", t)
    t = m[1] if m else ""
    t = re.sub(r'<(?:see|paramref|c) ?(?:cref|name)?="?([^"/>]*)"?\s*/?>', r"\1", t)
    t = duz(t)
    return t if len(t) <= 220 else t[:217].rsplit(" ", 1)[0] + "…"


def gorunen(f):
    """Dosyadaki başlıklar ile alan ve düğme yazıları: [(yazı, satır)], [(yazı, satır)]"""
    metin = "\n".join(satirlar(f))
    metin = re.sub(r"@\*.*?\*@|<!--.*?-->|<(script|style)\b.*?</\1>", lambda m: "\n" * m[0].count("\n"), metin, flags=re.S)
    bas, alan, gor = [], [], set()
    for m in re.finditer(r"<(h[1-6]|summary|legend|label|button|th)\b[^>]*>(.*?)</\1>", metin, re.S):
        y = duz(m[2])
        y = y if len(y) <= 60 else y[:57].rsplit(" ", 1)[0] + "…"
        if len(y) < 2 or not re.search(r"\w", y) or re.search(r"=>|==|Model\.|\belse\b|@\(|\bis not\b|^\([^)]*\)?( …)?$", y):
            continue
        n = metin.count("\n", 0, m.start()) + 1
        hedef = bas if m[1][0] == "h" or m[1] in ("summary", "legend") else alan
        if (y, hedef is bas) in gor:
            continue
        gor.add((y, hedef is bas))
        hedef.append((y, n))
    kod = f + ".cs"
    if (KOK / kod).exists():
        ad = {}
        cs = satirlar(kod)
        for i, l in enumerate(cs):
            m = re.search(r'Display\(.*?Name\s*=\s*"([^"]+)"', l)
            if m:
                for k in range(i, min(i + 6, len(cs))):
                    p = re.search(r"public [\w<>?\[\] ]+ (\w+)\s*\{", cs[k])
                    if p:
                        ad[p[1]] = duz(m[1])
                        break
        for m in re.finditer(r'<label\b[^>]*asp-for="(?:\w+\.)*(\w+)"[^>]*?(?:/>|>\s*</label>)', metin):
            if m[1] in ad and (ad[m[1]], False) not in gor:
                gor.add((ad[m[1]], False))
                alan.append((ad[m[1]], metin.count("\n", 0, m.start()) + 1))
    alan.sort(key=lambda a: a[1])
    return bas, alan


def yol(f):
    for i, l in enumerate(satirlar(f)[:5]):
        m = re.match(r'\s*@page(?:\s+"([^"]*)")?', l)
        if m:
            kendi = re.sub(r"^.*?Pages/|\.cshtml$", "", f)
            for kok, _ in _alan_yollari():
                if f.startswith(kok):
                    kendi = f[len(kok):-7]
            varsayilan = "/" + re.sub(r"(^|/)Index$", "", kendi)
            varsayilan = _donustur(varsayilan)
            if m[1] is None or m[1] == "":
                return varsayilan
            return m[1] if m[1].startswith(("/", "~")) else varsayilan.rstrip("/") + "/" + m[1]
    return None


_kucuk = None


def _donustur(y):
    """Küçük harfli adres ayarı açıksa adres küçük yazılır."""
    global _kucuk
    if _kucuk is None:
        _kucuk = any("LowercaseUrls" in l for f in dosyalar(["."], ".cs") for l in satirlar(f))
    return y.lower() if _kucuk else y


def _alan_yollari():
    return [(f.split("Pages/")[0] + "Pages/", "") for f in dosyalar(["."], ".cshtml") if "Pages/" in f]


def rotalar():
    """Program.cs içindeki AddPageRoute("/Sayfa", "adres") kayıtları."""
    out = {}
    for f in dosyalar(["."], ".cs"):
        for l in satirlar(f):
            for m in re.finditer(r'AddPageRoute\("([^"]+)",\s*"([^"]*)"', l):
                out.setdefault(m[1], []).append("/" + m[2].lstrip("/"))
    return out


def islemler(kod):
    out = []
    if not (KOK / kod).exists():
        return out
    for i, l in enumerate(satirlar(kod)):
        m = re.search(r"\bpublic\b.*?\b(On(?:Get|Post|Put|Delete)\w*?)(?:Async)?\(", l)
        if m:
            out.append(bag(kod, i + 1, m[1]))
    return out


def sayfalar(yerler):
    ek = rotalar()
    sat = []
    # Kodu ayrı dosyada duran sayfalar: @model Ad -> class Ad
    siniflar = {}
    for f in dosyalar(["."], ".cs"):
        for i, l in enumerate(satirlar(f)):
            m = re.search(r"\bclass (\w+Model)\b", l)
            if m:
                siniflar.setdefault(m[1], []).append((f, i + 1))
    for f in dosyalar(yerler, ".cshtml"):
        if Path(f).name in ("_ViewImports.cshtml", "_ViewStart.cshtml"):
            continue
        ls = satirlar(f)
        metin = "\n".join(ls)
        ad = re.search(r'ViewData\["(?:Title|Baslik)"\]\s*=\s*\$?"([^"]+)"', metin) or re.search(r"<title>(.*?)</title>", metin)
        adres = yol(f)
        anahtar = "/" + re.sub(r"^.*?Pages/|\.cshtml$", "", f)
        adresler = ([adres] if adres else []) + ek.get(anahtar, [])
        bas, alan = gorunen(f)
        kod = f + ".cs"
        is_ = islemler(kod)
        if not (KOK / kod).exists():
            m = re.search(r"^\s*@model\s+([\w.]+)", metin, re.M)
            yer = siniflar.get(m[1].split(".")[-1]) if m else None
            if yer and len(yer) == 1:
                is_ = [bag(yer[0][0], yer[0][1])]
        sat.append((" ".join(f"`{a}`" for a in adresler) or "parça", duz(ad[1]) if ad else "", bag(f, 1, Path(f).name) + (" · " + bag(kod, 1, "kod") if (KOK / kod).exists() else ""),
                    ", ".join(is_), " · ".join(bag(f, n, y) for y, n in bas), " · ".join(bag(f, n, y) for y, n in alan)))
    return tablo(["Adres", "Sayfa adı", "Görünüm", "İşlemler", "Ekrandaki başlıklar", "Alanlar, düğmeler, sütunlar"], sat)


def denetleyiciler(yerler):
    """MVC: her işlem, adres niteliği, görünümü."""
    # Adresler.cs gibi bir tablo varsa oradan okunur: ("adres", "Denetleyici", "İşlem")
    tab = {}
    for f in dosyalar(["."], ".cs"):
        for l in satirlar(f):
            m = re.search(r'\(?"([^"]*)",\s*"(\w+)",\s*"(\w+)"', l)
            if m and "Adres" in f:
                tab.setdefault((m[2], m[3]), []).append("/" + m[1].lstrip("/"))
            m = re.search(r'\("([^"]*)",\s*"(\w+)/(\w+)"\)', l)
            if m and "Adres" in f:
                tab.setdefault((m[2], m[3]), []).append("/" + m[1])
    sat = []
    for f in dosyalar(yerler, "Controller.cs"):
        ls = satirlar(f)
        den = Path(f).name[:-len("Controller.cs")]
        gorulen = {}
        for i, l in enumerate(ls):
            m = re.match(r"\s+public (?:async )?(?:Task<)?I?\w*Result>? (\w+)\(", l)
            if not m:
                continue
            post = any("HttpPost" in x for x in ls[max(0, i - 5):i] if x.strip().startswith("["))
            gorulen.setdefault(m[1], []).append(bag(f, i + 1, "gönderme" if post else "açma"))
        for islem, yer in gorulen.items():
            g = f"{f.split('Controllers/')[0]}Views/{den}/{islem}.cshtml"
            bas, alan = gorunen(g) if (KOK / g).exists() else ([], [])
            sat.append((" ".join(f"`{a}`" for a in tab.get((den, islem), [])) or f"{den}/{islem}", ", ".join(yer), bag(g, 1, f"{den}/{islem}.cshtml") if (KOK / g).exists() else "",
                        " · ".join(bag(g, n, y) for y, n in bas), " · ".join(bag(g, n, y) for y, n in alan)))
    return tablo(["Adres", "Kodu", "Görünüm", "Ekrandaki başlıklar", "Alanlar, düğmeler, sütunlar"], sat)


def gorunumler(yerler):
    """Denetleyiciye bağlı olmayan parçalar."""
    sat = []
    for f in dosyalar(yerler, ".cshtml"):
        if Path(f).name.startswith("_View"):
            continue
        bas, alan = gorunen(f)
        sat.append((bag(f, 1, "/".join(Path(f).parts[-2:])), " · ".join(bag(f, n, y) for y, n in bas), " · ".join(bag(f, n, y) for y, n in alan)))
    return tablo(["Parça", "Başlıklar", "Alanlar, düğmeler, sütunlar"], sat)


def adresler(yerler):
    sat = []
    genel = {}
    for f in dosyalar(["."], ".cs"):
        sinif = ""
        for l in satirlar(f):
            m = re.search(r"\bclass (\w+)", l)
            sinif = m[1] if m else sinif
            m = re.search(r'const string (\w+) = "([^"]*)"', l)
            if m:
                genel[f"{sinif}.{m[1]}"] = m[2]
    for f in dosyalar(yerler, ".cs"):
        if "test" in f.lower():
            continue
        ls = satirlar(f)
        sabit = {m[1]: m[2] for l in ls for m in [re.search(r'const string (\w+) = "([^"]*)"', l)] if m}
        grup = {m[1]: m[2] for l in ls for m in [re.search(r'(\w+) = \w+\.MapGroup\("([^"]*)"', l)] if m}
        for i, l in enumerate(ls):
            m = re.search(r'(\w+)\.Map(Get|Post|Put|Delete|Methods|Hub)(?:<\w+>)?\(\s*([^,]+),\s*(.*)', l)
            if not m:
                continue
            ifade = m[3]
            for k, v in genel.items():
                ifade = re.sub(rf"(?<![\w\"]){re.escape(k)}(?!\w)", lambda _: f'"{v}"', ifade)
            for k, v in sabit.items():
                ifade = re.sub(rf"(?<![\w.\"]){k}(?![\w\"])", f'"{v}"', ifade)
            parca = re.findall(r'"([^"]*)"', ifade)
            adres = grup.get(m[1], "") + ("".join(parca) if parca else ifade)
            tur = {"Methods": "/".join(re.findall(r'"([A-Z]+)"', m[4])) or "ÇOK", "Hub": "CANLI"}.get(m[2], m[2].upper())
            sat.append((f"`{tur} {adres}`", bag(f, i + 1)))
    return tablo(["Adres", "Yeri"], sorted(sat, key=lambda s: s[0].split(" ", 1)[1]))


SINIF = re.compile(r"^(\s*)(?:public|internal)(?: (?:static|sealed|abstract|partial|readonly))* (class|record struct|record|enum|interface|struct) (\w+)")


def govde(ls, i):
    """Sınıfın kapandığı satır (girintiye göre)."""
    gir = re.match(r"\s*", ls[i])[0]
    for j in range(i + 1, len(ls)):
        if ls[j].startswith(gir + "}"):
            return j
        if SINIF.match(ls[j]) and re.match(r"\s*", ls[j])[0] == gir:
            return j
    return len(ls)


def veri(yerler):
    """Kayıt sınıfları: her alan kendi satırına bağlı."""
    sat = []
    for f in dosyalar(yerler, ".cs"):
        ls = satirlar(f)
        for i, l in enumerate(ls):
            m = SINIF.match(l)
            if not m:
                continue
            son = govde(ls, i)
            alan = []
            if m[2] == "enum":
                ic = "\n".join(ls[i:son + 1])
                if "{" in ic:
                    for x in re.finditer(r"(?m)(?:^|[{,])\s*(\w+)(?:\s*=\s*[-\w<< ]+)?\s*(?=,|\}|$|//)", re.sub(r"(?m)^\s*///.*$", lambda a: "", ic.split("{", 1)[1].join(["{", ""]))):
                        if x[1] and not x[1].isdigit():
                            n = next((k for k in range(i, son + 1) if re.search(rf"\b{x[1]}\b", ls[k]) and "///" not in ls[k] and (k > i or len(ic.split(chr(10))) < 3)), i)
                            alan.append(bag(f, n + 1, x[1]))
            else:
                bas = " ".join(re.sub(r"//.*$", "", x) for x in ls[i:min(son + 1, i + 24)])
                if "record" in m[2] and re.match(r".*?\b" + m[3] + r"(<[^>]*>)?\(", bas):
                    alan += re.findall(r"[\w?\]>)]\s+(\w+)(?:\s*=\s*[^,()]+)?\s*(?=,|\))", bas.split("(", 1)[1].split(";", 1)[0])
                ic_son = i
                for k in range(i + 1, son):
                    ic = SINIF.match(ls[k])
                    if ic:
                        ic_son = max(ic_son, govde(ls, k))
                    if k <= ic_son and ic_son > i:
                        continue
                    p = re.match(r"\s+(?:\[[^\]]*\]\s*)*public (?:required |virtual |override |new )*(?!static|const|class)[\w<>\[\]?.,() ]+? (\w+) *(?:\{ *(?:get|set|init)|=> )", ls[k])
                    if p:
                        g = re.search(r'Display\(.*?Name\s*=\s*"([^"]+)"', ls[k] + (ls[k - 1] if ls[k - 1].strip().startswith("[") else ""))
                        alan.append(bag(f, k + 1, p[1]) + (f" ({duz(g[1])})" if g else ""))
            if alan:
                sat.append((f"**{m[3]}**", aciklama(ls, i), bag(f, i + 1), ", ".join(alan)))
    return tablo(["Kayıt", "Ne tutar", "Yeri", "Alanlar"], sat)


def siniflar(yerler):
    """İş kuralları: sınıf, açıklaması, dışa açık işlemleri."""
    sat = []
    for f in dosyalar(yerler, ".cs"):
        ls = satirlar(f)
        for i, l in enumerate(ls):
            m = SINIF.match(l)
            if not m or m[2] == "enum" or (m[2] != "class" and m[2] != "interface" and ls[i].rstrip().endswith(";")):
                continue
            son = govde(ls, i)
            ic_son = i
            yont, gor = [], set()
            for k in range(i + 1, son):
                if SINIF.match(ls[k]):
                    ic_son = max(ic_son, govde(ls, k))
                if k <= ic_son and ic_son > i:
                    continue
                p = re.match(r"\s+(?:public|internal|protected override)(?: (?:static|async|override|virtual|new|partial|extern))* (?!class|record|const|event|readonly|implicit|explicit)[\w<>\[\]?.,() ]+? (\w+)(?:<\w+>)?\((?!\) *=> *$)", ls[k])
                if p and p[1] not in gor and p[1] not in ("if", "new", "get", "set"):
                    gor.add(p[1])
                    yont.append(bag(f, k + 1, p[1]))
            ac = aciklama(ls, i)
            if yont or ac:
                sat.append((f"**{m[3]}**", ac, bag(f, i + 1), ", ".join(yont)))
    return tablo(["Sınıf", "Ne yapar", "Yeri", "İşlemleri"], sat)


def stil(yerler):
    sat = []
    for f in dosyalar(yerler, ".css"):
        ls = satirlar(f)
        bol, gor = [], set()
        for i, l in enumerate(ls):
            m = re.match(r"\s{0,2}/\*[\s=─—-]*(.*)", l)
            if m:
                y = m[1] or (ls[i + 1] if i + 1 < len(ls) else "")
                y = duz(re.sub(r"[\s=─—-]*\*/.*$", "", y).strip(" =─—-"))
                y = y if len(y) <= 70 else y[:67].rsplit(" ", 1)[0] + "…"
                if len(y) > 2 and y not in gor:
                    gor.add(y)
                    bol.append(bag(f, i + 1, y))
        sat.append((bag(f, 1, Path(f).name), str(len(ls)), " · ".join(bol)))
    return tablo(["Dosya", "Satır", "Bölümler"], sat)


def betik(yerler):
    sat = []
    for f in dosyalar(yerler, (".js", ".mjs", ".php")):
        ls = satirlar(f)
        if len(ls) < 3 and len("".join(ls)) > 3000:
            continue
        ilk = next((l for l in ls if l.strip()), "")
        ac = duz(re.sub(r"^\s*(//|/\*+)\s*|\*/.*$", "", ilk)) if re.match(r"\s*(//|/\*)", ilk) else ""
        gir = " " * (min([len(re.match(r" *", l)[0]) for l in ls if re.match(r" *(async )?function \w+|^ *const \w+ = (async )?(\([^)]*\)|\w+) =>", l)] or [0]))
        bol, gor = [], set()
        for i, l in enumerate(ls):
            m = re.match(rf"{gir}(?:export )?(?:default )?(?:async )?function\*? (\w+)|{gir}(?:export )?const (\w+) = (?:async )?(?:\([^)]*\)|\w+) =>|{gir}class (\w+)", l)
            ad = m and (m[1] or m[2] or m[3])
            if ad and ad not in gor:
                gor.add(ad)
                bol.append(bag(f, i + 1, ad))
        y = re.findall(r"^\s*// ?[-─=]+ ?(.+?) ?[-─=]*$", "\n".join(ls), re.M)
        sat.append((bag(f, 1, "/".join(Path(f).parts[-2:])), ac, str(len(ls)), ", ".join(bol)))
    return tablo(["Dosya", "Ne yapar", "Satır", "İşlemleri"], sat)


def sema(yerler):
    """SQL ile kurulan tablolar ve sonradan eklenen sütunlar."""
    tab = {}
    for f in dosyalar(yerler, (".cs", ".php", ".sql")):
        if "test" in f.lower():
            continue
        for i, l in enumerate(satirlar(f)):
            for m in re.finditer(r"(?i)\b(create table(?: if not exists)?|alter table) (\w+)(?:\s+(?:add(?: column)?|rename column|drop column)\s+(\w+))?", l):
                t = tab.setdefault(m[2], ["", []])
                if m[1].lower().startswith("create"):
                    t[0] = t[0] or bag(f, i + 1)
                elif m[3]:
                    t[1].append(bag(f, i + 1, m[3]))
    return tablo(["Tablo", "Kurulduğu yer", "Sonradan eklenen"], [(f"`{k}`", v[0], ", ".join(v[1])) for k, v in sorted(tab.items()) if v[0]])


def metinler(yerler):
    """Betik içindeki ekran yazıları."""
    sat = []
    for f in dosyalar(yerler, ".js"):
        bol, gor = [], set()
        for i, l in enumerate(satirlar(f)):
            for m in re.finditer(r"'([^'\\\n]{3,90})'|`([^`\n]{3,90})`", l):
                y = duz(m[1] or m[2])
                if re.match(r"[A-ZÇĞİÖŞÜ0-9…]", y) and re.search(r"[a-zçğıöşü]{2}", y) and not re.search(r"[;{}=\\]|^[A-Z][a-z]+-|^\w+/", y) and y not in gor:
                    gor.add(y)
                    bol.append(bag(f, i + 1, y if len(y) <= 60 else y[:57].rsplit(" ", 1)[0] + "…"))
        if bol:
            sat.append((bag(f, 1, Path(f).name), " · ".join(bol)))
    return tablo(["Dosya", "Ekrandaki yazılar"], sat)


TUR = dict(sema=sema, metinler=metinler, sayfalar=sayfalar, denetleyiciler=denetleyiciler, gorunumler=gorunumler, adresler=adresler, veri=veri, siniflar=siniflar, stil=stil, betik=betik)


def cozum(f, metin):
    if not (KOK / f).is_file():
        HATALAR.append(f"Dosya yok: {f}")
        return f"[{Path(f).name}]({f})"
    n = next((i for i, l in enumerate(satirlar(f), 1) if metin in l), 0)
    if not n:
        HATALAR.append(f'Bulunamadı: {f} içinde "{metin}"')
        n = 1
    t = metin.replace("&", "&amp;").replace('"', "&quot;").replace("|", "&#124;").replace("\\", "&#92;")
    return f'[{Path(f).name}:{n}]({f}#L{n} "{t}")'


def uret(s):
    s = re.sub(r"\[\[([^|\]\n]+)\|(.+?)\]\]", lambda m: cozum(m[1], m[2]), s)
    s = re.sub(r'\[[^\]\n]+:\d+\]\(([^)#\s]+)#L\d+ "([^"\n]+)"\)', lambda m: cozum(m[1], html.unescape(m[2])), s)

    def blok(m):
        tur, *yer = m[1].split()
        if tur not in TUR:
            HATALAR.append(f"Bilinmeyen bölüm: {tur}")
            return m[0]
        return f"<!-- otomatik:{m[1]} -->\n\n{TUR[tur](yer or ['.'])}\n\n<!-- /otomatik -->"
    return re.sub(r"<!-- otomatik:([^>]+?) -->.*?<!-- /otomatik -->", blok, s, flags=re.S)


if __name__ == "__main__":
    eski = README.read_text(encoding="utf-8")
    yeni = uret(eski)
    for h in dict.fromkeys(HATALAR):
        print(h, file=sys.stderr)
    if HATALAR:
        sys.exit(1)
    if "--denetle" in sys.argv:
        if yeni != eski:
            sys.exit("README eski. Çalıştırın: python3 araclar/rehber.py")
    else:
        README.write_text(yeni, encoding="utf-8", newline="\n")
    print("README güncel")
