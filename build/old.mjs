// The version people have now, from the release page: does it find the new one by itself, fetch it and start it?
import { spawn } from 'child_process'; import path from 'path';
const want = process.argv[2], exe = path.join(process.env.LOCALAPPDATA, 'Programs', 'Hey Claude', 'Hey Claude.exe'), wait = ms => new Promise(r => setTimeout(r, ms));
let ended = null; const c = spawn(exe, ['--remote-debugging-port=9333', '--use-fake-device-for-media-stream'], { stdio: 'ignore' }); c.on('exit', q => { ended = q; });
let page; for (let i = 0; i < 90 && !page; i++) { try { page = (await (await fetch('http://127.0.0.1:9333/json')).json()).find(p => p.url.startsWith('hey://')); } catch {} if (!page) await wait(1000); }
if (!page) { console.log('FAIL  the old version does not open'); process.exit(1); }
const ws = new WebSocket(page.webSocketDebuggerUrl); await new Promise(r => { ws.onopen = r; }); let n = 0; const wants = new Map(); ws.onmessage = e => { const m = JSON.parse(e.data); wants.get(m.id)?.(m.result); };
const js = async x => (await new Promise(r => { wants.set(++n, r); ws.send(JSON.stringify({ id: n, method: 'Runtime.evaluate', params: { expression: x, awaitPromise: true, returnByValue: true } })); })).result?.value;
console.log('installed: ' + await js("document.getElementById('version').textContent")); let note = '', again = 0; const t = Date.now();
for (let i = 0; i < 240; i++) { note = await js("document.getElementById('updNote').textContent"); if (note.includes(want) && /ready/.test(note)) break; if (/Could not check/.test(note) && again < 5) { again++; console.log('it said "' + note + '" after ' + ((Date.now() - t) / 1000).toFixed(1) + ' s, pressing Check now again'); await wait(4000); await js("document.getElementById('upd').click(), 1"); await wait(1000); } await wait(500); }
const ok = note.includes(want) && /ready/.test(note); console.log((ok ? 'ok    ' : 'FAIL  ') + 'it says "' + note + '" after ' + ((Date.now() - t) / 1000).toFixed(1) + ' s');
spawn(exe, ['--quit'], { stdio: 'ignore' }); for (let i = 0; i < 40 && ended === null; i++) await wait(500); console.log('closed: ' + ended); process.exit(ok ? 0 : 1);
