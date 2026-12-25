// The listener. Runs in its own worker so the window can stay asleep in the tray.
// Sound comes in, gets turned into a small picture of its frequencies every hundredth of a second,
// a pretrained speech model turns that into features, and a small network trained on "Hey Claude" scores them.
// Nothing here records, stores or sends sound: each piece is dropped once it has been scored.
import * as ort from './ort.mjs';

const RATE = 16000, FRAME = 400, HOP = 160, BINS = 80, FFT = 512;

// ---- sound to log-mel frames (same recipe as the speech model was trained with) ----
class Mel {
  constructor() {
    this.win = Float32Array.from({ length: FRAME }, (_, i) => Math.pow(0.5 - 0.5 * Math.cos(2 * Math.PI * i / (FRAME - 1)), 0.85));
    const mel = f => 1127 * Math.log(1 + f / 700), lo = mel(20), hi = mel(RATE / 2 - 400), step = (hi - lo) / (BINS + 1);
    this.banks = Array.from({ length: BINS }, (_, b) => {
      const l = lo + b * step, c = l + step, r = c + step, w = []; let first = -1;
      for (let i = 0; i < FFT / 2; i++) {
        const m = mel(i * RATE / FFT);
        if (m > l && m < r) { if (first < 0) first = i; w.push(m <= c ? (m - l) / (c - l) : (r - m) / (r - c)); }
      }
      return { first, w: Float32Array.from(w) };
    });
    this.cos = Float64Array.from({ length: FFT / 2 }, (_, i) => Math.cos(2 * Math.PI * i / FFT));
    this.sin = Float64Array.from({ length: FFT / 2 }, (_, i) => Math.sin(2 * Math.PI * i / FFT));
    this.rev = Uint16Array.from({ length: FFT }, (_, i) => { let r = 0; for (let b = 0; b < 9; b++) r |= ((i >> b) & 1) << (8 - b); return r; });
    this.re = new Float64Array(FFT); this.im = new Float64Array(FFT); this.left = null;
  }
  // Takes any amount of sound, returns the finished frames.
  push(x) {
    let buf;
    if (this.left === null) { // the first frame reaches 120 samples before the start: mirror them, as the model's own tools do
      if (x.length < 120) { this.wait = join(this.wait || new Float32Array(0), x); if (this.wait.length < 120) return []; x = this.wait; }
      const m = new Float32Array(120); for (let i = 0; i < 120; i++) m[i] = x[119 - i];
      buf = join(m, x);
    } else buf = join(this.left, x);
    const out = []; let p = 0;
    for (; p + FRAME <= buf.length; p += HOP) out.push(this.frame(buf, p));
    this.left = buf.slice(p);
    return out;
  }
  frame(x, p) {
    const { re, im, win, rev, cos, sin } = this, w = this.tmp || (this.tmp = new Float64Array(FRAME));
    let mean = 0; for (let i = 0; i < FRAME; i++) mean += x[p + i]; mean /= FRAME;
    for (let i = 0; i < FRAME; i++) w[i] = x[p + i] - mean;
    for (let i = FRAME - 1; i > 0; i--) w[i] -= 0.97 * w[i - 1];
    w[0] -= 0.97 * w[0];
    re.fill(0); im.fill(0);
    for (let i = 0; i < FRAME; i++) re[rev[i]] = w[i] * win[i];
    for (let n = 2; n <= FFT; n <<= 1) {
      const h = n >> 1, s = FFT / n;
      for (let i = 0; i < FFT; i += n) for (let j = 0, k = 0; j < h; j++, k += s) {
        const a = i + j, b = a + h, c = cos[k], d = sin[k], tr = re[b] * c + im[b] * d, ti = im[b] * c - re[b] * d;
        re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
      }
    }
    const out = new Float32Array(BINS);
    for (let b = 0; b < BINS; b++) {
      const { first, w: k } = this.banks[b]; let e = 0;
      for (let i = 0; i < k.length; i++) { const f = first + i; e += k[i] * (re[f] * re[f] + im[f] * im[f]); }
      out[b] = Math.log(Math.max(e, 1.1920928955078125e-7));
    }
    return out;
  }
}
const join = (a, b) => { const c = new Float32Array(a.length + b.length); c.set(a); c.set(b, a.length); return c; };

// ---- any sample rate to 16 kHz, for microphones that are read directly ----
class Resample {
  constructor(from) { this.r = from / RATE; this.pos = 0; this.buf = new Float32Array(0); this.half = Math.ceil(16 * Math.max(1, this.r)); this.cut = Math.min(1, 1 / this.r) * 0.95; }
  push(x) {
    if (this.r === 1) return x;
    const b = this.buf = join(this.buf, x), H = this.half, n = Math.max(0, Math.floor((b.length - 2 * H - this.pos) / this.r)), out = new Float32Array(n);
    for (let i = 0; i < n; i++) {
      const c = this.pos + i * this.r + H, k0 = Math.floor(c) - H + 1; let s = 0;
      for (let k = k0; k < k0 + 2 * H; k++) { const t = c - k, u = t * this.cut, w = 0.5 + 0.5 * Math.cos(Math.PI * t / H); s += b[k] * (Math.abs(t) >= H ? 0 : w * this.cut * (u === 0 ? 1 : Math.sin(Math.PI * u) / (Math.PI * u))); }
      out[i] = s;
    }
    const used = Math.floor(this.pos + n * this.r); this.pos = this.pos + n * this.r - used; this.buf = b.slice(used);
    return out;
  }
}

// ---- the pretrained speech model, fed 0.32 s at a time, remembering what came before ----
class Encoder {
  async load(wasm, model) {
    ort.env.wasm.numThreads = 1; ort.env.wasm.proxy = false; ort.env.logLevel = 'error'; ort.env.wasm.wasmBinary = wasm;
    this.s = await ort.InferenceSession.create(model, { executionProviders: ['wasm'], graphOptimizationLevel: 'all', enableCpuMemArena: true });
    this.names = this.s.inputNames.filter(n => n !== 'x'); this.reset();
  }
  reset() {
    this.st = {};
    const L = [64, 32, 16, 8, 16, 32], K = [15, 15, 7, 7, 7, 15], z = (d) => new ort.Tensor('float32', new Float32Array(d.reduce((a, b) => a * b, 1)), d);
    L.forEach((l, i) => {
      this.st['cached_key_' + i] = z([l, 1, 32 * (i === 3 ? 8 : 4)]); this.st['cached_nonlin_attn_' + i] = z([1, 1, l, 96]);
      this.st['cached_val1_' + i] = z([l, 1, 12 * (i === 3 ? 8 : 4)]); this.st['cached_val2_' + i] = z([l, 1, 12 * (i === 3 ? 8 : 4)]);
      this.st['cached_conv1_' + i] = z([1, 128, K[i]]); this.st['cached_conv2_' + i] = z([1, 128, K[i]]);
    });
    this.st.embed_states = z([1, 128, 3, 19]); this.st.processed_lens = new ort.Tensor('int64', new BigInt64Array(1), [1]);
  }
  async run(frames) { // 45 frames in, 8 rows of 320 features out
    const x = new Float32Array(45 * BINS); frames.forEach((f, i) => x.set(f, i * BINS));
    const r = await this.s.run({ x: new ort.Tensor('float32', x, [1, 45, BINS]), ...this.st });
    for (const n of this.names) this.st[n] = r['new_' + n];
    return r.encoder_out.data;
  }
}

// ---- the small network that knows the phrase: 320 features in, how much this sounds like "Hey Claude" out ----
class Phrase {
  constructor(buf, head) { const all = new Float32Array(buf); let p = 0; this.h = head; this.w = {}; for (const [n, len] of head.parts) { this.w[n] = all.subarray(p, p + len); p += len; } this.reset(); }
  reset() { this.mem = this.h.gaps.map(d => ({ b: new Float32Array(this.h.width * (2 * d + 1)), i: 0, n: 2 * d + 1 })); }
  step(row) { // one row is 0.04 s
    const { w, h } = this, C = h.width, D = h.inputs; let x = new Float32Array(C);
    for (let i = 0; i < D; i++) { const v = (row[i] - w.mean[i]) / w.std[i]; for (let c = 0; c < C; c++) x[c] += v * w.in_w[i * C + c]; }
    for (let c = 0; c < C; c++) x[c] = Math.max(0, x[c] + w.in_b[c]);
    h.gaps.forEach((d, l) => { // each layer looks at now, d rows ago and 2d rows ago
      const m = this.mem[l], W = w['c' + l + '_w'], B = w['c' + l + '_b'], o = Float32Array.from(B); m.b.set(x, m.i * C);
      for (let k = 0; k < 3; k++) { const at = ((m.i - (2 - k) * d + 2 * m.n) % m.n) * C, K = k * C * C; for (let a = 0; a < C; a++) { const v = m.b[at + a]; if (v !== 0) for (let c = 0; c < C; c++) o[c] += v * W[K + a * C + c]; } }
      m.i = (m.i + 1) % m.n; const y = new Float32Array(C); for (let c = 0; c < C; c++) y[c] = x[c] + Math.max(0, o[c]); x = y;
    });
    let z = w.out_b[0]; for (let c = 0; c < C; c++) z += x[c] * w.out_w[c];
    return 1 / (1 + Math.exp(-z));
  }
}

// ---- whose voice: a second pretrained model turns the last 1.15 s into 256 numbers that differ from person to person ----
class Voice {
  async load(model) { this.s = await ort.InferenceSession.create(model, { executionProviders: ['wasm'], graphOptimizationLevel: 'all' }); }
  async print(part) {
    const T = part.length, x = new Float32Array(T * BINS), avg = new Float32Array(BINS);
    for (const f of part) for (let b = 0; b < BINS; b++) avg[b] += f[b] / T;
    part.forEach((f, t) => { for (let b = 0; b < BINS; b++) x[t * BINS + b] = f[b] - avg[b]; });
    const v = Float32Array.from((await this.s.run({ feats: new ort.Tensor('float32', x, [1, T, BINS]) })).embs.data); return unit(v);
  }
}
const unit = v => { let n = 0; for (const a of v) n += a * a; n = Math.sqrt(n) || 1; return v.map(a => a / n); };
const alike = (a, b) => { let s = 0; for (let i = 0; i < a.length; i++) s += a[i] * b[i]; return s; };

// ---- quick live words for the pop-up: a rough guess at what is being said, straight from the same speech model ----
class Words {
  async load(j) {
    const make = b => ort.InferenceSession.create(new Uint8Array(open64(new TextEncoder().encode(b).buffer)), { executionProviders: ['wasm'] });
    this.d = await make(j.decoder); this.j = await make(j.joiner); this.t = j.tokens; this.ctx = new Map(); this.clear();
  }
  clear() { this.beam = [{ t: [], w: [], p: 0 }]; this.said = ''; this.n = 0; }   // t: the pieces of words, w: when each one came, in rows of 0.04 s
  async context(a, b) {
    const k = a * 500 + b; let v = this.ctx.get(k);
    if (!v) { v = (await this.d.run({ y: new ort.Tensor('int64', BigInt64Array.from([BigInt(a), BigInt(b)]), [1, 2]) })).decoder_out.data.slice(); this.ctx.set(k, v); if (this.ctx.size > 4000) this.ctx.clear(); }
    return v;
  }
  async step(row) { // keeps the four likeliest sentences so far
    this.n++; const B = this.beam, n = B.length, e = new Float32Array(n * 320), d = new Float32Array(n * 320);
    for (let i = 0; i < n; i++) { const t = B[i].t; e.set(row, i * 320); d.set(await this.context(t.at(-2) ?? 0, t.at(-1) ?? 0), i * 320); }
    const z = (await this.j.run({ encoder_out: new ort.Tensor('float32', e, [n, 320]), decoder_out: new ort.Tensor('float32', d, [n, 320]) })).logit.data, all = new Map();
    for (let i = 0; i < n; i++) {
      let hi = -1e9, sum = 0; for (let k = 0; k < 500; k++) hi = Math.max(hi, z[i * 500 + k]); for (let k = 0; k < 500; k++) sum += Math.exp(z[i * 500 + k] - hi); const norm = hi + Math.log(sum);
      const best = []; for (let k = 0; k < 500; k++) { const v = z[i * 500 + k] - norm; if (best.length < 4 || v > best[3][0]) { best.push([v, k]); best.sort((a, b) => b[0] - a[0]); best.length = Math.min(4, best.length); } }
      for (const [v, k] of best) { const same = k === 0 || k === 2, t = same ? B[i].t : [...B[i].t, k], w = same ? B[i].w : [...B[i].w, this.n], id = t.join(), p = B[i].p + v, was = all.get(id); if (was) { const m = Math.max(was.p, p); was.p = m + Math.log(Math.exp(was.p - m) + Math.exp(p - m)); } else all.set(id, { t, w, p }); }
    }
    this.beam = [...all.values()].sort((a, b) => b.p - a.p).slice(0, 4);
    return this.text(this.beam[0].t);
  }
  // Only what came after "Hey Claude". mark: the row in which the phrase was sure. The phrase itself is written down in many ways, so its end is found by its name if that is there, and by the clock if not.
  after(mark, exact) {
    const { t, w } = this.beam[0], starts = []; t.forEach((k, i) => { if (!i || this.t[k].startsWith('\u2581')) starts.push(i); });
    let from = starts.find(i => w[i] > mark + 1) ?? t.length;
    for (const i of starts) { if (exact || w[i] > mark + 7) break; const end = starts[starts.indexOf(i) + 1] ?? t.length; if (/^(claude|cloud|clouds|clawed|clod|clog|clock|claw|close|clothes|clyde|club|glad|laude|lord|quad)('s)?$/.test(this.text(t.slice(i, end)).toLowerCase())) from = end; }
    return this.text(t.slice(from));
  }
  text(t) {
    return t.map(k => this.t[k]).join('').replace(/\u2581/g, ' ').trim().toLowerCase().replace(/\bi\b/g, 'I').replace(/\bhay ?(?=cl)/g, 'hey ').replace(/\b(claud|clod|clot|clo)\b/g, 'Claude').replace(/\b(hey|up|thanks|okay|hi) (cloud|club|cla)\b/g, '$1 Claude');
  }
}

// ---- your own opening phrases: typed in, nothing to teach ----
// The speech model hears 500 pieces of words. A typed phrase is cut into those pieces. For every row of sound the question is then: how well do
// these pieces, one after the other, explain what was heard, next to the likeliest thing that could have been said instead? 0 is perfect, below -2 is something else.
const PIECES = '2am gi 33 75 52 o m x t 28 f 8 3z 18 2 5 1w x 6 x 1 15 1b l 1 t a 1d 34 1e o 1y 1j m a m j 0 5 9 0 7 9 e 2 f 8 r 1g 5 t c o m 6 15 r c b i n 7 5 j b 1 1m t h 0 b i f r 1 g 8 0 4 5 6 10 b 1 7 b 5 8 h 3 0 6 2j c 2 f 0 5 3 1 4 b 18 8 4 6 1 5 f g 7 8 5 3 9 h 5 4 1 0 2 e 9 8 2 4 1 1 i 7 3 4 0 7 c 9 1 1 1 3 5 5 b 6 3 5 9 c 7 e x 3 4 8 3 a 4 r 3 8 2 2 c 1 0 7 4 3 1 1 1 h 1 g 3 1 2 8 2 f 1 c 9 7 0 4 b 1 3 h 3 2 2 6 4 1 1 4 1 8 a 7 6 7 0 a d 6 3 2 4 4 5 0 2 f 1 3 d 2 2 2 2 1 7 2 1 1 4 5 4 6 5 2 1 2 5 2 6 2 h c 1 0 8 b 1 1 7 1 e 1 1 9 b 0 0 1 m b 7 3 1 2 3 9 1 4 6 4 d 8 7 8 0 2 a 3 8 c 1 1 2 l 2 3 5 6 1 5 2 3 3 1 5 4 b 7 2 1 3 5 1 1 3 1 1 e a 4 c 4 a 2 7 7 3 2 3 0 3 6 3 1 g a 1 0 3 5 0 2 3 3 5 4 b a 4 1 b 1 2 g 1 4 g 1 2 8 4 1 0 6 6 d 1 0 2 8 6 8 1 e 3 8 4 8 3 2 1 k 5 1 8 1 d 7 4 0 e a 0 1 7 6 d 5 1 3 b 2 5 3 i 9 2 6 2 7 a 2 a 1 1 6 8 3 3 d 0 2 6 2 1 8 3 b h 4 8 3 j n 5 c 2 k 7 h 9 2 5 2 5 6 7 3 2 7 2 8 e c 9 5 t 9 a 9 c 8 2 6 0 4 3 1 9 8 0 3 1 4 0 g 3 c 6 b 9 e d 1 4 c 9 k 8 3 5 0 9 p 4 2 7 3 5 f 5 d 0 3 a 0 11y';   // how rare each piece is, in steps of a thousandth: it decides how a word is cut up, exactly as the speech model learned it
const EVERYDAY = new Set("i the you a to and that is it in of like my me on so have was what i'm no don't know for are your just with this not yeah do it's he but be get all up if they hi she at out oh we can there one her how that's want well go hey about you're from think here when his or why got man really him going see then who people will right did now would good had some can't too an back where look as mean time them because off need any were take am say make he's gonna train over new didn't has come girl been never only said love god tell wanna even could i'll down should yes more into by day she's way much ever give what's two thing i've other guys guy does than stop those these nice still last us ok okay wait they're night call someone work talk we're around room little always ain't their hot put money maybe sure next sorry i'd bad eat there's find long name told doesn't let let's old looks again today hello first uh um head please big before feel excuse guess thanks thank away getting talking very isn't after doing being its keep life many wow home left place hear years kids every our gotta same made went help heard great tonight lot called trying won't care enough kind while having actually wasn't wouldn't times cool must already food own men year says three which use things walk goes through change morning evening hand myself shut play leave school try open haven't hard week fine side house days such you'll true another done soon later bye most though either wish front behind yep yup nope ready once turn show watch hang move everybody everyone everything something anything nothing somebody anybody nobody totally remember whatever understand seriously probably anyway different supposed beautiful sometimes family together tomorrow yesterday imagine attention finally favorite exactly conversation definitely basically suddenly forever horrible important ridiculous usually everywhere anywhere somewhere afternoon business obviously absolutely amazing apparently interesting excellent yourself".split(' ')), USUAL = new Set("my friend|wake up|oh my gosh|listen up|excuse me|of course|no idea|don't worry|what happened|what do you mean|what do you think|what are you doing|how are you doing|do you want to|i have no idea|sounds good|no problem|never mind".split('|'));   // words and groups of words that turn up in any talk
const OWN_BARS = [-0.7, -0.9, -1.1, -1.3, -1.55, -1.8, -1.95, -2.1, -2.3, -2.55, -2.8], OWN_VOICE = [0.4, 0.38, 0.36, 0.35, 0.33, 0.32, 0.31, 0.3, 0.28, 0.26, 0.24], OVER = -1e9;
class Own {
  constructor() { this.list = []; this.said = []; this.ease = 5; this.n = 0; this.turn = 0; }
  load(words) { let at = 0; this.w = words; this.rare = [0, 0, 0, ...PIECES.split(' ').map(s => (at += parseInt(s, 36)) / 1000)]; this.ids = new Map(words.t.map((t, i) => [t, i])); this.inside = words.t.flatMap((t, i) => i > 2 && !t.startsWith('\u2581') ? [i] : []); }
  clear() { for (const p of this.list) { p.v.fill(OVER); p.v[0] = 0; p.hit = null; } }
  forget(p, n) { for (let s = 1; s <= p.L; s++) if (p.from[s] <= n) p.v[s] = OVER; if (p.hit && p.hit.from <= n) p.hit = null; }   // everything that began before row n
  clean(text) { return String(text ?? '').normalize('NFKC').toLowerCase().replace(/[\u2018\u2019\u02bc`]/g, "'").replace(/[.,!?;:"\u201c\u201d\u2026-]+/g, ' ').replace(/\s+/g, ' ').trim(); }
  beats(word) { const w = word.replace(/'/g, ''); return Math.max(1, (/[^aeiouy]le$/.test(w) ? w : w.replace(/(..)e$/, '$1')).match(/[aeiouy]+/g)?.length || 1); }   // roughly, its syllables
  check(text) { // ok, or why this phrase can't be used
    const t = this.clean(text), w = t.split(' '), n = t.replace(/[^a-z]/g, '').length;
    if (!/^[a-z' ]*$/.test(t)) return 'letters';
    if (w.length > 6 || n > 34) return 'long';
    if (w.length > 1 ? n < 6 : this.beats(t) < 3 && t !== 'jarvis') return 'short';
    return w.length < 4 && w.every(x => EVERYDAY.has(x)) || USUAL.has(t) ? 'common' : 'ok';
  }
  cut(text) { // the likeliest way to build each word from the pieces
    return text.toUpperCase().split(' ').flatMap(word => {
      const w = '\u2581' + word, best = [0], from = [], id = [], out = [];
      for (let e = 1; e <= w.length; e++) { best[e] = Infinity; for (let b = Math.max(0, e - 11); b < e; b++) { const k = this.ids.get(w.slice(b, e)); if (k > 2 && best[b] + this.rare[k] < best[e]) { best[e] = best[b] + this.rare[k]; from[e] = b; id[e] = k; } } }
      for (let e = w.length; e > 0; e = from[e]) out.unshift(id[e]); return out;
    });
  }
  async set(phrases) { // phrases that can't work are left out. "claude" is written down in two ways by the speech model, so both are followed
    this.said = phrases || []; const list = [], turn = ++this.turn; if (!this.w) return;   // too early: start() asks again
    for (const [i, text] of this.said.entries()) {
      const t = this.clean(text); if (!['ok', 'common'].includes(this.check(t))) continue;
      for (const as of /\bclaude\b/.test(t) ? ['claude', 'claud'] : ['']) {
        const y = this.cut(t.replace(/\bclaude\b/g, as)), h = [0, 0, ...y], c = []; for (let s = 1; s <= y.length; s++) c.push(await this.w.context(h[s], h[s + 1]));
        list.push({ i, y, c, L: y.length, wait: /claude$/.test(t) ? 2 : 6, ease: t.includes(' ') ? 1 : 0.7, most: Math.min(62, 12 + 3 * t.replace(/[^a-z]/g, '').length), v: new Float64Array(y.length + 1), from: new Int32Array(y.length + 1), at: new Int32Array(y.length + 1), hit: null });
      }
    }
    this.first = await this.w.context(0, 0); if (turn === this.turn) { this.list = list; this.clear(); }
  }
  async step(row) { // one row is 0.04 s. Gives null, or { i, score, back, long } when phrase i was just said: it ended `back` rows ago and took `long` rows
    const list = this.list; if (!list.length) return null; const n = ++this.n, ask = [this.first]; let won = null;
    for (const p of list) for (let s = 1; s <= p.L; s++) if (s < p.L ? p.v[s] > OVER : p.hit) { p.at[s] = ask.length; ask.push(p.c[s - 1]); }   // only the places that are still in the running
    const m = ask.length, e = new Float32Array(m * 320), d = new Float32Array(m * 320); for (let k = 0; k < m; k++) { e.set(row, k * 320); d.set(ask[k], k * 320); }
    const z = (await this.w.j.run({ encoder_out: new ort.Tensor('float32', e, [m, 320]), decoder_out: new ort.Tensor('float32', d, [m, 320]) })).logit.data, top = new Float64Array(m).fill(OVER), sum = new Float64Array(m);
    for (let k = 0; k < m; k++) { for (let i = k * 500, end = i + 500; i < end; i++) if (z[i] > top[k]) top[k] = z[i]; for (let i = k * 500, end = i + 500; i < end; i++) if (z[i] > top[k] - 12) sum[k] += Math.exp(z[i] - top[k]); sum[k] = top[k] + Math.log(sum[k]); }   // top: the likeliest piece, sum: all of them together. In noise everything is a little likely, so a piece has to beat them all together
    for (const p of list) {
      const { v, from, at, L } = p, floor = OWN_BARS[this.ease] * p.ease * L;
      if (p.hit && p.wait > 2) { // all said. Wait 0.24 s, because "computers" is not "computer", unless the next word starts sooner. Not after "claude": no word goes on from there, and people let it ring like "clauds"
        const k = at[L] * 500, hi = top[at[L]]; let all = 0, on = 0; for (let i = 0; i < 500; i++) all += Math.exp(z[k + i] - hi); for (const i of this.inside) on += Math.exp(z[k + i] - hi);
        if (on > 0.5 * all) this.forget(p, p.hit.n); else if (all - on - Math.exp(z[k] - hi) - Math.exp(z[k + 2] - hi) > 0.4 * all) p.hit.sure = true;
      }
      for (let s = L; s > 0; s--) { // from the end, so one row says one piece at most
        const k = at[s] * 500, j = (s > 1 ? at[s - 1] : 0), stay = s < L && v[s] > OVER && n - from[s] <= p.most ? v[s] + z[k] - top[at[s]] : OVER, go = s === 1 || v[s - 1] > OVER && n - from[s - 1] <= p.most ? v[s - 1] + z[j * 500 + p.y[s - 1]] - sum[j] : OVER;
        if (s === L) { if (go >= floor && !(p.hit && p.hit.sum >= go)) p.hit = { sum: go, n, from: L > 1 ? from[L - 1] : n }; continue; }
        if (go >= stay) { v[s] = go; from[s] = s > 1 ? from[s - 1] : n; } else v[s] = stay;
        if (v[s] < floor) v[s] = OVER;
      }
      if (p.hit && (p.hit.sure || n - p.hit.n >= p.wait)) { const score = p.hit.sum / L, long = p.hit.n - p.hit.from; if (!won || long > won.long || long === won.long && score > won.score) won = { i: p.i, score, back: n - p.hit.n, long }; }   // "yo computer" goes before "computer"
    }
    if (won) for (const p of list) this.forget(p, n - won.back); return won;   // one time said, one time heard
  }
}
const own = new Own();
// ---- putting it together ----
const mel = new Mel(), enc = new Encoder(), who = new Voice(), words = new Words(); let writing = false, guess = '', phrase, head, resample = null, owner = null, learning = false, past = [];
let frames = [], busy = false, seen = true, bar = 0.7, streak = 0, rest = 0, best = 0, floor = null, calm = 0, ticks = 0;
let tail = [], sinceWake = 0, first = false, replay = false, mark = 0, exact = false;   // the last two seconds, kept so that words right behind "Hey Claude" are not lost
let armed = true, low = 0, since = 99, near = 0, nearAt = 0, quietRows = 0, lateAt = 0, voiceBar = 0.38;

async function work() {
  if (busy || !phrase) return; busy = true;
  try {
    while (frames.length >= 45) { // the model takes 45 frames at a time and moves on by 32 (0.32 s)
      if (calm > 15) { armed = true; near = 0; own.clear(); if (frames.length > 77) frames.splice(0, frames.length - 77); break; } // quiet room: rest, but keep the last 0.8 s so the start of a word is never lost
      if (frames.length > 300 && Date.now() - lateAt > 60000) { lateAt = Date.now(); self.postMessage({ type: 'late', s: frames.length / 100 }); }
      if (frames.length > 900) frames.splice(0, 640);                                         // very busy PC: skip ahead
      const part = frames.slice(0, 45); frames.splice(0, 32);
      const out = await enc.run(part), n = head.inputs;
      for (let r = 0; r * n < out.length; r++) {
        const row = out.subarray(r * n, r * n + n), z = phrase.step(row);
        if (writing) {
          if (replay) { replay = false; mark = Math.max(0, tail.length - sinceWake); for (const old of tail.splice(0)) guess = await words.step(old); }
          guess = await words.step(row); if (first) guess = words.after(mark, exact); armed = false; low = 0; near = 0; continue;
        }
        tail.push(row.slice()); if (tail.length > 50) tail.shift(); sinceWake++;
        const mine = learning ? null : await own.step(row);   // one of your own phrases? Not within a second of another wake: one time said, one wake
        if (mine && since >= 25 && !writing) {
          streak = 0; armed = false; low = 0; since = 0; near = 0; best = 0; sinceWake = mine.back; exact = true; let same = null; const score = Math.exp(mine.score), by = own.said[mine.i];
          if (owner) { const all = past.concat(part), end = past.length + Math.min(45, 4 * r + 17) - 4 * mine.back, from = Math.max(0, end - 200, Math.min(end - 150, end - 4 * mine.long - 22)); same = alike(await who.print(all.slice(from, end)), owner); }   // the whole phrase, 1.5 to 2 s
          self.postMessage(same !== null && same < OWN_VOICE[own.ease] ? { type: 'other', same, score, by } : { type: 'wake', score, same, by }); continue;
        }
        // One "Hey Claude", one wake: it listens again as soon as the phrase has faded, not after a fixed pause, so saying it again right away counts.
        since++; low = z < 0.2 ? low + 1 : 0; if (!armed && low >= 4 && since >= 9) { armed = true; best = 0; near = 0; }
        if (rest > 0) { rest--; continue; }
        if (!armed) continue;
        best = Math.max(best * 0.9, z); streak = z > bar ? streak + 1 : 0;
        if (streak < head.need) { // close, but not sure enough: say so, and the person can turn it up
          near = Math.max(near, z); quietRows = z < 0.1 ? quietRows + 1 : 0;
          if (quietRows > 12) { if (near > Math.max(0.12, bar * 0.45) && Date.now() - nearAt > 3000) { nearAt = Date.now(); self.postMessage({ type: 'near', score: near }); } near = 0; }
          continue;
        }
        streak = 0; armed = false; low = 0; since = 0; near = 0; sinceWake = 0; exact = false; own.clear(); if (learning) rest = 20; let same = null;
        if (learning || owner) { const all = past.concat(part), end = past.length + Math.min(45, 4 * r + 17), v = await who.print(all.slice(Math.max(0, end - 115), end)); if (learning) { self.postMessage({ type: 'learned', v }); continue; } same = alike(v, owner); }
        self.postMessage(same !== null && same < voiceBar ? { type: 'other', same, score: best } : { type: 'wake', score: best, same });
      }
      if (writing && guess !== words.said) { words.said = guess; self.postMessage({ type: 'words', text: guess }); }   // once per 0.32 s, so the words don't flicker
      past = past.concat(part.slice(0, 32)).slice(-220);
    }
  } catch (e) { self.postMessage({ type: 'error', text: String(e && e.message || e) }); }
  busy = false;
}

// The last seconds of sound, only in memory: for the careful ears, when Claude could not hear you yet. Thrown away as soon as it is not needed.
let heard = [], from = 0, seen10 = 0;
const lately = () => { const a = heard.slice(Math.max(0, heard.length - (seen10 - from))); let n = 0; for (const c of a) n += c.length; const o = new Float32Array(n); n = 0; for (const c of a) { o.set(c, n); n += c.length; } return o; };
function sound(x) { // 0.1 s of 16 kHz sound, -1 to 1
  heard.push(x); seen10++; if (heard.length > (writing ? 400 : 30)) heard.shift();
  if (seen || writing) { let e = 0; for (const v of x) e += v * v; const db = 10 * Math.log10(e / x.length + 1e-9); self.postMessage({ type: 'level', v: Math.min(1, Math.max(0, (db + 55) / 38)) }); }
  else if (++ticks % 30 === 0) self.postMessage({ type: 'alive' });
  let hi = -99, lo = 99;
  for (const f of mel.push(x)) { let s = 0; for (let b = 8; b < 64; b++) s += f[b]; s /= 56; hi = Math.max(hi, s); lo = Math.min(lo, s); frames.push(f); }
  if (hi > -99) { // how loud is this next to the room's own noise?
    floor = floor === null ? lo : lo < floor ? floor + (lo - floor) * 0.3 : floor + Math.min(0.02, (lo - floor) * 0.02);
    calm = hi - floor < 1.2 ? calm + 1 : 0;
  }
  work();
}

const get = async (name, tick) => {
  const r = await fetch(name); if (!r.ok) throw new Error(name + ' did not load (' + r.status + ')');
  const all = [], rd = r.body.getReader(); let n = 0; for (;;) { const { done, value } = await rd.read(); if (done) break; all.push(value); n += value.length; tick?.(value.length); }
  const out = new Uint8Array(n); let p = 0; for (const c of all) { out.set(c, p); p += c.length; } return out.buffer;
};
// The models are kept as base64 text, because Claude's pages only serve text, scripts, pictures and wasm.
const open64 = buf => { const t = new Uint8Array(buf), map = new Uint8Array(128); 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'.split('').forEach((c, i) => { map[c.charCodeAt(0)] = i; }); const pad = t[t.length - 1] === 61 ? t[t.length - 2] === 61 ? 2 : 1 : 0, out = new Uint8Array(t.length / 4 * 3 - pad); for (let i = 0, p = 0; i < t.length; i += 4) { const n = map[t[i]] << 18 | map[t[i + 1]] << 12 | map[t[i + 2]] << 6 | map[t[i + 3]]; out[p++] = n >> 16; if (p < out.length) out[p++] = n >> 8; if (p < out.length) out[p++] = n; } return out.buffer; };
async function start() {
  try {
    let got = 0; const tick = n => { got += n; self.postMessage({ type: 'progress', done: Math.min(99, Math.round(got / 311e3)) }); };
    head = JSON.parse(new TextDecoder().decode(await get('phrase.json')));
    const [wasm, model, small, voice] = await Promise.all([get('ort.wasm', tick), get('speech.txt', tick).then(open64), get('phrase.txt', tick).then(open64), get('voice.txt', tick).then(open64)]), live = JSON.parse(new TextDecoder().decode(await get('words.json', tick)));
    await enc.load(wasm, model); await enc.run(Array.from({ length: 45 }, () => new Float32Array(BINS).fill(-10))); enc.reset(); await who.load(voice); await words.load(live); own.load(words); await own.set(own.said);
    phrase = new Phrase(small, head); self.postMessage({ type: 'ready' });
  } catch (e) { self.postMessage({ type: 'error', text: String(e && e.message || e) }); }
}
self.onmessage = ({ data: m }) => {
  if (m.type === 'pcm') { resample = null; m.port.onmessage = e => sound(e.data); }
  else if (m.type === 'read') read(m.readable);
  else if (m.type === 'fresh') { frames = []; past = []; mel.left = null; floor = null; calm = 0; streak = 0; armed = true; low = 0; own.clear(); }
  else if (m.type === 'ease') { own.ease = m.ease; bar = head.bars[m.ease]; voiceBar = head.voiceBars ? head.voiceBars[m.ease] : head.voiceBar; }
  else if (m.type === 'seen') seen = m.seen;
  else if (m.type === 'open') own.set(m.phrases).catch(e => self.postMessage({ type: 'error', text: String(e && e.message || e) }));   // your own opening phrases
  else if (m.type === 'check') self.postMessage({ type: 'checked', text: m.text, why: own.check(m.text) });   // ok, short, letters, common or long
  else if (m.type === 'write') { if (writing === m.on) return; writing = m.on; own.clear(); first = replay = !!m.first; if (!m.on || !first) tail = []; if (m.on) from = seen10 - (first ? 22 : 5); else heard = heard.slice(-30); guess = ''; words.clear(); streak = 0; best = 0; }
  else if (m.type === 'sound') { const x = lately(); self.postMessage({ type: 'sound', id: m.id, x }, [x.buffer]); }
  else if (m.type === 'learn') { learning = m.on; rest = 0; }
  else if (m.type === 'owner') owner = m.v ? unit(Float32Array.from(m.v)) : null;
};
async function read(readable) { // straight from the microphone, at whatever rate it runs
  const rd = readable.getReader(); let rate = 0, hold = new Float32Array(0);
  for (;;) {
    const { done, value: a } = await rd.read().catch(() => ({ done: true })); if (done) return;
    if (a.sampleRate !== rate) { rate = a.sampleRate; resample = new Resample(rate); }
    const x = new Float32Array(a.numberOfFrames); a.copyTo(x, { planeIndex: 0, format: 'f32-planar' }); a.close();
    hold = join(hold, resample.push(x)); if (hold.length >= 1600) { sound(hold); hold = new Float32Array(0); }
  }
}
start();
