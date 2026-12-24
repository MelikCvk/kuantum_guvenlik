// Fiyat, stok, sepet ve panel sayfaları hiçbir zaman önbellekten gösterilmez.
// Yalnızca çevrimdışı bilgi sayfası saklanır; bağlantı yoksa o açılır.
const DEPO = "cevrimdisi-1";
self.addEventListener("install", e => { e.waitUntil(caches.open(DEPO).then(c => c.add("/cevrimdisi.html"))); self.skipWaiting(); });
self.addEventListener("activate", e => e.waitUntil(caches.keys().then(k => Promise.all(k.filter(x => x !== DEPO).map(x => caches.delete(x)))).then(() => self.clients.claim())));
self.addEventListener("fetch", e => { if (e.request.mode === "navigate" && e.request.method === "GET") e.respondWith(fetch(e.request).catch(() => caches.match("/cevrimdisi.html"))); });

self.addEventListener("push", e => {
  let d = {}; try { d = e.data.json(); } catch { }
  e.waitUntil(self.registration.showNotification(d.baslik || "Yeni bildirim", { body: d.metin || "", icon: "/simge.png", badge: "/uygulama/192.png", data: d.yol || "/", tag: d.yol }));
});
self.addEventListener("notificationclick", e => {
  e.notification.close();
  const hedef = new URL(e.notification.data, self.location.origin);
  if (hedef.origin === self.location.origin) e.waitUntil(self.clients.openWindow(hedef.href));
});
