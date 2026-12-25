// node lab/run.mjs <part> <parts> [names]: sets off the known glitches on purpose and judges them from the watcher's samples.
import { spawn, execFileSync } from 'child_process'; import path from 'path'; import fs from 'fs';
const [part, parts, ...asked] = process.argv.slice(2), P = +part, N = +parts;
const wait = ms => new Promise(r => setTimeout(r, ms)), OUT = path.resolve('out', 'lab-' + part), SHOTS = path.join(OUT, 'shots');
const lines = []; const print = t => { console.log(t); lines.push(t); };
class Cannot extends Error {}                                  // the machine or the test itself could not do it: not the app's fault, and never a pass
const secs = ms => (ms / 1000).toFixed(1) + ' s';

// ---- the watcher ----
const TOOL = path.resolve('out/tool.exe'), SAMPLES = path.join(OUT, 'samples.txt'); let eyes, asks = new Map(), askN = 0, rest = '';
const tool = line => new Promise((ok, no) => { const id = 'q' + ++askN, t = setTimeout(() => { asks.delete(id); no(new Cannot('the watcher did not answer: ' + line)); }, 20000); asks.set(id, r => { clearTimeout(t); r.startsWith('ERR ') ? no(new Cannot(line + ': ' + r.slice(4))) : ok(r); }); eyes.stdin.write(id + ' ' + line + '\n'); });
const startEyes = () => { eyes = spawn(TOOL, ['watch', SAMPLES], { stdio: ['pipe', 'pipe', 'inherit'] }); eyes.stdout.setEncoding('utf8'); eyes.stdout.on('data', d => { rest += d; let i; while ((i = rest.indexOf('\n')) >= 0) { const l = rest.slice(0, i).trim(); rest = rest.slice(i + 1); const k = l.indexOf(' '), id = k < 0 ? l : l.slice(0, k); asks.get(id)?.(k < 0 ? '' : l.slice(k + 1)); asks.delete(id); } }); };
const NAMES = ['app', 'bar', 'claude', 'normal'];
const parse = l => { const a = l.split('|'); if (a.length < 7) return null; const s = { t: +a[0], front: a[1], order: a[2] ? a[2].split('>') : [] }; NAMES.forEach((n, i) => { const v = a[3 + i]; if (v === '-') { s[n] = null; return; } const [vis, min, x, y, w, h, alpha, cloak, through] = v.split(',').map(Number); s[n] = { vis: !!vis, min: !!min, x, y, w, h, alpha, cloak, through }; }); return s; };
const samples = (from, to) => fs.readFileSync(SAMPLES, 'utf8').split('\n').map(parse).filter(s => s && s.t >= from && s.t <= to);
const now = async () => parse(await tool('look')); let screen = { w: 1920, h: 1080 };
const open = w => !!w && w.vis && !w.min;                         // on the screen as far as Windows is concerned
const shown = w => open(w) && w.alpha !== 0 && !w.cloak && w.x < screen.w && w.y < screen.h && w.x + w.w > 0 && w.y + w.h > 0;   // and a person could see it
const covered = (s, n) => { const w = s[n], up = s.order.slice(0, s.order.indexOf(n)); return up.some(u => { const o = s[u]; return u !== 'bar' && shown(o) && o.alpha === 255 && o.x <= w.x + 8 && o.y <= w.y + 8 && o.x + o.w >= w.x + w.w - 8 && o.y + o.h >= w.y + w.h - 8; }); };
const until = async (what, f, ms, step = 60) => { const end = Date.now() + ms; for (;;) { const v = await f(); if (v) return v; if (Date.now() > end) return null; await wait(step); } };
let alarm = null; const shot = async name => { fs.mkdirSync(SHOTS, { recursive: true }); await tool('shot ' + path.join(SHOTS, name.replace(/[^\w.-]+/g, '_') + '.png')).catch(e => print('      (no screenshot: ' + e.message + ')')); };
// spells of samples where something was the case, as "from 1.2 s for 3.4 s"
const spells = (list, f, zero) => { const out = []; let a = null, b = null; for (const s of list) { if (f(s)) { a ??= s; b = s; } else if (a) { out.push([a, b]); a = null; } } if (a) out.push([a, b]); return out.map(([a, b]) => ({ from: a.t - zero, ms: b.t - a.t + 40, first: a, last: b })); };
const tellSpells = L => L.slice(0, 4).map(x => 'from ' + secs(x.from) + ' for ' + secs(x.ms) + ' (front: ' + x.first.front.slice(0, 40) + ')').join(', ') + (L.length > 4 ? ' and ' + (L.length - 4) + ' more times' : '');

// ---- the app under test, through its own page ----
let ws, wantN = 0; const wants = new Map(), PORT = 9333;
const cdp = (method, params = {}) => new Promise((ok, no) => { const id = ++wantN, t = setTimeout(() => { wants.delete(id); no(new Cannot('the app did not answer: ' + method)); }, 30000); wants.set(id, m => { clearTimeout(t); m.error ? no(new Cannot(method + ': ' + m.error.message)) : ok(m.result); }); ws.send(JSON.stringify({ id, method, params })); });
const js = async x => { const r = await cdp('Runtime.evaluate', { expression: x, awaitPromise: true, returnByValue: true }); if (r.exceptionDetails) throw new Cannot('in the app\'s page: ' + (r.exceptionDetails.exception?.description || r.exceptionDetails.text).slice(0, 200)); return r.result.value; };
const connect = async () => {
  let page; for (let i = 0; i < 160 && !page; i++) { try { page = (await (await fetch('http://127.0.0.1:' + PORT + '/json')).json()).find(p => p.url.startsWith('hey://')); } catch {} if (!page) await wait(250); }
  if (!page) throw new Cannot('the app\'s page did not come up'); ws = new WebSocket(page.webSocketDebuggerUrl); await new Promise((ok, no) => { ws.onopen = ok; ws.onerror = () => no(new Cannot('no line to the app\'s page')); }); ws.onmessage = e => { const m = JSON.parse(e.data); wants.get(m.id)?.(m); wants.delete(m.id); };
};
// the page keeps its parts inside one block, so they are fetched from the scope of one of its own buttons
const PARTS = ['wake', 'set', 'keep', 'order', 'tell', 'diary', 'paintShow', 'settle'];
const hook = async () => {
  const f = (await cdp('Runtime.evaluate', { expression: "document.getElementById('power').onclick" })).result, got = {};
  const inner = (await cdp('Runtime.getProperties', { objectId: f.objectId, ownProperties: true })).internalProperties.find(p => p.name === '[[Scopes]]');
  for (const s of (await cdp('Runtime.getProperties', { objectId: inner.value.objectId, ownProperties: true })).result) if (/^\d+$/.test(s.name)) for (const p of (await cdp('Runtime.getProperties', { objectId: s.value.objectId, ownProperties: true })).result) if (PARTS.includes(p.name) && !got[p.name] && p.value?.objectId) got[p.name] = p.value.objectId;
  const names = Object.keys(got), lost = PARTS.filter(n => !got[n]); if (lost.some(n => /wake|set|keep|diary/.test(n))) throw new Cannot('could not reach these parts of the page: ' + lost.join(', '));
  await cdp('Runtime.callFunctionOn', { objectId: f.objectId, arguments: [{ value: names.join() }, ...names.map(n => ({ objectId: got[n] }))], functionDeclaration: `function (names, ...v) { const L = globalThis.__lab = { events: [] }; names.split(',').forEach((n, i) => { L[n] = v[i]; }); L.diary.push = function (t) { L.events.push([Date.now(), String(t).replace(/^.*?  /, '')]); return Array.prototype.push.call(this, t); }; }` });
};
const events = async (from = 0) => (await js('__lab.events')).filter(e => e[0] >= from).map(([t, x]) => ({ t, x }));
const heard = (re, from, ms, no) => until('', async () => { const L = await events(from); if (no) { const bad = L.find(e => no.test(e.x)); if (bad) throw new Error('the app said "' + bad.x.slice(0, 160) + '"'); } return L.find(e => re.test(e.x)); }, ms, 80);
const state = () => js("document.getElementById('stateText').textContent");
const choose = async (show, type, fresh, more = {}) => { await js(`Object.assign(__lab.set, ${JSON.stringify({ show, type, ...(fresh == null ? {} : { fresh }), ...more })}); __lab.keep(); document.getElementById('fresh').checked = __lab.set.fresh; __lab.paintShow?.(); __lab.tell?.('hang ' + __lab.set.hang); 1`); };
const wake = async () => { const t = Date.now(); await js('__lab.wake(true, .99, .99), 1'); return t; };

// ---- the stand-in ----
const post = async (p, body) => { const r = await fetch('http://127.0.0.1:8797' + p, { method: 'POST', body, signal: AbortSignal.timeout(60000) }).catch(e => { throw new Cannot('the stand-in does not answer: ' + e.message); }); return r.text(); };
const fake = async code => { const r = JSON.parse(await post('/js', code) || 'null'); if (r && r.error) throw new Cannot('in the stand-in: ' + r.error); return r; }, fakeWin = what => post('/win?do=' + what, ''), info = async () => JSON.parse(await post('/info', ''));
const landed = async text => (await until('', () => fake(`(landed.filter(x => x.text === ${JSON.stringify(text)}).at(-1) || {}).chat`), 6000)) || null;
let away = 0; const elsewhere = async () => { const id = String(22222222 + away++) + '-aaaa-4bbb-8ccc-0123456789ab'; await fake(`go('/chat/${id}')`); await wait(250); return id; };
const short = id => id ? String(id).slice(0, 8) : 'nowhere';

// ---- setting the scene ----
const LAY = { app: [480, 30, 900, 700], normal: [20, 90, 720, 640], claude: [760, 80, 1100, 720] };
const clickNormal = () => tool(`click ${LAY.normal[0] + 180} ${LAY.normal[1] + 330}`), mouseAway = () => tool(`move ${LAY.normal[0] + 180} ${LAY.normal[1] + 560}`);
const idle = async () => { for (let i = 0; i < 3; i++) { if (await until('', async () => /^Listening$/.test(await state()), i ? 9000 : 400)) return; await js("__lab.tell('stop'), 1"); } throw new Error('the app does not come back to listening, it says "' + await state() + '"'); };
const scene = async ({ claude = 'min', page = '/new', app = 'closed', normalAt = LAY.normal } = {}) => {
  await idle(); await until('', async () => !open((await now()).bar), 6000); await fake("st.voice && endVoice('the test'); W = window; opt.think = 0; opt.reply = ''; 1").catch(() => {});
  let s = await now(); if (!open(s.claude)) { await fakeWin('restore'); await fakeWin('show'); } await tool('place claude ' + LAY.claude.join(' ')); if (page) await fake(`location.pathname === ${JSON.stringify(page)} || go(${JSON.stringify(page)})`);
  await tool('place normal ' + normalAt.join(' ')); if (claude === 'min') await fakeWin('minimize'); if (claude === 'tray') await fakeWin('close'); await clickNormal();
  if (app === 'front') { await js("window.hey.call('show')"); if (!await until('', async () => open((await now()).app), 4000)) throw new Cannot('the app\'s window did not open for the test'); await tool('place app ' + LAY.app.join(' ')); await wait(120); await tool('frame app title'); if (!await until('', async () => (await now()).front === 'app', 3000)) throw new Cannot('could not bring the app\'s window to the front'); }
  else { if (open((await now()).app)) { await js("window.hey.call('hide')"); await until('', async () => !open((await now()).app), 3000); } await clickNormal(); if (!await until('', async () => (await now()).front === 'normal', 3000)) throw new Cannot('the normal window did not come to the front, but ' + (await now()).front); }
  await wait(250);
};

// ---- conversations ----
let count = 0; const words = w => w + ' ' + ++count + ' ' + P;
const BAD = /^(nobutton|pressed|nowindow|nosend|error|broken|limit|skip|already)\b/;
const talkStart = async () => { const t = await wake(), ok = await heard(/^ok\b/, t, 25000, BAD); if (!ok) throw new Error('no conversation came up within 25 s'); return { t, ok: ok.t }; };
const speak = async (text, reply = 'Water boils at one hundred degrees.') => { const r = await fake(`speak(${JSON.stringify(text)}, ${JSON.stringify(reply)})`); if (r !== 'ok' && r !== 'no reply') throw new Error('the stand-in ' + (r === 'not heard' ? 'was not listening' : 'was cut off') + ' while "' + text + '" was said'); };
const talkEnd = async from => { await fake("speak('end the conversation', '')").catch(() => {}); const e = await heard(/^ended/, from, 12000); if (!e) throw new Error('it did not hang up'); return e.t; };
const talk = async (text = words('tell me one thing')) => { const a = await talkStart(); await wait(200); await speak(text); await wait(2300); return { ...a, text, end: await talkEnd(a.t), chat: await landed(text) }; };
const typeStart = async () => { const t = await wake(), ok = await heard(/^typing/, t, 15000, BAD); if (!ok) throw new Error('the bar did not open for typing'); if (!await until('', async () => { const s = await now(); return open(s.bar) && s.front === 'bar'; }, 4000)) throw new Error('the bar did not get the keyboard, the front is ' + (await now()).front); await wait(150); return { t, ok: ok.t }; };
const typeSend = async (text, from) => { await tool('keys ' + text); await wait(80); await tool('key enter'); const t = Date.now(); if (!await heard(/^sent/, t - 50, 12000, BAD)) throw new Error('what was typed was not sent'); return t; };
const answered = async text => { if (!await until('', () => fake(`log.some(l => l.endsWith(' answered')) && !document.querySelector('[aria-label="Currently streaming message"]')`), 15000)) throw new Cannot('the stand-in did not answer'); await wait(2000); };
const barX = async () => { const s = await now(); if (!open(s.bar)) throw new Error('the bar was already gone'); await tool(`click ${s.bar.x + s.bar.w - 30} ${s.bar.y + 30}`); const t = Date.now(); await mouseAway(); return t; };
const type = async (text = words('one short question')) => { const a = await typeStart(); a.sent = await typeSend(text); await answered(); const x = await barX(), e = await heard(/^ended/, x - 50, 8000); if (!e) throw new Error('the X did not end it'); return { ...a, text, end: e.t, chat: await landed(text) }; };
const fullType = async (text = words('one short question')) => { const t = await wake(), ok = await heard(/^opened/, t, 20000, BAD); if (!ok) throw new Error('Claude did not open for typing'); await wait(700); await fake(`setBox(${JSON.stringify(text)}); 1`); await wait(350); if (!await fake(`(b => b ? (b.click(), 1) : 0)(document.querySelector('[aria-label="Send message"]'))`)) throw new Cannot('the stand-in showed no send button'); await answered(); return { t, ok: ok.t, text, end: Date.now(), chat: await landed(text) }; };
const HOW = { 'bar+talk': ['bar', false, talk], 'quiet+talk': ['quiet', false, talk], 'bar+type': ['bar', true, type], 'full+talk': ['full', false, talk], 'full+type': ['full', true, fullType] };
let last = null; const converse = async (how, fresh = false) => { const [show, typed, go] = HOW[how]; await choose(show, typed, fresh); const r = await go(); await clickNormal(); await wait(500); return last = { how, ...r }; };

// ---- the checks: each returns { ok, saw } ----
const checks = [];
const check = (name, share, f) => checks.push({ name, share, f });

// G1: the app's window never comes back by itself, and Claude's window stays out of view
const g1 = (how, way, claude) => async () => {
  const [show, typed] = HOW[how]; await choose(show, typed, true, { hang: 6 }); await scene({ claude, app: 'front' });
  const press = Date.now(); await tool('frame app ' + (way.startsWith('min') ? 'min' : 'close'));
  if (!/now$/.test(way)) { await until('', async () => !open((await now()).app), 3000); await clickNormal(); await wait(700); }
  const before = await now(); alarm = { f: s => open(s.app) && s.t > press + 700, name: 'unasked app window' }; alarm.also = { f: s => shown(s.claude) && !covered(s, 'claude') && s.t > press + 700, name: 'unasked Claude window' };
  const c = typed ? await type() : await talk(); await mouseAway(); await wait(Math.max(0, c.end + 5200 - Date.now())); const L = samples(press, c.end + 5000), gone = L.find(s => !open(s.app));
  if (!gone) return { ok: false, saw: 'the window did not go away at all' };
  const M = L.filter(s => s.t >= gone.t), a = spells(M, s => open(s.app), c.t), b = spells(M.filter(s => s.t > press + 300), s => shown(s.claude) && !covered(s, 'claude'), c.t), end = M.at(-1);
  const saw = [a.length ? 'the app window came back ' + tellSpells(a) : 'the app window stayed away', b.length ? 'Claude\'s window came into view ' + tellSpells(b) : 'Claude\'s stayed out of view', 'front at the wake: ' + before.front + ', at the end: ' + end.front];
  return { ok: !a.length && !b.length && end.front === 'normal', saw: saw.join('; '), from: press };
};
for (const [how, a, b] of [['quiet+talk', 1, 1], ['bar+talk', 1, 2], ['bar+type', 2, 2]]) {
  check(`g1 ${how}, closed, then the normal window`, a, g1(how, 'close', 'min')); check(`g1 ${how}, closed right before`, a, g1(how, 'close now', 'min')); check(`g1 ${how}, minimized`, b, g1(how, 'min', 'min')); check(`g1 ${how}, minimized right before`, b, g1(how, 'min now', 'min'));
}
check('g1 bar+talk, closed, Claude in the tray', 2, g1('bar+talk', 'close', 'tray'));

// ---- run ----
const mine = asked.length && asked[0] !== 'all' ? checks.filter(c => asked.some(a => c.name.toLowerCase().startsWith(a.toLowerCase()) || c.name.toLowerCase().includes(a.toLowerCase()))).filter((c, i) => i % N === P - 1) : checks.filter(c => c.share === P);
if (process.env.LAB_LIST) { console.log(mine.length); process.exit(0); }
if (!mine.length) { console.log('nothing to do for this part'); process.exit(0); }
fs.rmSync(OUT, { recursive: true, force: true }); fs.mkdirSync(SHOTS, { recursive: true }); const results = []; const t00 = Date.now(); const T = () => ((Date.now() - t00) / 1000).toFixed(0).padStart(4) + ' s  ';
const say = t => print(T() + t); let app, standin, normal, fatal = '';
try {
  { const n = 16000 * 20, b = Buffer.alloc(44 + n * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + n * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22); b.writeUInt32LE(16000, 24); b.writeUInt32LE(32000, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 2, 40); for (let i = 0; i < n; i++) b.writeInt16LE(Math.round(Math.random() * 12 - 6), 44 + i * 2); fs.writeFileSync(path.join(OUT, 'quiet.wav'), b); }   // a quiet room for the microphone
  normal = spawn(TOOL, ['normal', 'Normal window', ...LAY.normal.map(String)], { stdio: 'ignore' }); startEyes(); say('screen ' + await tool('screen 1920 1080')); say(await tool('tidy'));
  const claude = path.resolve('out/stand-in/claude.exe'); for (const [k, v] of [['', 'URL:claude'], ['shell\\open\\command', `"${claude}" "%1"`]]) execFileSync('reg', ['add', 'HKCU\\Software\\Classes\\claude' + (k && '\\' + k), '/ve', '/d', v, '/f'], { stdio: 'ignore' }); execFileSync('reg', ['add', 'HKCU\\Software\\Classes\\claude', '/v', 'URL Protocol', '/d', '', '/f'], { stdio: 'ignore' });
  standin = spawn(claude, [], { stdio: 'ignore', env: { ...process.env, LAB_OUT: OUT } }); if (!await until('', () => fetch('http://127.0.0.1:8797/info').then(r => r.ok, () => false), 40000, 250)) throw new Cannot('the stand-in did not start'); say('the stand-in is up: ' + JSON.stringify(await info()));
  const home = path.join(process.env.APPDATA, 'Hey Claude'); fs.mkdirSync(home, { recursive: true }); fs.writeFileSync(path.join(home, 'window.json'), JSON.stringify({ auto: false, told: true, bounds: { x: LAY.app[0], y: LAY.app[1], width: LAY.app[2], height: LAY.app[3] } }));   // no updates in the middle of a test
  const exe = path.resolve('out/app/Hey Claude.exe'); app = spawn(exe, ['--remote-debugging-port=' + PORT, '--use-fake-device-for-media-stream', '--use-file-for-fake-audio-capture=' + path.join(OUT, 'quiet.wav')], { stdio: 'ignore' }); let died = null; app.on('exit', c => { died = c; });
  await connect(); await hook(); const version = await js("document.getElementById('version').textContent"); say('the app is up: ' + version); fs.writeFileSync(path.join(OUT, 'version.txt'), version);
  if (!await until('', () => js("/ready: /.test(__lab.diary.join('\\n'))"), 60000, 250)) throw new Cannot('the Windows part of the app did not start: ' + (await js("__lab.diary.join(' / ')"))); say('its Windows part is ready');
  await js("document.getElementById('power').click(), 1"); if (!await until('', async () => await state() === 'Listening', 60000, 250)) throw new Cannot('the app does not listen: ' + await state()); say('it listens'); await wait(500);
  (async () => { for (;;) { await wait(110); if (!alarm) continue; try { const s = await now(); for (const a of [alarm, alarm?.also]) if (a && !a.done && a.f(s)) { a.done = true; await shot(alarm.check + ' - ' + a.name); } } catch {} } })();
  for (const c of mine) {
    const t = Date.now(); let r; alarm = null; try { r = await Promise.race([(async () => { const p = c.f(); return await p; })(), wait(170000).then(() => { throw new Cannot('it took longer than 170 s'); })]); r.status = r.ok ? 'ok' : 'FAIL'; } catch (e) { r = { status: e instanceof Cannot ? 'CANNOT' : 'FAIL', saw: e.message }; if (!(e instanceof Cannot)) await shot(c.name + ' - failed'); }
    alarm = null; say((r.status + '      ').slice(0, 7) + c.name + ': ' + r.saw); results.push({ name: c.name, status: r.status, saw: r.saw, seconds: Math.round((Date.now() - t) / 1000) });
    if (r.status !== 'ok') { for (const e of (await events(t).catch(() => [])).slice(-22)) print('           ' + secs(e.t - t).padStart(7) + '  ' + e.x.slice(0, 230)); if (died !== null) { print('      the app has ended with ' + died); break; } }
  }
} catch (e) { fatal = e.message; print('CANNOT  the test itself stopped: ' + e.stack); for (const c of mine) if (!results.some(r => r.name === c.name)) results.push({ name: c.name, status: 'CANNOT', saw: fatal, seconds: 0 }); }
try { await shot('the end'); } catch {}
try { fs.writeFileSync(path.join(OUT, 'diary.txt'), (await events()).map(e => new Date(e.t).toISOString().slice(11, 23) + '  ' + e.x).join('\n') + '\n\nWhy the window closed or hid:\n' + (await js("window.hey.call('life')")).join('\n') + '\n\nErrors:\n' + (await js("localStorage['hey-claude-errors'] || 'none'"))); } catch (e) { print('no diary: ' + e.message); }
try { fs.appendFileSync(path.join(OUT, 'stand-in.log'), '\npage: ' + (await fake('log.join("\\n")'))); } catch {}
const wide = Math.max(...results.map(r => r.name.length)); print(''); for (const r of results) print((r.status + '      ').slice(0, 7) + r.name.padEnd(wide) + '  ' + r.seconds + ' s'); fs.writeFileSync(path.join(OUT, 'results.json'), JSON.stringify(results, null, 1)); fs.writeFileSync(path.join(OUT, 'report.txt'), lines.join('\n'));
try { await tool('quit'); } catch {} for (const p of [normal, eyes, app, standin]) try { p?.kill(); } catch {} process.exit(0);
