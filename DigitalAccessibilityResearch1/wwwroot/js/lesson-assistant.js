// Lesson page enhancements: Original/Simplified switch, AI tutor and code copy buttons.
// All forms also work without JavaScript (the server then returns a full page).
(() => {
    const post = (form, extra) => fetch(form.action, {
        method: 'POST',
        body: extra ?? new FormData(form),
        headers: { 'X-Requested-With': 'fetch' },
        credentials: 'same-origin'
    });

    const failureText = status => status === 429
        ? 'Too many AI requests. Please wait a minute and try again.'
        : 'The AI service could not be reached. Please try again later.';

    // ---------- Original / Simplified lesson text ----------
    const versionForm = document.querySelector('form[data-lesson-version]');
    if (versionForm) {
        const original = document.getElementById('lesson-original');
        const simplified = document.getElementById('lesson-simplified');
        const status = document.getElementById('lesson-version-status');
        const buttons = versionForm.querySelectorAll('[data-version]');
        let loaded = false;
        let busy = false;

        const show = version => {
            const simple = version === 'simplified';
            original.hidden = simple;
            simplified.hidden = !simple;
            buttons.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.version === version)));
            if (window.speechSynthesis) window.speechSynthesis.cancel();
        };

        versionForm.addEventListener('click', event => {
            const button = event.target.closest('[data-version="original"]');
            if (!button) return;
            show('original');
            status.textContent = 'Showing the original lesson.';
        });

        versionForm.addEventListener('submit', async event => {
            event.preventDefault();
            if (busy) return;
            if (loaded) { show('simplified'); status.textContent = 'Showing the simplified lesson.'; return; }

            busy = true;
            status.textContent = 'Creating a simplified version. This can take up to half a minute.';
            simplified.setAttribute('aria-busy', 'true');
            try {
                const response = await post(versionForm);
                if (!response.ok) { status.textContent = failureText(response.status); return; }
                simplified.innerHTML = await response.text(); // Razor-encoded server output
                if (simplified.querySelector('[data-simplified-ready]')) {
                    loaded = true;
                    show('simplified');
                    status.textContent = 'Showing the simplified lesson. Use Original to switch back.';
                } else {
                    // Keep the original visible and announce why.
                    status.textContent = simplified.textContent.trim();
                    simplified.innerHTML = '';
                }
            } catch {
                status.textContent = 'Network error. Check your connection and try again.';
            } finally {
                busy = false;
                simplified.removeAttribute('aria-busy');
            }
        });
    }

    // ---------- Lesson tutor ----------
    const tutorForm = document.querySelector('form[data-lesson-tutor]');
    if (tutorForm) {
        const output = document.getElementById('tutor-answer');
        const status = document.getElementById('tutor-status');
        const button = tutorForm.querySelector('button[type="submit"]');
        const label = button.textContent;

        tutorForm.addEventListener('submit', async event => {
            event.preventDefault();
            if (button.getAttribute('aria-disabled') === 'true') return;
            const question = tutorForm.querySelector('textarea');
            if (!question.value.trim()) { status.textContent = 'Please type a question first.'; question.focus(); return; }

            button.setAttribute('aria-disabled', 'true');
            button.textContent = 'Thinking…';
            status.textContent = 'The tutor is answering. This can take a few seconds.';
            try {
                const response = await post(tutorForm);
                const body = await response.text();
                if (response.status === 400) { status.textContent = body; return; }
                if (!response.ok) { status.textContent = failureText(response.status); return; }
                output.innerHTML = body; // Razor-encoded server output
                output.hidden = false;
                status.textContent = '';
                output.querySelector('[data-ai-heading]')?.focus();
            } catch {
                status.textContent = 'Network error. Check your connection and try again.';
            } finally {
                button.removeAttribute('aria-disabled');
                button.textContent = label;
            }
        });
    }

    // ---------- Copy code ----------
    document.addEventListener('click', async event => {
        const button = event.target.closest('[data-copy-code]');
        if (!button) return;
        const code = document.getElementById(button.dataset.copyCode);
        const status = button.parentElement.querySelector('[data-copy-status]');
        try {
            await navigator.clipboard.writeText(code.innerText);
            if (status) status.textContent = 'Code copied.';
        } catch {
            // Clipboard API unavailable (e.g. http): select the code so the user can press Ctrl+C.
            const range = document.createRange();
            range.selectNodeContents(code);
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            code.focus();
            if (status) status.textContent = 'Code selected. Press Ctrl+C to copy.';
        }
        setTimeout(() => { if (status) status.textContent = ''; }, 4000);
    });
})();
