// One theme for everything: this window, the typing pop-up and the meter. Without one it is the app's own purple, which follows dark and light.
{
const $ = id => document.getElementById(id), root = document.documentElement, hc = window.heyApp, set = hc.set, hey = window.hey, OWN = 'Hey Claude';
const all = window.THEMES, worn = () => set.wear ? all.find(t => t.n === set.wear) : null, still = matchMedia('(prefers-reduced-motion:reduce)');
const hex = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16)), mix = (a, b, k) => '#' + hex(a).map((x, i) => Math.round(x + (hex(b)[i] - x) * k).toString(16).padStart(2, '0')).join('');
const vars = t => Object.fromEntries(t.v.split(' ').map((c, i) => [window.THEME_VARS[i], '#' + c]));

// ---- behind the window: the walls and a large faint sign, which stand still, and in front of them what moves ----
const back = $('wall'), c = $('scene'), g = c.getContext('2d'), power = $('power'), words = $('state'); let scene = null, raf = 0, last = 0, under = false, swift = false, W = 0, H = 0, d = 1, looked = 0, goal = null, hush = null;
const seen = () => scene && !document.hidden && !under, moves = () => !still.matches && set.move !== false;
const build = () => {
  const t = worn(), w = innerWidth, h = innerHeight; scene = null; back.hidden = c.hidden = !t; if (!t || !w || !h) return;
  d = Math.min(devicePixelRatio, 2, Math.sqrt(3.7e6 / (w * h))); W = back.width = c.width = Math.round(w * d); H = back.height = c.height = Math.round(h * d);   // never more dots than a full HD screen at 130 % has: on a 4K screen it is drawn a little coarser, which nobody sees behind the cards
  const unit = d * Math.max(1.7, Math.min(3, Math.sqrt(w * h) / 420)), q = back.getContext('2d'); Scene.texture(q, t, W, H, unit * .9, 1.1);
  if (t.g.length) { const r = Math.min(W * .42, H * .36), s = new OffscreenCanvas(Math.ceil(r * 2.2), Math.ceil(r * 2.2)); Scene.sign(s.getContext('2d'), { ...t, c: [t.c[0], t.c[1], t.c[2], t.c[3], t.c[3], t.c[3]] }, r * 1.1, r * 1.1, r, mix(t.c[0], t.c[1], .5)); q.globalAlpha = t.l ? .075 : .06; q.drawImage(s, W - r * 2.25, H - r * 2.2); q.globalAlpha = 1; }
  goal = null; scene = new Scene(t, { unit, size: 1.45, fast: 1.7, many: Math.max(1, Math.min(2.2, Math.sqrt(w * h / 330000))), dial: [W * .6, H * .4] }); swift = /streak|laser|bolt|pulse/.test(t.m); looked = 0;
};
const look = () => { // what circles or spreads has its middle in the big button, and nothing busy runs right behind the words under it
  const b = power.getBoundingClientRect(); hush = null; if (!b.width) return; const p = [(b.left + b.width / 2) * d, (b.top + b.height / 2) * d]; if (!goal) scene.dial = p; goal = p;
  const w = words.parentNode.getBoundingClientRect(); hush = [(w.left + w.width / 2) * d, (w.top + w.height / 2) * d, Math.min(w.width * .62, 330) * d, w.height * .85 * d];
};
const paint = now => {
  if (now - looked > 400 || !looked) { looked = now || 1; look(); } if (goal) scene.dial = scene.dial.map((x, i) => x + (goal[i] - x) * .08);
  g.clearRect(0, 0, W, H); g.globalAlpha = 1; scene.draw(g, W, H, now / 1000 + 40);
  if (hush) { const [x, y, a, b] = hush; g.save(); g.globalCompositeOperation = 'destination-out'; g.translate(x, y); g.scale(a, b); const s = g.createRadialGradient(0, 0, 0, 0, 0, 1); s.addColorStop(0, '#000b'); s.addColorStop(.55, '#0009'); s.addColorStop(1, '#0000'); g.fillStyle = s; g.fillRect(-1, -1, 2, 2); g.restore(); }
};
const loop = now => { raf = 0; if (!seen() || !moves()) return; if (now - last >= (document.hasFocus() ? swift ? 15 : 30 : swift ? 30 : 45)) { last = now; paint(now); } raf = requestAnimationFrame(loop); };   // slower while you work in another window
const go = () => { if (seen()) { paint(performance.now()); if (!raf && moves()) raf = requestAnimationFrame(loop); } };
let wide = 0; addEventListener('resize', () => { clearTimeout(wide); wide = setTimeout(() => { build(); go(); }, 120); }); document.addEventListener('visibilitychange', go); still.onchange = () => { hc.tell(drift()); go(); };

// ---- putting it on: the window's colours, the pop-up's and the meter's ----
const light = () => root.dataset.theme === 'light';
const lum = c => { const [r, g, b] = hex(c).map(x => (x /= 255) <= .03928 ? x / 12.92 : ((x + .055) / 1.055) ** 2.4); return .2126 * r + .7152 * g + .0722 * b; }, apart = (a, b) => (Math.max(lum(a), lum(b)) + .05) / (Math.min(lum(a), lum(b)) + .05);
const popup = () => { // the pop-up knows its colours by their places in this line. It is see-through, so its background is made as dark (or as light) as the words need over a white (or black) window
  const t = worn(); if (!t) return 'paint none'; const v = vars(t); let k = v.glass; for (let i = 0; i < 14 && apart(v.said, mix(t.l ? '#000000' : '#ffffff', k, .7)) < 4.6; i++) k = mix(k, t.l ? '#ffffff' : '#000000', .1); return 'paint ' + [k, v.edge, v.acc, v.ink, v.dusk, v.dusk, mix(k, v.ink, .16), v.said, v.soft, v.acc, t.l ? '#ffffff' : mix(k, v.ink, .1), t.l ? mix(k, '#ffffff', .4) : mix(k, '#000000', .16), mix(k, v.ink, .26), v.sel, v.ink, v.dusk, mix(v.dusk, k, .2), v.deep, mix(v.acc, k, .35), mix(k, t.l ? t.c[1] : mix(k, '#000000', .5), t.l ? .2 : .72)].map(x => x.slice(1)).join(' ');
};
const drift = () => { // and what moves in it: the petals, stars or rain of the theme, with their outlines
  const t = worn(), l = t && moves() ? t.m.split(';').map(x => x.trim()).filter(x => /^(fall|rise|twinkle|streak) /.test(x)).slice(0, 3) : []; if (!l.length) return 'drift none';
  const forms = [...new Set(l.map(x => (/ s=(\w+)/.exec(x) || [])[1]).filter(s => window.SHAPES[s]))]; return 'drift ' + t.c.slice(2).map(c => c.slice(1)).join() + ' ' + l.join(';') + (forms.length ? ' # ' + forms.map(s => s + ':' + window.SHAPES[s].find(p => !p[0])[1].replace(/ /g, '_')).join(' ') : '');
};
const meterName = () => set.wear || (light() ? OWN + ' Light' : OWN), tellMeter = () => { if (window.meter?.on()) hey.call('meter-tell', 'theme ' + meterName()); };
const put = () => {
  const t = worn(), v = t && vars(t); for (const k of window.THEME_VARS) v ? root.style.setProperty('--' + k, k === 'glass' ? hex(v[k]).join(' ') : v[k]) : root.style.removeProperty('--' + k);
  if (t) { root.style.setProperty('--top', t.c[0]); root.style.setProperty('--low', t.c[1]); } root.toggleAttribute('data-worn', !!t); root.dataset.wear = t ? t.n : ''; $('themeNow').textContent = $('mTheme').textContent = t ? t.n : OWN; $('plain').hidden = !!t;
  hey.call('theme', set.theme, v ? v.ground : '', t ? !!t.l : null); hc.tell(popup()); hc.tell(drift()); tellMeter(); build(); go(); mark();
};
const wear = name => { set.wear = all.some(t => t.n === name) ? name : ''; hc.keep(); hc.theme(); };

// ---- the page with all of them ----
const GROUPS = ['All', 'Battle', 'Space', 'Magic', 'TV', 'Anime', 'Warhammer'], own = { n: OWN, s: '', a: 'Calm purple, dark or light', l: 0, c: ['#33204d', '#1f1230', '#ffffff', '#cda3f5', '#b98be8', '#efe3fb'], g: [], x: '', m: 'wave n=4 m=8 l=130 v=.5 t=1.3 a=.45 c=1 y=.62 g=7', shapes: {} };
const cards = new Map(), pages = $('themeCards'), near = new IntersectionObserver(l => { for (const e of l) if (e.isIntersecting) { near.unobserve(e.target); cards.get(e.target).draw(9); } }, { root: $('screens'), rootMargin: '300px' });
const make = t => {
  const b = document.createElement('button'), p = document.createElement('canvas'), n = document.createElement('span'), a = document.createElement('small'); b.className = 'tcard'; b.dataset.set = t.s; n.textContent = t.n; a.textContent = t.a; b.append(p, n, a); const accent = t.v ? vars(t).acc : t.c[3]; b.style.cssText = `--a:${accent};--i:${t.c[2]};background:linear-gradient(${t.c[0]},${t.c[1]})`;
  let s = null, run = 0; const draw = time => {
    const w = p.clientWidth || 200, h = p.clientHeight || 124, d = Math.min(2, devicePixelRatio || 1), q = p.getContext('2d'); if (!s || p.width !== Math.round(w * d)) { p.width = Math.round(w * d); p.height = Math.round(h * d); s = new Scene(t, { unit: d * 1.15, size: 1.1, many: .9, fast: 1.1, dial: [38 * d, 38 * d] }); }
    q.clearRect(0, 0, p.width, p.height); Scene.texture(q, t, p.width, p.height, d * 1.1); s.draw(q, p.width, p.height, time); const f = q.createLinearGradient(0, p.height * .4, 0, p.height * .82); f.addColorStop(0, t.c[1] + '00'); f.addColorStop(1, t.c[1] + (t.l ? 'd8' : 'c4')); q.fillStyle = f; q.fillRect(0, 0, p.width, p.height); q.save(); q.scale(d, d); q.lineWidth = 4; q.lineCap = 'round'; q.strokeStyle = t.c[2] + '30'; q.beginPath(); q.arc(38, 38, 24, 0, 7); q.stroke(); q.strokeStyle = accent; q.beginPath(); q.arc(38, 38, 24, -Math.PI / 2, 2.3); q.stroke();
    if (t.g.length) Scene.sign(q, t, 38, 38, 15.5); else { q.lineWidth = 4.2; q.strokeStyle = accent; for (const [x, r] of [[-8, 8], [0, 2], [8, 8]]) { q.beginPath(); q.moveTo(38 + x, 38 - r); q.lineTo(38 + x, 38 + r); q.stroke(); } } q.restore();
  };
  const play = () => { if (!run || !b.isConnected) return; draw(9 + performance.now() / 1000 - from); run = setTimeout(() => requestAnimationFrame(play), 24); }; let from = 0;
  b.onpointerenter = b.onfocus = () => { if (run || still.matches) return; from = performance.now() / 1000; run = 1; play(); }; b.onpointerleave = b.onblur = () => { clearTimeout(run); run = 0; };
  b.onclick = () => wear(t.n); cards.set(b, { t, draw }); near.observe(b); return b;
};
const mark = () => { for (const [b, { t }] of cards) b.setAttribute('aria-pressed', String(t.n === (set.wear || OWN))); };
const group = name => { $('fanNote').hidden = !/All|Anime|Warhammer/.test(name); for (const b of $('themeGroups').children) b.setAttribute('aria-pressed', String(b.textContent === name)); for (const [b, { t }] of cards) b.hidden = name !== 'All' && t.s !== name; };
const page = () => { if (cards.size) return; pages.append(make(own), ...all.map(make)); for (const n of GROUPS) { const b = document.createElement('button'); b.textContent = n; b.onclick = () => group(n); $('themeGroups').append(b); } group('All'); mark(); };
new MutationObserver(() => { if (!$('themes').hidden) page(); }).observe($('themes'), { attributes: true, attributeFilter: ['hidden'] });
$('lucky').onclick = () => { const rest = [...cards].filter(([b, { t }]) => !b.hidden && t.n !== (set.wear || OWN)); if (rest.length) { const [b, { t }] = rest[Math.floor(Math.random() * rest.length)]; wear(t.n); b.scrollIntoView({ block: 'center', behavior: still.matches ? 'auto' : 'smooth' }); } };

// ---- a new one every few hours ----
const next = () => { if (!set.turn || hc.talking()) return; if (!set.turnAt) { set.turnAt = Date.now(); hc.keep(); } if (Date.now() - set.turnAt < set.turn * 36e5) return; set.turnAt = Date.now(); const i = all.findIndex(t => t.n === set.wear); wear(all[(i + 1 + Math.floor(Math.random() * (all.length - 1))) % all.length].n); };
const TURNS = [1, 3, 6, 12, 24]; $('turn').value = String(set.turn || 0); $('turn').onchange = e => { set.turn = +e.target.value; set.turnAt = Date.now(); hc.keep(); }; setInterval(next, 60000);
$('moving').checked = set.move !== false; $('moving').onchange = e => { set.move = e.target.checked; hc.keep(); hey.call('meter-tell', 'animate ' + (set.move ? 'on' : 'off')); hc.tell(drift()); go(); };

if (set.wear && !worn()) set.wear = '';   // a theme that is no longer there
let met = false;   // met: the meter has said what it wears since it was switched on
window.wear = {
  put, covered: on => { under = on; go(); }, popup, orders: () => [popup(), drift()],
  // The meter says which theme it wears. The window leads and the meter follows, except once: a theme that the meter had before the two belonged together is taken over.
  meter: (name, turns, moves) => {
    if (!name) { met = false; return; } if (turns) { if (!set.turn) { set.turn = TURNS.reduce((a, b) => Math.abs(b - turns) < Math.abs(a - turns) ? b : a); set.turnAt = Date.now(); hc.keep(); $('turn').value = String(set.turn); } hey.call('meter-tell', 'turn off'); }
    if (moves !== (set.move !== false)) { if (met || set.wear === undefined) { set.move = $('moving').checked = moves; hc.keep(); hc.tell(drift()); go(); } else hey.call('meter-tell', 'animate ' + (set.move === false ? 'off' : 'on')); } met = true;   // its own menu can switch the movement too
    if (set.wear === undefined) { if (!name.startsWith(OWN)) return wear(name); set.wear = ''; hc.keep(); }
    if (name !== meterName()) tellMeter();
  }
};
put(); { const l = window.meter?.look(); if (l?.theme) window.wear.meter(l.theme, l.turn, l.animate !== false); }
}
