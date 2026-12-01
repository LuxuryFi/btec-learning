// Admin resource form: show the fields of the chosen video source, read the length of a chosen
// video file in the browser, and announce long uploads.
(() => {
    const form = document.getElementById('resource-form');
    if (!form) return;

    const sources = form.querySelectorAll('input[name="VideoSource"][type="radio"]');
    const applySource = () => {
        const selected = form.querySelector('input[name="VideoSource"]:checked')?.value;
        if (!selected) return;
        form.querySelectorAll('[data-source-section]').forEach(section => {
            section.hidden = section.dataset.sourceSection !== selected;
        });
    };
    sources.forEach(radio => radio.addEventListener('change', applySource));
    applySource();

    const fileInput = form.querySelector('input[type="file"][name="File"]');
    const duration = form.querySelector('input[name="DurationSeconds"]');
    fileInput?.addEventListener('change', () => {
        const file = fileInput.files?.[0];
        if (!file || !duration || !file.type.startsWith('video/')) return;
        const url = URL.createObjectURL(file);
        const probe = document.createElement('video');
        probe.preload = 'metadata';
        probe.onloadedmetadata = () => {
            if (Number.isFinite(probe.duration) && probe.duration > 0) duration.value = probe.duration.toFixed(2);
            URL.revokeObjectURL(url);
        };
        probe.onerror = () => URL.revokeObjectURL(url);
        probe.src = url;
    });

    form.addEventListener('submit', () => {
        const status = document.getElementById('upload-status');
        const big = [...form.querySelectorAll('input[type="file"]')].some(input => (input.files?.[0]?.size ?? 0) > 5 * 1024 * 1024);
        if (status && big) status.textContent = 'Uploading… large videos can take a few minutes. Please keep this page open.';
    });
})();
