// What moves behind everything, in each theme: petals, rain, sparks, orbits. A theme says it in a line of text ("fall s=petal n=12 ..."), and each of the movements below reads its own numbers from it.
// A picture depends only on the time, so nothing has to be remembered from one to the next. The meter does the same with the same lines (meter/Scenes.cs).
{
const TAU = Math.PI * 2, { sin, cos, floor, abs, min, max, sqrt } = Math, frac = x => x - floor(x), mod = (a, b) => a - floor(a / b) * b;
const h = (a, b) => frac(sin(a * 127.1 + b * 311.7 + 17.31) * 43758.5453);   // always the same "chance" for the same two numbers
const hex = c => [1, 3, 5].map(i => parseInt(c.slice(i, i + 2), 16)), rgb = (c, a = 1) => 'rgb(' + c.map(Math.round).join(' ') + '/' + max(0, min(1, a)).toFixed(3) + ')', mix = (a, b, k) => a.map((x, i) => x + (b[i] - x) * k);
const span = s => { const [a, b] = String(s).split('-').map(Number); return [a, b ?? a]; };
const read = text => text.split(';').map(l => { const [kind, ...p] = l.trim().split(/\s+/), o = { kind, n: 1, a: .5, c: '1', p: 5, w: 0, h: .2, r: 0, t: 1, k: 0 }; for (const q of p) { const [k, v] = q.split('='); o[k] = /^(s|z|l|d|v|c|x)$/.test(k) ? v : Number(v); } if (o.z) o.z = span(o.z); if (o.l) o.l = span(o.l); if (o.d && /-/.test(o.d)) o.d = span(o.d); if (o.v && /,/.test(o.v)) o.v = o.v.split(',').map(Number); return o; });

// one place where a theme moves: the window, or a small picture of it. unit: how many pixels one step of the drawing has; size, fast and many: larger, quicker and more in a large window than on the meter's narrow bar
class Scene {
  constructor(theme, { unit = 1, size = 1, fast = 1, many = 1, dim = 1, dial = null } = {}) {
    Object.assign(this, { unit, size, fast, many, dim, dial, light: !!theme.l }); this.plate = hex(theme.c[0]); this.floor = hex(theme.c[1]); this.tones = [hex(theme.c[2]), ...theme.c.slice(3).map(hex)]; this.layers = read(theme.m); this.sprites = new Map(); this.shapes = theme.shapes || window.SHAPES; this.glyphs = window.GLYPHS;
  }
  tone(o, i) { const c = o.c || '1'; return this.tones[+c[i % c.length]] || this.tones[1]; }
  dark(c) { return this.light ? mix(c, [255, 255, 255], .45) : mix(c, this.plate, .5); }
  bright(c) { return mix(c, [255, 255, 255], this.light ? .35 : .5); }
  // a small picture of a shape in one colour, made once
  sprite(name, c, r) {
    const px = max(4, Math.ceil(r * this.unit * 1.25)), key = name + c + px; let s = this.sprites.get(key); if (s) return s;
    s = new OffscreenCanvas(px * 2 + 4, px * 2 + 4); const g = s.getContext('2d'); g.translate(px + 2, px + 2);
    if (name === 'spark' || name === 'dot' || name === 'fog') { const w = g.createRadialGradient(0, 0, 0, 0, 0, px); if (name === 'fog') for (let i = 0; i <= 8; i++) w.addColorStop(i / 8, rgb(c, (1 - (i / 8) ** 2) ** 2)); else { if (this.light) { w.addColorStop(0, rgb(c)); w.addColorStop(.34, rgb(c)); w.addColorStop(.42, rgb(c, .16)); w.addColorStop(.7, rgb(c, 0)); } else { w.addColorStop(0, rgb(this.bright(c))); w.addColorStop(.26, rgb(c)); w.addColorStop(.42, rgb(c, .3)); w.addColorStop(1, rgb(c, 0)); } } g.fillStyle = w; g.fillRect(-px, -px, px * 2, px * 2); }
    else { g.scale(px / 10, px / 10); for (const [tint, d] of name[0] === '#' ? [[0, this.glyphs[+name.slice(1)]]] : this.shapes[name]) { g.fillStyle = rgb(tint > 0 ? this.bright(c) : tint < 0 ? this.dark(c) : c); g.fill(new Path2D(d)); } }
    this.sprites.set(key, s); return s;
  }
  stamp(g, name, c, x, y, r, turn = 0, wide = 1, a = 1) {
    if (a <= .01 || r <= .05) return; const glow = name === 'spark' || name === 'dot', s = this.sprite(name, c, glow ? r * 2.6 : r), q = (glow ? r * 2.6 : r) * 1.0; g.globalAlpha = min(1, a); g.save(); g.translate(x, y); if (turn) g.rotate(turn); if (wide !== 1) g.scale(wide, 1); const f = q * (s.width / (s.width - 4)); g.drawImage(s, -f, -f, f * 2, f * 2); g.restore(); g.globalAlpha = 1;
  }
  draw(g, w, height, time) {   // w and height in pixels
    const u = this.unit, W = w / u, H = height / u, dial = this.dial ? [this.dial[0] / u, this.dial[1] / u] : [W / 2, H / 2]; g.save(); g.scale(u, u); g.lineCap = g.lineJoin = 'round';
    this.layers.forEach((o, j) => { g.save(); if (!this.light && /streak|bolt|laser|rays|sweep|radar|pulse|fog/.test(o.kind)) g.globalCompositeOperation = 'lighter'; MOVES[o.kind].call(this, g, o, time, W, H, j, dial); g.restore(); }); g.restore();
  }
}
const at = (o, dial, W, H) => o.x === 'dial' ? dial : [Number(o.x) * W, (o.y ?? .5) * H];
const line = (g, p, wide, style) => { g.lineWidth = wide; g.strokeStyle = style; g.beginPath(); for (let i = 0; i < p.length; i += 2) i ? g.lineTo(p[i], p[i + 1]) : g.moveTo(p[i], p[i + 1]); g.stroke(); };
const drift = function (g, o, t, W, H, j) {   // falls, or rises
  const n = Math.round(o.n * this.many), [z0, z1] = o.z, f = this.fast, k = this.size, m = z1 * k * 2 + (o.w || 0) * k;
  for (let i = 0; i < n; i++) {
    const a = h(i, j), b = h(i, j + 9), c = h(i, j + 18), d = h(i, j + 27), X = W + 2 * m, Y = H + 2 * m, s = .7 + .6 * c, along = mod(b * Y + o.v[1] * f * s * t, Y), x = mod(a * X + o.v[0] * f * s * t, X) - m + (o.w ? o.w * k * .5 * cos(t * o.h * TAU * .7 + d * 9) : 0), y = along - m + (o.w ? o.w * k * sin(t * o.h * TAU + d * TAU) : 0);
    const r = (z0 + (z1 - z0) * d) * k, glow = o.s === 'spark' || o.s === 'dot', wide = o.f ? cos(t * (1.1 + 1.3 * c) + a * TAU) : 1, near = o.e ? sin(Math.PI * along / Y) ** .7 * (.75 + .25 * sin(t * 5 * s + a * 40)) : 1;
    const lean = o.v[0] && /fish|bird/.test(o.s) ? sin(t * 3 * s + a * 9) * .12 : 0;
    this.stamp(g, o.s, this.tone(o, i), x, y, r, o.r ? t * o.r * (c > .5 ? 1 : -1) * s + a * TAU : lean + (/leaf|petal|gem|shard|confetti/.test(o.s) ? a * TAU : /feather|page|note/.test(o.s) ? (a - .5) * 1.2 : 0), glow ? 1 : abs(wide) < .12 ? .12 * Math.sign(wide || 1) : wide, o.a * near * (.6 + .4 * b));
  }
};
const MOVES = {
  fall: drift, rise: drift,
  streak(g, o, t, W, H, j) {
    const n = Math.round(o.n * this.many), slope = o.g * Math.PI / 180, dx = cos(slope), dy = sin(slope), flat = abs(dx) > .7;
    for (let i = 0; i < n; i++) {
      const a = h(i, j), b = h(i, j + 9), c = h(i, j + 18), len = (o.l[0] + (o.l[1] - o.l[0]) * c) * this.size, v = o.v * this.fast * (.7 + .6 * c); let x, y;
      if (flat) { const R = (W + 2 * len) * (o.k ? 1.6 : 1); x = mod(a * R + v * t, R) - len; y = b * H + (x - W / 2) * dy / dx; } else { const R = H + 2 * len; y = mod(a * R + v * t, R) - len; x = b * (W + H * .3) - H * .15 + (y - H / 2) * dx / dy; }
      const col = this.tone(o, i), x2 = x - dx * len, y2 = y - dy * len, s = g.createLinearGradient(x, y, x2, y2); s.addColorStop(0, rgb(o.k ? this.bright(col) : col, o.a * (.6 + .4 * b))); s.addColorStop(1, rgb(col, 0)); line(g, [x, y, x2, y2], o.t * (this.size + 1) / 2 * (.7 + .5 * c), s); if (o.k) this.stamp(g, 'spark', col, x, y, o.t * 1.5 * this.size, 0, 1, o.a);
    }
  },
  twinkle(g, o, t, W, H, j) {
    const n = Math.round(o.n * this.many * 1.15), [z0, z1] = o.z; for (let i = 0; i < n; i++) {
      const a = h(i, j), b = h(i, j + 9), c = h(i, j + 18), q = frac(t / (o.p * (.7 + .6 * c)) + a * 7), lit = sin(Math.PI * q) ** 2, w = (o.w || 0) * this.size; this.stamp(g, o.s, this.tone(o, i), a * W + w * sin(t * .5 + b * 9), b * H + w * .6 * cos(t * .4 + a * 9), (z0 + (z1 - z0) * c) * this.size * (o.s === 'dot' || o.s === 'spark' ? 1 : .55 + .45 * lit), /star4|cross|gem|hex/.test(o.s) ? 0 : (a - .5) * .9, 1, o.a * (o.s === 'dot' ? .25 + .75 * lit : lit));
    }
  },
  orbit(g, o, t, W, H, j, dial) {
    const [cx, cy] = o.x ? at(o, dial, W, H) : dial, n = Math.round(o.n), big = min(2.6, max(1, H / 90)), e = min(.62, o.e * big); for (let i = 0; i < n; i++) {
      const c = h(i, j + 18), d = (o.d[0] + (o.d[1] - o.d[0]) * (n > 1 ? i / (n - 1) : .5)) * (H > 90 ? this.size * 1.25 : 1), q = t / (o.p * (.6 + .8 * i / n)) * TAU + c * TAU, x = cx + d * cos(q), y = cy + d * e * sin(q); g.globalAlpha = 1; g.lineWidth = .5; g.strokeStyle = rgb(this.tone(o, i), .22); g.beginPath(); g.ellipse(cx, cy, d, d * e, 0, 0, TAU); g.stroke();
      this.stamp(g, o.s, this.tone(o, i), x, y, (o.z[0] + (o.z[1] - o.z[0]) * c) * this.size, 0, 1, o.a);
    }
  },
  rings(g, o, t, W, H, j, dial) {
    const n = o.x ? o.n : Math.round(o.n * this.many), top = Number(o.d) * this.size * (H > 90 && o.x ? 1.2 : 1); for (let i = 0; i < n; i++) {
      const q = t / o.p + i / n, c = floor(q), f = q - c, [x, y] = o.x ? at(o, dial, W, H) : [h(i, c) * W, h(i + 40, c) * H]; g.lineWidth = o.t * (this.size + 1) / 2; g.strokeStyle = rgb(this.tone(o, i), o.a * (1 - f) ** 1.5 * min(1, f * 8)); g.beginPath(); g.arc(x, y, max(.1, top * f), 0, TAU); g.stroke();
    }
  },
  bolt(g, o, t, W, H, j) {
    for (let i = 0; i < 2; i++) {
      const q = t / o.p + i * .37, c = floor(q), s = (q - c) * o.p; if (s > .45) continue; const lit = s < .06 ? 1 : s < .11 ? .25 : s < .2 ? .95 : max(0, 1 - (s - .2) / .25), n = H > 90 ? 13 : 7, wild = H > 90 ? 11 : 6, col = this.tone(o, i); let x = (.12 + .8 * h(c, i)) * W, p = [], q2 = null;
      for (let k = 0; k <= n; k++) { p.push(x, -3 + (H + 6) * k / n); x += (h(c * 3 + k, i + 5) - .5) * 2 * wild; if (k === floor(n / 2)) q2 = [x, p[p.length - 1]]; }
      g.fillStyle = rgb(col, .07 * lit); g.fillRect(0, 0, W, H); line(g, p, 5 * this.size, rgb(col, .16 * lit)); line(g, p, 2.2 * this.size, rgb(col, .4 * lit)); line(g, p, .9 * this.size, rgb(this.bright(col), o.a * lit));
      const b = [...q2]; for (let k = 0; k < 4; k++) b.push(b[b.length - 2] + (h(c, i) > .5 ? 1 : -1) * wild * (.5 + h(c + k, i + 9)), b[b.length - 1] + H / n * .8); line(g, b, .7 * this.size, rgb(this.bright(col), .7 * lit));
    }
  },
  wave(g, o, t, W, H, j) {
    const big = H > 90, k = big ? this.size * 1.7 : 1, gap = (o.g || 5) * k * (big ? 1.4 : 1); for (let i = 0; i < o.n; i++) {
      const p = [], y0 = o.y * H + (i - (o.n - 1) / 2) * gap, step = big ? 7 : 4; for (let x = -4; x <= W + step; x += step) p.push(x, y0 + o.m * k * (sin(x / (o.l[0] * k) * TAU - t * o.v * 2 + i * .8) * .7 + .3 * sin(x / (o.l[0] * k * .53) * TAU + t * o.v * 1.3 + i * 1.7)));
      const col = this.tone(o, i); if (o.b) { g.beginPath(); g.moveTo(-4, H + 2); for (let q = 0; q < p.length; q += 2) g.lineTo(p[q], p[q + 1]); g.lineTo(W + 8, H + 2); g.closePath(); const s = g.createLinearGradient(0, y0 - o.m * k, 0, H); s.addColorStop(0, rgb(col, o.a * .5)); s.addColorStop(1, rgb(col, o.a * .08)); g.fillStyle = s; g.fill(); } line(g, p, o.t * (big ? 1.5 : 1), rgb(col, o.a * (1 - .12 * i)));
    }
  },
  fog(g, o, t, W, H, j) {
    const n = Math.round(o.n * min(1.6, this.many)), k = H > 90 ? this.size * 2.2 : 1; for (let i = 0; i < n; i++) { const a = h(i, j), b = h(i, j + 9), c = h(i, j + 18), r = (o.z[0] + (o.z[1] - o.z[0]) * c) * k, X = W + 2 * r, x = mod(a * X + o.v * this.fast * (.6 + .8 * c) * t, X) - r, y = b * H; g.globalAlpha = o.a * (H > 90 ? .72 : 1) * (.65 + .35 * sin(t * .5 + a * 9)); g.drawImage(this.sprite('fog', this.tone(o, i), min(r, 60)), x - r, y - r, r * 2, r * 2); } g.globalAlpha = 1;
  },
  sweep(g, o, t, W, H) {
    const s = mod(t, o.p); if (s > o.d) return; const k = H > 90 ? 3 : 1, w = o.w * k, lean = (o.k || 0) * H * (H > 90 ? .5 : 1), x = -w - abs(lean) + (W + 2 * w + 2 * abs(lean)) * s / o.d, f = g.createLinearGradient(x - w, 0, x + w, 0), c = this.tone(o, 0); f.addColorStop(0, rgb(c, 0)); f.addColorStop(.5, rgb(c, o.a * (H > 90 ? .6 : 1))); f.addColorStop(1, rgb(c, 0)); g.transform(1, 0, -(o.k || 0) * (H > 90 ? .5 : 1), 1, lean / 2, 0); g.fillStyle = f; g.fillRect(x - w, 0, w * 2, H);
  },
  roll(g, o, t, W, H) { const w = o.w * (H > 90 ? 4 : 1), y = mod(t / o.p, 1) * (H + 2 * w) - w, f = g.createLinearGradient(0, y - w, 0, y + w), c = this.tone(o, 0); f.addColorStop(0, rgb(c, 0)); f.addColorStop(.7, rgb(c, o.a)); f.addColorStop(1, rgb(c, 0)); g.fillStyle = f; g.fillRect(0, y - w, W, w * 2); },
  radar(g, o, t, W, H, j, dial) { const [x, y] = dial, f = g.createConicGradient(t / o.p * TAU, x, y), c = this.tone(o, 0); f.addColorStop(0, rgb(c, 0)); f.addColorStop(.72, rgb(c, 0)); f.addColorStop(.995, rgb(c, o.a)); f.addColorStop(1, rgb(c, 0)); g.fillStyle = f; g.fillRect(0, 0, W, H); },
  grid(g, o, t, W, H) {
    const y0 = o.y * H, c = this.tone(o, 0), n = H > 90 ? 12 : 9; for (let i = 0; i < n; i++) { const q = frac(i / n + t / (o.p * n)), y = y0 + (H - y0) * q ** 2.3; line(g, [0, y, W, y], (.4 + .8 * q) * (H > 90 ? 1.2 : 1), rgb(c, o.a * min(1, q * 1.6))); }
    const s = g.createLinearGradient(0, y0, 0, H); s.addColorStop(0, rgb(c, o.a * .1)); s.addColorStop(1, rgb(c, o.a)); const m = Math.ceil(W / (H > 90 ? 30 : 22)); for (let i = -m; i <= m; i++) line(g, [W / 2 + i * (H > 90 ? 9 : 14), y0, W / 2 + i * (H > 90 ? 62 : 44), H], .7, s);
  },
  glyph(g, o, t, W, H, j) { const n = Math.round(o.n * this.many); for (let i = 0; i < n; i++) { const q = t / (o.p * (.7 + .6 * h(i, j))) + h(i, j + 9) * 5, c = floor(q), f = q - c; this.stamp(g, '#' + floor(h(i + 9, c) * 8), this.tone(o, i), h(i, c + 3) * W, (.08 + .84 * h(i + 50, c)) * H, (o.z[0] + (o.z[1] - o.z[0]) * h(i, j + 18)) * this.size, 0, 1, o.a * sin(Math.PI * f) ** .8); } },
  pulse(g, o, t, W, H) {
    const big = H > 90, m = o.m * (big ? 3.4 : 1), L = big ? 190 : 110, y0 = H * (big ? .8 : .5), beat = q => q < .4 ? 0 : q < .44 ? (q - .4) / .04 * .14 : q < .47 ? .14 - (q - .44) / .03 * .34 : q < .5 ? -.2 + (q - .47) / .03 * 1.2 : q < .54 ? 1 - (q - .5) / .04 * 1.4 : q < .57 ? -.4 + (q - .54) / .03 * .4 : q < .68 ? 0 : q < .78 ? .2 * sin((q - .68) / .1 * Math.PI) : 0, tail = L * 1.5, X = W + tail, head = mod(t / o.p * L, X), c = this.tone(o, 0);
    for (let x = max(0, head - tail); x < min(W, head); x += 1.5) { const f = 1 - (head - x) / tail; line(g, [x, y0 - m * beat(frac(x / L)), x + 1.5, y0 - m * beat(frac((x + 1.5) / L))], o.t * (big ? 1.7 : 1), rgb(c, o.a * f * f)); } if (head < W) this.stamp(g, 'spark', c, head, y0 - m * beat(frac(head / L)), 2.2 * this.size, 0, 1, 1);
  },
  bars(g, o, t, W, H, j) {
    if (o.k === 2) { const w = 15 * (H > 90 ? 1.8 : 1), x0 = mod(t * W / o.p / 4, w * 2); g.fillStyle = rgb(this.tone(o, 0), o.a * (H > 90 ? .55 : 1)); for (let x = -H - w * 2 + x0; x < W + H; x += w * 2) { g.beginPath(); g.moveTo(x, H); g.lineTo(x + H, 0); g.lineTo(x + H + w, 0); g.lineTo(x + w, H); g.fill(); } return; }
    if (o.k === 3) { for (let i = 0; i < 2; i++) { const c = this.tone(o, i), q = mod(t + i * 1.7, o.p), on = q < .08 ? .3 : q < .14 ? 1 : q < .2 ? .45 : 1, y = i ? H - 3.4 * this.size : 3.4 * this.size; line(g, [0, y, W, y], 4.4 * this.size, rgb(c, .16 * on)); line(g, [0, y, W, y], 1.3 * this.size, rgb(this.bright(c), o.a * on)); } return; }
    const q = t / o.p, c = floor(q), s = (q - c) * o.p; if (s > .38) return; const tick = floor(t * 16); for (let i = 0; i < o.n * (H > 90 ? 2 : 1); i++) { const a = h(tick, i), b = h(tick + 7, i); if (a < .35) continue; g.fillStyle = rgb(this.tone(o, i), o.a * a); g.fillRect((b - .2) * W, h(tick + 3, i) * H, W * (.1 + .4 * a), (1 + 2.6 * b) * this.size); }
  },
  rays(g, o, t, W, H, j, dial) {
    const [x, y] = at(o, dial, W, H), R = sqrt(W * W + H * H) * 1.1, n = o.n, s = g.createRadialGradient(x, y, 0, x, y, R * .8), c = this.tone(o, 0); s.addColorStop(0, rgb(c, o.a)); s.addColorStop(1, rgb(c, 0)); g.fillStyle = s; g.beginPath(); for (let i = 0; i < n; i++) { const a = t / o.p * TAU + i / n * TAU, b = TAU / n * (.18 + .12 * sin(t * .4 + i * 2)); g.moveTo(x, y); g.lineTo(x + R * cos(a - b), y + R * sin(a - b)); g.lineTo(x + R * cos(a + b), y + R * sin(a + b)); g.closePath(); } g.fill();
  },
  noise(g, o, t, W, H) { const tick = floor(t * 11), n = o.n * this.many * 1.3; for (let i = 0; i < n; i++) { const a = h(i, tick), b = h(i + 90, tick); g.fillStyle = rgb(this.tone(o, i), o.a * h(i, tick + 5)); g.fillRect(a * W, b * H, (1 + 6 * h(i + 7, tick)) * this.size * .8, .8 * this.size); } },
  trace(g, o, t, W, H, j) {
    const n = Math.round(o.n * this.many * 1.3), big = H > 90 ? 2 : 1; for (let i = 0; i < n; i++) { const a = h(i, j), b = h(i, j + 9), c = h(i, j + 18), x = a * W - 20 * big, y = (.08 + .84 * b) * H, e = (6 + 12 * c) * big, dir = b > .5 ? -1 : 1, l = (22 + 40 * c) * big, p = [x, y, x + l, y, x + l + e, y + dir * e, x + l * 2 + e, y + dir * e], col = this.tone(o, i), all = l * 2 + e * 1.414; line(g, p, .7 * big ** .5, rgb(col, o.a * .28)); g.setLineDash([9 * big, all + 40 * big]); g.lineDashOffset = -frac(t / (o.p * (.7 + .6 * c)) + a) * (all + 49 * big) + 9 * big; line(g, p, 1.3 * big ** .5, rgb(this.bright(col), o.a)); g.setLineDash([]); g.fillStyle = rgb(col, o.a * .6); g.beginPath(); g.arc(p[6], p[7], 1.5 * big ** .5, 0, TAU); g.fill(); }
  },
  laser(g, o, t, W, H, j) { for (let i = 0; i < o.n; i++) { const a = h(i, j), b = h(i, j + 9), s = t / o.p * TAU, x = W * (.5 + .55 * sin(s * (.6 + .5 * a) + a * 9)), y = W * (.5 + .55 * sin(s * (.5 + .5 * b) + b * 9 + 2)), c = this.tone(o, i); line(g, [x, -2, y, H + 2], 4.6 * this.size, rgb(c, .12)); line(g, [x, -2, y, H + 2], 1 * this.size ** .5, rgb(this.bright(c), o.a * (.7 + .3 * sin(t * 3 + i)))); } }
};
// the quiet pattern a plate or a wall is made of
const TEX = {
  waves(g, W, H, c) { g.lineWidth = .8; g.strokeStyle = c; for (let y = 0, r = 0; y < H + 12; y += 6, r++) for (let x = r % 2 * 12 - 12; x < W + 12; x += 24) for (const q of [11, 7, 3]) { g.beginPath(); g.arc(x, y + 6, q, Math.PI, TAU); g.stroke(); } },
  grid(g, W, H, c) { g.lineWidth = .5; g.strokeStyle = c; g.beginPath(); for (let x = 6; x < W; x += 12) { g.moveTo(x, 0); g.lineTo(x, H); } for (let y = 5; y < H; y += 12) { g.moveTo(0, y); g.lineTo(W, y); } g.stroke(); },
  lines(g, W, H, c) { g.lineWidth = .7; g.strokeStyle = c; g.beginPath(); for (let y = 1; y < H; y += 3) { g.moveTo(0, y); g.lineTo(W, y); } g.stroke(); },
  dots(g, W, H, c) { g.fillStyle = c; for (let y = 4, r = 0; y < H; y += 6, r++) for (let x = r % 2 * 5 + 3; x < W; x += 10) { g.beginPath(); g.arc(x, y, .9, 0, TAU); g.fill(); } },
  stars(g, W, H, c) { g.fillStyle = c; for (let i = 0; i < W * H / 160; i++) { g.beginPath(); g.arc(h(i, 1) * W, h(i, 2) * H, .3 + .5 * h(i, 3), 0, TAU); g.fill(); } },
  planks(g, W, H, c) { g.lineWidth = .7; g.strokeStyle = c; g.beginPath(); for (let y = 0, r = 0; y < H + 14; y += 14, r++) { g.moveTo(0, y); g.lineTo(W, y); for (let x = r % 2 * 40 + 20; x < W; x += 80) { g.moveTo(x, y); g.lineTo(x, y + 14); } } g.stroke(); },
  fibre(g, W, H, c) { g.lineWidth = .5; g.strokeStyle = c; for (let i = 0; i < W * H / 220; i++) { const x = h(i, 4) * W, y = h(i, 5) * H, a = h(i, 6) * TAU, l = 3 + 7 * h(i, 7); g.beginPath(); g.moveTo(x, y); g.quadraticCurveTo(x + l * cos(a), y + l * sin(a), x + l * 1.6 * cos(a + .6), y + l * 1.6 * sin(a + .6)); g.stroke(); } }
};
Scene.texture = (g, theme, w, height, unit, strong = 1) => { if (!TEX[theme.x]) return; g.save(); g.scale(unit, unit); TEX[theme.x](g, w / unit, height / unit, rgb(hex(theme.c[theme.l ? 4 : 2]), (theme.l ? .07 : .045) * strong)); g.restore(); };
Scene.sign = (g, theme, x, y, r, plate) => { g.save(); g.translate(x - r, y - r); g.scale(r / 50, r / 50); for (const [i, d] of theme.g) { g.fillStyle = i ? theme.c[2 + i] : plate || theme.c[0]; g.fill(new Path2D(d)); } g.restore(); };
window.Scene = Scene;
}
