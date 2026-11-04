// Local static server + same-origin proxy. Production uses IIS/ARR or nginx.
import http from 'node:http';
import https from 'node:https';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const serverRoute = /^\/(bff(?:\/|$)|downloads(?:\/|$)|login$|logout$|auth-callback$|signin-oidc$|signout-callback-oidc$|signout-oidc$)/;
const types = { '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.mjs': 'text/javascript', '.css': 'text/css', '.json': 'application/json', '.wasm': 'application/wasm', '.svg': 'image/svg+xml', '.png': 'image/png', '.jpg': 'image/jpeg', '.ico': 'image/x-icon', '.woff': 'font/woff', '.woff2': 'font/woff2', '.ttf': 'font/ttf' };

export function createStaticClient(root, api, basePath = '/') {
    root = path.resolve(root);
    if (!/^\/(?:[a-z0-9_-]+\/)*$/i.test(basePath)) throw new Error('Base path must start and end with / and contain application segments only.');
    const backend = new URL(api);
    if (!['http:', 'https:'].includes(backend.protocol)) throw new Error('HTTP(S) API URL required.');
    return http.createServer(async (req, res) => {
        let pathname;
        try { pathname = decodeURIComponent(new URL(req.url, 'http://localhost').pathname); }
        catch { res.writeHead(400).end(); return; }
        const requestUrl = new URL(req.url, 'http://localhost');
        if (basePath !== '/' && pathname === basePath.slice(0, -1)) {
            res.writeHead(302, { Location: basePath + requestUrl.search }).end(); return;
        }
        if (!pathname.startsWith(basePath)) { res.writeHead(404).end(); return; }
        pathname = '/' + pathname.slice(basePath.length);
        if (serverRoute.test(pathname)) {
            const headers = { ...req.headers };
            for (const key of Object.keys(headers)) if (key.startsWith('x-forwarded-') || key === 'forwarded') delete headers[key];
            headers['x-forwarded-host'] = req.headers.host;
            headers['x-forwarded-proto'] = 'http';
            headers['x-forwarded-for'] = req.socket.remoteAddress;
            const upstream = (backend.protocol === 'https:' ? https : http).request({
                hostname: backend.hostname, port: backend.port, method: req.method,
                path: backend.pathname.replace(/\/$/, '') + '/' + requestUrl.pathname.slice(basePath.length) + requestUrl.search, headers
            }, response => { res.writeHead(response.statusCode, response.headers); response.pipe(res); });
            upstream.on('error', () => { if (!res.headersSent) res.writeHead(502, { 'Content-Type': 'text/plain; charset=utf-8' }); res.end('Az API nem érhető el.'); });
            req.on('aborted', () => upstream.destroy());
            req.pipe(upstream);
            return;
        }
        if (!['GET', 'HEAD'].includes(req.method)) { res.writeHead(405).end(); return; }
        if (pathname.includes('\\') || pathname.includes('\0') || pathname.split('/').some(part => part.startsWith('.')) || /\.config$/i.test(pathname)) {
            res.writeHead(404).end(); return;
        }
        let filename = path.resolve(root, '.' + pathname);
        if (filename !== root && !filename.startsWith(root + path.sep)) { res.writeHead(404).end(); return; }
        try {
            const stat = await fs.promises.stat(filename).catch(() => null);
            if (!stat?.isFile()) {
                if (path.extname(pathname) || pathname.startsWith('/_framework/')) { res.writeHead(404).end(); return; }
                filename = path.join(root, 'index.html');
            }
            const contentType = types[path.extname(filename)] || 'application/octet-stream';
            let encoding;
            const accept = String(req.headers['accept-encoding'] || '').split(',').map(x => x.trim());
            for (const [name, extension] of [['br', '.br'], ['gzip', '.gz']]) {
                if (accept.includes(name) && fs.existsSync(filename + extension)) { filename += extension; encoding = name; break; }
            }
            const size = (await fs.promises.stat(filename)).size;
            res.writeHead(200, { 'Content-Type': contentType, 'Content-Length': size, 'Cache-Control': 'no-cache', 'X-Content-Type-Options': 'nosniff', 'Vary': 'Accept-Encoding', ...(encoding ? { 'Content-Encoding': encoding } : {}) });
            if (req.method === 'HEAD') res.end();
            else fs.createReadStream(filename).on('error', () => res.destroy()).pipe(res);
        } catch { if (!res.headersSent) res.writeHead(404); res.end(); }
    });
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
    const args = process.argv.slice(2);
    const option = (name, fallback) => args.includes(name) ? args[args.indexOf(name) + 1] : fallback;
    const root = option('--root');
    if (!root || !fs.existsSync(path.join(root, 'index.html'))) throw new Error('Publish the WebAssembly client first and pass --root <publish/wwwroot>.');
    const port = Number(option('--port', '4200'));
    createStaticClient(root, option('--api', 'http://localhost:5180'), option('--base-path', '/')).listen(port, '127.0.0.1', () => console.log(`Static WebAssembly: http://localhost:${port}${option('--base-path', '/')}`));
}
