// Offline HTTP smoke against a prepared package, with a fake API and no database access.
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import http from 'node:http';
import { createStaticClient } from './static-client.mjs';

const packageRoot = path.resolve(process.argv[2]);
const wrapped = await fs.access(path.join(packageRoot, 'wwwroot', 'index.html')).then(() => true, () => false);
const root = wrapped ? path.join(packageRoot, 'wwwroot') : packageRoot;
const html = await fs.readFile(path.join(root, 'index.html'), 'utf8');
const base = /<base href="([^"]+)"/.exec(html)?.[1];
assert.equal(base, '/BillingRequestTest/');
const config = await fs.readFile(path.join(wrapped ? packageRoot : root, 'web.config'), 'utf8');
assert.match(config, /url="https:\/\/inside2\.process-solutions\.hu:10443\/gateway\/BillingRequestTest\/\{R:0\}"/);
assert.match(config, /name="Application trailing slash"/);
assert.match(config, /pattern="\^\/BillingRequestTest\/\(_framework\|api\|health\)/);
if (wrapped) {
    assert.match(config, /name="Serve subdir"/);
    assert.match(config, /url="wwwroot\\\{R:0\}"/);
    const flatConfig = await fs.readFile(path.join(root, 'web.config'), 'utf8');
    assert.match(flatConfig, /<rules>\s*<clear\s*\/>/);
    assert.match(flatConfig, /name="BillingRequest API and authentication"/);
    assert.match(flatConfig, /url="https:\/\/inside2\.process-solutions\.hu:10443\/gateway\/BillingRequestTest\/\{R:0\}"/);
    for (const name of ['dotnet.js', 'BillingRequest.Client.WebAssembly.runtimeconfig.json', 'BillingRequest.Client.WebAssembly.staticwebassets.endpoints.json']) {
        await fs.access(path.join(packageRoot, name));
    }
}
assert.doesNotMatch(config, /<aspNetCore\b/);
for (const extension of ['br', 'gz']) assert.equal(await fs.access(path.join(root, 'index.html.' + extension)).then(() => true, () => false), false);
const listen = server => new Promise(resolve => server.listen(0, '127.0.0.1', () => resolve(`http://127.0.0.1:${server.address().port}`)));
const close = server => new Promise(resolve => { server.close(resolve); server.closeAllConnections?.(); });
const api = http.createServer((req, res) => {
    assert.equal(req.url, '/gateway/BillingRequestTest/bff/bootstrap');
    res.writeHead(200, { 'Content-Type': 'application/json' }).end('{"test":true}');
});
const backend = await listen(api);
const server = createStaticClient(root, backend + '/gateway/BillingRequestTest/', base);
const origin = await listen(server);
let files = 0;
try {
    const entry = await fetch(origin + base.slice(0, -1), { redirect: 'manual' });
    assert.equal(entry.status, 302);
    assert.equal(entry.headers.get('location'), base);
    for (const route of ['', 'formeditor/form/157109', 'ruleeditor/rule/28935']) {
        assert.equal(await (await fetch(origin + base + route)).text(), html);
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
    assert.deepEqual(await (await fetch(origin + base + 'bff/bootstrap')).json(), { test: true });
    console.log(JSON.stringify({ package: root, base, files, entryAndDeepLinks: 'passed', assetsAndWasm: 'passed', apiSubpathProxy: 'passed', api: 'fake; no database', iis: 'configuration checked; real IIS pending' }, null, 2));
} finally { await close(server); await close(api); }
