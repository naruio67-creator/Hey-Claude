// The sound waves on Home: rings around the big button, and a see-through ribbon of long waves that runs right through it.
// They follow how loud you are and how loud Claude is, each told about ten times a second.
{
const c = document.getElementById('ripples'), g = c.getContext('2d'), root = document.documentElement, button = c.parentNode, area = document.getElementById('screens'), words = document.getElementById('state'), bars = button.querySelector('span');
const less = matchMedia('(prefers-reduced-motion:reduce)'), TAU = Math.PI * 2, sin = Math.sin;
let style = 'both', state = 'paused', raf = 0, nap = 0, last = 0, under = false; const PULSE = 1;   // under: another window lies on top. PULSE: seconds one pulse lasts
let R = 0, half = 0, up = 0, down = 0, room = 0, dpr = 1, thin = 1;   // the button's radius, how far the picture reaches from its middle, and how thin the lines are on a small button
let clock = 0, life = 0, force = 0, who = 0, pulses = [], turn = 0, air = 0, pace = 1, calm = 0;   // life: 0 paused, 1 listening. force: how loud right now. who: 0 you, 1 Claude. turn, air and pace: the slow breath, how full it is and how fast it moves. calm: seconds since the last sound
const nobody = () => !R || style === 'off' || under || document.hidden;   // nobody can see it: then nothing is drawn at all

// ---- how loud ----
const ear = () => ({ v: 0, at: 0, floor: .15, a: 0, b: 0 }), you = ear(), claude = ear();
const near = (a, b, dt, rise, fall) => a + (b - a) * (1 - Math.exp(-dt / (b > a ? rise : fall)));
const hear = (e, v) => {   // the hum of the room does not count: only what stands out from it
  e.floor += (v - e.floor) * (v < e.floor ? .4 : .006); e.v = Math.max(0, Math.min(1, (v - e.floor - .07) / (.95 - e.floor))) ** 1.5; e.at = performance.now(); if (e.v > .02) go(true);
};
const flow = (e, now, dt) => { if (now - e.at > 300) e.v = 0; e.a = near(e.a, e.v, dt, .03, .12);   // nothing told for 0.3 s: it is quiet
  e.b = near(e.b, e.a, dt, .035, .17); };   // smoothed twice, so ten values a second look like one flow

// ---- the last second and a half, so that sound can travel outwards from the button ----
const past = new Float32Array(128); let head = 0, rest = 0;
const remember = (from, to, dt) => { rest += dt * 80; const n = Math.floor(rest); rest -= n; for (let i = 1; i <= n; i++) { head = head + 1 & 127; past[head] = from + (to - from) * i / n; } };
const ago = s => { const i = Math.min(125, s * 80), k = i | 0; return past[head - k & 127] * (1 - i + k) + past[head - k - 1 & 127] * (i - k); };
const forget = () => { past.fill(0); force = 0; pulses = []; for (const e of [you, claude]) e.v = e.a = e.b = 0; lift(); };   // while nobody looked, time went on
let high = ''; const lift = () => { const w = style === 'off' || less.matches ? '' : (.83 * force ** .75).toFixed(3); if (w !== high) bars.style.setProperty('--w', high = w); };   // the three bars move with the waves, in the same pictures

// ---- colours, from the page ----
let mine, his, light, inside, bright;
const read = n => { g.fillStyle = '#808080'; g.fillStyle = getComputedStyle(root).getPropertyValue(n).trim(); const h = g.fillStyle; return [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16)); };
const mix = (a, b, k) => a.map((x, i) => x + (b[i] - x) * k), ink = (a, o) => 'rgb(' + a.map(Math.round).join(' ') + '/' + Math.max(0, Math.min(1, o)).toFixed(3) + ')';
const colours = () => { bright = root.dataset.theme === 'light'; mine = read('--acc'); his = bright ? mix(mine, read('--ground'), .45) : mix(mine, read('--ink'), .72); light = bright ? mix(mine, [255, 255, 255], .2) : mix(mine, read('--ink'), .22); inside = [255, 255, 255]; };

// ---- size ----
const measure = () => {
  R = button.offsetWidth / 2; if (!R) return;
  const b = button.getBoundingClientRect(), a = area.getBoundingClientRect(), x = b.left + b.width / 2, y = b.top + b.height / 2;
  half = Math.floor(style === 'around' ? Math.min(R * 1.7, x - a.left) : Math.min(x - a.left, a.left + area.clientWidth - x, Math.max(R * 4.8, 340)));
  up = Math.floor(Math.min(R * 1.66, y - a.top + area.scrollTop)); room = Math.max(10, words.getBoundingClientRect().top - y - R); down = Math.ceil(R + room); dpr = devicePixelRatio; thin = Math.min(1, .6 + .4 * R / 110);
  const w = Math.round(half * 2 * dpr), h = Math.round((up + down) * dpr); if (c.width !== w || c.height !== h) { c.width = w; c.height = h; }
  c.style.cssText = 'left:' + (R - half) + 'px;top:' + (R - up) + 'px;width:' + half * 2 + 'px;height:' + (up + down) + 'px';
};

// ---- the ribbon ----
// Its four strands are one and the same wave, each a little later than the one above it. So they flow side by side and never become a tangle.
// for each: where it crosses the button, how much later, how high, how strong, how thick
const STRANDS = [[-.27, -.75, .8, .5, 1.5], [-.09, -.25, 1, 1, 2.4], [.09, .25, .95, .8, 2], [.27, .75, .75, .45, 1.4]];
const late = x => Math.max(0, Math.abs(x) - R * .8) / 1100;   // the whole button answers at once, and from its edge the sound runs outwards
const strand = ([y0, lag, high], breath) => {
  const p = [], step = Math.max(7, R / 9); for (let x = -half; x < half + step; x += step) {
    const u = Math.min(1, Math.abs(x) / half), wide = (1 - u * u) ** .9, e = ago(late(x)) * (1 - .25 * u), a = x / R * TAU;
    p.push(x, R * (y0 * (.45 + .55 * wide) + wide * ((.05 + .02 * breath) * sin(a / 4.6 - clock * .7 + lag * 1.6 + 1) + (e > .01 ? e * high * (.4 * sin(a / 1.8 - clock * 2.6 + lag) + .13 * sin(a / .95 - clock * 3.7 + lag * 1.5 + 2)) : 0))));
  } return p;
};
const smooth = (path, p, back) => {   // a soft line through these points, from the left or from the right
  const n = p.length, at = i => back ? n - 2 - i : i; path.lineTo(p[at(0)], p[at(0) + 1]);
  for (let i = 2; i < n - 2; i += 2) { const j = at(i), k = at(i + 2); path.quadraticCurveTo(p[j], p[j + 1], (p[j] + p[k]) / 2, (p[j + 1] + p[k + 1]) / 2); } path.lineTo(p[at(n - 2)], p[at(n - 2) + 1]); return path;
};
const ribbon = (breath, faint, tint, shine) => {
  const all = STRANDS.map(s => strand(s, breath)), lines = all.map(p => smooth(new Path2D(), p)), body = smooth(smooth(new Path2D(), all[0]), all[3], true), out = g.createLinearGradient(-half, 0, half, 0), on = g.createLinearGradient(-R, 0, R, 0);
  for (let i = 0; i <= 12; i++) { const u = Math.abs(i / 6 - 1), e = ago(late(u * half)) * (1 - .25 * u); out.addColorStop(i / 12, ink(mix(tint, shine, e), Math.min(1, (1 - u) * 2.6) * (faint * .75 + e * .6))); }
  for (let i = 0; i <= 4; i++) on.addColorStop(i / 4, ink(inside, life * (bright ? .55 : 1) * (.3 + .4 * ago(late((i / 2 - 1) * R)))));
  const lay = colour => { g.fillStyle = g.strokeStyle = colour; g.globalAlpha = .16; g.fill(body); lines.forEach((l, i) => { g.globalAlpha = STRANDS[i][3]; g.lineWidth = STRANDS[i][4] * thin; g.stroke(l); }); g.globalAlpha = 1; };
  lay(out); if (life > .02) { g.save(); g.beginPath(); g.arc(0, 0, R, 0, TAU); g.clip(); lay(on); g.restore(); }   // on the button the same ribbon goes on in white
};

// ---- the rings ----
// for each: how far out, how strong, how thick. They all carry the same ripples, each a little later than the ring inside it, the way a sound spreads
const RINGS = [[.105, .9, 2.2], [.21, .6, 1.8], [.325, .36, 1.4]];
const ring = (gap, k, breath, fit) => {
  const p = new Path2D(), e = ago(.015 + k * .08), N = force > .02 ? 120 : 60, t = clock - k * .3; let px, py;
  for (let i = 0; i <= N + 1; i++) {
    const a = i / N * TAU, below = Math.max(0, sin(a)) ** 2, s = (.72 + .28 * sin(2 * a - t * .5 + 1)) * sin(12 * a - t * 2.8);
    const r = R * (1 + fit * (1 - .45 * below) * (gap + .01 * breath + e * (.035 + .045 * k) + (.003 + e * (.058 + .016 * k)) * s)), x = r * Math.cos(a), y = r * sin(a);
    if (i) { const mx = (px + x) / 2, my = (py + y) / 2; if (i === 1) p.moveTo(mx, my); else p.quadraticCurveTo(px, py, mx, my); } px = x; py = y;
  }
  p.closePath(); return p;
};
const rings = (n, breath, faint, tint, shine) => RINGS.slice(0, n).forEach(([gap, strong, thick], k) => {
  const e = ago(.015 + k * .08), col = mix(tint, shine, e), o = strong * (faint * .85 + e * .7), v = g.createConicGradient(-TAU / 4, 0, 0), side = n < 3 ? .3 : .9, low = k ? .35 * side : .9;
  for (const [at, m] of [[0, 1], [.13, 1], [.25, side], [.37, low], [.5, k ? 0 : .8], [.63, low], [.75, side], [.87, 1], [1, 1]]) v.addColorStop(at, ink(col, o * m));   // faint at the sides, where the ribbon comes out, and gone before the words
  g.strokeStyle = v; g.lineWidth = thick * thin * (1 + e * .3); g.stroke(ring(gap, k, breath, Math.max(.45, Math.min(1, (up - R - 3) / (R * .52)))));
});

// ---- the picture ----
const melt = y => { const m = g.createLinearGradient(0, y, 0, R + room * .95); m.addColorStop(0, 'rgb(0 0 0/0)'); m.addColorStop(1, 'rgb(0 0 0/1)'); g.globalCompositeOperation = 'destination-out'; g.fillStyle = m; g.fillRect(-half, y, half * 2, down); g.globalCompositeOperation = 'source-over'; };   // nothing ever reaches the words
const clean = () => { g.setTransform(dpr, 0, 0, dpr, half * dpr, up * dpr); g.clearRect(-half, -up, half * 2, up + down); g.lineCap = g.lineJoin = 'round'; };
const pulse = (k, shine) => {   // "Hey Claude": one ring that runs outwards, with a soft light behind it
  const far = R * (1.02 + (Math.min(1.62, up / R) - 1.04) * (1 - (1 - k) ** 2.2)), o = (1 - k) ** 1.3, w = g.createRadialGradient(0, 0, R * .9, 0, 0, far); w.addColorStop(0, ink(shine, 0)); w.addColorStop(1, ink(shine, o * .3));
  g.beginPath(); g.arc(0, 0, far, 0, TAU); g.strokeStyle = ink(shine, o); g.lineWidth = 1 + 3 * (1 - k); g.stroke(); g.arc(0, 0, R, 0, TAU, true); g.fillStyle = w; g.fill();
};
const paint = () => {
  const breath = life * air, tint = mix(mine, his, who), shine = mix(light, his, who), faint = .42 + .3 * life + .06 * breath; clean();
  if (pulses.length) { for (const p of pulses) pulse(p / PULSE, shine); melt(R * .1); }
  if (style !== 'across') rings(style === 'both' ? 2 : 3, breath, faint, tint, shine);   // with the ribbon, two rings are enough
  if (style !== 'around') ribbon(breath, faint, tint, shine);
  if (force > .02) melt(R + room * .5);
};

// for people who asked Windows for less motion: a soft light round the button that follows the loudness, and nothing moves
let lit = -1; const glow = () => {
  lit = force; clean(); const far = Math.min(R * 1.62, up), v = g.createRadialGradient(0, 0, R, 0, 0, far), col = mix(mix(mine, his, who), light, .3), o = .1 + .14 * life + .44 * force;
  for (let i = 0; i <= 4; i++) v.addColorStop(i / 4, ink(col, o * (1 - i / 4) ** 2)); g.fillStyle = v; g.beginPath(); g.arc(0, 0, far, 0, TAU); g.arc(0, 0, R, 0, TAU, true); g.fill(); melt(R * .3);
};

// ---- when to draw: every frame while there is sound (half of them while you work or play in another window), a few times a second while it only breathes, and not at all after 20 seconds of silence or when nobody can see it ----
const draw = now => {
  raf = 0; if (nobody()) return;
  let dt = (now - last) / 1000; if (dt < (document.hasFocus() ? .012 : .028)) { raf = requestAnimationFrame(draw); return; } last = now; dt = Math.min(dt, .65); const s = Math.min(dt, .034);   // after a nap the slow breath catches up, but a sound starts from its beginning
  flow(you, now, s); flow(claude, now, s); const before = force; force = Math.max(you.b, claude.b * .85, pulses.length ? .5 * sin(Math.min(1, pulses.at(-1) / .55) * Math.PI) ** 2 : 0); remember(before, force, s);
  life = near(life, state === 'paused' ? 0 : 1, dt, .25, .5); if (Math.max(you.b, claude.b) > .03) who = near(who, claude.b > you.b ? 1 : 0, dt, .12, .12); else if (state !== 'talking') who = near(who, 0, dt, .3, .3);
  turn = (turn + dt * TAU / 6.4) % TAU; air = -Math.cos(turn); pace = .1 + .9 * sin(turn) ** 2; calm = force > .02 ? 0 : calm + dt; clock += dt * life * (.26 * pace + 1.9 * force);   // in, a short rest, out, a short rest
  pulses = pulses.map(p => p + s).filter(p => p < PULSE); if (devicePixelRatio !== dpr) measure();
  const busy = force > .02 || you.v > .02 || claude.v > .02 || pulses.length || life > .02 && life < .98;
  if (less.matches) { if (Math.abs(force - lit) > .006 || busy) glow(); if (busy) go(true); } else { paint(); lift(); if (busy || calm < 20 || pace > .16) go(busy); }
};
const go = fast => {
  if (raf || nobody()) return; if (nap) { if (!fast) return; clearTimeout(nap); nap = 0; }
  if (fast) raf = requestAnimationFrame(draw); else if (life > .01) nap = setTimeout(() => { nap = 0; raf = requestAnimationFrame(draw); }, Math.min(600, 190 / pace));
};

const fresh = () => { colours(); measure(); if (nobody()) return; less.matches ? glow() : paint(); go(true); };   // painted at once, so it never blinks while the window changes its size
const looked = () => { if (nobody()) forget(); else go(true); };
new ResizeObserver(fresh).observe(button); addEventListener('resize', fresh); less.onchange = fresh; new MutationObserver(fresh).observe(root, { attributes: true, attributeFilter: ['data-theme', 'data-wear'] }); document.addEventListener('visibilitychange', looked);
window.waves = {
  level: v => hear(you, v), claude: v => hear(claude, v),
  state: s => { calm = 0; if (s === 'heard') { pulses.push(0); if (state === 'paused') state = 'listening'; } else state = s; go(true); },
  style: s => { style = s; root.dataset.waves = s; c.hidden = s === 'off'; lift(); fresh(); },
  covered: on => { under = on; looked(); }   // another window lies right on top of this one
};
}
