// Garde les gros fichiers du jeu sur l'appareil. La partie, elle, se joue toujours en ligne.
const BOX = 'babisims-1';
const LASTING = /\/(Build|StreamingAssets|musique)\/|\.png$/;

self.addEventListener('install', () => self.skipWaiting());

self.addEventListener('activate', event => event.waitUntil((async () => {
  for (const name of await caches.keys()) if (name !== BOX) await caches.delete(name);
  await self.clients.claim();
})()));

self.addEventListener('fetch', event => {
  const { request } = event, address = new URL(request.url);
  if (request.method !== 'GET' || address.origin !== location.origin || request.headers.has('range')) return;
  if (request.mode === 'navigate' && address.pathname === '/') event.respondWith(page(request));
  else if (LASTING.test(address.pathname)) event.respondWith(file(request, event));
});

// La page se redemande à chaque fois ; sans réseau, on montre la dernière.
async function page(request) {
  const box = await caches.open(BOX);
  try {
    const answer = await fetch(request);
    if (answer.ok) {
      await box.put('/', answer.clone());
      await sweep(box, await answer.clone().text());
    }
    return answer;
  } catch (error) {
    return (await box.match('/')) || Response.error();
  }
}

// Le nom des fichiers de Build change à chaque version : ceux que la page ne cite plus s'en vont.
async function sweep(box, text) {
  for (const old of await box.keys()) {
    const path = new URL(old.url).pathname;
    if (path.includes('/Build/') && !text.includes(path.slice(path.lastIndexOf('/') + 1))) await box.delete(old);
  }
}

async function file(request, event) {
  const box = await caches.open(BOX), kept = await box.match(request);
  if (kept) return kept;
  const answer = await fetch(request);
  if (answer.status === 200) event.waitUntil(box.put(request, answer.clone()).catch(() => { }));
  return answer;
}
