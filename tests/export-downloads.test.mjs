import assert from 'assert';
import fs from 'fs';

const source = fs.readFileSync(new URL('../src/BillingRequest.Client.WebAssembly/wwwroot/export-downloads.js', import.meta.url), 'utf8');
const { downloadExports } = await import(`data:text/javascript;base64,${Buffer.from(source).toString('base64')}`);
for (const base of ['https://client.invalid/', 'https://client.invalid/BillingRequestTest/']) {
const first = 'downloads/exports/11111111-1111-1111-1111-111111111111';
const second = 'downloads/exports/22222222-2222-2222-2222-222222222222';
const calls = [], clicks = [], removed = [], links = [];
global.document = { baseURI: base,
    body: { appendChild() {} },
    createElement: () => ({ click() { clicks.push(this.download); links.push(this.href); }, remove() { removed.push(true); } })
};
global.fetch = async (path, options) => {
    calls.push(path);
    assert.equal(options.credentials, 'same-origin');
    assert.equal(options.method, 'HEAD');
    assert.equal(options.redirect, 'error');
    return { ok: true, headers: { get: () => "attachment; filename*=UTF-8''C%C3%A9g.xlsx" }, blob: async () => ({}) };
};
assert.equal(await downloadExports([first, first, second]), 0);
assert.deepEqual(calls, [base + first, base + second]);
assert.deepEqual(clicks, ['Cég.xlsx', 'Cég.xlsx']);
assert.equal(removed.length, 2);
assert.deepEqual(links,[base + first, base + second]);
assert.equal(await downloadExports(['https://example.invalid/export', '/api/exports']), 2);
assert.equal(calls.length, 2); // Rejected before any network call.
assert.equal(await downloadExports([]), 0); // Reset-only re-export.
global.fetch = async path => {
    if (path === base + first) throw new Error('Network failure');
    return { ok: true, headers: { get: () => 'attachment; filename="second.csv"' }, blob: async () => ({}) };
};
assert.equal(await downloadExports([first, second]), 1);
assert.equal(clicks[2], 'second.csv'); // One failure does not suppress another company.
global.fetch = async () => ({ ok: false });
assert.equal(await downloadExports([first]), 1);
global.fetch = async () => ({ ok: true, headers: { get: () => null } });
assert.equal(await downloadExports([first]), 1); // Never download a login/error page as an invoice file.
assert.equal(clicks.length, 3);
console.log('Export downloads: multiple files, duplicate suppression, names, cleanup, empty selection and failure handling passed.');

}
