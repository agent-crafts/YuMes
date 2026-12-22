(() => {
    const page = document.querySelector('.td-page');
    if (!page) return;
    const canvas = page.querySelector('.td-canvas');
    const tree = page.querySelector('.td-tree');
    const output = page.querySelector('.td-zoom');
    const branches = [...page.querySelectorAll('[data-td-branch]')];
    const activeBranches = () => branches.filter(button => tree.contains(button));
    const baseScale = 1.056;
    let zoom = 1;
    const ns = 'http://www.w3.org/2000/svg';
    const edges = document.createElementNS(ns, 'svg');
    edges.classList.add('td-edges');
    edges.setAttribute('aria-hidden', 'true');
    tree.prepend(edges);
    tree.classList.add('td-node-canvas');
    let frame = 0;
    function scheduleEdges() {
        if (!frame) frame = requestAnimationFrame(drawEdges);
    }
    function drawEdges() {
        frame = 0;
        const bounds = tree.getBoundingClientRect();
        const scale = bounds.width / tree.offsetWidth || zoom * baseScale;
        edges.setAttribute('width', String(tree.offsetWidth));
        edges.setAttribute('height', String(tree.offsetHeight));
        edges.setAttribute('viewBox', '0 0 ' + tree.offsetWidth + ' ' + tree.offsetHeight);
        edges.replaceChildren();
        function point(element, side) {
            const r = element.getBoundingClientRect();
            return { x: ((side === 'left' ? r.left : (r.left + r.right) / 2) - bounds.left) / scale,
                y: ((side === 'bottom' ? r.bottom : side === 'left' ? (r.top + r.bottom) / 2 : r.top) - bounds.top) / scale };
        }
        function connect(from, to, side) {
            if (!from?.getClientRects().length || !to?.getClientRects().length) return;
            const a = point(from, 'bottom'), b = point(to, side);
            const path = document.createElementNS(ns, 'path');
            const mid = (a.y + b.y) / 2;
            if (side === 'left') {
                const x = b.x - 10, y = a.y + 7;
                path.setAttribute('d', 'M '+a.x+' '+a.y+' V '+y+' H '+x+' V '+b.y+' H '+b.x);
            } else {
                path.setAttribute('d', 'M '+a.x+' '+a.y+' C '+a.x+' '+mid+' '+b.x+' '+mid+' '+b.x+' '+b.y);
            }
            edges.append(path);
        }
        tree.querySelectorAll('.td-org-children').forEach(group => {
            const parent = group.parentElement;
            const manager = parent.querySelector(':scope > .td-member-card, :scope > .td-root');
            group.querySelectorAll(':scope > .td-org-member > .td-member-card').forEach(card => connect(manager, card, 'top'));
        });
    }
    const observer = new ResizeObserver(scheduleEdges);
    observer.observe(tree);
    observer.observe(canvas);
    tree.querySelectorAll('.td-member-card, .td-discipline, .td-root').forEach(node => observer.observe(node));
    window.addEventListener('resize', scheduleEdges);
    setZoom(zoom);
    async function revealChart() {
        try {
            await document.fonts?.ready;
            if (frame) cancelAnimationFrame(frame);
            drawEdges();
        } finally {
            tree.removeAttribute('data-chart-pending');
        }
    }
    revealChart();
    function setExpanded(button, expanded) {
        button.setAttribute('aria-expanded', String(expanded));
        document.getElementById(button.getAttribute('aria-controls')).hidden = !expanded;
        scheduleEdges();
    }
    function setZoom(value) {
        zoom = Math.min(1.5, Math.max(0.35, value));
        tree.style.zoom = String(zoom * baseScale);
        output.textContent = Math.round(zoom * 100) + '%';
        scheduleEdges();
    }
    branches.forEach(button => button.addEventListener('click', () => {
        setExpanded(button, button.getAttribute('aria-expanded') !== 'true');
    }));
    page.querySelectorAll('[data-td-action]').forEach(button => button.addEventListener('click', () => {
        switch (button.dataset.tdAction) {
            case 'expand': activeBranches().forEach(branch => setExpanded(branch, true)); break;
            case 'collapse': activeBranches().forEach(branch => setExpanded(branch, false)); break;
            case 'in': setZoom(zoom + 0.1); break;
            case 'out': setZoom(zoom - 0.1); break;
            case 'fit':
                setZoom(1);
                setZoom(Math.min(1, canvas.clientWidth / (tree.scrollWidth * baseScale)));
                canvas.scrollLeft = 0;
                canvas.scrollTop = 0;
                break;
        }
    }));
})();
