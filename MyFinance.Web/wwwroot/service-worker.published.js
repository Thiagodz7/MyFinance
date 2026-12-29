// Este arquivo é gerado automaticamente pelo Blazor no Build de Produção
self.importScripts('./service-worker-assets.js');
self.addEventListener('install', event => event.waitUntil(onInstall(event)));
self.addEventListener('activate', event => event.waitUntil(onActivate(event)));
self.addEventListener('fetch', event => event.respondWith(onFetch(event)));

const cacheNamePrefix = 'offline-cache-';
const cacheName = `${cacheNamePrefix}${self.assetsManifest.version}`;

async function onInstall(event) {
    // Baixa todos os arquivos (DLLs, CSS, JS) para o cache
    const assetsRequests = self.assetsManifest.assets
        .map(asset => new Request(asset.url, { integrity: asset.hash, cache: 'no-cache' }));
    await caches.open(cacheName).then(cache => cache.addAll(assetsRequests));
    // Não espera todas as abas/app instalados fecharem: a versão nova do
    // service worker assume assim que termina de baixar os assets, para o
    // usuário não ficar preso em CSS/JS velhos depois de um deploy.
    await self.skipWaiting();
}

async function onActivate(event) {
    // Apaga os caches das versões anteriores (eles nunca eram limpos) e
    // assume o controle das páginas abertas na hora, sem precisar reabrir o app.
    const cacheKeys = await caches.keys();
    await Promise.all(cacheKeys
        .filter(key => key.startsWith(cacheNamePrefix) && key !== cacheName)
        .map(key => caches.delete(key)));
    await self.clients.claim();
}

async function onFetch(event) {
    if (event.request.method !== 'GET') return fetch(event.request);

    // O segredo do PWA SPA: Se o usuário estiver navegando para qualquer 
    // rota da aplicação (ex: /dashboard, /lancamentos), nós forçamos 
    // a entrega do index.html. O roteador do Blazor assume a partir daí.
    const shouldServeIndexHtml = event.request.mode === 'navigate';
    const requestToFetch = shouldServeIndexHtml ? 'index.html' : event.request;

    const cache = await caches.open(cacheName);
    const cachedResponse = await cache.match(requestToFetch);

    // Se estiver no cache (e o index.html ESTARÁ), ele retorna na hora.
    // Se não (uma imagem nova, por exemplo), tenta a rede.
    return cachedResponse || fetch(event.request);
}