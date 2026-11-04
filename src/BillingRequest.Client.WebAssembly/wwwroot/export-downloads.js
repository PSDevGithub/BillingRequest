const previews = new Map();
let nextPreview = 0;
export function openPreview() {
    const target = window.open('about:blank', '_blank');
    if (!target) return null;
    target.opener = null;
    const id = String(++nextPreview);
    previews.set(id, target);
    return id;
}
export function closePreview(id) {
    previews.get(id)?.close();
    previews.delete(id);
}
export function saveFile(bytes, contentType, name, previewId = null) {
    const url = URL.createObjectURL(new Blob([bytes], { type: contentType }));
    const target = previewId ? previews.get(previewId) : null;
    previews.delete(previewId);
    try {
        if (target && !target.closed && contentType === 'application/pdf') {
            target.location.replace(url);
        } else {
            target?.close();
            const link = document.createElement('a');
            link.href = url;
            link.download = name.replace(/[\\/]/g, '_');
            document.body.appendChild(link);
            try { link.click(); } finally { link.remove(); }
        }
    } finally { setTimeout(() => URL.revokeObjectURL(url), 60000); }
}
