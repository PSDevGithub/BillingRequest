// Offline HTTP smoke against a prepared package, with a fake API and no database access.
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import http from 'node:http';
import { brotliDecompressSync, gunzipSync } from 'node:zlib';
import { createStaticClient } from './static-client.mjs';

const packageRoot = path.resolve(process.argv[2]);
const environment = process.argv[3] ?? 'Test';
assert.ok(['Test', 'Production'].includes(environment), 'Expected Test or Production environment');
const wrapped = await fs.access(path.join(packageRoot, 'wwwroot', 'index.html')).then(() => true, () => false);
const root = wrapped ? path.join(packageRoot, 'wwwroot') : packageRoot;
const html = await fs.readFile(path.join(root, 'index.html'), 'utf8');
const base = /<base href="([^"]+)"/.exec(html)?.[1];
assert.equal(base, '/BillingRequestTest/');
const config = await fs.readFile(path.join(wrapped ? packageRoot : root, 'web.config'), 'utf8');
assert.match(config, /name="Application trailing slash"/);
assert.match(config, /pattern="\^\/BillingRequestTest\/\(_framework\|api\|health\)/);
if (wrapped) {
    assert.match(config, /name="Serve subdir"/);
    assert.match(config, /url="wwwroot\\\{R:0\}"/);
    const flatConfig = await fs.readFile(path.join(root, 'web.config'), 'utf8');
    assert.match(flatConfig, /<rules>\s*<clear\s*\/>/);
    for (const name of ['dotnet.js', 'BillingRequest.Client.WebAssembly.runtimeconfig.json', 'BillingRequest.Client.WebAssembly.staticwebassets.endpoints.json']) {
        await fs.access(path.join(packageRoot, name));
    }
}
assert.doesNotMatch(config, /<aspNetCore\b/);
for (const [extension, decompress] of [['br', brotliDecompressSync], ['gz', gunzipSync]]) {
    const compressed = await fs.readFile(path.join(root, 'index.html.' + extension)).catch(() => null);
    if (compressed) assert.equal(decompress(compressed).toString('utf8'), html);
}
const settings = JSON.parse(await fs.readFile(path.join(root, `appsettings.${environment}.json`), 'utf8'));
assert.equal(settings.BillingApi.BaseUrl, 'https://inside2.process-solutions.hu:10443/gateway/BillingRequestTest/api/');
assert.equal(settings.Authentication.ClientId, 'billingui');
assert.doesNotMatch(config, /bff|type="Rewrite" url="https?:/i);
const frameworkFiles = await fs.readdir(path.join(root, '_framework'));
const runtimeConfig = await fs.readFile(path.join(root, '_framework', frameworkFiles.find(name => /^dotnet(?:\.[^.]+)?\.js$/.test(name))), 'utf8');
assert.match(runtimeConfig, new RegExp(`"applicationEnvironment"\\s*:\\s*"${environment}"`));
assert.doesNotMatch(await fs.readFile(path.join(root, 'appsettings.json'), 'utf8'), /ConnectionStrings|ClientSecret|Password/i);
const listen = server => new Promise(resolve => server.listen(0, '127.0.0.1', () => resolve(`http://127.0.0.1:${server.address().port}`)));
const close = server => new Promise(resolve => { server.close(resolve); server.closeAllConnections?.(); });
const server = createStaticClient(root, base);
const origin = await listen(server);
let files = 0;
try {
    const entry = await fetch(origin + base.slice(0, -1), { redirect: 'manual' });
    assert.equal(entry.status, 302);
    assert.equal(entry.headers.get('location'), base);
    for (const route of ['', 'formeditor/form/157109', 'ruleeditor/rule/28935', 'auth-callback', 'authentication/logout']) {
        assert.equal(await (await fetch(origin + base + route)).text(), html.replace(/^\uFEFF/, ''));
    }
    const refs = [...html.matchAll(/(?:src|href)="([^"]+)"/g)].map(x => x[1]).filter(x => x !== base);
    for (const ref of refs) {
        const url = new URL(ref, origin + base);
        assert.ok(url.pathname.startsWith(base), ref);
        const response = await fetch(url);
        assert.equal(response.status, 200, ref);
        assert.notEqual(response.headers.get('content-type'), 'text/html; charset=utf-8', ref);
    }
    async function walk(directory) {
        for (const entry of await fs.readdir(directory, { withFileTypes: true })) {
            const full = path.join(directory, entry.name);
            if (entry.isDirectory()) { await walk(full); continue; }
            if (/\.(config|br|gz)$/.test(entry.name)) continue;
            const relative = path.relative(root, full).replaceAll('\\', '/');
            const response = await fetch(origin + base + relative, { method: 'HEAD', headers: { 'Accept-Encoding': 'identity' } });
            assert.equal(response.status, 200, relative);
            assert.equal(Number(response.headers.get('content-length')), (await fs.stat(full)).size, relative);
            if (relative.endsWith('.wasm')) assert.equal(response.headers.get('content-type'), 'application/wasm');
            files++;
        }
    }
    await walk(root);
    console.log(JSON.stringify({ package: root, base, files, entryAndDeepLinks: 'passed', assetsAndWasm: 'passed', authenticationRoutes: 'static SPA; no BFF', api: 'direct URL configured; no database', iis: 'configuration checked; real IIS pending' }, null, 2));
} finally { await close(server); }
