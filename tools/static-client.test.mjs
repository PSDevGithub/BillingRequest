import test from 'node:test';
import assert from 'node:assert/strict';
import http from 'node:http';
import fs from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { gzipSync } from 'node:zlib';
import { createStaticClient } from './static-client.mjs';

const workspace = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const listen = server => new Promise(resolve => server.listen(0, '127.0.0.1', () => resolve(`http://127.0.0.1:${server.address().port}`)));
const close = server => new Promise(resolve => { server.close(resolve); server.closeAllConnections?.(); });

test('Virtual directories preserve assets, deep links and the distinct API application path', async () => {
    const root = await fs.mkdtemp(path.join(workspace, 'tmp', 'subpath-test-'));
    await fs.writeFile(path.join(root, 'index.html'), '<base href="/BillingRequestTest/" />');
    await fs.writeFile(path.join(root, 'app.css'), 'body { color: blue; }');
    const api = http.createServer((req, res) => res.end(req.url));
    const backend = await listen(api);
    const server = createStaticClient(root, backend + '/ps_dev_team_solutions/BillingRequestServiceTest/', '/BillingRequestTest/');
    const origin = await listen(server);
    try {
        const redirect = await fetch(origin + '/BillingRequestTest?x=1', { redirect: 'manual' });
        assert.equal(redirect.status, 302);
        assert.equal(redirect.headers.get('location'), '/BillingRequestTest/?x=1');
        for (const route of ['/', '/formeditor/form/157109', '/ruleeditor/rule/28935']) {
            const response = await fetch(origin + '/BillingRequestTest' + route);
            assert.equal(response.status, 200);
            assert.match(await response.text(), /base href="\/BillingRequestTest\/"/);
        }
        assert.match(await (await fetch(origin + '/BillingRequestTest/app.css')).text(), /color: blue/);
        for (const route of ['/bff/bootstrap', '/bff/api/invoices?name=a%20b', '/login', '/logout', '/auth-callback', '/downloads/invoices/1/document']) {
            assert.equal(await (await fetch(origin + '/BillingRequestTest' + route)).text(), '/ps_dev_team_solutions/BillingRequestServiceTest' + route);
        }
        for (const route of ['/app.css', '/bff/bootstrap', '/BillingRequestTestOther/app.css', '/BillingRequestTest/_framework/missing.wasm']) {
            assert.equal((await fetch(origin + route)).status, 404);
        }
    } finally {
        await close(server);
        await close(api);
        await fs.rm(root, { recursive: true, force: true });
    }
});

test('Static frontend serves WASM independently and proxies only server routes', async t => {
    const root = await fs.mkdtemp(path.join(workspace, 'tmp', 'static-server-test-'));
    await fs.mkdir(path.join(root, '_framework'));
    await fs.writeFile(path.join(root, 'index.html'), '<div id="app"></div><script src="_framework/blazor.webassembly.js"></script>');
    await fs.writeFile(path.join(root, '_framework', 'sample.wasm'), Buffer.from([0, 97, 115, 109]));
    await fs.writeFile(path.join(root, '_framework', 'sample.wasm.gz'), gzipSync(Buffer.from([0, 97, 115, 109])));
    await fs.writeFile(path.join(root, 'web.config'), 'not public');
    let requestSeen;
    const api = http.createServer((req, res) => {
        let body = '';
        req.on('data', data => body += data);
        req.on('end', () => {
            requestSeen = { path: req.url, method: req.method, headers: req.headers, body };
            res.writeHead(302, { Location: '/signed-in', 'Set-Cookie': 'session=test; HttpOnly; SameSite=Lax', 'Cache-Control': 'no-store' }).end('API');
        });
    });
    const backend = await listen(api);
    const server = createStaticClient(root, backend);
    const origin = await listen(server);
    try {
        await t.test('deep links load the same static shell, without backend requests', async () => {
            for (const route of ['/', '/formeditor/form/157109', '/ruleeditor/rule/28935']) {
                const response = await fetch(origin + route);
                assert.equal(response.status, 200);
                assert.match(await response.text(), /blazor.webassembly.js/);
            }
            assert.equal(requestSeen, undefined);
        });
        await t.test('WASM MIME, binary content and compressed HEAD are correct', async () => {
            const response = await fetch(origin + '/_framework/sample.wasm', { headers: { 'Accept-Encoding': 'identity' } });
            assert.equal(response.headers.get('content-type'), 'application/wasm');
            assert.deepEqual(new Uint8Array(await response.arrayBuffer()), new Uint8Array([0, 97, 115, 109]));
            const head = await fetch(origin + '/_framework/sample.wasm', { method: 'HEAD', headers: { 'Accept-Encoding': 'gzip' } });
            assert.equal(head.headers.get('content-encoding'), 'gzip');
            assert.equal((await head.text()).length, 0);
        });
        await t.test('missing assets and server configuration are never served as HTML', async () => {
            for (const route of ['/web.config', '/appsettings.json', '/_framework/missing.wasm', '/.local/token', '/%2e%2e%5csecret']) {
                assert.equal((await fetch(origin + route)).status, 404, route);
            }
            assert.equal((await fetch(origin + '/formeditor/form/1', { method: 'POST' })).status, 405);
        });
        await t.test('CSRF, cookie, upload body, query and authentication redirects survive the proxy', async () => {
            const response = await fetch(origin + '/bff/api/invoices/1?version=3', { method: 'POST', redirect: 'manual', headers: {
                Cookie: 'session=test', 'X-BillingRequest-CSRF': 'csrf', Origin: origin, 'Content-Type': 'application/json', 'X-Forwarded-Host': 'attacker.invalid'
            }, body: '{"test":true}' });
            assert.equal(response.status, 302);
            assert.equal(response.headers.get('location'), '/signed-in');
            assert.match(response.headers.get('set-cookie'), /HttpOnly/);
            assert.equal(requestSeen.path, '/bff/api/invoices/1?version=3');
            assert.equal(requestSeen.headers['x-billingrequest-csrf'], 'csrf');
            assert.equal(requestSeen.headers.cookie, 'session=test');
            assert.equal(requestSeen.headers['x-forwarded-host'], new URL(origin).host);
            assert.equal(requestSeen.body, '{"test":true}');
            for (const route of ['/login', '/logout', '/auth-callback', '/signin-oidc', '/signout-callback-oidc', '/downloads/invoices/1/document']) {
                assert.equal((await fetch(origin + route, { redirect: 'manual' })).status, 302, route);
                assert.equal(requestSeen.path, route);
            }
        });
        await t.test('frontend remains available when API is stopped; API request returns 502', async () => {
            await close(api);
            assert.equal((await fetch(origin + '/formeditor/form/1')).status, 200);
            assert.equal((await fetch(origin + '/bff/bootstrap')).status, 502);
        });
    } finally {
        await close(server);
        if (api.listening) await close(api);
        await fs.rm(root, { recursive: true, force: true });
    }
});
