// Starts the installed app on real Windows and checks that every part comes up. No microphone or Claude here, so a pretend microphone is used.
import { spawn } from 'child_process'; import path from 'path'; import fs from 'fs';
const exe = path.join(process.env.LOCALAPPDATA, 'Programs', 'Hey Claude', 'Hey Claude.exe'), wait = ms => new Promise(r => setTimeout(r, ms)); let bad = 0; const check = (n, ok, more = '') => { console.log((ok ? 'ok    ' : 'FAIL  ') + n + ' ' + more); if (!ok) bad++; };
let ended = null; const c = spawn(exe, ['--remote-debugging-port=9333', '--use-fake-device-for-media-stream'], { stdio: 'ignore' }); c.on('exit', q => { ended = q; });
let page; for (let i = 0; i < 90 && !page; i++) { try { page = (await (await fetch('http://127.0.0.1:9333/json')).json()).find(p => p.url.startsWith('hey://')); } catch {} if (!page) await wait(1000); }
check('the window opens', !!page); if (!page) process.exit(1);
const ws = new WebSocket(page.webSocketDebuggerUrl); await new Promise(r => { ws.onopen = r; }); let n = 0; const wants = new Map(); ws.onmessage = e => { const m = JSON.parse(e.data); wants.get(m.id)?.(m.result); };
const call = (method, params = {}) => new Promise(r => { wants.set(++n, r); ws.send(JSON.stringify({ id: n, method, params })); }), js = async x => (await call('Runtime.evaluate', { expression: x, awaitPromise: true, returnByValue: true })).result?.value;
const until = async (x, s) => { for (let i = 0; i < s * 2; i++) { if (await js(x)) return true; await wait(500); } return false; };
check('the Windows part starts', await until("/ready: /.test(localStorage['hey-claude-diary'] || '')", 60));
await js("document.getElementById('power').click()"); check('it listens', await until("document.getElementById('stateText').textContent === 'Listening'", 60), await js("document.getElementById('stateText').textContent"));
check('it reaches the updates', await until("/^Up to date|is ready$/.test(document.getElementById('updNote').textContent)", 60), await js("document.getElementById('updNote').textContent"));
const shot = await call('Page.captureScreenshot'); fs.mkdirSync('out', { recursive: true }); fs.writeFileSync('out/screen.png', Buffer.from(shot.data, 'base64'));
console.log(await js("localStorage['hey-claude-diary']")); console.log(await js("window.hey.call('life').then(x => x.join('\\n'))")); check('no errors noted', !(await js("localStorage['hey-claude-errors']")), await js("localStorage['hey-claude-errors']") || '');
await js("document.getElementById('boot').click()"); check('it can start with Windows', await until("document.getElementById('boot').checked", 10));
// the meter: a program of its own that comes and goes with the app. There is no Claude Code here, and it has to say so
const meters = async () => (await new Promise(r => { let o = ''; const p = spawn('tasklist', ['/FI', 'IMAGENAME eq HeyClaudeMeter.exe', '/FO', 'CSV', '/NH']); p.stdout.on('data', d => { o += d; }); p.on('exit', () => r(o)); })).split('HeyClaudeMeter.exe').length - 1;
await js("document.getElementById('mOn').click()"); check('the meter starts, and says that Claude Code is missing', await until("/not on this PC/.test(document.getElementById('mNote').textContent)", 20), await js("document.getElementById('mNote').textContent") + '; it runs ' + await meters() + ' times');
spawn(exe, ['--quit'], { stdio: 'ignore' }); for (let i = 0; i < 40 && ended === null; i++) await wait(500); check('it closes when asked', ended !== null, String(ended)); await wait(1500); check('the meter is gone with it', await meters() === 0); process.exit(bad ? 1 : 0);
