(() => {
    'use strict';
    for (const layout of document.querySelectorAll('[data-profile-tabs]')) {
        const navigation = layout.querySelector('.profile-navigation');
        if (!navigation) continue;
        const links = [...navigation.querySelectorAll('a[href*="tab="]')];
        const panels = [...layout.querySelectorAll('[data-profile-panel]')];
        const select = name => {
            const selected = name.toLowerCase();
            const link = links.find(item => new URL(item.href).searchParams.get('tab')?.toLowerCase() === selected);
            if (!link) return;
            for (const item of links) {
                if (item === link) item.setAttribute('aria-current', 'page');
                else item.removeAttribute('aria-current');
            }
            for (const panel of panels) panel.hidden = panel.dataset.profilePanel !== selected;
        };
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
