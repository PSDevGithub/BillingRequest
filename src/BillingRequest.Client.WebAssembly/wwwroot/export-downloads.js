export async function downloadExports(paths) {
    const failed = [];
    for (const path of [...new Set(paths)]) {
        try {
            // Only existing, authenticated export downloads; never an export command.
            if (!/^downloads\/exports\/[0-9a-f-]{36}$/i.test(path)) throw new Error('Invalid export path');
            const url = new URL(path, document.baseURI).href;
            const response = await fetch(url, { method: 'HEAD', credentials: 'same-origin', redirect: 'error' });
            if (!response.ok) throw new Error('Download failed');
            const disposition = response.headers.get('Content-Disposition') ?? '';
            if (!/^attachment\b/i.test(disposition)) throw new Error('Expected a file');
            const encoded = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1];
            const plain = /filename="([^"]+)"|filename=([^;]+)/i.exec(disposition);
            const name = encoded ? decodeURIComponent(encoded) : plain?.[1] ?? plain?.[2]?.trim() ?? 'export.xlsx';
            const link = document.createElement('a');
            link.href = url;
            link.download = name.replace(/[\\/]/g, '_');
            document.body.appendChild(link);
            try { link.click(); } finally { link.remove(); }
        } catch {
            failed.push(path);
        }
    }
    return failed.length;
}
