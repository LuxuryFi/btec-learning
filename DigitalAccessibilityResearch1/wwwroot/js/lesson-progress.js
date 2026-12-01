// Continue Learning: remember the furthest lesson part the learner has reached.
// Headings marked data-progress-anchor are watched; the position is saved to the server
// (so it works on other devices) at most every few seconds and when the page is closed.
(() => {
    const form = document.getElementById('lesson-progress-form');
    if (!form || !('IntersectionObserver' in window)) return;

    const anchors = [...document.querySelectorAll('[data-progress-anchor][id]')];
    if (anchors.length === 0) return;

    let furthest = -1;
    let saved = -1;
    let timer = null;

    const save = (useBeacon = false) => {
        if (furthest <= saved) return;
        const anchor = anchors[furthest];
        const data = new FormData(form); // includes lessonId and the antiforgery token
        data.set('anchor', anchor.id);
        data.set('label', anchor.textContent.replace(/\s+/g, ' ').trim().slice(0, 150));
        saved = furthest;
        if (useBeacon && navigator.sendBeacon) {
            navigator.sendBeacon(form.action, data);
        } else {
            fetch(form.action, { method: 'POST', body: data, credentials: 'same-origin', keepalive: true }).catch(() => { saved = -1; });
        }
    };

    const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (!entry.isIntersecting) continue;
            const index = anchors.indexOf(entry.target);
            if (index > furthest) furthest = index;
        }
        clearTimeout(timer);
        timer = setTimeout(save, 3000);
    }, { rootMargin: '0px 0px -50% 0px' }); // counts once a heading reaches the top half of the screen

    anchors.forEach(anchor => observer.observe(anchor));
    window.addEventListener('pagehide', () => save(true));
})();
