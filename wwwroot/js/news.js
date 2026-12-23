const bell = document.getElementById('bell');
const badge = bell.querySelector('b');
const box = document.getElementById('newsBox');
let seen = 0;
try { seen = Number(localStorage.getItem('newsSeen')) || 0; } catch { }

async function load() {
    const list = await (await fetch('/News/List')).json();
    box.replaceChildren(...list.map(n => {
        const item = document.createElement('div');
        item.style.cssText = 'padding:10px 4px;border-bottom:1px solid #e5edf7;overflow-wrap:anywhere';
        const time = document.createElement('small');
        time.style.cssText = 'display:block;color:#66758c';
        time.textContent = new Date(n.sentAt).toLocaleString('ar-EG', { hour: 'numeric', minute: '2-digit' });
        item.append(n.text, time);
        return item;
    }));
    if (!list.length) box.textContent = 'مفيش إشعارات لسه.';
    else {
        seen = list[0].id;
        try { localStorage.setItem('newsSeen', seen); } catch { }
    }
    badge.hidden = true;
}

function show(open) {
    box.hidden = !open;
    bell.setAttribute('aria-expanded', open);
    if (open) load().catch(() => box.textContent = 'مش قادر أجيب الإشعارات.');
}

bell.onclick = () => show(box.hidden);
document.addEventListener('click', e => {
    if (!bell.contains(e.target) && !box.contains(e.target)) show(false);
});

async function check() {
    try {
        if (!box.hidden) return await load();
        const { count } = await (await fetch(`/News/Count?after=${seen}`)).json();
        badge.textContent = count > 9 ? '9+' : count;
        badge.hidden = !count;
    } catch { }
}
check();
setInterval(check, 15000);
