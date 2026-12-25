// The careful ears. The listener writes along roughly; when you have finished a sentence that Claude could not hear yet, this writes it down properly.
// A small speech model (Moonshine, MIT licence, see ears/LICENSE), on this PC only. It sleeps until it is needed and nothing is kept.
import * as ort from './ort.mjs';

let enc, dec, tokens, coming = null, sleep;
const get = async name => { const r = await fetch('ears/' + name); if (!r.ok) throw new Error(name + ' did not load (' + r.status + ')'); return r.arrayBuffer(); };
const wakeUp = () => coming = coming || (async () => {
  if (!ort.env.wasm.wasmBinary) { const r = await fetch('ort.wasm'); ort.env.wasm.numThreads = 1; ort.env.wasm.proxy = false; ort.env.logLevel = 'error'; ort.env.wasm.wasmBinary = await r.arrayBuffer(); }
  const [a, b, t] = await Promise.all([get('encoder.ort'), get('decoder.ort'), get('tokens.txt')]), o = { executionProviders: ['wasm'], graphOptimizationLevel: 'all' };
  enc = await ort.InferenceSession.create(new Uint8Array(a), o); dec = await ort.InferenceSession.create(new Uint8Array(b), o);
  tokens = []; for (const l of new TextDecoder().decode(t).split('\n')) { const i = l.lastIndexOf(' '); if (i > 0) tokens[+l.slice(i + 1)] = Uint8Array.from(atob(l.slice(0, i)), c => c.charCodeAt(0)); }
})().catch(e => { coming = null; throw e; });

const T = (type, data, dims) => new ort.Tensor(type, data, dims), ones = n => new BigInt64Array(n).fill(1n);
// The model takes a bit over nine seconds at a time. Longer sound is cut where it is quietest, so no word is cut in two.
const PIECE = 8.6 * 16000, pieces = x => {
  const out = []; let p = 0;
  while (x.length - p > PIECE) { let best = p + PIECE, low = Infinity; for (let i = p + 4.5 * 16000; i < p + PIECE - 1600; i += 480) { let e = 0; for (let k = i - 1600; k < i + 1600; k++) e += x[k] * x[k]; if (e < low) { low = e; best = i; } } out.push(x.slice(p, best)); p = best; }
  if (x.length - p > 3200) out.push(x.slice(p)); return out;
};
async function hear(x) { const all = []; for (const s of pieces(x)) { const t = await hearOne(s); if (t) all.push(t); } return all.join(' '); }
async function hearOne(x) { // 16 kHz sound in, text out
  let hi = 0; for (const v of x) hi = Math.max(hi, Math.abs(v)); if (hi < .002) return ''; const up = Math.min(20, .5 / hi), s = x.map(v => v * up);   // a quiet voice counts as much as a loud one
  const states = (await enc.run({ input_values: T('float32', s, [1, s.length]), attention_mask: T('int64', ones(s.length), [1, s.length]) })).last_hidden_state, n = states.dims[1];
  const names = dec.inputNames.filter(k => k.startsWith('past_key_values.')), past = {}; for (const k of names) past[k] = T('float32', new Float32Array(0), [1, 8, 0, 36]);
  const out = [], most = Math.ceil(s.length / 16000 * 6.5) + 6; let id = 1;
  for (let i = 0; i < most; i++) {
    const r = await dec.run({ input_ids: T('int64', BigInt64Array.from([BigInt(id)]), [1, 1]), encoder_hidden_states: states, encoder_attention_mask: T('int64', ones(n), [1, n]), use_cache_branch: T('bool', [i > 0], [1]), ...past });
    for (const k of names) if (i === 0 || k.includes('.decoder.')) past[k] = r[k.replace('past_key_values', 'present')];
    const z = r.logits.data, base = z.length - 32768; let best = 0; for (let k = 1; k < 32768; k++) if (z[base + k] > z[base + best]) best = k;
    if (best === 2) break; out.push(id = best);
  }
  return words(out);
}
const words = ids => { const b = []; for (const i of ids) if (tokens[i]) b.push(...tokens[i]); return new TextDecoder().decode(Uint8Array.from(b)).replace(/\u2581/g, ' ').replace(/<<?[\w/]+>?>/g, '').replace(/\s+/g, ' ').trim(); };   // the pieces are kept as base64
let queue = Promise.resolve();
self.onmessage = ({ data: m }) => { queue = queue.then(async () => {
  clearTimeout(sleep); sleep = setTimeout(() => self.postMessage({ type: 'asleep' }), 600000);   // ten minutes without a talk: the page closes this, which gives the memory back
  const t = performance.now(); try { await wakeUp(); if (!m.sound) return self.postMessage({ type: 'awake', ms: Math.round(performance.now() - t) }); const text = await hear(m.sound); self.postMessage({ type: 'heard', id: m.id, text, ms: Math.round(performance.now() - t) }); }
  catch (e) { self.postMessage({ type: 'error', id: m.id, text: String(e && e.message || e) }); }
}); };
