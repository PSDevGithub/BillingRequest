import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import path from 'node:path';
import { createStaticClient } from './static-client.mjs';

for (const base of ['/', '/BillingRequestTest/']) {
    test(`Static WASM and OIDC callback at ${base}`, async () => {
        const root = await fs.mkdtemp(path.resolve('tmp/static-direct-'));
        await fs.writeFile(path.join(root, 'index.html'), '<html>SPA</html>');
        await fs.writeFile(path.join(root, 'appsettings.json'), '{"BillingApi":{"BaseUrl":"https://api.test/api/"}}');
        await fs.writeFile(path.join(root, 'test.wasm'), new Uint8Array([0, 97, 115, 109]));
        await fs.writeFile(path.join(root, 'web.config'), 'private config');
        const server = createStaticClient(root, base);
        await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
        const origin = `http://127.0.0.1:${server.address().port}`;
        try {
            for (const route of ['', 'auth-callback', 'authentication/login', 'authentication/logout', 'formeditor/form/1'])
                assert.equal(await (await fetch(origin + base + route)).text(), '<html>SPA</html>');
            assert.equal((await fetch(origin + base + 'test.wasm')).headers.get('content-type'), 'application/wasm');
            assert.equal((await (await fetch(origin + base + 'appsettings.json')).json()).BillingApi.BaseUrl, 'https://api.test/api/');
            for (const route of ['web.config', '_framework/missing.wasm'])
                assert.equal((await fetch(origin + base + route)).status, 404);
            assert.equal((await fetch(origin + base, { method: 'POST' })).status, 405);
        } finally {
            await new Promise(resolve => { server.close(resolve); server.closeAllConnections(); });
            await fs.rm(root, { recursive: true });
        }
    });
}
