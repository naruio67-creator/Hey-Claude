// The meter: a small program of its own (meter/HeyClaudeMeter.exe) that shows how much of the Claude plan is left.
// It runs only while it is switched on, takes its orders as single lines, and stops when this program does.
const path = require('path'), fs = require('fs'), { spawn, execFile } = require('child_process');
const EXE = path.join(__dirname, 'meter', 'HeyClaudeMeter.exe'), ORDER = /^(show (bar|small|strip|none)|open (clear|alerts|projects|setup)|level [01](\.\d{1,3})?|used (on|off)|animate (on|off)|turn off|theme [A-Za-z0-9' -]{1,40}|refresh|quiet (on|off)|say [^\r\n]{1,500})$/;
let child = null, want = false, falls = [], hear = () => {}, last = {};
const start = () => {
  if (child || !want || !fs.existsSync(EXE)) return; let text = '', c;
  try { c = child = spawn(EXE, ['--host'], { stdio: ['pipe', 'pipe', 'ignore'] }); } catch (e) { child = null; hear('note', 'the meter did not start: ' + e.message); return; }
  c.stdin.on('error', () => {}); c.stdout.setEncoding('utf8');
  c.stdout.on('data', d => { text += d; let i; while ((i = text.indexOf('\n')) >= 0) { const l = text.slice(0, i).trim(), k = l.indexOf('\t'); text = text.slice(i + 1); if (k < 0) continue; const tag = l.slice(0, k), more = l.slice(k + 1); if (tag === 'usage' || tag === 'look') last[tag] = more; hear(tag, more); } });
  const gone = why => { if (c.over) return; c.over = true; if (child === c) child = null; c.done?.(); if (!want || c.done) return; hear('note', 'the meter stopped: ' + why); falls = falls.filter(t => Date.now() - t < 600000).concat(Date.now()); if (falls.length < 4) setTimeout(start, 2000); else hear('gone', why); };
  c.on('error', e => gone(e.message)); c.on('exit', code => gone('code ' + code));
};
const stop = (ms = 3000) => { const c = child; if (!c) return Promise.resolve(); child = null; return new Promise(ok => { const t = setTimeout(() => { try { c.kill(); } catch {} ok(); }, ms); c.done = () => { clearTimeout(t); ok(); }; try { c.stdin.end('quit\n'); } catch {} }); };
// The separate Claude Meter that was there before: is it on this PC, and off with it. Its settings and projects stay, this one goes on with them.
const ask = flag => new Promise(ok => { if (!fs.existsSync(EXE)) return ok('none'); try { execFile(EXE, [flag], { timeout: 90000 }, (e, out) => ok((/^old\t"?([^"\r\n]*)/m.exec(out || '') || [])[1] || (e ? 'failed: ' + e.message : 'none'))); } catch (e) { ok('failed: ' + e.message); } });
const OLD = path.join(process.env.LOCALAPPDATA || '', 'Programs', 'Claude Meter', 'unins000.exe');
module.exports = {
  there: () => fs.existsSync(EXE), on: () => want, last, hear: f => { hear = f; }, old: async () => fs.existsSync(OLD) ? 'installed' : want ? 'none' : ask('--old'), retire: () => ask('--retire'), stop: () => { want = false; return stop(); },
  turn: on => { want = !!on; if (want) { falls = []; start(); } else { delete last.usage; return stop(); } }, tell: line => { if (child && ORDER.test(line)) child.stdin.write(line + '\n'); }
};
