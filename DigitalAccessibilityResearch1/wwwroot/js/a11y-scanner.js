// Accessibility Scanner (Admin). Each selected page of this site is loaded into an off-screen,
// same-origin iframe; the locally bundled axe-core runs inside it and the results are posted
// to the server. The frame is positioned off-screen rather than hidden, because axe needs the
// rendered page (for example to measure colour contrast).
(() => {
    const form = document.getElementById('scan-form');
    if (!form) return;

    const status = document.getElementById('scan-status');
    const progress = document.getElementById('scan-progress');
    const host = document.getElementById('scan-frame-host');
    const startButton = form.querySelector('button[type="submit"]');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    const tags = form.dataset.axeTags.split(',');
    const WIDTH = 1280, HEIGHT = 900, PAGE_TIMEOUT_MS = 45000, MAX_NODES = 10;

    form.querySelectorAll('[data-select]').forEach(button => button.addEventListener('click', () => {
        const all = button.dataset.select === 'all';
        form.querySelectorAll('input[name="pages"]').forEach(box => { box.checked = all; });
    }));

    const withTimeout = (promise, ms, message) => Promise.race([
        promise,
        new Promise((_, reject) => setTimeout(() => reject(new Error(message)), ms))
    ]);

    const loadFrame = url => new Promise((resolve, reject) => {
        const frame = document.createElement('iframe');
        frame.title = 'Page being scanned';
        frame.tabIndex = -1;
        frame.setAttribute('aria-hidden', 'true');
        frame.style.cssText = `position:absolute;left:-${WIDTH + 2000}px;top:0;width:${WIDTH}px;height:${HEIGHT}px;border:0;`;
        frame.addEventListener('load', () => resolve(frame), { once: true });
        frame.addEventListener('error', () => reject(new Error('The page could not be loaded.')), { once: true });
        frame.src = url;
        host.appendChild(frame);
    });

    const injectAxe = frame => new Promise((resolve, reject) => {
        const doc = frame.contentDocument;
        if (frame.contentWindow.axe) return resolve(frame.contentWindow.axe);
        const script = doc.createElement('script');
        script.src = form.dataset.axeSrc;
        script.onload = () => resolve(frame.contentWindow.axe);
        script.onerror = () => reject(new Error('axe-core could not be loaded.'));
        doc.head.appendChild(script);
    });

    const trimRules = rules => rules.map(rule => ({
        id: rule.id,
        impact: rule.impact || null,
        help: rule.help,
        description: rule.description,
        helpUrl: rule.helpUrl,
        tags: rule.tags,
        nodeCount: rule.nodes.length,
        nodes: rule.nodes.slice(0, MAX_NODES).map(node => ({
            target: node.target.map(t => Array.isArray(t) ? t.join(' >>> ') : String(t)),
            html: (node.html || '').slice(0, 400),
            failureSummary: (node.failureSummary || '').slice(0, 800)
        }))
    }));

    async function scanPage(url) {
        const focusBefore = document.activeElement;
        let frame;
        try {
            frame = await withTimeout(loadFrame(url), PAGE_TIMEOUT_MS, 'The page took too long to load.');
            const doc = frame.contentDocument;
            if (!doc) throw new Error('The page could not be read (not same-origin).');
            const finalPath = frame.contentWindow.location.pathname;
            if (finalPath.toLowerCase().startsWith('/account/')) throw new Error('The page redirected to ' + finalPath + '.');
            const axe = await injectAxe(frame);
            const result = await withTimeout(
                axe.run(doc, { runOnly: { type: 'tag', values: tags }, resultTypes: ['violations', 'incomplete'] }),
                PAGE_TIMEOUT_MS, 'axe-core did not finish in time.');
            return {
                url, title: doc.title, passes: result.passes.length,
                violations: trimRules(result.violations), incomplete: trimRules(result.incomplete),
                axeVersion: axe.version
            };
        } catch (error) {
            return { url, title: '', passes: 0, violations: [], incomplete: [], error: error.message };
        } finally {
            frame?.remove();
            // Scripts inside the scanned page must not steal keyboard focus from this page.
            if (focusBefore && document.activeElement !== focusBefore) focusBefore.focus?.();
        }
    }

    form.addEventListener('submit', async event => {
        event.preventDefault();
        const urls = [...form.querySelectorAll('input[name="pages"]:checked')].map(box => box.value);
        if (urls.length === 0) { status.textContent = 'Select at least one page.'; return; }

        startButton.disabled = true;
        progress.hidden = false;
        progress.max = urls.length;
        progress.value = 0;
        const pages = [];
        let axeVersion = '';

        for (let i = 0; i < urls.length; i++) {
            status.textContent = `Scanning page ${i + 1} of ${urls.length}: ${urls[i]}`;
            const page = await scanPage(urls[i]);
            if (page.axeVersion) axeVersion = page.axeVersion;
            delete page.axeVersion;
            pages.push(page);
            progress.value = i + 1;
        }

        status.textContent = 'Saving results…';
        try {
            const response = await fetch(form.dataset.saveUrl, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ axeVersion, viewport: `${WIDTH}x${HEIGHT}`, pages })
            });
            const body = await response.json().catch(() => ({}));
            if (!response.ok) throw new Error(body.error || `The server returned ${response.status}.`);
            status.textContent = 'Scan saved. Opening the results…';
            window.location.href = body.url;
        } catch (error) {
            status.textContent = 'The results could not be saved: ' + error.message;
            startButton.disabled = false;
        }
    });
})();
