// node lab/run.mjs <part> <parts> [names]: sets off the known glitches on purpose and judges them from the watcher's samples.
import { spawn, execFileSync } from 'child_process'; import path from 'path'; import fs from 'fs';
const [part, parts, ...asked] = process.argv.slice(2), P = +part, N = +parts;
const wait = ms => new Promise(r => setTimeout(r, ms)), OUT = path.resolve('out', 'lab-' + part), SHOTS = path.join(OUT, 'shots');
const lines = []; const print = t => { console.log(t); lines.push(t); };
class Cannot extends Error {}                                  // the machine or the test itself could not do it: not the app's fault, and never a pass
const secs = ms => (ms / 1000).toFixed(1) + ' s';

// ---- the watcher ----
const TOOL = path.resolve('out/tool.exe'), SAMPLES = path.join(OUT, 'samples.txt'); const trail = []; let eyes, asks = new Map(), askN = 0, rest = '';
const tool = line => new Promise((ok, no) => { const id = 'q' + ++askN, t = setTimeout(() => { asks.delete(id); no(new Cannot('the watcher did not answer: ' + line)); }, 20000); asks.set(id, r => { clearTimeout(t); if (!/^(look|now|shot|move)/.test(line)) trail.push([Date.now(), line + (r && r !== 'ok' ? ' -> ' + r : '')]); r.startsWith('ERR ') ? no(new Cannot(line + ': ' + r.slice(4))) : ok(r); }); eyes.stdin.write(id + ' ' + line + '\n'); });
const startEyes = () => { eyes = spawn(TOOL, ['watch', SAMPLES], { stdio: ['pipe', 'pipe', 'inherit'] }); eyes.stdout.setEncoding('utf8'); eyes.stdout.on('data', d => { rest += d; let i; while ((i = rest.indexOf('\n')) >= 0) { const l = rest.slice(0, i).trim(); rest = rest.slice(i + 1); const k = l.indexOf(' '), id = k < 0 ? l : l.slice(0, k); asks.get(id)?.(k < 0 ? '' : l.slice(k + 1)); asks.delete(id); } }); };
const NAMES = ['app', 'bar', 'claude', 'normal', 'second'];
const parse = l => { const a = l.split('|'); if (a.length < 8) return null; const s = { t: +a[0], front: a[1], order: a[2] ? a[2].split('>') : [] }; NAMES.forEach((n, i) => { const v = a[3 + i]; if (v === '-') { s[n] = null; return; } const [vis, min, x, y, w, h, alpha, cloak, through, top] = v.split(',').map(Number); s[n] = { vis: !!vis, min: !!min, x, y, w, h, alpha, cloak, through, top: !!top }; }); return s; };
const samples = (from, to) => fs.readFileSync(SAMPLES, 'utf8').split('\n').map(parse).filter(s => s && s.t >= from && s.t <= to);
const now = async () => parse(await tool('look')); let screen = { w: 1920, h: 1080 };
const open = w => !!w && w.vis && !w.min;                         // on the screen as far as Windows is concerned
const shown = w => open(w) && w.alpha !== 0 && !w.cloak && w.x < screen.w && w.y < screen.h && w.x + w.w > 0 && w.y + w.h > 0;   // and a person could see it
const covered = (s, n) => { const w = s[n], up = s.order.slice(0, s.order.indexOf(n)); return up.some(u => { const o = s[u]; return u !== 'bar' && shown(o) && o.alpha === 255 && o.x <= w.x + 8 && o.y <= w.y + 8 && o.x + o.w >= w.x + w.w - 8 && o.y + o.h >= w.y + w.h - 8; }); };
const until = async (what, f, ms, step = 60) => { const end = Date.now() + ms; for (;;) { const v = await f(); if (v) return v; if (Date.now() > end) return null; await wait(step); } };
const word = w => !w ? 'gone' : !w.vis ? 'hidden' : w.min ? 'minimized' : w.cloak ? 'cloaked' : w.alpha === 0 ? 'SEE-THROUGH' : w.alpha > 0 && w.alpha < 255 ? 'alpha ' + w.alpha : 'on screen';
const digest = (list, zero, most = 34) => { const out = []; let was = ''; for (const s of list) { const k = 'front ' + s.front.slice(0, 44) + ' | order ' + (s.order.join('>') || '-') + ' | ' + NAMES.filter(n => n !== 'second' || open(s[n])).map(n => n + ' ' + word(s[n]) + (n === 'claude' && s[n]?.top ? ' TOPMOST' : '')).join(', '); if (k !== was) { out.push(((s.t - zero) / 1000).toFixed(2).padStart(8) + ' s  ' + k); was = k; } } return out.length > most ? out.slice(0, most - 8).concat('        ... ' + (out.length - most) + ' more changes ...', out.slice(-8)) : out; };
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
  if (!await until('', () => js("!!document.getElementById('power')?.onclick").catch(() => false), 20000, 100)) throw new Cannot('the app\'s page did not get ready');
  await cdp('Debugger.enable'); const f = (await cdp('Runtime.evaluate', { expression: "document.getElementById('power').onclick" })).result, got = {};   // the scopes only show while this is on
  const inner = (await cdp('Runtime.getProperties', { objectId: f.objectId, ownProperties: true })).internalProperties.find(p => p.name === '[[Scopes]]');
  for (const s of (await cdp('Runtime.getProperties', { objectId: inner.value.objectId, ownProperties: true })).result) if (/^\d+$/.test(s.name)) for (const p of (await cdp('Runtime.getProperties', { objectId: s.value.objectId, ownProperties: true })).result) if (PARTS.includes(p.name) && !got[p.name] && p.value?.objectId) got[p.name] = p.value.objectId;
  await cdp('Debugger.disable'); const names = Object.keys(got), lost = PARTS.filter(n => !got[n]); if (lost.some(n => /wake|set|keep|diary/.test(n))) throw new Cannot('could not reach these parts of the page: ' + lost.join(', '));
  await cdp('Runtime.callFunctionOn', { objectId: f.objectId, arguments: [{ value: names.join() }, ...names.map(n => ({ objectId: got[n] }))], functionDeclaration: `function (names, ...v) { const L = globalThis.__lab = { events: [] }; names.split(',').forEach((n, i) => { L[n] = v[i]; }); L.diary.push = function (t) { L.events.push([Date.now(), String(t).replace(/^.*?  /, '')]); return Array.prototype.push.call(this, t); }; }` });
};
const events = async (from = 0) => (await js('__lab.events')).filter(e => e[0] >= from).map(([t, x]) => ({ t, x }));
const heard = (re, from, ms, no) => until('', async () => { const L = await events(from); if (no) { const bad = L.find(e => no.test(e.x)); if (bad) throw new Error('the app said "' + bad.x.slice(0, 160) + '"'); } return L.find(e => re.test(e.x)); }, ms, 80);
const state = () => js("document.getElementById('stateText').textContent");
const choose = async (show, type, fresh, more = {}) => { await js(`Object.assign(__lab.set, ${JSON.stringify({ show, type, ...(fresh == null ? {} : { fresh }), ...more })}); __lab.keep(); document.getElementById('fresh').checked = __lab.set.fresh; __lab.paintShow?.(); __lab.tell?.('hang ' + __lab.set.hang); 1`); };
let older = []; const likeNew = async () => { // the page and its Windows part start over with nothing remembered: no last chat
  older = older.concat(await events()); await js("localStorage.clear(), localStorage.setItem('hey-claude', JSON.stringify({ on: true, ran: true, fresh: false, later: true })), 1"); await cdp('Page.reload'); await wait(700);
  if (!await until('', () => js("typeof __lab === 'undefined' && document.readyState === 'complete' && !!document.getElementById('power')?.onclick").catch(() => false), 20000, 150)) throw new Cannot('the page did not start over'); await hook(); await up(); };
const up = async () => { if (!await until('', () => js("/ready: /.test(__lab.diary.join('\\n'))"), 60000, 200)) throw new Cannot('the Windows part of the app did not start: ' + (await js("__lab.diary.join(' / ')"))); if (!await until('', async () => await state() === 'Listening', 60000, 200)) throw new Cannot('the app does not listen: ' + await state()); await wait(300); };
const wake = async () => { last = null; const t = Date.now(); await js('__lab.wake(true, .99, .99), 1'); return t; };

// ---- the stand-in ----
const post = async (p, body) => { const r = await fetch('http://127.0.0.1:8797' + p, { method: 'POST', body, signal: AbortSignal.timeout(60000) }).catch(e => { throw new Cannot('the stand-in does not answer: ' + e.message); }); return r.text(); };
const fake = async code => { const r = JSON.parse(await post('/js', code) || 'null'); if (r && r.error) throw new Cannot('in the stand-in: ' + r.error); return r; }, fakeWin = what => post('/win?do=' + what, ''), info = async () => JSON.parse(await post('/info', ''));
const landed = async text => (await until('', () => fake(`(landed.filter(x => x.text === ${JSON.stringify(text)}).at(-1) || {}).chat`), 6000)) || null;
let standin; const CLAUDE = path.resolve('out/stand-in/claude.exe'), startFake = async env => {
  if (standin) { await post('/quit', '').catch(() => {}); await wait(1500); }
  standin = spawn(CLAUDE, [], { stdio: 'ignore', env: { ...process.env, LAB_OUT: OUT, ...env } }); if (!await until('', () => fetch('http://127.0.0.1:8797/info').then(r => r.ok, () => false), 40000, 250)) throw new Cannot('the stand-in did not start'); last = null; };
// what happened inside the stand-in: its window coming to the front, and which of its buttons were pressed
const inside = async (from, to) => { const own = fs.readFileSync(path.join(OUT, 'stand-in.log'), 'utf8').split('\n').filter(l => /window (focus|blur)|link /.test(l)), page = (await fake('log')).filter(l => / (pressed|page|voice|sent)\b/.test(l)); return own.concat(page).map(l => [+l.slice(0, 13), l.slice(14)]).filter(x => x[0] >= from && x[0] <= to).sort((a, b) => a[0] - b[0]); };
let away = 0; const elsewhere = async () => { const id = String(22222222 + away++) + '-aaaa-4bbb-8ccc-0123456789ab'; await fake(`go('/chat/${id}')`); await wait(250); return id; };
const short = id => id ? String(id).slice(0, 8) : 'nowhere';

// ---- setting the scene ----
const LAY = { app: [480, 30, 900, 700], normal: [20, 90, 720, 640], claude: [760, 80, 1100, 720] };
let NOR = LAY.normal; const clickNormal = () => tool(`click ${NOR[0] + 180} ${NOR[1] + 330}`), mouseAway = () => tool(`move ${NOR[0] + 180} ${NOR[1] + Math.min(560, NOR[3] - 60)}`);
const idle = async () => { for (let i = 0; i < 3; i++) { if (await until('', async () => /^Listening$/.test(await state()), i ? 9000 : 400)) return; await js("__lab.tell('stop'), 1"); } throw new Error('the app does not come back to listening, it says "' + await state() + '"'); };
const scene = async ({ claude = 'min', page = '/new', app = 'closed', normalAt = LAY.normal, alone } = {}) => {
  await idle(); await until('', async () => !open((await now()).bar), 6000); await fake("st.voice && endVoice('the test'); W = window; opt.think = 0; opt.reply = ''; 1").catch(() => {});
  let s = await now(); if (!open(s.claude)) { await fakeWin('restore'); await fakeWin('show'); } await tool('place claude ' + LAY.claude.join(' ')); if (page) await fake(`location.pathname === ${JSON.stringify(page)} || go(${JSON.stringify(page)})`);
  NOR = normalAt; await tool('place normal ' + normalAt.join(' ')); await tool('under claude normal'); await tool('aside second'); if (alone) await tool('aside normal'); if (claude === 'min') await fakeWin('minimize'); if (claude === 'tray') await fakeWin('close'); if (!alone) await clickNormal();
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
const answered = async text => { if (!await until('', () => fake(`(landed.filter(x => x.text === ${JSON.stringify(text)}).at(-1) || {}).done`), 20000)) throw new Cannot('the stand-in did not answer'); await wait(2000); };
const barX = async () => { const s = await now(); if (!open(s.bar)) throw new Error('the bar was already gone'); await tool(`click ${s.bar.x + s.bar.w - 30} ${s.bar.y + 30}`); const t = Date.now(); await mouseAway(); return t; };
const type = async (text = words('one short question')) => { const a = await typeStart(); a.sent = await typeSend(text); await answered(text); a.x = await barX(); const e = await heard(/^ended/, a.x - 150, 8000); if (!e) throw new Error('the X did not end it'); return { ...a, text, end: e.t, chat: await landed(text) }; };
const fullType = async (text = words('one short question')) => { const t = await wake(), ok = await heard(/^opened/, t, 20000, BAD); if (!ok) throw new Error('Claude did not open for typing'); await wait(700); await fake(`setBox(${JSON.stringify(text)}); 1`); await wait(350); if (!await fake(`(b => b ? (b.click(), 1) : 0)(document.querySelector('[aria-label="Send message"]'))`)) throw new Cannot('the stand-in showed no send button'); await answered(text); return { t, ok: ok.t, text, end: Date.now(), chat: await landed(text) }; };
const HOW = { 'bar+talk': ['bar', false, talk], 'quiet+talk': ['quiet', false, talk], 'bar+type': ['bar', true, type], 'full+talk': ['full', false, talk], 'full+type': ['full', true, fullType] };
let last = null; const converse = async (how, fresh = false) => { last = null; const [show, typed, go] = HOW[how]; await choose(show, typed, fresh); await idle(); const r = await go(); if (!r.chat) throw new Cannot('the message is not in any chat'); await clickNormal(); await wait(600); return last = { how, ...r }; };   // fresh: null leaves the switch as it is

// ---- the checks: each returns { ok, saw } ----
const checks = [];
const check = (name, share, f) => checks.push({ name, share, f });

// G1: the app's window never comes back by itself, and Claude's window stays out of view
const g1 = (how, way, claude = 'min', alone = false) => async () => {
  const [show, typed] = HOW[how], min = way.startsWith('min'), late = /after/.test(way); await choose(show, typed, true, { hang: 6 }); await scene({ claude, app: 'front', alone }); let press = Date.now(), c, before, F = '';
  const close = async () => { press = Date.now(); await tool('frame app ' + (min ? 'min' : 'close')); if (late || /before/.test(way)) setTimeout(() => tool('fronts').then(x => { F = x; }, () => {}), 1100); };
  const watchFor = () => { const from = press + 700; alarm = { f: s => open(s.app) && s.t > from, name: 'unasked app window', also: { f: s => shown(s.claude) && !covered(s, 'claude') && s.t > from, name: 'unasked Claude window' } }; };
  if (late) { // it was in front when the phrase came, and is closed while the conversation goes on
    before = await now(); const a = typed ? await typeStart() : await talkStart(); await close(); await wait(500); watchFor(); const text = words(typed ? 'one short question' : 'tell me one thing');
    if (typed) { const s = await now(); await tool(`click ${s.bar.x + 200} ${s.bar.y + 30}`); await wait(200); await typeSend(text); await answered(text); await barX(); const e = await heard(/^ended/, a.t, 8000); if (!e) throw new Error('the X did not end it'); c = { ...a, end: e.t }; }
    else { await speak(text); await wait(2300); c = { ...a, end: await talkEnd(a.t) }; }
  } else {
    await close(); if (!/before/.test(way)) { await until('', async () => !open((await now()).app), 3000); await clickNormal(); await wait(700); } before = await now(); watchFor(); c = typed ? await type() : await talk();
  }
  await mouseAway(); await wait(Math.max(0, c.end + 5200 - Date.now())); const L = samples(press, c.end + 5000), gone = L.find(s => !open(s.app)); if (!gone) throw new Cannot('the click did not ' + (min ? 'minimize' : 'close') + ' the window');
  const M = L.filter(s => s.t >= gone.t), a = spells(M, s => open(s.app), c.t), b = spells(M.filter(s => s.t > press + 300), s => shown(s.claude) && !covered(s, 'claude'), c.t), end = M.at(-1), after = M.find(s => s.t > gone.t + 1100) || end, fine = end.front === 'normal' || !late && end.front === before.front || late && end.front === after.front || alone;
  return { ok: !a.length && !b.length && fine, from: press - 300, zero: c.t, note: F && 'front after the ' + (min ? 'minimize' : 'X') + ': ' + F, saw: [a.length ? 'the app window CAME BACK ' + tellSpells(a) : 'the app window stayed away', b.length ? 'Claude\'s window CAME INTO VIEW ' + tellSpells(b) : 'Claude\'s stayed out of view', 'front at the wake: ' + before.front + (late ? ', 1 s after the ' + (min ? 'minimize' : 'X') + ': ' + after.front : '') + ', at the end: ' + end.front].join('; ') };
};
for (const [how, a, b] of [['quiet+talk', 1, 1], ['bar+talk', 1, 2], ['bar+type', 2, 2]]) {
  check(`g1 ${how}, closed, then the normal window`, a, g1(how, 'close')); check(`g1 ${how}, closed right before the wake`, a, g1(how, 'close before')); check(`g1 ${how}, minimized, then the normal window`, b, g1(how, 'min')); check(`g1 ${how}, minimized right before the wake`, b, g1(how, 'min before')); check(`g1 ${how}, in front at the wake, closed after it`, how === 'bar+type' ? 1 : b, g1(how, 'close after'));
}
check('g1 bar+talk, closed, Claude in the tray', 2, g1('bar+talk', 'close', 'tray'));
for (const [how, share] of [['bar+talk', 2], ['bar+type', 1]]) check(`g1 ${how}, closed right before the wake, no other window open`, share, g1(how, 'close before', 'min', true));
check('g1 net, another program shows the hidden app window', 2, async () => {
  await scene({ claude: 'min', app: 'front' }); await tool('frame app close'); if (!await until('', async () => !open((await now()).app), 3000)) throw new Cannot('the click did not close the window'); await clickNormal(); await wait(1200); const had = (await js("window.hey.call('life')")).length, t = Date.now(), poke = await tool('poke app'); await wait(2500);
  const L = samples(t - 100, Date.now()), seen = spells(L, s => open(s.app), t), life = (await js("window.hey.call('life')")).slice(-3).join(' / '), up = seen.reduce((n, x) => n + x.ms, 0), gone = !open(L.at(-1).app); if (!gone) await js("window.hey.call('hide')"); await clickNormal();
  return { ok: gone && up <= 400 && /came up by itself, hidden again/.test(life), from: t - 100, zero: t, note: 'life: ' + life, saw: `${poke}; it was visible ${seen.length ? tellSpells(seen) : 'at no time'}${gone ? ', then hidden again' : ', and it STAYED OPEN'}` };
});
for (const min of [false, true]) check(`g1 front, ${min ? 'minimized' : 'closed'} with no wake at all, the window behind gets the front`, 2, async () => {
  await scene({ claude: 'min', app: 'front' }); const press = Date.now(); await tool('frame app ' + (min ? 'min' : 'close')); await wait(1800); const L = samples(press, Date.now()), gone = L.find(s => !open(s.app)); if (!gone) throw new Cannot('the click did not do it'); const held = spells(L.filter(s => s.t >= gone.t), s => s.front === 'app', gone.t);
  return { ok: L.at(-1).front === 'normal', from: press, zero: press, saw: 'front after it: ' + L.at(-1).front + (held.length ? '; the hidden app window itself still counted as the front ' + tellSpells(held) : '') };
});

// G2: with "New chat each time" off it goes on in the same chat, whichever way it is used
const place = (one, two, el) => two === one ? 'the same chat' : two === el ? 'the chat Claude happened to show, ' + short(el) : 'a different chat, ' + short(two);
const g2 = (a, b) => async () => {
  if (last?.how !== a || last.fresh) { await scene({ claude: 'view' }); await converse(a); } const one = last, el = await elsewhere(), two = await converse(b);
  return { ok: two.chat === one.chat, saw: `${a} was in chat ${short(one.chat)}; ${b} after it went to ${place(one.chat, two.chat, el)}` };
};
const chain = ['bar+talk', 'bar+talk', 'quiet+talk', 'quiet+talk', 'full+talk', 'full+talk', 'full+type', 'full+type', 'bar+type', 'bar+type', 'bar+talk'];
for (let i = 1; i < chain.length; i++) check(chain[i] === chain[i - 1] ? `g2 ${chain[i]} twice, same chat` : `g2 ${chain[i - 1]}, then ${chain[i]}, same chat`, 3, g2(chain[i - 1], chain[i]));
for (const how of ['quiet+talk', 'full+talk']) check(`x1 after the X of the bar, ${how} still starts`, 1, async () => { await scene({ claude: 'view' }); await converse('bar+type'); await wait(500); const r = await converse(how); return { ok: true, saw: 'it started and landed in chat ' + short(r.chat) }; });
const cover = (how, keep) => async () => { // Chromium stops drawing a page that is fully covered, and then its buttons do not change for the helper either
  if (keep) await startFake({ LAB_KEEP: '1' }); let seen = ''; try {
    const [show, typed, go] = HOW[how]; await choose(show, typed, true); await scene({ claude: 'min', normalAt: [-8, -8, screen.w + 16, screen.h - 24] }); const t = Date.now(); setTimeout(() => info().then(i => { seen = `4 s after the wake the page is "${i.vis}", voice "${i.voice}"`; }, () => {}), 4000);
    let c, bad = ''; try { c = await go(); } catch (e) { if (e instanceof Cannot) throw e; bad = e.message; } await clickNormal(); const read = (await js("JSON.parse(localStorage['hey-claude-recent'] || '[]')[0]")) || {}, took = (await events(t)).find(e => /^(ok|sent)/.test(e.x)), got = !!c && read.q === c.text && !!read.a;
    return { ok: got, zero: t, from: t - 200, note: seen, saw: bad || `it ${typed ? 'sent the message' : 'could hear'} ${secs(took.t - t)} after the wake; the answer was ${got ? 'read: "' + read.a.slice(0, 40) + '"' : 'NOT read'}` };
  } finally { if (keep) await startFake({}); }
};
for (const how of ['bar+talk', 'bar+type']) { check(`x2 a window over the whole screen in front, ${how} works`, 3, cover(how, false)); check(`x3 the same with a stand-in that draws while covered, ${how}`, 0, cover(how, true)); }   // x3 only by name: is the covering the reason?
for (const n of [1, 2, 3]) check(`g2 bar+type, first message, X after ${n} s, same chat`, 4, async () => {
  await scene({ claude: 'view' }); await likeNew(); await choose('bar', true, false); await fake("opt.think = 2600; opt.reply = 'A longer answer that takes its time, '.repeat(6); 1"); const a = await typeStart(), text = words('the first message'), sent = await typeSend(text); const seen = (await heard(/^sent/, sent - 50, 5000)).t;
  await wait(seen + n * 1000 - Date.now()); const x = await barX(), e = await heard(/^ended/, x - 150, 9000); if (!e) throw new Error('the X did not end it'); const one = await landed(text); await clickNormal(); await answered(text); await fake("opt.think = 0; opt.reply = ''; 1"); const el = await elsewhere(), two = await converse('bar+type');
  return { ok: two.chat === one, saw: `the X came ${secs(x - seen)} after sending; the first message is in chat ${short(one)}, the next one went to ${place(one, two.chat, el)}` };
});
for (const after of [false, true]) check(`g2 Hey Claude again ${after ? 'after an answer' : 'with half a message'} in the bar`, 4, async () => {
  if (last?.how !== 'bar+type') { await scene({ claude: 'view' }); await converse('bar+type'); } const one = last, el = await elsewhere(); last = null; await choose('bar', true, false); await idle(); await typeStart(); let was = 'half a thought';
  if (after) { was = words('a question before'); await typeSend(was); await answered(was); } else await tool('keys ' + was); await wait(400); await shot(`g2 again ${after ? 'after an answer' : 'half'} - before`);
  const t = await wake(); if (!await heard(/^typing/, t, 12000, BAD)) throw new Error('a second "Hey Claude" did nothing'); await until('', async () => { const s = await now(); return open(s.bar) && s.front === 'bar'; }, 3000); await wait(400); await shot(`g2 again ${after ? 'after an answer' : 'half'} - after`);
  const text = words('the whole message'), n = await fake('landed.length'); await typeSend(text); await until('', async () => await fake('landed.length') > n, 6000); const got = await fake('landed.at(-1)'); await answered(got.text); await barX(); await clickNormal(); await wait(600);
  return { ok: got.text === text && got.chat === one.chat, saw: `the box ${got.text === text ? 'was empty' : 'still held "' + got.text.replace(text, '') + '"'}; the message went to ${place(one.chat, got.chat, el)}` };
});

// G3: typing. Half a reply is never thrown away, and Claude's own window is left alone
const reply = async () => { // an answer in the bar, and the cursor in it for the next question
  await choose('bar', true, true, { hang: 6 }); await scene({ claude: 'min' }); const a = await typeStart(), text = words('one short question'); await typeSend(text); await answered(text); const s = await now(); if (!open(s.bar)) throw new Error('the bar was gone right after the answer');
  if (s.front !== 'bar') await tool(`click ${s.bar.x + 200} ${s.bar.y + 30}`); await mouseAway(); if (!await until('', async () => (await now()).front === 'bar', 2500)) throw new Error('a click on the bar did not give it the keyboard'); return { ...a, chat: await landed(text) };
};
check('g3 words cleared, it closes by itself', 4, async () => {
  await reply(); const some = 'never mind this'; await tool('keys ' + some); await wait(1500); if (!open((await now()).bar)) throw new Error('the bar closed while there were words in it'); await tool('key back ' + some.length); const t = Date.now(); await shot('g3 words cleared');
  const s = await until('', async () => { const s = await now(); return !open(s.bar) && s; }, 110000, 200); await clickNormal(); return { ok: !!s, saw: s ? `it closed ${secs(s.t - t)} after the words were cleared` : 'it was still open 110 s after the words were cleared' };
});
for (const how of ['bar+talk', 'bar+type']) check(`g3 Claude in view, ${how}, its window is left alone`, 4, async () => {
  const page = '/chat/11111111-aaaa-4bbb-8ccc-0123456789ab', [show, typed, go] = HOW[how]; await choose(show, typed, true, { hang: 6 }); await scene({ claude: 'view', page }); const s0 = await now(); if (!shown(s0.claude)) throw new Cannot('the stand-in is not in view'); await shot(`g3 ${how} in view - before`);
  alarm = { f: s => s.claude && s.claude.alpha === 0, name: 'Claude see-through' }; const c = await go(), box = w => [w.x, w.y, w.w, w.h, w.vis, w.min].join(), pair = s => s.order.filter(n => n === 'claude' || n === 'normal').join(' over '); await wait(Math.max(0, c.end + 3000 - Date.now())); await shot(`g3 ${how} in view - after`);
  const L = samples(c.t - 100, c.end + 3000), Z = c.t, moved = spells(L, s => !s.claude || box(s.claude) !== box(s0.claude), Z), thin = spells(L, s => s.claude && (s.claude.alpha !== 255 || s.claude.cloak), Z), turned = spells(L, s => pair(s) !== pair(s0), Z);
  const typing = t => typed && (t < c.sent + 800 || t > c.x - 200 && t < c.x + 800), away = spells(L, s => s.front !== 'normal' && s.front !== 'none' && !(s.front === 'bar' && typing(s.t)), Z), end = L.at(-1), at = await fake('location.pathname');
  const bad = [[moved, 'its window was moved or hidden'], [thin, 'its window was see-through (alpha ' + (thin[0]?.first.claude.alpha) + ')'], [turned, 'the order of the windows changed to ' + (turned[0] ? pair(turned[0].first) || 'nothing' : '')], [away, 'the normal window lost the keyboard']].filter(x => x[0].length);
  const steps = (await inside(c.t - 100, c.end + 3000)).map(([t, x]) => ((t - Z) / 1000).toFixed(2) + ' s ' + x).join('; ');
  return { ok: !bad.length && end.front === 'normal', from: Z - 200, zero: Z, note: 'inside the stand-in: ' + steps, saw: (bad.length ? bad.map(([L, t]) => t + ' ' + tellSpells(L)).join('; ') : 'place, alpha, order and keyboard stayed as they were') + '; at the end the front is ' + end.front + (at === page ? '' : ', and Claude shows another page than before') };
});

// G4: the switch in Settings, pressed with the mouse
const clickOn = async sel => { const [x, y] = await js(`(r => [(r.x + r.width / 2) * devicePixelRatio, (r.y + r.height / 2) * devicePixelRatio])(document.querySelector(${JSON.stringify(sel)}).getBoundingClientRect())`), [cx, cy] = (await tool('client app')).split(' ').map(Number); await tool(`click ${Math.round(cx + x)} ${Math.round(cy + y)}`); await wait(250); };
const flip = async want => {
  await idle(); await js("window.hey.call('show')"); if (!await until('', async () => open((await now()).app), 4000)) throw new Cannot('the app\'s window did not open'); await tool('place app ' + LAY.app.join(' ')); await wait(150); await tool('frame app title'); await wait(200); await clickOn('nav button[data-to=more]'); if (await js("document.getElementById('more').hidden")) throw new Cannot('the press on Settings did not arrive');
  if (await js("!!document.querySelector('#more [data-to=chats]')")) { await js("document.querySelector('#more [data-to=chats]').scrollIntoView({ block: 'center' }), 1"); await wait(150); await clickOn('#more [data-to=chats]'); }   // from 4.0 on it is a page of its own
  await js("document.getElementById('fresh').scrollIntoView({ block: 'center' }), 1"); await wait(200); if (!await js("document.getElementById('fresh').getBoundingClientRect().width > 0")) throw new Cannot('the switch is not on the screen');
  const look = () => js("[__lab.set.fresh, document.getElementById('fresh').checked, JSON.parse(localStorage['hey-claude']).fresh]"), press = async to => { await clickOn('#fresh'); await wait(250); const got = await look(); if (got.some(x => x !== to)) throw new Error(`after a click on the switch it is ${got.map(x => x ? 'on' : 'off').join(', ')} (in use, on the screen, saved), not ${to ? 'on' : 'off'}`); };
  if ((await look())[0] === want) await press(!want); await press(want); await shot('g4 switch ' + (want ? 'on' : 'off')); await tool('frame app close'); await until('', async () => !open((await now()).app), 3000); await clickNormal(); await wait(400);
};
for (const how of ['bar+talk', 'bar+type']) for (const on of [true, false]) check(`g4 ${how}, switched ${on ? 'on, a new chat' : 'off, the same chat'}`, how === 'bar+talk' ? 1 : 2, async () => {
  if (!last) { await scene({ claude: 'view' }); await converse(how, !on); } const one = last; await flip(on); const el = await elsewhere(), known = [...new Set((await fake('landed')).map(x => x.chat))].concat(el), two = await converse(how, null);
  return { ok: on ? !known.includes(two.chat) : two.chat === one.chat, saw: `the last chat was ${short(one.chat)}; after switching it ${on ? 'on' : 'off'} the next message went to ${known.includes(two.chat) ? place(one.chat, two.chat, el) : 'a new chat, ' + short(two.chat)}` };
});

// T: while Claude's window is see-through it may lie on top of everything. Nobody may see it there, and afterwards all must be as before
const HOLD = { 'partly covered': [500, 60, 760, 760], 'mostly covered': [500, 60, 1240, 760], 'fully covered': [700, 40, 1190, 800], 'maximized behind': [-8, -8, 1936, 1056] }, OLD = '/chat/11111111-aaaa-4bbb-8ccc-0123456789ab';
const stack = async (how, normalAt) => { // the normal window over Claude's, and a second window under it
  await scene({ claude: 'view', page: OLD, normalAt: normalAt || HOLD[how] || LAY.normal }); if (how === 'maximized behind') { await fakeWin('maximize'); await wait(300); } await tool('place second 900 300 700 600'); await tool('under claude normal'); await tool('under second claude'); if (how === 'minimized') await fakeWin('minimize'); if (how === 'in the tray') await fakeWin('close');
  await clickNormal(); await wait(500); const s = await now(); if (s.front !== 'normal') throw new Cannot('the normal window did not come to the front, but ' + s.front); return s; };
const pile = s => s.order.filter(n => /normal|claude|second/.test(n)).join(' over '), box = w => w && [w.x, w.y, w.w, w.h].join(), kind = w => word(w) + (w?.top ? ', still TOPMOST' : '');
const overTask = s => { const i = s.order.indexOf('taskbar'); return i < 0 || s.order.slice(0, i).some(n => n !== 'bar' && !(n === 'claude' && s.claude.alpha === 0)); };
const judgeStack = (L, s0, zero, keep) => { const bad = [], end = L.at(-1), T0 = !overTask(s0);
  const lit = spells(L, s => shown(s.claude) && s.claude.top, zero), over = spells(L, s => shown(s.claude) && s.order.includes('normal') && s.order.indexOf('claude') < s.order.indexOf('normal') && !covered(s, 'claude'), zero), task = T0 ? spells(L, overTask, zero) : [];
  if (lit.length) bad.push('Claude could be SEEN while topmost ' + tellSpells(lit)); if (over.length && !keep) bad.push('Claude could be SEEN over the normal window ' + tellSpells(over)); if (task.length) bad.push('the taskbar was behind something ' + tellSpells(task));
  if (kind(end.claude) !== kind(s0.claude)) bad.push(`Claude was ${kind(s0.claude)} and is now ${kind(end.claude)}`); if (pile(end) !== pile(s0)) bad.push(`the order was ${pile(s0)} and is now ${pile(end)}`); if (s0.claude.vis && !s0.claude.min && box(end.claude) !== box(s0.claude)) bad.push(`its place was ${box(s0.claude)} and is now ${box(end.claude)}`); if (end.front !== 'normal') bad.push('the front at the end is ' + end.front);
  const most = L.filter(s => s.claude?.top && s.claude.alpha === 0).length; return { bad, saw: `${T0 ? '' : '(the taskbar was not above the windows to begin with, so that is not judged) '}see-through and topmost in ${most} of ${L.length} samples` + (keep && over.length ? '; in view, it came over the normal window ' + tellSpells(over) + ' (see g3)' : '') }; };
const top = (sit, how) => async () => {
  await tool('pace 10'); try {
    const [show, typed, go] = HOW[how]; await choose(show, typed, true); const s0 = await stack(sit); const c = await go(); await mouseAway(); await wait(Math.max(0, c.end + 4200 - Date.now())); const L = samples(c.t - 50, c.end + 4000), j = judgeStack(L, s0, c.t, sit === 'partly covered');
    if (sit === 'minimized' || sit === 'in the tray') { await fakeWin(sit === 'minimized' ? 'restore' : 'show'); await wait(500); const s = await now(); if (word(s.claude) !== 'on screen' || s.claude.top || box(s.claude) !== LAY.claude.join()) j.bad.push(`opened again afterwards it is ${kind(s.claude)} at ${box(s.claude)}`); }
    return { ok: !j.bad.length, zero: c.t, from: c.t - 100, saw: (j.bad.length ? j.bad.join('; ') : `as before: ${pile(s0)}, Claude ${kind(s0.claude)}`) + '; ' + j.saw };
  } finally { await tool('pace 40'); await tool('aside second').catch(() => {}); }
};
for (const [sit, how] of [['partly covered', 'bar+talk'], ['mostly covered', 'bar+talk'], ['fully covered', 'bar+talk'], ['fully covered', 'bar+type'], ['maximized behind', 'bar+talk'], ['minimized', 'bar+talk'], ['minimized', 'bar+type'], ['in the tray', 'bar+talk'], ['fully covered', 'quiet+talk']]) check(`t1 Claude ${sit}, ${how}, all as before`, 5, top(sit, how));
for (const how of ['bar+type', 'bar+talk']) for (let i = 1; i <= 6; i++) check(`r${i} Claude fully covered, ${how}, again`, 0, async () => { const n = +(await tool('torn')); const r = await top('fully covered', how)(); r.saw += `; the watcher threw away ${+(await tool('torn')) - n} mixed samples`; return r; });   // only by name, for things that are a matter of timing
check('t2 clicks and keys reach the window under it', 5, async () => {
  await choose('bar', false, true); await stack('minimized', [700, 200, 1190, 520]); const a = await talkStart(), s = await now(), lies = shown({ ...s.claude, alpha: 255 }) && s.claude.alpha === 0; const [x, y, had] = (await tool('button')).split(' ').map(Number), hits = []; const said = speak(words('tell me one thing')).catch(e => e);
  for (let i = 0; i < 3; i++) { hits.push(await tool(`click ${x} ${y}`)); await wait(350); } const got = +(await tool('button')).split(' ')[2] - had; await clickNormal(); await tool('keys typed below'); await wait(300); const text = await tool('text'), task = await tool('at 900 1065'); await said; await wait(2300); await talkEnd(a.t); await tool('aside second');
  const inside = x > s.claude.x && x < s.claude.x + s.claude.w && y > s.claude.y && y < s.claude.y + s.claude.h; if (!inside || !lies) throw new Cannot(`Claude's see-through window did not lie over the button: ${kind(s.claude)} at ${box(s.claude)}, the button at ${x},${y}`);
  return { ok: got === 3 && /typed below$/.test(text) && /Shell_TrayWnd/.test(task), zero: a.t, from: a.t - 100, saw: `Claude lay see-through over the button${s.order.indexOf('claude') < s.order.indexOf('normal') ? ', above the normal window' : ', but BELOW the normal window'}; 3 clicks gave ${got} (on ${hits[0].replace(/^.* on /, '')}); the text box holds "${text.slice(-24)}"; on the taskbar the pointer meets ${task}` };
});
for (const sit of ['fully covered', 'minimized']) check(`t3 the helper killed in a talk, Claude ${sit}`, 5, async () => {
  await choose('bar', false, true); const s0 = await stack(sit), a = await talkStart(); await speak(words('tell me one thing')).catch(() => {}); await wait(300); const mid = await now(), kill = Date.now(), who = await tool('killbar'); const back = await until('', async () => { const s = await now(); return s.claude && s.claude.alpha === 255 && !s.claude.top && s; }, 30000, 40); await wait(4000);
  const quiet = await until('', async () => !(await fake('st.voice')), 12000, 200), L = samples(kill, Date.now()), end = L.at(-1), front = spells(L, s => s.front === 'claude', kill), lit = spells(L, s => shown(s.claude) && s.claude.top, kill), over = spells(L, s => shown(s.claude) && s.order.includes('normal') && s.order.indexOf('claude') < s.order.indexOf('normal') && !covered(s, 'claude'), kill); await until('', async () => /^Listening$/.test(await state()), 15000, 200); await tool('aside second').catch(() => {});
  const bad = []; if (!back) bad.push('Claude did NOT come back within 30 s, it is ' + kind(end.claude)); else if (back.t - kill > 8000) bad.push('it took ' + secs(back.t - kill)); if (lit.length) bad.push('it could be SEEN while topmost ' + tellSpells(lit)); if (over.length) bad.push('it could be SEEN over the normal window ' + tellSpells(over)); if (end.front !== 'normal') bad.push('the front at the end is ' + end.front); if (!quiet) bad.push('voice mode was still on');
  return { ok: !bad.length, zero: kill, from: kill - 300, saw: `${who}, Claude was ${kind(mid.claude)}; ${back ? 'solid again after ' + secs(back.t - kill) : ''}, now ${kind(end.claude)}, order ${pile(end)} (before: ${pile(s0)}, ${kind(s0.claude)}), front ${end.front}${front.length ? ', Claude had the front ' + tellSpells(front) : ''}${quiet ? ', voice mode off' : ''}${bad.length ? '; ' + bad.join('; ') : ''}` };
});

// C1: talks in a row in the background. Every single wake has to be heard, and the go-ahead chime has to sound when Claude can hear
const recentTop = async () => (await js("JSON.parse(localStorage['hey-claude-recent'] || '[]')[0]")) || {};
for (const claude of ['min', 'tray']) check(`c1 three background talks, 9 s apart, Claude ${claude === 'min' ? 'minimized' : 'in the tray'}`, 6, async () => {
  await choose('quiet', false, false, { hang: 6, chime: true }); await scene({ claude }); const t0 = Date.now(), did = [], bad = []; let end = 0, chat = null;
  for (let i = 1; i <= 3; i++) {
    if (i > 1) await wait(Math.max(0, end + 9000 - Date.now())); const text = words('tell me one thing'); let a; try { a = await talkStart(); } catch (e) { bad.push(`wake ${i}: ${e.message}`); break; }
    await wait(200); try { await speak(text); } catch (e) { bad.push(`talk ${i}: ${e.message}`); } await wait(2300); if (i === 2) { const e = await heard(/^ended/, a.t, 20000); if (!e) { bad.push('talk 2 did not hang up when it was quiet'); break; } end = e.t; } else end = await talkEnd(a.t);
    const L = await events(a.t), ok = L.find(e => /^ok\b/.test(e.x)), low = L.find(e => /^low chime/.test(e.x)), go = L.find(e => /^go-ahead chime/.test(e.x) && e.t > ok.t - 100), where = await landed(text), read = (await recentTop()).q === text; chat ??= where;
    did.push(`${i}: ok after ${secs(ok.t - a.t)}, ${low ? low.x : 'NO low chime'}, ${go ? go.x + ' ' + secs(go.t - ok.t) + ' after ok' : 'NO go-ahead chime'}`); if (!low || !/ played$/.test(low.x)) bad.push(`wake ${i}: ${low ? low.x : 'no line about the low chime'}`); if (!go || !/ played$/.test(go.x) || go.t - ok.t > 1500) bad.push(`talk ${i}: ${go ? go.x + ', ' + secs(go.t - ok.t) + ' after ok' : 'no line about the go-ahead chime'}`);
    if (!where) bad.push(`talk ${i} was not heard`); else if (where !== chat) bad.push(`talk ${i} went to ${short(where)}, not to ${short(chat)}`); if (!read) bad.push(`the answer of talk ${i} was not read`);
  }
  await clickNormal(); const kept = (await events()).filter(e => /^note: chimes kept/.test(e.x)).map(e => e.x.slice(6)); return { ok: !bad.length && did.length === 3, zero: t0, from: t0, note: did.join('\n        ') + '\n        ' + (kept.length ? kept.join(' / ') : 'no line "chimes kept at full volume"'), saw: bad.length ? bad.join('; ') : `all three were heard and answered in chat ${short(chat)}, every chime played` };
});

// C2: Ctrl+A in the bar
const sendWhat = async text => { const n = await fake('landed.length'); await tool('keys ' + text); await wait(80); await tool('key enter'); if (!await until('', async () => await fake('landed.length') > n, 8000)) throw new Error('nothing was sent'); const got = (await fake('landed.at(-1)')).text; await answered(got); await barX().catch(() => {}); await clickNormal(); return got; };
check('c2 Ctrl+A, Delete: the box is empty', 6, async () => {
  await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(), n = await fake('landed.length'); await tool('keys some words to remove'); await tool('key ctrl+a'); await wait(150); await tool('key delete'); await wait(150); await tool('key enter'); await wait(1500); const sent = await fake('landed.length') - n; if (sent) { await barX().catch(() => {}); return { ok: false, zero: a.t, saw: `after Ctrl+A and Delete the box was not empty: "${(await fake('landed.at(-1)')).text}" was sent` }; }
  const text = words('only this'), got = await sendWhat(text); return { ok: got === text, zero: a.t, saw: `Enter sent nothing, so it was empty; typed after that and sent: "${got}"` };
});
check('c2 Ctrl+A, then other words: only the new ones are sent', 6, async () => {
  await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(); await tool('keys the old words'); await tool('key ctrl+a'); await wait(150); const text = words('the new words'), got = await sendWhat(text); return { ok: got === text, zero: a.t, saw: `sent: "${got}"` };
});
for (const theme of ['dark', 'light']) check(`c2 the selected words can be read, ${theme}`, 6, async () => {
  const dress = t => js(`(r => { r.checked = true; r.dispatchEvent(new Event('change')); return 1; })(document.querySelector('input[name=theme][value=${t}]'))`); await dress(theme); try {
    await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(), line = 'these words are selected now'; await tool('keys ' + line); await mouseAway(); await wait(300); const b = (await now()).bar, part = `${b.x + 64} ${b.y + 19} 150 22`, plain = (await tool('colours ' + part)).split(' '); await tool('key ctrl+a'); await wait(300); const marked = (await tool('colours ' + part)).split(' '), beside = (await tool(`colours ${b.x + 420} ${b.y + 19} 60 22`)).split(' ');
    const file = path.join(SHOTS, `c2_selected_${theme}.png`); await tool(`shot ${file} ${b.x} ${b.y} ${b.w} ${b.h}`); const read = execFileSync('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.resolve('lab/read.ps1'), file], { encoding: 'utf8' }).trim().replace(/\r?\n/g, ' / '); await barX().catch(() => {}); await clickNormal();
    const seen = marked[0] !== plain[0] && marked[0] !== beside[0]; return { ok: seen && +marked[3] >= 4.5, zero: a.t, note: 'read from the picture: ' + read, saw: `marking ${marked[0]} with words in ${marked[2]}, contrast ${marked[3]} to 1 (4.5 is enough)${seen ? '' : '; but the marking CANNOT be seen'}; before: ${plain[0]} with ${plain[2]}, ${plain[3]} to 1; beside it: ${beside[0]}` };
  } finally { await dress('dark'); }
});

// C3: the typing bar closes 30 s after the last key press, and not while an answer is on the way or keys keep coming
const closes = async (from, most = 45000) => { const s = await until('', async () => { const s = await now(); return !open(s.bar) && s; }, from + most - Date.now(), 100); if (!s) { await barX().catch(() => {}); return null; } await wait(900); return samples(from, s.t + 20).find(x => !open(x.bar)).t - from; };
const judgeClose = async (ms, what, a) => { const end = await now(), why = (await events(a.t)).filter(e => /^ended/.test(e.x)).map(e => e.x).join(' / '); await clickNormal(); return { ok: ms !== null && ms >= 28000 && ms <= 34000 && end.front === 'normal', zero: a.t, saw: `${ms === null ? 'it was STILL OPEN 45 s after' : 'it closed ' + secs(ms) + ' after'} ${what}${why ? ' (' + why + ')' : ''}; the front is then ${end.front}` }; };
check('c3 empty from the start, it closes after 30 s', 7, async () => { await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(); await mouseAway(); return judgeClose(await closes(a.ok), 'it opened, with no key pressed', a); });
check('c3 half a sentence before the first message, it closes 30 s after the last key', 7, async () => { await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(); await tool('keys half a sentence'); const t = Date.now(); await mouseAway(); return judgeClose(await closes(t), 'the last key', a); });
check('c3 half a reply after an answer, it closes 30 s after the last key', 7, async () => { const a = await reply(); await tool('keys half a reply'); const t = Date.now(); return judgeClose(await closes(t), 'the last key', a); });
check('c3 an answer that takes 45 s, it stays open', 8, async () => {
  await choose('bar', true, true); await scene({ claude: 'min' }); await fake("opt.think = 45000; 1"); try { const a = await typeStart(), text = words('a hard question'), sent = await typeSend(text); await mouseAway(); const done = await until('', () => fake(`(landed.filter(x => x.text === ${JSON.stringify(text)}).at(-1) || {}).done`), 70000, 300); if (!done) throw new Cannot('the stand-in did not answer'); await wait(2500);
    const L = samples(sent, Date.now()), gone = L.find(s => !open(s.bar)), r = await recentTop(); await barX().catch(() => {}); await clickNormal(); return { ok: !gone && r.q === text && !!r.a, zero: a.t, saw: gone ? `the bar closed ${secs(gone.t - sent)} after sending, before the answer` : `the bar stayed ${secs(L.at(-1).t - sent)}, the answer came after ${secs(done - sent)} and was ${r.q === text && r.a ? 'read' : 'NOT read'}` }; } finally { await fake("opt.think = 0; 1").catch(() => {}); }
});
check('c3 a key every 10 s, it stays open, then closes 30 s after the last one', 8, async () => {
  await choose('bar', true, true); await scene({ claude: 'min' }); const a = await typeStart(); await mouseAway(); let t; for (const c of 'slowly') { await tool('keys ' + c); t = Date.now(); if (c !== 'y') await wait(10000); if (!open((await now()).bar)) return { ok: false, zero: a.t, saw: `the bar closed while a key came every 10 s, ${secs(Date.now() - a.ok)} after it opened` }; }
  const r = await judgeClose(await closes(t), 'the last key', a); r.saw = `it stayed ${secs(t - a.ok)} with a key every 10 s; then ` + r.saw; return r;
});

// LOOK: what can be said about the pictures without a person: cut or overlapping words, the fonts really used, sharpness, the icon. Only by name
const MEASURE = `(() => { const out = { cut: [], over: [], n: 0 }, pen = document.createElement('canvas').getContext('2d'), all = [], w = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  while (w.nextNode()) { const n = w.currentNode, t = n.nodeValue.replace(/\\s+/g, ' ').trim(), e = n.parentElement; if (!t || !e.getClientRects().length || getComputedStyle(e).visibility === 'hidden' || /^(SCRIPT|STYLE|TEXTAREA|OPTION)$/.test(e.tagName)) continue; const r = document.createRange(); r.selectNodeContents(n); const q0 = r.getBoundingClientRect(); if (q0.width < 1 || q0.height < 1 || getComputedStyle(e).opacity === '0') continue; out.n++; let b = q0; if (r.getClientRects().length === 1) { const cs = getComputedStyle(e); pen.font = cs.fontStyle + ' ' + cs.fontWeight + ' ' + cs.fontSize + ' ' + cs.fontFamily; const k = pen.measureText(n.nodeValue.trim()), base = q0.top + (q0.height - k.fontBoundingBoxAscent - k.fontBoundingBoxDescent) / 2 + k.fontBoundingBoxAscent; b = { left: q0.left, right: q0.right, top: base - k.actualBoundingBoxAscent, bottom: base + k.actualBoundingBoxDescent }; }
    let bad = b.left < -1 || b.right > innerWidth + 1 ? 'outside the window' : ''; for (let a = e; a && a !== document.documentElement; a = a.parentElement) { const s = getComputedStyle(a), q = a.getBoundingClientRect(); if (/inset\\(50%/.test(s.clipPath)) { bad = 'x'; break; } if (/hidden|clip/.test(s.overflowX) && (b.left < q.left - 1.5 || b.right > q.right + 1.5)) bad = 'cut at the side'; if (/hidden|clip/.test(s.overflowY) && (b.top < q.top - 2 || b.bottom > q.bottom + 2)) bad = 'cut above or below'; if (/auto|scroll/.test(s.overflowY)) { if (b.bottom < q.top || b.top > q.bottom) bad = 'x'; break; } }
    if (bad === 'x') continue; if (bad) out.cut.push('"' + t.slice(0, 50) + '" ' + bad + ' (its ink ' + Math.round(b.top) + '..' + Math.round(b.bottom) + ')'); all.push({ t, e, b }); }
  for (let i = 0; i < all.length; i++) for (let j = i + 1; j < all.length; j++) { const p = all[i], q = all[j]; if (p.e.contains(q.e) || q.e.contains(p.e)) continue; const x = Math.min(p.b.right, q.b.right) - Math.max(p.b.left, q.b.left), y = Math.min(p.b.bottom, q.b.bottom) - Math.max(p.b.top, q.b.top); if (x > 2 && y > 4) out.over.push('"' + p.t.slice(0, 30) + '" and "' + q.t.slice(0, 30) + '"'); }
  out.scroll = document.documentElement.scrollWidth > innerWidth + 1 ? 'the page is wider than the window' : ''; out.size = innerWidth + 'x' + innerHeight; out.fonts = [...document.fonts].map(f => f.family.replace(/"/g, '') + ' ' + f.status).filter((x, i, a) => a.indexOf(x) === i); return out; })()`;
const usedFonts = async () => { await cdp('DOM.enable'); await cdp('CSS.enable'); const { root } = await cdp('DOM.getDocument', { depth: 1 }), { nodeIds } = await cdp('DOM.querySelectorAll', { nodeId: root.nodeId, selector: '.screen[data-on] *, nav *' }), used = {}; for (const id of nodeIds.slice(0, 220)) for (const f of (await cdp('CSS.getPlatformFontsForNode', { nodeId: id }).catch(() => ({ fonts: [] }))).fonts || []) used[f.familyName + (f.isCustomFont ? ' (its own)' : ' (from Windows)')] = (used[f.familyName + (f.isCustomFont ? ' (its own)' : ' (from Windows)')] || 0) + f.glyphCount; await cdp('CSS.disable'); await cdp('DOM.disable'); return Object.entries(used).sort((a, b) => b[1] - a[1]).map(([n, c]) => n + ' ' + c).join(', '); };
for (const theme of ['dark', 'light']) check(`look the app's screens, ${theme}`, 0, async () => {
  await js(`__lab.set.theme = '${theme}'; (document.querySelector('input[name=theme][value=${theme}]') || {}).checked = true; document.querySelector('input[name=theme][value=${theme}]')?.dispatchEvent(new Event('change')); 1`); await scene({ claude: 'min', app: 'front' }); const bad = [], notes = [];
  const pages = [['Home', 'nav button[data-to=home]'], ['Settings', 'nav button[data-to=more]'], ...(await js("!!document.querySelector('#more [data-to=chats]')") ? [['Settings, Chats', 'nav button[data-to=more]', '#more [data-to=chats]']] : [])];
  for (const [name, ...path] of pages) { for (const p of path) { await clickOn(p); await wait(350); } await tool('move 1500 900'); await wait(300); await shot(`look ${theme} ${name}`); const m = await js(MEASURE), [cx, cy] = (await tool('client app')).split(' ').map(Number); if (m.cut.length) bad.push(name + ': ' + m.cut.slice(0, 5).join(', ')); if (m.over.length) bad.push(name + ', words over each other: ' + m.over.slice(0, 4).join(', ')); if (m.scroll) bad.push(name + ': ' + m.scroll);
    const [w, h] = m.size.split('x').map(Number); notes.push(`${name} (${m.size}, ${m.n} pieces of text): fonts ${await usedFonts()}; edges: ${await tool(`sharp ${cx} ${cy} ${w} ${h}`)}`); if (name === 'Home') notes.push('fonts loaded: ' + m.fonts.join(', ')); }
  notes.push('title bar icon: ' + await tool('icon app')); return { ok: !bad.length, note: notes.join('\n        '), saw: bad.length ? bad.join('; ') : 'no word is cut, outside the window or over another one' };
});
check('look the bar with an answer', 0, async () => {
  await choose('bar', true, true, { hang: 6 }); await js("(document.querySelector('input[name=theme][value=dark]') || {}).checked = true; document.querySelector('input[name=theme][value=dark]')?.dispatchEvent(new Event('change')); 1"); await scene({ claude: 'min' }); await typeStart(); const text = 'what is the weather tomorrow'; await fake("opt.reply = 'It will be cold and sunny tomorrow, with a high of minus four and a light wind from the west in the afternoon.\\nA warm coat is a good idea.'; 1"); await typeSend(text); await answered(text); await mouseAway(); await wait(300);
  const b = (await now()).bar, file = path.join(SHOTS, 'look_the_bar.png'); await shot('look the bar on the screen'); await tool(`shot ${file} ${b.x} ${b.y} ${b.w} ${b.h}`); const sharp = await tool(`sharp ${b.x + 60} ${b.y + 10} ${b.w - 160} ${b.h - 20}`), read = execFileSync('powershell.exe', ['-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', path.resolve('lab/read.ps1'), file], { encoding: 'utf8' }).trim().split(/\r?\n/), flat = read.join(' ').toLowerCase().replace(/[^a-z ]/g, ''); await barX().catch(() => {});
  const want = (text + ' it will be cold and sunny tomorrow with a high of minus four and a light wind from the west in the afternoon a warm coat is a good idea').split(' '), lost = want.filter(w => !flat.includes(w)); if (/no text reader|failed/.test(read[0] || '')) throw new Cannot(read[0]);
  return { ok: lost.length < 3, note: ['fonts on this PC: ' + await tool('fonts Segoe UI Variable Text,Segoe UI,Inter'), 'edges: ' + sharp, 'read from the picture:', ...read.map(l => '  ' + l)].join('\n        '), saw: `the bar is ${b.w}x${b.h} at ${b.x},${b.y} on ${screen.w}x${screen.h}; ${lost.length ? 'the text reader did not find: ' + lost.join(', ') : 'the text reader found every word of the question and the answer'}` };
});

// ---- run ----
const mine = asked.length && asked[0] !== 'all' ? checks.filter(c => asked.some(a => c.name.toLowerCase().startsWith(a.toLowerCase()) || c.name.toLowerCase().includes(a.toLowerCase()))).filter((c, i) => i % N === P - 1) : checks.filter(c => c.share === P);
if (process.env.LAB_LIST) { console.log(mine.length); process.exit(0); }
if (!mine.length) { console.log('nothing to do for this part'); process.exit(0); }
fs.rmSync(OUT, { recursive: true, force: true }); fs.mkdirSync(SHOTS, { recursive: true }); const results = []; const t00 = Date.now(); const T = () => ((Date.now() - t00) / 1000).toFixed(0).padStart(4) + ' s  ';
const say = t => print(T() + t); let app, normal, second, fatal = '';
try {
  { const n = 16000 * 20, b = Buffer.alloc(44 + n * 2); b.write('RIFF', 0); b.writeUInt32LE(36 + n * 2, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(1, 22); b.writeUInt32LE(16000, 24); b.writeUInt32LE(32000, 28); b.writeUInt16LE(2, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 2, 40); for (let i = 0; i < n; i++) b.writeInt16LE(Math.round(Math.random() * 12 - 6), 44 + i * 2); fs.writeFileSync(path.join(OUT, 'quiet.wav'), b); }   // a quiet room for the microphone
  normal = spawn(TOOL, ['normal', 'Normal window', ...LAY.normal.map(String)], { stdio: 'ignore' }); second = spawn(TOOL, ['normal', 'Second window', '900', '300', '700', '600', 'min'], { stdio: 'ignore' }); startEyes(); say('screen ' + await tool('screen 1920 1080')); say(await tool('tidy'));
  for (const [k, v] of [['', 'URL:claude'], ['shell\\open\\command', `"${CLAUDE}" "%1"`]]) execFileSync('reg', ['add', 'HKCU\\Software\\Classes\\claude' + (k && '\\' + k), '/ve', '/d', v, '/f'], { stdio: 'ignore' }); execFileSync('reg', ['add', 'HKCU\\Software\\Classes\\claude', '/v', 'URL Protocol', '/d', '', '/f'], { stdio: 'ignore' });
  await startFake({}); say('the stand-in is up: ' + JSON.stringify(await info()));
  const home = path.join(process.env.APPDATA, 'Hey Claude'); fs.mkdirSync(home, { recursive: true }); fs.writeFileSync(path.join(home, 'window.json'), JSON.stringify({ auto: false, told: true, bounds: { x: LAY.app[0], y: LAY.app[1], width: LAY.app[2], height: LAY.app[3] } }));   // no updates in the middle of a test
  const exe = path.resolve('out/app/Hey Claude.exe'); app = spawn(exe, ['--remote-debugging-port=' + PORT, '--use-fake-device-for-media-stream', '--use-file-for-fake-audio-capture=' + path.join(OUT, 'quiet.wav')], { stdio: 'ignore' }); let died = null; app.on('exit', c => { died = c; });
  await connect(); await hook(); const version = await js("document.getElementById('version').textContent"); say('the app is up: ' + version); fs.writeFileSync(path.join(OUT, 'version.txt'), version);
  if (!await until('', () => js("/ready: /.test(__lab.diary.join('\\n'))"), 60000, 250)) throw new Cannot('the Windows part of the app did not start: ' + (await js("__lab.diary.join(' / ')"))); say('its Windows part is ready');
  await js("document.getElementById('power').click(), 1"); if (!await until('', async () => await state() === 'Listening', 60000, 250)) throw new Cannot('the app does not listen: ' + await state()); say('it listens'); await wait(500);
  (async () => { for (;;) { await wait(110); if (!alarm) continue; try { const s = await now(); for (const a of [alarm, alarm?.also]) if (a && !a.done && a.f(s)) { a.done = true; await shot(alarm.check + ' - ' + a.name); } } catch {} } })();
  for (const c of mine) {
    const t = Date.now(); let r; alarm = null; try { r = await Promise.race([(async () => { const p = c.f(); return await p; })(), wait(170000).then(() => { throw new Cannot('it took longer than 170 s'); })]); r.status = r.ok ? 'ok' : 'FAIL'; } catch (e) { r = { status: e instanceof Cannot ? 'CANNOT' : 'FAIL', saw: e.message }; if (!(e instanceof Cannot)) await shot(c.name + ' - failed'); }
    alarm = null; say((r.status + '      ').slice(0, 7) + c.name + ': ' + r.saw); if (r.note) print('        ' + r.note); results.push({ name: c.name, status: r.status, saw: r.saw, note: r.note, seconds: Math.round((Date.now() - t) / 1000) });
    if (r.status !== 'ok') { const z = r.zero || t; print('      diary (0 is ' + (r.zero ? 'the wake' : 'the start of the check') + '):'); for (const e of (await events(t).catch(() => [])).slice(-22)) print('        ' + ((e.t - z) / 1000).toFixed(2).padStart(8) + ' s  ' + e.x.slice(0, 230)); print('      watcher, every change:'); for (const l of digest(samples(r.from || t, Date.now()), z)) print('        ' + l); print('      pressed:'); for (const [at, l] of trail.filter(x => x[0] >= t).slice(-14)) print('        ' + ((at - z) / 1000).toFixed(2).padStart(8) + ' s  ' + l.slice(0, 200)); if (died !== null) { print('      the app has ended with ' + died); break; } }
  }
} catch (e) { fatal = e.message; print('CANNOT  the test itself stopped: ' + e.stack); for (const c of mine) if (!results.some(r => r.name === c.name)) results.push({ name: c.name, status: 'CANNOT', saw: fatal, seconds: 0 }); }
try { await shot('the end'); } catch {}
try { fs.writeFileSync(path.join(OUT, 'diary.txt'), older.concat(await events()).map(e => new Date(e.t).toISOString().slice(11, 23) + '  ' + e.x).join('\n') + '\n\nWhy the window closed or hid:\n' + (await js("window.hey.call('life')")).join('\n') + '\n\nErrors:\n' + (await js("localStorage['hey-claude-errors'] || 'none'"))); } catch (e) { print('no diary: ' + e.message); }
try { fs.appendFileSync(path.join(OUT, 'stand-in.log'), '\npage: ' + (await fake('log.join("\\n")'))); } catch {}
try { print('\nwhy the window closed or hid, last lines:'); for (const l of (await js("window.hey.call('life')")).slice(-12)) print('  ' + l); print('errors noted by the app: ' + (await js("localStorage['hey-claude-errors'] || 'none'")).slice(0, 600)); } catch {}
const wide = Math.max(...results.map(r => r.name.length)); print(''); for (const r of results) print((r.status + '      ').slice(0, 7) + r.name.padEnd(wide) + '  ' + r.seconds + ' s'); fs.writeFileSync(path.join(OUT, 'results.json'), JSON.stringify(results, null, 1)); fs.writeFileSync(path.join(OUT, 'report.txt'), lines.join('\n'));
try { await tool('quit'); } catch {} for (const p of [normal, second, eyes, app, standin]) try { p?.kill(); } catch {} process.exit(0);
