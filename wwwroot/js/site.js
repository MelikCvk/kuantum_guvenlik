(() => {
  const $ = (s, k = document) => [...k.querySelectorAll(s)];

  // Çift gönderimi ve yanlışlıkla silmeyi önle
  document.addEventListener("submit", e => {
    const f = e.target;
    if (f.dataset.sor && !confirm(f.dataset.sor)) { e.preventDefault(); return; }
    if (f.hasAttribute("data-tek")) setTimeout(() => $("button", f).forEach(b => b.disabled = true));
  });
  addEventListener("pageshow", () => $("form[data-tek] button").forEach(b => b.disabled = false));

  $("[data-kopyala]").forEach(b => b.addEventListener("click", async () => {
    const eski = b.textContent;
    try { await navigator.clipboard.writeText(b.dataset.kopyala); b.textContent = "Kopyalandı"; }
    catch { b.textContent = "Kopyalanamadı"; }
    setTimeout(() => b.textContent = eski, 1800);
  }));
  $("[data-buyuk]").forEach(b => b.addEventListener("click", () => document.getElementById("buyuk").src = b.dataset.buyuk));
  $("[data-yazdir]").forEach(b => b.addEventListener("click", () => print()));
  $("[data-ac]").forEach(k => {
    const h = document.getElementById(k.dataset.ac), ayarla = () => h.hidden = !k.checked;
    k.addEventListener("change", ayarla); ayarla();
  });

  // Telefon fotoğraflarını yüklemeden önce küçült
  $("input[data-kucult]").forEach(g => g.addEventListener("change", async () => {
    const dugmeler = $("button", g.form); dugmeler.forEach(b => b.disabled = true);
    try {
      const t = new DataTransfer();
      for (const d of g.files) t.items.add(await kucult(d));
      g.files = t.files;
    } finally { dugmeler.forEach(b => b.disabled = false); }
  }));
  async function kucult(d) {
    try {
      const r = await createImageBitmap(d), o = Math.min(1, 1600 / Math.max(r.width, r.height));
      if (o === 1 && d.size < 600000) return d;
      const c = document.createElement("canvas"); c.width = Math.round(r.width * o); c.height = Math.round(r.height * o);
      const x = c.getContext("2d"); x.fillStyle = "#fff"; x.fillRect(0, 0, c.width, c.height); x.drawImage(r, 0, 0, c.width, c.height);
      const b = await new Promise(t => c.toBlob(t, "image/jpeg", .85));
      return b && b.size < d.size ? new File([b], "foto.jpg", { type: "image/jpeg" }) : d;
    } catch { return d; }
  }

  // Kapaktaki kamera imleci izler; dokunmatik ekranda kendi kendine etrafı tarar
  const tuval = document.getElementById("kamera"), sakin = matchMedia("(prefers-reduced-motion: reduce)").matches;
  if (tuval && !sakin && !navigator.connection?.saveData) {
    const kok = $("img", tuval.parentNode)[0].src.replace(/kamera-\d+\.webp.*/, "kamera-"), n = +tuval.dataset.kare;
    const kareler = Array.from({ length: n }, (_, i) => { const g = new Image(); g.src = kok + String(i).padStart(2, "0") + ".webp"; return g; });
    Promise.all(kareler.map(g => g.decode())).then(() => {
      tuval.width = kareler[0].width; tuval.height = kareler[0].height; tuval.hidden = false;
      const c = tuval.getContext("2d"), fare = matchMedia("(hover: hover)").matches, orta = (n - 1) / 2;
      let hedef = orta, yer = orta, son = -1, gorunur = true, imlec = 0;
      if (fare) addEventListener("pointermove", e => {
        const r = tuval.getBoundingClientRect(), x = (e.clientX - r.left - r.width / 2) / (innerWidth * .5);
        hedef = orta + Math.max(-1, Math.min(1, x)) * orta; imlec = performance.now();
      }, { passive: true });
      new IntersectionObserver(k => { const o = gorunur; gorunur = k[0].isIntersecting; if (gorunur && !o) requestAnimationFrame(ciz); }).observe(tuval);
      const ciz = t => {
        if (!gorunur) return;
        if (!imlec || t - imlec > 6000) hedef = orta + Math.sin(t / 2600) * orta * .85;
        yer += (hedef - yer) * .07;
        const k = Math.round(yer);
        if (k !== son) { c.clearRect(0, 0, tuval.width, tuval.height); c.drawImage(kareler[k], 0, 0); son = k; }
        requestAnimationFrame(ciz);
      };
      requestAnimationFrame(ciz);
    }).catch(() => { });
  }
  const saatler = $("[data-saat]");
  if (saatler.length) { const yaz = () => { const t = new Date().toLocaleString("tr-TR"); saatler.forEach(s => s.textContent = t); }; yaz(); setInterval(yaz, 1000); }

  // Seçilen çeşidin fiyatı ve stok sınırı
  $("[data-fiyat]").filter(r => r.type === "radio").forEach(r => r.addEventListener("change", () => {
    document.getElementById("fiyat").textContent = r.dataset.fiyat;
    const a = r.form.elements.adet; a.max = r.dataset.stok; if (+a.value > +a.max) a.value = a.max;
  }));

  // Ürün formunda yalnızca seçilen fiyat türünün alanları görünür
  $("[data-tur]").forEach(s => {
    const ayarla = () => $("[data-turu]", s.form).forEach(e => e.hidden = e.dataset.turu !== s.value);
    s.addEventListener("change", ayarla); ayarla();
  });

  // “Arayın”: dokununca numara görünür, telefonda arama ekranı da açılır
  $("[data-numara]").forEach(a => a.addEventListener("click", () => { $("span", a)[0].textContent = a.dataset.numara; }));

  // Telefon tarayıcısındaki site menüsü: dışarı dokununca ya da Escape ile kapanır
  const mm = $(".mobil-menu")[0];
  if (mm) {
    document.addEventListener("click", e => { if (!mm.contains(e.target)) mm.open = false; });
    document.addEventListener("keydown", e => { if (e.key === "Escape" && mm.open) { mm.open = false; $("summary", mm)[0].focus(); } });
    addEventListener("pageshow", () => mm.open = false);
  }

  // Panel menüsü
  const md = $("[data-menu]")[0];
  if (md) {
    const ayarla = a => { document.body.classList.toggle("menu-acik", a); md.setAttribute("aria-expanded", a); if (a) $(".yan-menu a")[1]?.focus(); };
    md.addEventListener("click", e => { e.stopPropagation(); ayarla(!document.body.classList.contains("menu-acik")); });
    $("[data-menu-kapat]").forEach(b => b.addEventListener("click", () => { ayarla(false); md.focus(); }));
    document.addEventListener("click", e => { if (!e.target.closest(".yan-menu")) ayarla(false); });
    document.addEventListener("keydown", e => { if (e.key === "Escape") { ayarla(false); md.focus(); } });
  }

  // Satır eklenip silinen formlar (teklif kalemleri, ürün seçenekleri)
  $("[data-satirlar]").forEach(k => {
    const f = k.closest("fieldset, details, form"), toplam = $("[data-toplam]", f)[0];
    const sayi = s => { s = s.replace(/[^\d.,]/g, ""); const i = Math.max(s.lastIndexOf(","), s.lastIndexOf(".")); return i >= 0 && s.length - i - 1 <= 2 ? +(s.slice(0, i).replace(/[.,]/g, "") + "." + s.slice(i + 1)) : +s.replace(/[.,]/g, ""); };
    const hesap = () => {
      if (!toplam) return;
      let t = 0; for (const r of k.children) t += sayi($("[name=kFiyat]", r)[0].value) * (+$("[name=kAdet]", r)[0].value || 0);
      toplam.textContent = "Toplam " + (t - sayi($("[name=Iskonto]", f)[0].value)).toLocaleString("tr-TR") + " TL";
    };
    $("[data-satir-ekle]", f).forEach(b => b.addEventListener("click", () => {
      const y = k.lastElementChild.cloneNode(true);
      $("input, textarea", y).forEach(i => i.value = i.name === "kAdet" ? "1" : i.name === "sId" || i.name === "sEski" ? "0" : "");
      k.append(y); $("input:not([type=hidden])", y)[0].focus();
    }));
    k.addEventListener("click", e => {
      const b = e.target.closest("[data-satir-sil]"); if (!b) return;
      const r = b.closest(".satirli");
      if (k.children.length > 1) r.remove(); else $("input:not([type=hidden]), textarea", r).forEach(i => i.value = "");
      hesap();
    });
    f.addEventListener("input", e => {
      if (e.target.name === "kAd") {
        const u = $("#urunler option").find(o => o.value === e.target.value), p = $("[name=kFiyat]", e.target.closest(".satirli"))[0];
        if (u?.dataset.fiyat && !p.value) p.value = u.dataset.fiyat;
      }
      hesap();
    });
    hesap();
  });

  // Ana sayfa bölümlerinin sırası
  $("[data-siralama]").forEach(k => k.addEventListener("click", e => {
    const b = e.target.closest("[data-tasi]"); if (!b) return;
    const s = b.closest("li"), h = b.dataset.tasi < 0 ? s.previousElementSibling : s.nextElementSibling;
    if (h) { b.dataset.tasi < 0 ? h.before(s) : h.after(s); b.focus(); }
  }));
  $("[data-gonder]").forEach(s => s.addEventListener("change", () => s.form.requestSubmit()));
  $("[data-sec]").forEach(i => i.addEventListener("focus", () => i.select()));
  // Kapalı bölümde kalan hatalı kutu görünsün
  document.addEventListener("invalid", e => { const d = e.target.closest("details:not([open])"); if (d) d.open = true; }, true);

  // Satış grafiği ipucu
  $("[data-grafik]").forEach(k => {
    const ip = $(".ipucu", k)[0];
    $(".cubuk", k).forEach(c => {
      const ac = () => {
        const [gun, tutar, adet] = c.dataset.ipucu.split("|");
        ip.replaceChildren(gun, Object.assign(document.createElement("b"), { textContent: tutar }), adet); ip.hidden = false;
        const r = c.getBoundingClientRect(), q = k.getBoundingClientRect();
        ip.style.left = Math.max(0, Math.min(r.left - q.left + k.scrollLeft + r.width / 2 - ip.offsetWidth / 2, k.scrollLeft + q.width - ip.offsetWidth)) + "px";
      };
      c.addEventListener("pointerenter", ac); c.addEventListener("focus", ac);
      c.addEventListener("pointerleave", () => ip.hidden = true); c.addEventListener("blur", () => ip.hidden = true);
    });
  });

  // Anlık bildirim aboneliği
  const bf = $("[data-bildirim]")[0];
  if (bf && "serviceWorker" in navigator) (async () => {
    const durum = $("[data-bildirim-durum]")[0], dg = $("button", bf)[0], de = t => { if (durum) durum.textContent = t; };
    bf.addEventListener("submit", e => e.preventDefault());
    if (!("PushManager" in window)) { de("Bu tarayıcı bildirimi desteklemiyor. iPhone’da sayfayı önce ana ekrana ekleyin."); dg.disabled = true; return; }
    const kayit = await navigator.serviceWorker.ready;
    let abone = await kayit.pushManager.getSubscription();
    // Paneldeki düğme açıp kapatır; müşteri sayfasındaki kutu yalnızca izin henüz sorulmadıysa ya da verildiyse görünür
    const acik = () => abone && bf.dataset.sil; const yaz = () => { dg.textContent = acik() ? "Bu cihazda kapat" : bf.dataset.sil ? "Bu cihazda aç" : "Bildirimleri aç"; };
    if (Notification.permission !== "denied") bf.hidden = false; else de("Bildirim izni kapalı. Tarayıcı ayarlarından bu siteye izin verin.");
    yaz();
    const yolla = (yol, d) => { const v = new FormData(bf); for (const k in d) v.set(k, d[k]); return fetch(yol, { method: "POST", body: v }); };
    dg.addEventListener("click", async () => {
      dg.disabled = true;
      try {
        if (acik()) { await yolla(bf.dataset.sil, { uc: abone.endpoint }); await abone.unsubscribe(); abone = null; de("Bu cihazda bildirimler kapandı."); yaz(); return; }
        if (await Notification.requestPermission() !== "granted") { de("Bildirim izni verilmedi."); return; }
        const h = atob(bf.dataset.bildirim.replace(/-/g, "+").replace(/_/g, "/")), anahtar = Uint8Array.from(h, c => c.charCodeAt(0));
        abone = await kayit.pushManager.getSubscription() || await kayit.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: anahtar });
        const j = abone.toJSON(), r = await yolla(bf.action, { uc: j.endpoint, p256dh: j.keys.p256dh, auth: j.keys.auth });
        if (!r.ok) throw 0;
        de("Bildirimler açıldı."); if (bf.dataset.sil) yaz(); else bf.replaceChildren("Bildirimler açıldı. Sipariş durumu değişince haber vereceğiz.");
      } catch { de("Bildirim açılamadı. Sayfayı yenileyip tekrar deneyin."); if (!durum) dg.textContent = "Açılamadı, tekrar deneyin"; }
      finally { dg.disabled = false; }
    });
  })();

  // Ana ekrana ekleme
  if ("serviceWorker" in navigator) navigator.serviceWorker.register("/sw.js");
  const kutu = document.getElementById("yukle");
  if (!kutu || matchMedia("(display-mode: standalone)").matches || navigator.standalone) return;
  const saklanan = () => { try { return +localStorage.getItem("yukle-kapandi") || 0; } catch { return 0; } };
  if (Date.now() - saklanan() < 30 * 864e5) return;
  const kapat = () => { kutu.hidden = true; try { localStorage.setItem("yukle-kapandi", Date.now()); } catch { } };
  const ekle = document.getElementById("yukle-ekle");
  document.getElementById("yukle-kapat").addEventListener("click", kapat);
  let istek;
  addEventListener("beforeinstallprompt", e => { e.preventDefault(); istek = e; if (location.pathname === "/") kutu.hidden = false; });
  ekle.addEventListener("click", () => { istek?.prompt(); kapat(); });
  if (/iphone|ipad|ipod/i.test(navigator.userAgent) && location.pathname === "/") {
    document.getElementById("yukle-metin").textContent = "Uygulama gibi kullanmak için Safari’de Paylaş düğmesine, sonra “Ana Ekrana Ekle”ye dokunun.";
    ekle.hidden = true; kutu.hidden = false;
  }
})();
