const el = document.getElementById('map');
const msg = document.getElementById('msg');
const places = JSON.parse(el.dataset.places);
const venue = JSON.parse(el.dataset.venue);
const icons = { toilet: '🚻', canteen: '🍴', hall: '🎤', pool: '🏊', gate: '🚪' };
const map = L.map(el, { crs: L.CRS.Simple, zoomControl: false, attributionControl: false, minZoom: -3, zoomSnap: 0.25 });

// شبكة الممرات: النقط القريبة من بعض بتتحسب تقاطع واحد
const nodes = [], links = [];
const node = ([x, y]) => {
    let i = nodes.findIndex(n => Math.hypot(n.x - x, n.y - y) < 1);
    if (i < 0) { i = nodes.push({ x, y }) - 1; links.push([]); }
    return i;
};
venue.paths.forEach(path => path.map(node).forEach((n, i, all) => {
    if (i) { links[n].push(all[i - 1]); links[all[i - 1]].push(n); }
}));

function start(w, h, url) {
    const ll = p => L.latLng(h * (1 - p.y / 100), w * p.x / 100);
    const px = (a, b) => Math.hypot((a.x - b.x) * w / 100, (a.y - b.y) * h / 100);
    const bounds = [[0, 0], [h, w]];
    L.imageOverlay(url, bounds).addTo(map);
    map.fitBounds(bounds);

    // Dijkstra: أقصر طريق على الممرات
    function route(from, to) {
        const straight = { points: [from, to], length: px(from, to), straight: true };
        if (!nodes.length) return straight;
        const closest = p => nodes.reduce((best, n, i) => px(p, n) < px(p, nodes[best]) ? i : best, 0);
        const first = closest(from), last = closest(to);
        const cost = nodes.map(() => Infinity), prev = [], open = new Set(nodes.keys());
        cost[first] = 0;
        while (open.size) {
            const u = [...open].reduce((a, b) => cost[b] < cost[a] ? b : a);
            open.delete(u);
            if (u === last || cost[u] === Infinity) break;
            for (const v of links[u]) {
                const c = cost[u] + px(nodes[u], nodes[v]);
                if (c < cost[v]) { cost[v] = c; prev[v] = u; }
            }
        }
        if (cost[last] === Infinity) return straight;
        const points = [to];
        for (let i = last; i !== undefined; i = prev[i]) points.unshift(nodes[i]);
        points.unshift(from);
        return { points, length: px(from, nodes[first]) + cost[last] + px(nodes[last], to) };
    }

    let me, pin, pending, target;
    const line = L.polyline([], { color: '#e5484d', weight: 6, dashArray: '10 8' }).addTo(map);

    function go(place) {
        if (!me) { pending = () => go(place); msg.textContent = 'دوس على مكانك الأول'; return; }
        target = place;
        const r = route(me, place);
        line.setLatLngs(r.points.map(ll));
        map.fitBounds(line.getBounds(), { padding: [60, 60], maxZoom: 1 });
        let text = '📍 ' + place.name;
        if (venue.width) {
            const meters = Math.round(r.length * venue.width / w);
            text += ` — حوالي ${meters} متر (${Math.max(1, Math.round(meters / 70))} دقيقة)`;
        }
        msg.textContent = r.straight ? text + ' (اتجاه تقريبي)' : text;
    }
    function nearest(type) {
        if (!me) { pending = () => nearest(type); msg.textContent = 'دوس على مكانك الأول'; return; }
        const list = places.filter(p => p.type === type).sort((a, b) => route(me, a).length - route(me, b).length);
        if (list.length) go(list[0]); else msg.textContent = 'مفيش مكان من النوع ده على الخريطة';
    }
    function here(p) {
        me = p;
        pin ??= L.circleMarker(ll(p), { radius: 9, color: '#fff', fillColor: '#1d4f91', fillOpacity: 1 }).addTo(map);
        pin.setLatLng(ll(p));
        msg.textContent = '';
        const next = pending;
        pending = null;
        if (next) next(); else if (target) go(target);
    }

    places.forEach(p => L.marker(ll(p), {
        title: p.name,
        icon: L.divIcon({ className: '', html: `<div class="pin ${p.type}">${icons[p.type]}</div>`, iconSize: [40, 40] })
    }).on('click', () => go(p)).addTo(map));

    map.on('click', e => here({ x: e.latlng.lng / w * 100, y: (1 - e.latlng.lat / h) * 100 }));
    // QR في المكان: /Map?at=رقم_المكان
    const at = places.find(p => p.id == new URLSearchParams(location.search).get('at'));
    if (at) here(at);

    document.querySelectorAll('[data-near]').forEach(b => b.onclick = () => nearest(b.dataset.near));
    document.getElementById('me').onclick = () => me ? map.panTo(ll(me)) : msg.textContent = 'دوس على مكانك في الخريطة';
    document.getElementById('in').onclick = () => map.zoomIn();
    document.getElementById('out').onclick = () => map.zoomOut();
    document.getElementById('fit').onclick = () => map.fitBounds(bounds);

    const all = L.layerGroup(venue.paths.map(p => L.polyline(p.map(([x, y]) => ll({ x, y })), { color: '#7ac52c', weight: 5 })));
    document.getElementById('paths').onclick = () => map.hasLayer(all) ? all.remove() : all.addTo(map);

    // مسار الفريق: خط بين كل محطة والتانية ورقم على كل محطة
    const stops = JSON.parse(el.dataset.journey)
        .map(s => ({ ...s, at: places.find(p => p.id === s.place) }))
        .filter(s => s.at);
    const mine = L.featureGroup();
    stops.forEach((s, i) => {
        if (i) L.polyline(route(stops[i - 1].at, s.at).points.map(ll), { color: '#8b5cf6', weight: 5 }).addTo(mine);
        L.marker(ll(s.at), {
            icon: L.divIcon({
                className: '', iconSize: [24, 24], iconAnchor: [-8, 28 + (i % 3) * 4],
                html: `<div style="width:24px;height:24px;border-radius:50%;background:#8b5cf6;color:#fff;font-weight:800;text-align:center;line-height:24px">${i + 1}</div>`
            })
        }).bindPopup(document.createTextNode(`${i + 1}. ${s.title} - ${s.at.name}`)).addTo(mine);
    });
    const showMine = () => {
        mine.addTo(map);
        map.fitBounds(mine.getBounds(), { padding: [50, 50], maxZoom: 1 });
        msg.textContent = 'مسار فريقك: امشي بالأرقام';
    };
    document.getElementById('mine').onclick = () => {
        if (!stops.length) msg.textContent = 'مسار فريقك لسه ما اتحطش على الخريطة';
        else if (map.hasLayer(mine)) mine.remove();
        else showMine();
    };
    if (stops.length && !at) showMine();

    const q = document.getElementById('q');
    document.getElementById('searchBtn').onclick = () => { q.hidden = !q.hidden; q.value = ''; q.focus(); };
    q.onchange = () => {
        const found = places.find(p => p.name.includes(q.value.trim()));
        q.hidden = true;
        if (found) go(found); else msg.textContent = 'المكان ده مش على الخريطة';
    };
}

const img = new Image();
img.onload = () => start(img.naturalWidth, img.naturalHeight, img.src);
img.onerror = () => msg.textContent = 'صورة المكان مش موجودة';
img.src = el.dataset.image;
