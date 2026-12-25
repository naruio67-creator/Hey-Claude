// The sound waves on Home: rings around the big button, and long strands that run through it.
// They follow how loud you are and how loud Claude is, each told about ten times a second.
{
const c = document.getElementById('ripples'), g = c.getContext('2d'), root = document.documentElement, button = c.parentNode, area = document.getElementById('screens'), words = document.getElementById('state');
const less = matchMedia('(prefers-reduced-motion:reduce)'), TAU = Math.PI * 2, sin = Math.sin;
let style = 'both', state = 'paused', raf = 0, nap = 0, last = 0; const PULSE = 1;   // seconds one pulse lasts
let R = 0, half = 0, up = 0, down = 0, room = 0, dpr = 1;            // the button's radius, and how far the picture reaches from its middle
let clock = 0, life = 0, force = 0, who = 0, pulses = [], air = 0, pace = 1;   // life: 0 paused, 1 listening. force: how loud right now. who: 0 you, 1 Claude. air and pace: the slow breath, and how fast it moves right now

// ---- how loud ----
const ear = () => ({ v: 0, at: 0, floor: .15, a: 0, b: 0 }), you = ear(), claude = ear();
const near = (a, b, dt, rise, fall) => a + (b - a) * (1 - Math.exp(-dt / (b > a ? rise : fall)));
const hear = (e, v) => {   // the hum of the room does not count: only what stands out from it
  e.floor += (v - e.floor) * (v < e.floor ? .4 : .006); e.v = Math.max(0, Math.min(1, (v - e.floor - .07) / (.95 - e.floor))) ** 1.5; e.at = performance.now(); if (e.v > .02) go(true);
};
const flow = (e, now, dt) => { e.a = near(e.a, now - e.at > 300 ? 0 : e.v, dt, .03, .12); e.b = near(e.b, e.a, dt, .035, .17); };   // smoothed twice, so ten values a second look like one flow

// ---- the last second and a half, so that sound can travel outwards from the button ----
const past = new Float32Array(128); let head = 0, rest = 0;
const remember = (from, to, dt) => { rest += dt * 80; const n = Math.floor(rest); rest -= n; for (let i = 1; i <= n; i++) { head = head + 1 & 127; past[head] = from + (to - from) * i / n; } };
const ago = s => { const i = Math.min(125, s * 80), k = i | 0; return past[head - k & 127] * (1 - i + k) + past[head - k - 1 & 127] * (i - k); };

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
  up = Math.floor(Math.min(R * 1.66, y - a.top)); room = Math.max(10, words.getBoundingClientRect().top - y - R); down = Math.ceil(R + room); dpr = devicePixelRatio;
  c.width = Math.round(half * 2 * dpr); c.height = Math.round((up + down) * dpr); c.style.cssText = 'left:' + (R - half) + 'px;top:' + (R - up) + 'px;width:' + half * 2 + 'px;height:' + (up + down) + 'px';
};

// ---- the picture ----
// each strand: where it crosses the button, three wave lengths, their speeds, where they start, how strong, how thick
const STRANDS = [[-.3, [2.7, 1.55, .8], [1.5, -.8, 3.4], [.4, 2.1, 4], .55, 1.5], [-.09, [3.3, 1.9, .95], [1.2, .9, 2.8], [2.2, .3, 1], 1, 2.4], [.12, [2.3, 1.35, .7], [1.8, -1.1, 3.8], [4.4, 1.2, 2.6], .8, 2], [.31, [3, 1.7, .88], [1.35, 1, 3.1], [5.6, 3.3, .7], .5, 1.4]];
const strand = ([y0, len, speed, start], breath) => {   // gives the whole strand, and the piece of it that lies on the button
  const p = new Path2D(), q = new Path2D(), step = 8; let px, py, mx, my, was = false;
  for (let x = -half; x < half + step; x += step) {
    const u = Math.min(1, Math.abs(x) / half), wide = (1 - u * u) ** .9, e = ago(Math.abs(x) / 620) * (1 - .3 * u), a = x / R * TAU;
    const s = .62 * sin(a / len[0] - clock * speed[0] + start[0] + .8 * sin(a / 5.7 + clock * .33 + start[1])) + .32 * sin(a / len[1] - clock * speed[1] + start[1]) + (e > .02 ? e * .34 * sin(a / len[2] - clock * speed[2] + start[2]) : 0);
    const y = R * (y0 * (.45 + .55 * wide) + (.05 + .022 * breath + .34 * e) * wide * s);
    if (px === undefined) p.moveTo(mx = x, my = y); else {
      const nx = (px + x) / 2, ny = (py + y) / 2, on = nx * nx + ny * ny < R * R; p.quadraticCurveTo(px, py, nx, ny);
      if (on && was) q.quadraticCurveTo(px, py, nx, ny); else if (on !== was) { const a = Math.hypot(mx, my), k = (R - a) / (Math.hypot(nx, ny) - a), ex = mx + (nx - mx) * k, ey = my + (ny - my) * k; if (on) { q.moveTo(ex, ey); q.lineTo(nx, ny); } else q.lineTo(ex, ey); }
      was = on; mx = nx; my = ny;
    } px = x; py = y;
  }
  return [p, q];
};
// each ring: how far out, how strong, how thick. All three carry the same ripples, each a little later than the one inside it, so they never tangle
const RINGS = [[.1, .85, 2.2], [.2, .55, 1.8], [.315, .34, 1.4]];
const ring = (gap, k, breath, fit) => {
  const p = new Path2D(), e = ago(.015 + k * .08), N = force > .02 ? 96 : 60, t = clock - k * .34; let px, py, fx, fy;
  for (let i = 0; i <= N + 1; i++) {
    const a = i / N * TAU, swell = .55 + .45 * sin(2 * a - t * .55 + 1), swell2 = .5 + .5 * sin(3 * a + t * .4);   // where on the ring the ripples are high; it wanders round slowly
    const s = (.5 - .32 * e) * sin(3 * a + t * .6) + swell * .8 * sin(8 * a - t * 2.1) + (e > .02 ? e * swell2 * .62 * sin(13 * a + t * 3) : 0);
    const r = R * (1 + fit * (gap + .014 * breath + e * (.035 + .02 * k) + (.007 + e * (.072 + .012 * k)) * s)), x = r * Math.cos(a), y = r * sin(a);
    if (i) { const mx = (px + x) / 2, my = (py + y) / 2; if (i === 1) p.moveTo(fx = mx, fy = my); else p.quadraticCurveTo(px, py, mx, my); } px = x; py = y;
  }
  p.closePath(); return p;
};
const melt = y => { const m = g.createLinearGradient(0, y, 0, R + room * .95); m.addColorStop(0, 'rgb(0 0 0/0)'); m.addColorStop(1, 'rgb(0 0 0/1)'); g.globalCompositeOperation = 'destination-out'; g.fillStyle = m; g.fillRect(-half, y, half * 2, down); g.globalCompositeOperation = 'source-over'; };   // nothing ever reaches the words
const paint = () => {
  const breath = life * air, tint = mix(mine, his, who), shine = mix(light, his, who), across = style !== 'around', around = style !== 'across', faint = .42 + .3 * life + .06 * breath;
  g.setTransform(dpr, 0, 0, dpr, half * dpr, up * dpr); g.clearRect(-half, -up, half * 2, up + down); g.lineCap = g.lineJoin = 'round';
  if (around) {
    const fit = Math.max(.45, Math.min(1, (up - R - 3) / (R * .52)));
    RINGS.slice(0, across ? 2 : 3).forEach(([gap, strong, thick], k) => {   // with the strands, two rings are enough
      const e = ago(.015 + k * .08), col = mix(tint, shine, e), o = strong * (faint * .85 + e * .7), v = g.createLinearGradient(0, k ? -R * .1 : R, 0, R + room * (k ? .45 : .9));
      v.addColorStop(0, ink(col, o)); v.addColorStop(k ? .55 : .5, ink(col, o * (k ? .5 : .9))); v.addColorStop(1, ink(col, 0)); g.strokeStyle = v; g.lineWidth = thick * (1 + e * .3); g.stroke(ring(gap, k, breath, fit));   // it melts away downwards, before the words
    });
  }
  for (const p of pulses) {   // "Hey Claude": one ring that runs outwards, with a soft light behind it
    const k = p / PULSE, far = R * (1.02 + (Math.min(1.62, up / R) - 1.04) * (1 - (1 - k) ** 2.2)), o = (1 - k) ** 1.3, v = o => { const v = g.createLinearGradient(0, -R * .1, 0, R + room * .45); v.addColorStop(0, ink(shine, o)); v.addColorStop(1, ink(shine, 0)); return v; };
    g.beginPath(); g.arc(0, 0, far, 0, TAU); g.strokeStyle = v(o); g.lineWidth = 1 + 4 * (1 - k); g.stroke(); g.arc(0, 0, R, 0, TAU, true); g.fillStyle = v(o * .2); g.fill();
  }
  if (across) {
    const f = g.createLinearGradient(-half, 0, half, 0), h = g.createLinearGradient(-R, 0, R, 0);
    for (let i = 0; i <= 12; i++) { const u = Math.abs(i / 6 - 1), e = ago(u * half / 620) * (1 - .3 * u); f.addColorStop(i / 12, ink(mix(tint, shine, e), Math.min(1, (1 - u) * 2.2) * (faint * .75 + e * .6))); }
    for (let i = 0; i <= 4; i++) { const e = ago(Math.abs(i / 2 - 1) * R / 620); h.addColorStop(i / 4, ink(inside, life * (.28 + .36 * e))); }
    STRANDS.forEach(s => { const [p, q] = strand(s, breath); g.globalAlpha = s[4]; g.lineWidth = s[5]; g.lineCap = 'round'; g.strokeStyle = f; g.stroke(p); if (life > .02) { g.lineCap = 'butt'; g.strokeStyle = h; g.stroke(q); } });
    g.globalAlpha = 1;
  }
  if (force > .02) melt(R + room * .5);
};

// for people who asked Windows for less motion: a soft light round the button that follows the loudness, and nothing moves
let lit = -1; const glow = () => {
  lit = force; g.setTransform(dpr, 0, 0, dpr, half * dpr, up * dpr); g.clearRect(-half, -up, half * 2, up + down); const far = Math.min(R * 1.62, up), v = g.createRadialGradient(0, 0, R, 0, 0, far), col = mix(mix(mine, his, who), light, .3), o = .1 + .14 * life + .44 * force;
  for (let i = 0; i <= 4; i++) v.addColorStop(i / 4, ink(col, o * (1 - i / 4) ** 2)); g.fillStyle = v; g.beginPath(); g.arc(0, 0, far, 0, TAU); g.arc(0, 0, R, 0, TAU, true); g.fill(); melt(R * .3);
};

// ---- when to draw: every frame while there is sound, slowly while it only breathes, not at all when nothing moves or nobody looks ----
const draw = now => {
  raf = 0; if (!R || style === 'off' || document.hidden) return;
  let dt = (now - last) / 1000; if (dt < .012) { raf = requestAnimationFrame(draw); return; } last = now; dt = Math.min(dt, .3);
  flow(you, now, dt); flow(claude, now, dt); const before = force; force = Math.max(you.b, claude.b * .85, pulses.length ? .5 * sin(Math.min(1, pulses.at(-1) / .55) * Math.PI) ** 2 : 0); remember(before, force, dt);
  life = near(life, state === 'paused' ? 0 : 1, dt, .25, .5); if (Math.max(you.b, claude.b) > .03) who = near(who, claude.b > you.b ? 1 : 0, dt, .12, .12); else if (state !== 'talking') who = near(who, 0, dt, .3, .3);
  const turn = now / 5600 % 1 * TAU; air = -Math.cos(turn); pace = .1 + .9 * sin(turn) ** 2; clock += dt * life * (.36 * pace + 1.85 * force);   // in, a short rest, out, a short rest
  pulses = pulses.map(p => p + dt).filter(p => p < PULSE); if (devicePixelRatio !== dpr) measure();
  const busy = force > .02 || you.v > .02 || claude.v > .02 || pulses.length || life > .02 && life < .98;
  if (less.matches) { if (Math.abs(force - lit) > .006 || busy) glow(); if (busy) go(true); } else { paint(); go(busy); }
};
const go = fast => {
  if (raf || !R || style === 'off' || document.hidden) return; if (nap) { if (!fast) return; clearTimeout(nap); nap = 0; }
  if (fast) raf = requestAnimationFrame(draw); else if (life > .01) nap = setTimeout(() => { nap = 0; raf = requestAnimationFrame(draw); }, Math.min(330, 110 / pace));
};

const fresh = () => { colours(); measure(); go(true); };
new ResizeObserver(fresh).observe(button); addEventListener('resize', fresh); less.onchange = fresh; new MutationObserver(fresh).observe(root, { attributes: true, attributeFilter: ['data-theme'] }); document.addEventListener('visibilitychange', () => go(true));
window.waves = {
  level: v => hear(you, v), claude: v => hear(claude, v),
  state: s => { if (s === 'heard') { pulses.push(0); if (state === 'paused') state = 'listening'; } else state = s; go(true); },
  style: s => { style = s; root.dataset.waves = s; c.hidden = s === 'off'; fresh(); }
};
}
