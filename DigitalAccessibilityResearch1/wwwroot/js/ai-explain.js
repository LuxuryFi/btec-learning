// Progressive enhancement for "Explain my mistake with AI" forms.
// Without JavaScript the form posts normally and the server returns a full page.
document.addEventListener('submit', async event => {
    const form = event.target.closest('form[data-ai-explain]');
    if (!form) return;
    event.preventDefault();

    const button = form.querySelector('button[type="submit"]');
    const target = document.getElementById(form.dataset.aiTarget);
    const status = document.getElementById(form.dataset.aiStatus);
    if (!button || !target || button.getAttribute('aria-disabled') === 'true') return;

    const label = button.textContent;
    const setStatus = text => { if (status) status.textContent = text; };
    const restore = () => {
        button.removeAttribute('aria-disabled');
        button.textContent = label;
    };

    // aria-disabled (not disabled) keeps keyboard focus on the button while waiting.
    button.setAttribute('aria-disabled', 'true');
    button.textContent = 'Generating explanation…';
    setStatus('Generating an AI explanation. This can take a few seconds.');
    target.setAttribute('aria-busy', 'true');

    try {
        const response = await fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'X-Requested-With': 'fetch' },
            credentials: 'same-origin'
        });

        if (response.status === 429) {
            setStatus('Too many AI requests. Please wait a minute and try again.');
            restore();
            return;
        }
        if (!response.ok) {
            setStatus('The explanation could not be loaded. The explanation above still applies.');
            restore();
            return;
        }

        // Server-rendered Razor output: all text is HTML-encoded on the server.
        target.innerHTML = await response.text();
        target.hidden = false;
        setStatus('');
        form.hidden = true;
        const heading = target.querySelector('[data-ai-heading]');
        if (heading) heading.focus();
    } catch {
        setStatus('Network error. Check your connection and try again.');
        restore();
    } finally {
        target.removeAttribute('aria-busy');
    }
});
