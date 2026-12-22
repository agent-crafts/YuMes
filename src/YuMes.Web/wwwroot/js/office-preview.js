(() => {
    const personDialog=document.getElementById('office-person-dialog');
    const context=document.getElementById('office-context');
    const roster=[...document.querySelectorAll('[data-office-person]')];
    if(!personDialog||!context)return;
    let opener, contextOpener;
    function showPerson(button,source){
        opener=source;
        for(const field of ['name','role','discipline','status','task'])document.getElementById('office-person-'+field).textContent=button.dataset[field];
        personDialog.showModal();
    }
    roster.forEach(button=>button.addEventListener('click',()=>showPerson(button,button.offsetParent?button:document.querySelector('[data-camera="reset"]'))));
    personDialog.addEventListener('close',()=>opener?.focus());
    document.querySelectorAll('[data-office-panel]').forEach(button=>button.addEventListener('click',()=>{
        contextOpener=button;
        const type=button.dataset.officePanel;
        document.getElementById('office-context-title').textContent=button.dataset.panelTitle || type;
        context.querySelectorAll('[data-context]').forEach(section=>section.hidden=section.dataset.context!==type);
        context.showModal();
    }));
    context.addEventListener('close',()=>{contextOpener?.focus();});
})();

// Fullscreen the office panel, keeping its camera controls and header available.
(() => {
    const panel = document.getElementById('office-living-panel');
    const toggle = document.getElementById('office-fullscreen-toggle');
    const message = document.getElementById('office-fullscreen-message');
    if (!panel || !toggle || !document.fullscreenEnabled || !panel.requestFullscreen) return;
    toggle.hidden = false;
    const sync = () => {
        const active = document.fullscreenElement === panel;
        const label = active ? 'Exit fullscreen' : 'Enter fullscreen';
        toggle.setAttribute('aria-label', label);
        toggle.setAttribute('aria-pressed', String(active));
        toggle.title = label;
        toggle.querySelector('path').setAttribute('d', active ? 'M3 8h5V3 M21 8h-5V3 M16 21v-5h5 M8 21v-5H3' : 'M8 3H3v5 M16 3h5v5 M21 16v5h-5 M3 16v5h5');
    };
    document.addEventListener('fullscreenchange', sync);
    toggle.addEventListener('click', async () => {
        message.hidden = true;
        try {
            if (document.fullscreenElement === panel) await document.exitFullscreen();
            else await panel.requestFullscreen();
        } catch {
            message.textContent = 'Fullscreen is unavailable in this browser.';
            message.hidden = false;
        }
    });
})();

(() => {
    const menu=document.querySelector('.office-camera-menu');
    const heading=document.querySelector('.office-living-heading');
    if(!menu||!heading)return;
    let wide;
    new ResizeObserver(([entry])=>{const next=entry.contentRect.width>=720;if(next!==wide){wide=next;menu.open=wide;}}).observe(heading);
})();
