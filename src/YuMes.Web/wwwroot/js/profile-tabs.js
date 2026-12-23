(() => {
    'use strict';
    for (const layout of document.querySelectorAll('[data-profile-tabs]')) {
        const navigation = layout.querySelector('.profile-navigation');
        if (!navigation) continue;
        const links = [...navigation.querySelectorAll('a[href*="tab="]')];
        const panels = [...layout.querySelectorAll('[data-profile-panel]')];
        const load = async panel => {
            if (!panel.dataset.profileLazyUrl || panel.dataset.profileLoaded === 'true' || panel.dataset.profileLoading === 'true') return;
            panel.dataset.profileLoading = 'true';
            panel.setAttribute('aria-busy', 'true');
            panel.replaceChildren(Object.assign(document.createElement('p'), { className: 'panel studio-empty', textContent: 'Loading versions…' }));
            try {
                const response = await fetch(panel.dataset.profileLazyUrl, { credentials: 'same-origin' });
                if (!response.ok || response.redirected) throw new Error();
                panel.innerHTML = await response.text();
                panel.dataset.profileLoaded = 'true';
            } catch {
                const message = document.createElement('p');
                message.className = 'studio-notice studio-warning';
                message.setAttribute('role', 'status');
                message.textContent = 'Unable to load versions. Select the Versions tab to try again.';
                panel.replaceChildren(message);
            } finally {
                delete panel.dataset.profileLoading;
                panel.removeAttribute('aria-busy');
            }
        };
        const select = name => {
            const selected = name.toLowerCase();
            const link = links.find(item => new URL(item.href).searchParams.get('tab')?.toLowerCase() === selected);
            if (!link) return;
            for (const item of links) {
                if (item === link) item.setAttribute('aria-current', 'page');
                else item.removeAttribute('aria-current');
            }
            for (const panel of panels) panel.hidden = panel.dataset.profilePanel !== selected;
            const activePanel = panels.find(panel => panel.dataset.profilePanel === selected);
            if (activePanel) void load(activePanel);
        };
        const initialLink = links.find(link => link.getAttribute('aria-current') === 'page');
        const initialTab = initialLink ? new URL(initialLink.href).searchParams.get('tab') : null;
        select(new URL(location.href).searchParams.get('tab') ?? initialTab ?? 'overview');
        navigation.addEventListener('click', event => {
            const link = event.target.closest('a[href*="tab="]');
            if (!link || !navigation.contains(link) || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
            const url = new URL(link.href);
            if (url.origin !== location.origin || url.pathname !== location.pathname) return;
            event.preventDefault();
            history.pushState({}, '', url);
            select(url.searchParams.get('tab') ?? 'overview');
        });
        addEventListener('popstate', () => select(new URL(location.href).searchParams.get('tab') ?? 'overview'));
    }
})();
