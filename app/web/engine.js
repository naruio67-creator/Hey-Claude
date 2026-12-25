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
  after(mark) {
    const { t, w } = this.beam[0], starts = []; t.forEach((k, i) => { if (!i || this.t[k].startsWith('\u2581')) starts.push(i); });
    let from = starts.find(i => w[i] > mark + 1) ?? t.length;
    for (const i of starts) { if (w[i] > mark + 7) break; const end = starts[starts.indexOf(i) + 1] ?? t.length; if (/^(claude|cloud|clouds|clawed|clod|clog|clock|claw|close|clothes|clyde|club|glad|laude|lord|quad)('s)?$/.test(this.text(t.slice(i, end)).toLowerCase())) from = end; }
    return this.text(t.slice(from));
  }
  text(t) {
    return t.map(k => this.t[k]).join('').replace(/\u2581/g, ' ').trim().toLowerCase().replace(/\bi\b/g, 'I').replace(/\bhay ?(?=cl)/g, 'hey ').replace(/\b(claud|clod|clot|clo)\b/g, 'Claude').replace(/\b(hey|up|thanks|okay|hi) (cloud|club|cla)\b/g, '$1 Claude');
  }
}

// ---- putting it together ----
const mel = new Mel(), enc = new Encoder(), who = new Voice(), words = new Words(); let writing = false, guess = '', phrase, head, resample = null, owner = null, learning = false, past = [];
let frames = [], busy = false, seen = true, bar = 0.7, streak = 0, rest = 0, best = 0, floor = null, calm = 0, ticks = 0;
let tail = [], sinceWake = 0, first = false, replay = false, mark = 0;   // the last two seconds, kept so that words right behind "Hey Claude" are not lost
let armed = true, low = 0, since = 99, near = 0, nearAt = 0, quietRows = 0, lateAt = 0, voiceBar = 0.38;

async function work() {
  if (busy || !phrase) return; busy = true;
  try {
    while (frames.length >= 45) { // the model takes 45 frames at a time and moves on by 32 (0.32 s)
      if (calm > 15) { armed = true; near = 0; if (frames.length > 77) frames.splice(0, frames.length - 77); break; } // quiet room: rest, but keep the last 0.8 s so the start of a word is never lost
      if (frames.length > 300 && Date.now() - lateAt > 60000) { lateAt = Date.now(); self.postMessage({ type: 'late', s: frames.length / 100 }); }
      if (frames.length > 900) frames.splice(0, 640);                                         // very busy PC: skip ahead
      const part = frames.slice(0, 45); frames.splice(0, 32);
      const out = await enc.run(part), n = head.inputs;
      for (let r = 0; r * n < out.length; r++) {
        const row = out.subarray(r * n, r * n + n), z = phrase.step(row);
        if (writing) {
          if (replay) { replay = false; mark = Math.max(0, tail.length - sinceWake); for (const old of tail.splice(0)) guess = await words.step(old); }
          guess = await words.step(row); if (first) guess = words.after(mark); armed = false; low = 0; near = 0; continue;
        }
        tail.push(row.slice()); if (tail.length > 50) tail.shift(); sinceWake++;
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
        streak = 0; armed = false; low = 0; since = 0; near = 0; sinceWake = 0; if (learning) rest = 20; let same = null;
        if (learning || owner) { const all = past.concat(part), end = past.length + Math.min(45, 4 * r + 17), v = await who.print(all.slice(Math.max(0, end - 115), end)); if (learning) { self.postMessage({ type: 'learned', v }); continue; } same = alike(v, owner); }
        self.postMessage(same !== null && same < voiceBar ? { type: 'other', same, score: best } : { type: 'wake', score: best, same });
      }
      if (writing && guess !== words.said) { words.said = guess; self.postMessage({ type: 'words', text: guess }); }   // once per 0.32 s, so the words don't flicker
      past = past.concat(part.slice(0, 32)).slice(-120);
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
    await enc.load(wasm, model); await enc.run(Array.from({ length: 45 }, () => new Float32Array(BINS).fill(-10))); enc.reset(); await who.load(voice); await words.load(live);
    phrase = new Phrase(small, head); self.postMessage({ type: 'ready' });
  } catch (e) { self.postMessage({ type: 'error', text: String(e && e.message || e) }); }
}
self.onmessage = ({ data: m }) => {
  if (m.type === 'pcm') { resample = null; m.port.onmessage = e => sound(e.data); }
  else if (m.type === 'read') read(m.readable);
  else if (m.type === 'fresh') { frames = []; past = []; mel.left = null; floor = null; calm = 0; streak = 0; armed = true; low = 0; }
  else if (m.type === 'ease') { bar = head.bars[m.ease]; voiceBar = head.voiceBars ? head.voiceBars[m.ease] : head.voiceBar; }
  else if (m.type === 'seen') seen = m.seen;
  else if (m.type === 'write') { if (writing === m.on) return; writing = m.on; first = replay = !!m.first; if (!m.on || !first) tail = []; if (m.on) from = seen10 - (first ? 22 : 5); else heard = heard.slice(-30); guess = ''; words.clear(); streak = 0; best = 0; }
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
