document.addEventListener('DOMContentLoaded', () => {
    const trigger = document.getElementById('profileMenuToggle');
    const menu = document.getElementById('profileMenu');
    const settings = document.getElementById('accountSettingsToggle');
    const settingsPane = document.getElementById('accountSettingsSubmenu');
    const appearance = document.getElementById('appearanceToggle');
    const appearancePane = document.getElementById('accessibilitySettingsPane');
    const guestTrigger = document.getElementById('guestSettingsToggle');
    const guestPane = document.getElementById('guestSettingsPanel');

    function setExpanded(btn, pane, open) {
        if (!btn || !pane) return;
        btn.setAttribute('aria-expanded', String(open));
        pane.hidden = !open;
    }

    function closeMenus(focus = false) {
        setExpanded(trigger, menu, false);
        setExpanded(guestTrigger, guestPane, false);
        if (focus) (trigger || guestTrigger)?.focus();
    }

    trigger?.addEventListener('click', () => {
        const opening = menu.hidden;
        closeMenus();
        setExpanded(trigger, menu, opening);
        if (opening) menu.querySelector('a,button')?.focus();
    });

    guestTrigger?.addEventListener('click', () => {
        const opening = guestPane.hidden;
        closeMenus();
        setExpanded(guestTrigger, guestPane, opening);
        if (opening) guestPane.querySelector('button')?.focus();
    });

    settings?.addEventListener('click', () => {
        setExpanded(settings, settingsPane, settingsPane.hidden);
    });

    appearance?.addEventListener('click', () => {
        setExpanded(appearance, appearancePane, appearancePane.hidden);
    });

    document.addEventListener('pointerdown', event => {
        const inProfile = event.target.closest('#ctlProfileWrap');
        const inGuest = event.target.closest('.ctl-guest-actions');
        if (!inProfile && !inGuest) closeMenus();
    });

    document.addEventListener('keydown', event => {
        if (event.key === 'Escape') closeMenus(true);
    });

    // Buttons on the home page open the same settings in the profile dropdown.
    document.querySelectorAll('[data-open-appearance]').forEach(button => {
        button.addEventListener('click', () => {
            if (trigger && menu && settings && settingsPane && appearance && appearancePane) {
                setExpanded(trigger, menu, true);
                setExpanded(settings, settingsPane, true);
                setExpanded(appearance, appearancePane, true);
                appearancePane.querySelector('button')?.focus();
            } else if (guestTrigger && guestPane) {
                setExpanded(guestTrigger, guestPane, true);
                guestPane.querySelector('button')?.focus();
            }
        });
    });

    // Shows a navigable, focusable active link state on all pages.
    const currentPath = location.pathname.replace(/\/$/, '').toLowerCase();
    document.querySelectorAll('.ctl-nav-links .nav-link').forEach(link => {
        const target = new URL(link.href, location.origin).pathname.replace(/\/$/, '').toLowerCase();
        if (target === currentPath) {
            link.classList.add('ctl-nav-active');
            link.setAttribute('aria-current', 'page');
        }
    });

    const copyReport = document.getElementById('copyReportTemplate');
    copyReport?.addEventListener('click', async () => {
        const field = document.getElementById('reportTemplate');
        if (!field) return;
        try {
            await navigator.clipboard.writeText(field.value);
            const feedback = document.getElementById('reportCopyFeedback');
            if (feedback) feedback.textContent = 'Copied! Share this report with your project team.';
        } catch {
            field.focus(); field.select();
        }
    });
});

// Reset must clear both the legacy display settings and the newer motion setting.
document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('resetDisplay')?.addEventListener('click', () => {
        localStorage.removeItem('accesslearn-reduce-motion');
        document.documentElement.classList.remove('reduce-motion');
        const motion = document.getElementById('reduceMotionToggle');
        motion?.setAttribute('aria-pressed', 'false');
    });
});
