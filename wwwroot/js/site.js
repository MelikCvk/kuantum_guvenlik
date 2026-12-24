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
