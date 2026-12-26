{
const $ = id => document.getElementById(id), root = document.documentElement;
const wait = ms => new Promise(r => setTimeout(r, ms));

// ---- what the person chose, kept on this PC ----
const KEY = 'hey-claude';
let kept = {}; try { kept = JSON.parse(localStorage.getItem(KEY)) || {}; } catch {}
const set = Object.assign({ on: false, quiet: true, fresh: true, chime: true, mic: '', ease: 5, only: false, print: null, show: 'bar', type: false, tray: true, pad: 700, solid: 70, size: 100, spot: '', chat: '', hang: 6, idle: 15, keys: true, theme: 'dark', simple: true, waves: 'both', wear: undefined, move: true, turn: 0, turnAt: 0 }, kept);
const paintRows = () => { root.classList.toggle('simple', set.simple); $('lookNow').textContent = set.wear || { dark: 'Dark', light: 'Light' }[set.theme] || 'Same as Windows'; $('chatsNow').textContent = set.fresh ? 'New each time' : 'Same chat'; $('voiceNow').textContent = set.only ? 'Only me' : 'Anyone'; };   // three tabs or five, and what each row in Settings is now
const keep = () => { paintRows(); try { localStorage.setItem(KEY, JSON.stringify(set)); } catch {} };
paintRows();

// ---- dark, light, or whatever Windows uses ----
const windowsLight = matchMedia('(prefers-color-scheme:light)'), worn = () => set.wear ? window.THEMES.find(t => t.n === set.wear) : null, isLight = () => worn() ? !!worn().l : set.theme === 'light' || set.theme === 'auto' && windowsLight.matches;
const paintTheme = () => { root.dataset.theme = isLight() ? 'light' : 'dark'; for (const r of document.getElementsByName('theme')) r.checked = r.value === set.theme; };
paintTheme();

// ---- a short diary for when something goes wrong; it holds steps, never sound ----
const diary = [];
let before = []; try { before = JSON.parse(localStorage.getItem(KEY + '-diary')) || []; } catch {}   // what happened up to the last time it stopped
let aliveAt = 0; try { aliveAt = +localStorage.getItem(KEY + '-alive') || 0; } catch {}
const saveDiary = () => { try { localStorage.setItem(KEY + '-alive', Date.now()); localStorage.setItem(KEY + '-diary', JSON.stringify(diary.slice(-25).concat('last sign of life ' + new Date().toLocaleString() + (document.hidden ? ', minimized' : ', on screen')))); } catch {} };
const note = t => { diary.push(new Date().toLocaleTimeString() + '  ' + t); if (diary.length > 60) diary.shift(); saveDiary(); };
setInterval(saveDiary, 20000);
addEventListener('pagehide', () => note('the window was closed or reloaded')); document.addEventListener('freeze', () => note('the window was put to sleep')); document.addEventListener('resume', () => note('the window woke up'));

// ---- the big words lean into your voice ----
const letters = [];
for (const s of $('phrase').children) { const t = s.textContent; s.textContent = ''; for (const c of t) { const b = document.createElement('b'); b.textContent = c; s.append(b); letters.push(b); } }
const past = new Array(24).fill(0), calm = matchMedia('(prefers-reduced-motion:reduce)');
const lean = v => { past.unshift(v); past.pop(); if (calm.matches) return; letters.forEach((b, i) => { b.style.fontWeight = Math.round(200 + 600 * past[i]); }); $('power').style.setProperty('--v', v.toFixed(2)); };

// ---- screens ----
const above = p => !set.simple && /^(popup|voice)$/.test(p.id) ? '' : p.dataset.up || '', shown = () => document.querySelector('.screen[data-on]');   // the page it belongs to; Pop-up and Voice belong to none when they have their own tabs
const wide = matchMedia('(min-width:1180px) and (min-height:600px)');   // a big window: there the list of Settings stays beside the page that is open
const go = to => {
  const page = $(wide.matches && to === 'more' ? 'look' : to), was = shown(); let tab = page, row = ''; while (above(tab)) { row = tab.id; tab = $(above(tab)); }
  const two = wide.matches && tab.id === 'more'; $('screens').classList.toggle('two', two);
  for (const s of document.querySelectorAll('.screen')) { s.hidden = s !== page && !(two && s === tab); s.toggleAttribute('data-on', s === page); }
  for (const b of $('more').querySelectorAll('[data-to]')) two && b.dataset.to === row ? b.setAttribute('aria-current', 'page') : b.removeAttribute('aria-current');
  for (const b of $('nav').children) b.dataset.to === tab.id ? b.setAttribute('aria-current', 'page') : b.removeAttribute('aria-current');
  $('screens').scrollTop = 0;
  if (page === was) return;
  if (above(page) === was.id) page.querySelector('.back').focus(); else if (above(was) === to) page.querySelector('[data-to=' + was.id + ']').focus();   // going in: the back arrow; coming back: the row you came from
};
$('app').onclick = e => { const b = e.target.closest('[data-to]'); if (b) go(b.dataset.to); };
wide.onchange = () => go(shown().id);
addEventListener('keydown', e => { const up = above(shown()); if (e.key === 'F11') { e.preventDefault(); window.hey?.call('full'); } else if (e.key === 'Escape') { if (up && !(wide.matches && up === 'more')) go(up); else if (root.classList.contains('full')) window.hey?.call('full', false); } });
$('full').onclick = () => window.hey?.call('full'); window.hey?.on('full', on => { root.classList.toggle('full', on); $('fullText').textContent = on ? 'Leave full screen' : 'Full screen'; });
const fill = e => e.style.setProperty('--at', (e.value - e.min) / (e.max - e.min) * 100 + '%');
const clock = () => new Date().toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' });

const say = (mode, text) => { root.classList.toggle('live', mode === 'live'); root.classList.toggle('bad', mode === 'bad'); $('stateText').textContent = text; };
let heardTimer; const heard = () => { window.waves?.state('heard'); root.classList.add('heard'); clearTimeout(heardTimer); heardTimer = setTimeout(() => root.classList.remove('heard'), 1800); };
const VERSION = '5.2.1', BUILT = '2026-12-25';
let errors = []; try { errors = JSON.parse(localStorage.getItem(KEY + '-errors')) || []; } catch {}
const error = (code, text) => { errors.push({ code, text, at: new Date().toLocaleString(), v: VERSION }); errors = errors.slice(-12); try { localStorage.setItem(KEY + '-errors', JSON.stringify(errors)); } catch {} paintErrors(); };
const paintErrors = () => { const e = errors.at(-1); $('version').textContent = 'Version ' + VERSION + ' for Windows'; $('updatesNow').textContent = VERSION; $('lastError').textContent = e ? 'Last error: ' + e.code + ', ' + e.at : 'No errors so far'; $('clear').hidden = !e; };
$('clear').onclick = () => { errors = []; try { localStorage.removeItem(KEY + '-errors'); } catch {} paintErrors(); };
const trouble = (text, label, act) => {
  let code = ''; if (text) { [code, text] = text.split('|'); error(code, text); }
  $('fix').hidden = !text; if (!text) return; go('home');
  note(code + ': ' + text); $('fixText').textContent = text + ' (Error ' + code + ')'; $('fixDo').hidden = !label; $('fixDo').textContent = label || ''; $('fixDo').onclick = act || null;
};
$('fixCopy').onclick = $('log').onclick = async e => {
  const b = e.currentTarget;
  const t = 'Hey Claude app report\nVersion ' + VERSION + ' for Windows, on its own (' + BUILT + ')\n' + (navigator.userAgent.match(/Windows NT [\d.]+|Claude\/[\d.]+|Chrome\/\d+/g) || []).join(' ') + '\n' + JSON.stringify({ ...set, mic: set.mic ? 'chosen' : 'default', chat: set.chat ? 'remembered' : 'none', chatName: undefined, own: Object.values(set.own || {}).map(l => l.length).join('+'), spot: set.spot ? 'moved' : 'usual', print: set.print ? 'taught' : 'none' }) + '\n' + (window.meter?.report() || '') + '\nErrors:\n' + (errors.map(e => e.at + '  v' + e.v + '  ' + e.code + '  ' + e.text).join('\n') || 'none') + '\n\n' + (before.length ? 'Before it last stopped:\n' + before.join('\n') + '\nThis time:\n' : '') + diary.join('\n') + '\n\nWhy the window closed or hid:\n' + (await desk?.life?.().catch(() => []) || []).join('\n');
  try { await navigator.clipboard.writeText(t); b.textContent = 'Copied'; } catch { b.textContent = 'Could not copy, select it below'; $('reportText').hidden = false; $('reportText').value = t; $('reportText').select(); }
  setTimeout(() => { b.textContent = 'Copy report'; }, 4000);
};

// ---- the last answers, kept in this app on this PC only and never part of the report ----
let recent = []; try { recent = JSON.parse(localStorage.getItem(KEY + '-recent')) || []; } catch {}
const keepRecent = () => { try { localStorage.setItem(KEY + '-recent', JSON.stringify(recent)); } catch {} };
const addAnswer = text => {
  const [q, a, u] = text.split('\x1f'); if (!q || !a) return; const one = { q: q.slice(0, 600), a: a.replace(/\x1e/g, '\n').slice(0, 6000), u: /^https:\/\/claude\.ai\/([\w-]+\/)+[\w-]{12,}$/.test(u) ? u : '', t: Date.now() };
  if (recent[0] && recent[0].q === one.q && (recent[0].u === one.u || !recent[0].u)) recent[0] = { ...one, t: recent[0].t }; else recent.unshift(one);   // the full text can follow a moment after the spoken one
  recent = recent.slice(0, 8); keepRecent(); paintRecent();
};
const paintRecent = () => {
  $('none').hidden = $('homeNone').hidden = !!recent.length; $('forget').hidden = !recent.length; const box = $('answers'), few = $('homeAnswers'); box.textContent = few.textContent = '';
  recent.forEach(r => {
    const li = document.createElement('li'), q = document.createElement('p'), t = document.createElement('p'), d = document.createElement('div'), when = document.createElement('time');
    q.className = 'q'; q.textContent = r.q; t.className = 'a'; t.textContent = r.a; const day = new Date(r.t); when.dateTime = day.toISOString();
    when.textContent = day.toDateString() === new Date().toDateString() ? day.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }) : day.toLocaleDateString([], { month: 'short', day: 'numeric' });
    const b = (label, act) => { const e = document.createElement('button'); e.className = 'link'; e.textContent = label; e.onclick = () => act(e); d.append(e); };
    if (r.a.length > 150 || r.a.split('\n').length > 3) b('Show all', e => { e.textContent = li.classList.toggle('whole') ? 'Show less' : 'Show all'; });
    b('Copy', async e => { try { await navigator.clipboard.writeText(r.a); e.textContent = 'Copied'; } catch { e.textContent = 'Could not copy'; } setTimeout(() => { e.textContent = 'Copy'; }, 2000); });
    if (r.u) b('Open in Claude', () => order('open ' + r.u).catch(x => note(x.message)));
    d.append(when); li.append(q, t, d); box.append(li);
    if (few.childElementCount < 4) { const m = document.createElement('button'), mq = document.createElement('b'), ma = document.createElement('span'), mw = document.createElement('small'); m.className = 'mini'; m.dataset.to = 'recent'; mq.textContent = r.q; ma.textContent = r.a; mw.textContent = when.textContent; m.append(mq, ma, mw); few.append(m); }   // the newest ones, beside the button on Home when the window is big
  });
};
$('forget').onclick = () => { recent = []; keepRecent(); paintRecent(); };

// ---- icon: two tall sound bars and a short one, which also make an H ----
const icon = on => {
  const c = document.createElement('canvas'); c.width = c.height = 256; const g = c.getContext('2d');
  g.fillStyle = on ? '#cda3f5' : '#5f4a7c'; g.beginPath(); g.roundRect(8, 8, 240, 240, 56); g.fill();
  g.fillStyle = on ? '#25103a' : '#c2b1d3'; for (const [x, y, h] of [[60, 52, 152], [109, 104, 48], [158, 52, 152]]) { g.beginPath(); g.roundRect(x, y, 38, h, 19); g.fill(); }
  return c.toDataURL('image/png');
};

const about = () => ({ bar: set.type ? ', and type in the pop-up.' : ', and talk. The pop-up shows it all.', quiet: ', and talk. Nothing opens, Claude answers out loud.', full: set.type ? ', and Claude opens, ready to type.' : ', and Claude opens, listening.' })[set.show];
let mode = { show: 'bar', type: false };   // what the current "Hey Claude" is doing
let desk, live = false, starting = false, busyAt = 0, early = false, talking = '';   // early: from "Hey Claude" until Claude can hear; the app listens along by itself then
// // talking: 'voice' or 'typed' while the pop-up or background conversation runs

// ---- chime ----
// Two sounds that cannot be mixed up: one soft low note when it heard you, and the bright rising one when you can talk. In the background, where nothing shows, a falling one says that it did not work.
const LOW = [[392, 0]], READY = [[659.3, 0], [987.8, .1]], SORRY = [[392, 0], [293.7, .18]];
const chime = async (notes = READY) => {
  if (!set.chime) return; const name = notes === LOW ? 'low chime' : notes === SORRY ? 'sorry chime' : 'go-ahead chime', loud = notes === LOW ? .08 : notes === SORRY ? .15 : .3; let b;
  try { // a new player each time: an old one can go silent when another program opens the microphone
    b = new AudioContext({ latencyHint: 'interactive' }); await Promise.race([b.resume(), wait(500)]); const t = b.currentTime + .04;
    for (const [f, d] of notes) { const o = b.createOscillator(), g = b.createGain(); o.frequency.value = f; g.gain.setValueAtTime(0, t + d); g.gain.linearRampToValueAtTime(loud, t + d + .012); g.gain.exponentialRampToValueAtTime(.0008, t + d + .42); o.connect(g).connect(b.destination); o.start(t + d); o.stop(t + d + .44); }
    await wait(700); const ran = b.currentTime - t; note(name + (ran > .4 ? ' played' : ' DID NOT PLAY (' + b.state + ', ' + ran.toFixed(2) + ' s), trying it another way')); if (ran <= .4) await plainChime(notes, loud);
  } catch (e) { note(name + ': ' + e.message); plainChime(notes, loud).catch(() => {}); } finally { b?.close().catch(() => {}); }
};
const plainChime = async (notes, loud) => { // the same sound as a small file, for when the player does not run
  const R = 22050, n = Math.round(R * .6), v = new DataView(new ArrayBuffer(44 + n * 2)), put = (at, s) => { for (let i = 0; i < s.length; i++) v.setUint8(at + i, s.charCodeAt(i)); };
  put(0, 'RIFF'); v.setUint32(4, 36 + n * 2, true); put(8, 'WAVEfmt '); v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 1, true); v.setUint32(24, R, true); v.setUint32(28, R * 2, true); v.setUint16(32, 2, true); v.setUint16(34, 16, true); put(36, 'data'); v.setUint32(40, n * 2, true);
  for (let i = 0; i < n; i++) { let s = 0; for (const [f, d] of notes) { const t = i / R - d; if (t > 0) s += loud * Math.min(1, t / .012) * Math.exp(-t * 14) * Math.sin(2 * Math.PI * f * t); } v.setInt16(44 + i * 2, Math.max(-1, Math.min(1, s)) * 32000, true); }
  const u = URL.createObjectURL(new Blob([v.buffer], { type: 'audio/wav' })); try { await new Audio(u).play(); await wait(900); } finally { URL.revokeObjectURL(u); }
};

// ---- the Windows helper: works Claude's window and shows the pop-up ----
let helper = null, helperText = '', sinceSignIn = -1, startupReply = null, leaving = false, falls = [];
addEventListener('pagehide', () => { leaving = true; });
let helperComing = null; const startHelper = async () => helper || (helperComing = helperComing || launchHelper().finally(() => { helperComing = null; }));   // only ever one, also when two things ask at once
const launchHelper = async () => {
  helperText = helperText || (await (await fetch('helper.txt')).text()).replace('%%TITLE%%', document.title);
  const boot = "$l=New-Object Collections.Generic.List[string];while(($x=[Console]::In.ReadLine()) -ne '#RUN#'){$l.Add($x)};. ([scriptblock]::Create($l -join [char]10))";
  const c = desk.childProcess.spawn('powershell.exe', ['-NoLogo', '-NoProfile', '-NonInteractive', '-InputFormat', 'None', '-Command', boot]);
  let text = '', errors = '', ready; const isReady = new Promise((ok, no) => { ready = { ok, no }; });
  c.stdout.on('data', d => { text += d; let i; while ((i = text.indexOf('\n')) >= 0) { const l = text.slice(0, i).replace(/\r$/, ''); text = text.slice(i + 1); const k = l.indexOf('\t'); answer(k < 0 ? l : l.slice(0, k), k < 0 ? '' : l.slice(k + 1), ready); } });
  c.stderr.on('data', d => { errors = (errors + d).slice(-600); });
  c.on('error', e => { helper = null; ready.no(e); });
  c.on('exit', code => { if (helper && helper.c === c) helper = null; busyAt = 0; talking = ''; write(false); settle(); note('helper closed (' + code + ') ' + errors.replace(/\s+/g, ' ').slice(0, 300)); ready.no(new Error('The Windows helper closed. ' + errors.replace(/\s+/g, ' ').slice(0, 160)));
    falls = falls.filter(t => Date.now() - t < 600000).concat(Date.now()); if (!leaving && falls.length < 4) setTimeout(() => { if (!helper && !leaving) startHelper().catch(e => note(e.message)); }, 1500); });
  helper = { c, isReady }; isReady.catch(() => {});
  c.stdin.write(helperText.replace(/\r/g, '') + '\n#RUN#\n').catch(e => ready.no(e));
  return helper;
};
const order = async line => { const h = await startHelper(); await Promise.race([h.isReady, wait(20000).then(() => { throw new Error('The Windows helper did not start'); })]); await h.c.stdin.write(line + '\n'); };
const answer = (tag, text, ready) => {
  if (tag === 'chat') { set.chat = text; set.chatName = ''; keep(); return; }
  if (tag === 'title') { set.chatName = text.slice(0, 200); keep(); return; }
  if (tag === 'talk') { addAnswer(text); return; }
  if (tag === 'cl') { const v = Math.min(1, parseFloat(text) * 2.2 || 0); window.waves?.claude(v); if (talking === 'voice') window.meter?.wave(v, true); return; }   // how loud Claude is right now, for the waves
  if (tag === 'covered') { window.waves?.covered(/yes/.test(text)); window.wear?.covered(/yes/.test(text)); return; }   // another window lies right over this one
  if (!/^(go|said|turn)$/.test(tag)) note(tag + (text ? ': ' + text : ''));
  if (tag === 'ready') { sinceSignIn = parseInt(text, 10); ready.ok(); order('tray ' + (set.tray ? 'on' : 'off')).catch(() => {}); tell(look()); for (const l of window.wear?.orders() || []) tell(l); tell('hang ' + set.hang); tell('idle ' + set.idle); tellOwn(); tellSeen(); window.meter?.ready(); if (ears) tell('ears on'); for (const u of new Set(recent.map(r => r.u))) if (u) tell('knows ' + u); tell('spot ' + (set.spot || 'none')); if (set.chat) tell('chat ' + set.chat + (/^[\x20-\x7e]+$/.test(set.chatName || '') ? ' ' + set.chatName : '')); return; }
  if (tag === 'moved') { set.spot = text; keep(); return; }
  if (tag === 'left') { window.meter?.asked(text); return; }   // "how much do I have left?": answered here, Claude is not used for it
  if (tag === 'said' || tag === 'passed') { write(false); return; }
  if (tag === 'turn') { if (talking === 'voice') write(true); return; }
  if (tag === 'ask') { chime(); return; }
  if (tag === 'sent') return;
  if (tag === 'typing') { busyAt = 0; talking = 'typed'; trouble(''); settle(); return; }
  if (tag === 'ended') { window.meter?.calm(); busyAt = 0; talking = ''; write(false); settle(); return; }
  if (tag === 'limit') { outOf(text); return; }
  if (tag === 'startup') { startupReply?.(text); return; }
  const waits = !mode.type;   // talking: a soft low note now, the go-ahead chime when Claude can hear
  if (tag === 'go') { busyAt = Date.now(); if (waits && !early) { write(true); early = true; openEars(); } waits ? chime(LOW) : chime(); heard(); return; }
  if (tag === 'note') return;
  if (tag === 'check') { const [name, ok, more] = text.split('|'); result(name, ok === 'ok', more); return; }
  if (tag === 'checked') { checkDone?.(); return; }
  if (tag === 'broken') { ready.no(new Error('Windows did not allow the pop-up part: ' + text)); trouble('HC-05|Windows blocked the part that works Claude\'s window and shows the pop-up.'); return; }
  if (tag === 'nostop') { trouble('HC-18|I could not hang up. Press Stop in Claude\'s message box, so it stops listening.'); return; }
  if (tag === 'taskbar') { error('HC-17', 'Could not take the app off the taskbar: ' + text); return; }
  if (tag === 'pace') { set.pad = Math.max(200, Math.min(2000, set.pad + (text === 'slower' ? 400 : -100))); keep(); return; }   // learns the shortest wait that loses nothing
  if (tag === 'missed') { error('HC-12', 'Claude did not pick up what was said'); chime(); write(false); write(true); return; }
  if ((tag === 'ok' && !/already/.test(text) || tag === 'already') && waits) chime();   // already in a voice chat: then Claude hears you too. Talking already? Then no chime through your words
  if (early && tag !== 'ok') write(false);
  busyAt = 0;
  if (tag === 'skip') { $('last').textContent = 'Heard you, but stayed quiet because ' + (text || 'an app') + ' was full screen.'; settle(); return; }
  if (tag === 'ok' && set.out) { set.out = 0; keep(); }   // it works again
  if (tag === 'ok' && !mode.type) { talking = 'voice'; if (early) early = false; else write(true); }   // already writing along since "Hey Claude"? Then it just goes on
  if (tag === 'already') $('last').textContent = 'You were already in a voice chat with Claude, so I left it alone.';
  if (tag === 'ok' || tag === 'already' || tag === 'opened') { trouble(''); settle(); return; }
  settle(); if (mode.show === 'quiet' && /^(asks|pressed|nobutton|nosend|nowindow|error)$/.test(tag)) chime(SORRY);
  if (tag === 'asks') trouble('HC-19|Claude shows a message that needs you first. Open Claude, answer or close it, and say it again.');
  if (tag === 'pressed') trouble('HC-07|Claude opened and I pressed its voice button, but could not tell whether voice mode started. If it did not, press the sound wave in the message box once, then try again.');
  if (tag === 'nobutton') trouble('HC-06|Claude opened, but I could not find its voice button. Press the sound wave in the message box yourself for now, and send the report to whoever gave you this app.');
  if (tag === 'nosend') trouble(/words in box: True/.test(text) ? 'HC-09|Your words are in Claude\'s message box, but I could not send them. Open Claude and press Enter.' : 'HC-09|I could not get your words into Claude, so they were not sent.');
  if (tag === 'nowindow') trouble('HC-08|I could not find Claude. Get the Claude app from claude.com/download, sign in, then try again.');
  if (tag === 'error') trouble('HC-10|Something went wrong while opening Claude.');
};
const settle = () => { window.waves?.state(!live ? 'paused' : talking === 'voice' ? 'talking' : 'listening'); $('say').textContent = live ? (talking === 'voice' ? 'Say "That\'s all" when you are done.' : talking ? 'Press the X on the pop-up when you are done.' : outUntil() ? 'Claude is used up until ' + outTime() + '. I stay quiet until then.' : 'Say "Hey Claude"' + about()) : root.classList.contains('bad') ? '' : 'Press the button and it starts listening.'; if (live) say('live', talking === 'voice' ? 'Talking with Claude' : talking ? 'Waiting for you to type' : 'Listening'); $('try').textContent = talking ? 'Stop' : set.type ? 'Open it now' : 'Start talking now'; };
const write = (on, first) => { early = false; earId++; clearTimeout(careful); if (on) { behind = !!first; rough = ''; } worker?.postMessage({ type: 'write', on, first }); };   // first: right behind "Hey Claude"
const look = () => 'look ' + (set.solid / 100).toFixed(2) + ' ' + (set.size / 100).toFixed(2) + ' ' + (isLight() ? 'light' : 'dark');
const tell = line => helper?.c.stdin.write(line + '\n').catch(() => {});
const tellSeen = () => tell('seen ' + (document.hidden && !window.meter?.waving() ? 'off' : 'on'));   // whether anything shows how loud Claude is: the waves here, or the meter's

// ---- out of Claude for now: stay quiet until the time Claude gives ----
const resetAt = (text, now = new Date()) => { // "resets 8pm", "It resets Friday at 3:00 PM", "resets in 2 hr 5 min"; without a time, look again in a quarter of an hour
  const t = text.toLowerCase(), later = m => new Date(now.getTime() + m * 60000); let m = t.match(/resets? in (?:(\d+) ?h[a-z]*)? ?(?:(\d+) ?m[a-z]*)?/); if (m && (m[1] || m[2])) return later((+m[1] || 0) * 60 + (+m[2] || 0) + 1);
  m = t.match(/resets?(?: on| at)? ?(sun|mon|tue|wed|thu|fri|sat|tomorrow)?[a-z]*,?(?: at)? ?(\d{1,2})(?::(\d\d))? ?(am|pm|a\.m|p\.m)?/); if (!m || +m[2] > 23) return later(15);
  const d = new Date(now); let h = +m[2]; if (m[4]) h = h % 12 + (m[4][0] === 'p' ? 12 : 0); d.setHours(h, +m[3] || 0, 30, 0);
  if (m[1] === 'tomorrow') d.setDate(d.getDate() + 1); else if (m[1]) { d.setDate(d.getDate() + (['sun', 'mon', 'tue', 'wed', 'thu', 'fri', 'sat'].indexOf(m[1]) - d.getDay() + 7) % 7); if (d <= now) d.setDate(d.getDate() + 7); } else if (d <= now) d.setDate(d.getDate() + 1);
  return d;
};
const outUntil = () => set.out > Date.now() ? set.out : 0;
const outTime = () => { const d = new Date(set.out), t = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }); return d.toDateString() === new Date().toDateString() ? t : d.toLocaleDateString([], { weekday: 'long' }) + ' at ' + t; };
let outTimer; const outOf = text => { set.out = window.meter?.spent() || resetAt(text).getTime(); set.outBy = ''; keep(); window.meter?.refresh(); busyAt = 0; tell('say You have used up Claude for now. I will stay quiet until ' + outTime().replace(/[^\x20-\x7e]/g, ' ') + '.'); settle(); watchOut(); };
const watchOut = () => { clearTimeout(outTimer); if (outUntil()) outTimer = setTimeout(() => { settle(); watchOut(); }, Math.min(6e8, set.out - Date.now() + 500)); };

// The meter knows the exact minute at which Claude is there again. 0: there is something left.
const usedUp = ms => {
  if (ms ? Math.abs((set.out || 0) - ms) < 20000 : !set.out || set.outBy !== 'meter') return; set.out = ms; set.outBy = ms ? 'meter' : ''; keep(); note(ms ? 'the meter says Claude is used up until ' + outTime() : 'the meter says Claude is there again'); settle(); watchOut();
};
window.heyApp = { set, note, error, trouble, go, tell, keep, usedUp, theme: () => { paintTheme(); tell(look()); window.wear?.put(); }, talking: () => talking || early || busyAt > 0 };

const wake = async (byVoice, score, same, by) => {
  if (byVoice && outUntil() && !talking) { note('heard the phrase, but Claude is used up until ' + outTime()); $('last').textContent = 'Heard you at ' + clock() + ', but Claude is used up until ' + outTime() + '.'; if (window.meter?.on()) { woke = by || ''; write(true, true); early = true; openEars(); tell('only ' + set.show); } return; }   // one question still works then: how much is left
  if (talking && !byVoice) return tell('stop');
  const cut = talking === 'typed';   // "Hey Claude" while the typing pop-up is open: end that thought and open an empty one, in a new chat or the same one, as chosen
  if (lessons || checking || talking && !cut || busyAt && Date.now() - busyAt < 20000) return;
  mode = { show: set.show, type: set.type };
  woke = by || ''; busyAt = Date.now(); note((byVoice ? (by ? 'heard your own words, score ' : 'heard the phrase, score ') + score.toFixed(2) + (same != null ? ', voice match ' + same.toFixed(2) : '') : 'started by hand') + ', ' + ({ bar: 'pop-up', quiet: 'background', full: 'full Claude' })[mode.show] + (mode.type ? ', typing' : '') + (set.fresh ? ', new chat' : ', same chat'));
  if (byVoice) $('last').textContent = 'Last heard at ' + clock() + '.';
  if (live) say('live', 'Opening Claude');
  if (!mode.type) { write(true, byVoice); early = true; openEars(); }   // what you say from here on is not lost, also while Claude is still getting ready
  try { await order('wake ' + (set.fresh ? 'new' : 'current') + ' ' + (byVoice && set.quiet ? 'skipfull' : 'no') + ' ' + mode.show + ' ' + (mode.type ? 'type' : 'talk') + ' ' + set.pad); }
  catch (e) {
    note(String(e.message)); busyAt = 0; settle();
    try { await desk.childProcess.exec('start "" "claude://claude.ai/new"'); chime(); trouble('HC-05|Claude opened, but Windows blocked the part that presses its voice button. Press the sound wave in the message box to talk.'); }
    catch { needAccess(); }
  }
};
const needAccess = () => trouble('HC-01|Without Full access I cannot open Claude for you.', 'Open permissions', () => desk.permissions.manage().then(turnOn).catch(e => note(e.message)));

// ---- listening ----
const HEADSET = /head ?(set|phone)|hyperx|\bcloud (ii|iii|alpha|stinger|flight|mix|orbit|core)\b|arctis|steelseries|logitech (g|pro|zone)|corsair|razer|jabra|astro|sennheiser|epos|poly\b|plantronics|air ?pods|ear ?(buds?|phones?)|\bbuds\b|wh-1000|bose|beats/i;
let worker, stream, ctx, lastSound = 0, watch;
let engineComing = null; const startEngine = () => worker ? Promise.resolve() : (engineComing = engineComing || launchEngine().finally(() => { engineComing = null; }));
const launchEngine = () => new Promise((ok, no) => {
  const w = new Worker('engine.js', { type: 'module' });
  w.onerror = e => { note('listener: ' + e.message); w.terminate(); no(new Error(e.message || 'The listener could not start')); };
  w.onmessage = ({ data: m }) => {
    if (m.type === 'progress') { if (!live && !root.classList.contains('bad')) say('', 'Getting ready, ' + m.done + '%'); }
    else if (m.type === 'ready') { worker = w; w.postMessage({ type: 'ease', ease: set.ease }); w.postMessage({ type: 'seen', seen: !document.hidden }); tellOwner(); openOwn(); ok(); }
    else if (m.type === 'checked') asked?.(m);
    else if (m.type === 'error') { w.terminate(); note('listener: ' + m.text); no(new Error(m.text)); if (worker === w) { worker = null; if (live) { live = false; stopMic(); setTimeout(turnOn, 1500); } } }
    else if (m.type === 'level') { lastSound = Date.now(); if (live && !document.hidden) { lean(Math.round(m.v * 12) / 12); window.waves?.level(m.v); } if (talking === 'voice') { if (mode.show === 'bar') tell('lv ' + m.v.toFixed(2)); window.meter?.wave(m.v); } }
    else if (m.type === 'words') { if ((talking === 'voice' || early) && m.text) { tell('words ' + m.text.replace(/[^\x20-\x7e]/g, '')); rough = m.text; clearTimeout(careful); careful = setTimeout(() => ears && w.postMessage({ type: 'sound', id: ++earId }), 450); } }
    else if (m.type === 'sound') { if (m.id === earId) ears?.postMessage({ sound: m.x, id: m.id }, [m.x.buffer]); }
    else if (m.type === 'alive') lastSound = Date.now();
    else if (m.type === 'wake' && live) wake(true, m.score, m.same, m.by);
    else if (m.type === 'learned') learned(m.v);
    else if (m.type === 'near' && live && !talking && !lessons) { note('nearly heard it, score ' + m.score.toFixed(2)); $('last').textContent = 'Something close at ' + clock() + ', but not sure enough. If that was you, move this to the right.'; }
    else if (m.type === 'late') note('the listener fell ' + m.s.toFixed(1) + ' s behind');
    else if (m.type === 'other' && live) { note('a different voice, match ' + m.same.toFixed(2)); $('last').textContent = 'Heard "Hey Claude", but not in your voice.'; }
  };
});
// ---- the careful ears: what you said before Claude could hear you, or what it missed, written down properly on this PC ----
let ears = null, earId = 0, careful, rough = '', behind = false, woke = '';   // behind: the words follow "Hey Claude", so that is cut off first
const openEars = () => { if (ears) return; try {
  ears = new Worker('ears.js', { type: 'module' }); const lost = t => { note('careful ears: ' + t); tell('ears off'); ears?.terminate(); ears = null; };
  ears.onerror = e => lost(e.message || 'did not start');
  ears.onmessage = ({ data: m }) => {
    if (m.type === 'awake') { if (m.ms > 50) note('careful ears ready, ' + m.ms + ' ms'); }
    else if (m.type === 'asleep') { ears?.terminate(); ears = null; }   // not needed for a while: the memory goes back to Windows
    else if (m.type === 'heard') { if (m.id !== earId || !(talking === 'voice' || early)) return; const t = (behind ? afterPhrase(m.text, rough, woke) : m.text).replace(/[\u2018\u2019]/g, "'").replace(/[^\x20-\x7e]/g, '').trim(); if (t) tell('words= ' + t); }
    else if (m.type === 'error') lost(m.text);
  };
  ears.postMessage({}); tell('ears on');
} catch (e) { note('careful ears: ' + e.message); ears = null; } };
// The careful text starts with "Hey Claude" itself, sometimes spelled in odd ways ("He called", "Hey, cords"). This gives back what comes after it.
const NAME = /^(claude?s?|clau?d\w*|clawe?d|clod\w*|clouds?|cloths?|clothes|clot|clyde|call(ed|s)?|cords?|courts?|chords?|coach|quads?|quote|lord|card|cod|code|glad|club|clock|claws?)$/, ONE = /^(hey|hay|a|ac|pac|ay)(claude?\w*|clawe?d|clod|cloud|cord|court)s?$/, HEY = /^(hey|hay|he|hi|a|ay|eh|pay|i|okay|ok|aye|they|day|say|hate)$/;
const afterPhrase = (text, rough, own) => { // own: it was opened with your own words, so those are what comes off
  const w = text.split(' '), b = w.map(x => x.toLowerCase().replace(/[^a-z']/g, ''));
  if (!own) for (let i = 0; i < Math.min(4, w.length); i++) if (ONE.test(b[i]) || /^cla?(ud|wd|od)/.test(b[i]) || NAME.test(b[i]) && i > 0 && HEY.test(b[i - 1])) return w.slice(i + 1).join(' ').replace(/^[^\w"']+/, '').replace(/^"(.*)"\W*$/, '$1');
  // not there under any name: cut where the rest looks most like the rough version
  const plain = s => s.toLowerCase().replace(/[^a-z ]/g, ''), far = (a, c) => { let p = Array.from({ length: c.length + 1 }, (_, j) => j); for (let i = 1; i <= a.length; i++) { const q = [i]; for (let j = 1; j <= c.length; j++) q[j] = Math.min(p[j] + 1, q[j - 1] + 1, p[j - 1] + (a[i - 1] !== c[j - 1])); p = q; } return p[c.length]; };
  if (own) { let cut = 0, near = .5; const n = own.split(' ').length; for (let s = 0; s < 3; s++) for (let e = s + Math.max(1, n - 1); e <= Math.min(w.length, s + n + 1); e++) { const d = far(plain(w.slice(s, e).join(' ')), plain(own)) / own.length; if (d < near) { near = d; cut = e; } } if (cut) return w.slice(cut).join(' ').replace(/^[^\w"']+/, ''); }
  let best = 0, low = Infinity; for (let i = 0; i <= Math.min(own ? 5 : 3, w.length - 1); i++) { const d = far(plain(w.slice(i).join(' ')), plain(rough)); if (d < low) { low = d; best = i; } } return w.slice(best).join(' ');
};
const stopMic = () => { clearInterval(watch); stream?.getTracks().forEach(t => t.stop()); stream = null; ctx?.close().catch(() => {}); ctx = null; };
const startMic = async () => {
  stopMic();
  // The echo filter is for loudspeakers. A headset has no echo, and there the filter only eats into your voice while something plays.
  const known = (await navigator.mediaDevices.enumerateDevices().catch(() => [])).filter(d => d.kind === 'audioinput' && d.label), mine = known.find(d => d.deviceId === (set.mic || 'default')) || known[0];
  let headset = HEADSET.test(mine?.label || ''); const want = { channelCount: 1, echoCancellation: !headset, noiseSuppression: false, autoGainControl: true };
  try { stream = await navigator.mediaDevices.getUserMedia({ audio: set.mic ? { ...want, deviceId: { exact: set.mic } } : want }); }
  catch (e) { if (!set.mic || !/Overconstrained|NotFound/.test(e.name)) throw e; set.mic = ''; keep(); stream = await navigator.mediaDevices.getUserMedia({ audio: want }); }
  if (HEADSET.test(stream.getAudioTracks()[0].label) !== headset) { // its name was not known before it was allowed
    headset = !headset; want.echoCancellation = !headset; const id = stream.getAudioTracks()[0].getSettings().deviceId; stream.getTracks().forEach(t => t.stop());
    stream = await navigator.mediaDevices.getUserMedia({ audio: id ? { ...want, deviceId: { exact: id } } : want });
  }
  const track = stream.getAudioTracks()[0]; note('microphone: ' + track.label + ', echo filter ' + (headset ? 'off' : 'on'));
  track.onended = () => { if (live) { note('microphone went away'); setTimeout(() => live && restartMic(), 1500); } };
  worker.postMessage({ type: 'fresh' });
  let ok = false;
  try {
    try { ctx = new AudioContext({ sampleRate: 16000, sinkId: { type: 'none' } }); } catch { ctx = new AudioContext({ sampleRate: 16000 }); }
    await ctx.audioWorklet.addModule('worklet.js'); await Promise.race([ctx.resume(), wait(1500)]);
    if (ctx.state === 'running') {
      const n = new AudioWorkletNode(ctx, 'tap', { numberOfInputs: 1, numberOfOutputs: 1, outputChannelCount: [1], channelCount: 1, channelCountMode: 'explicit' }), pipe = new MessageChannel();
      n.port.postMessage(pipe.port1, [pipe.port1]); worker.postMessage({ type: 'pcm', port: pipe.port2, rate: 16000 }, [pipe.port2]);
      ctx.createMediaStreamSource(stream).connect(n).connect(ctx.destination); ok = true;
    }
  } catch (e) { note('sound path: ' + e.message); }
  if (!ok) { // no page sound allowed yet: read the microphone directly
    ctx?.close().catch(() => {}); ctx = null; const r = new MediaStreamTrackProcessor({ track }).readable; worker.postMessage({ type: 'read', readable: r }, [r]); note('reading the microphone directly');
  }
  lastSound = Date.now(); clearInterval(watch);
  watch = setInterval(() => { if (live && Date.now() - lastSound > 12000) { note('sound stopped, starting again'); restartMic(); } }, 4000);
  await listMics(track);
};
let again = 0; const restartMic = async () => { if (again) return; again = 1; try { await startMic(); trouble(''); say('live', 'Listening'); } catch (e) { note(e.name + ' ' + e.message); say('bad', 'No microphone'); trouble('HC-14|The microphone is gone or another app has taken it over. I will keep trying.'); setTimeout(() => live && restartMic(), 8000); } finally { again = 0; } };
const listMics = async track => {
  const all = (await navigator.mediaDevices.enumerateDevices()).filter(d => d.kind === 'audioinput' && d.deviceId !== 'communications'), box = $('mic'); box.textContent = '';
  const add = (v, t) => { const o = document.createElement('option'); o.value = v; o.textContent = t; box.append(o); };
  add('', 'Windows default'); all.filter(d => d.deviceId && d.deviceId !== 'default').forEach(d => add(d.deviceId, d.label || 'Microphone')); box.value = set.mic;
  const bt = /hands-?free|bluetooth|airpods|buds/i.test(track?.label || ''); $('micNote').hidden = !bt;
  $('micNote').textContent = 'Bluetooth headsets drop to phone-call sound while their microphone is on. A USB or webcam microphone avoids that.';
};
navigator.mediaDevices?.addEventListener?.('devicechange', () => { if (live) listMics(stream?.getAudioTracks()[0]); });

const turnOff = () => { if (lessons) endLesson(); if (talking) tell('stop'); live = false; set.on = false; keep(); stopMic(); lean(0); past.fill(0); lean(0); paint(); say('', 'Paused'); note('paused'); };
const turnOn = async () => {
  if (starting || live) return; starting = true; set.on = true; keep(); trouble(''); $('power').disabled = true; say('', 'Starting');
  try {
    // 1. Full access, for opening Claude. 2. The microphone. 3. The listener.
    let p = await desk.permissions.state();
    note('allowed so far: full access ' + p['full-access'] + ', clock icon ' + p['menu-bar']);
    if (p['full-access'] === 'prompt') p = await desk.permissions.request(['full-access']).catch(e => { note(e.message); return p; });   // this one usually covers the clock icon too, so one question is enough
    p = await desk.permissions.state();
    if (p['full-access'] === 'granted' && p['menu-bar'] === 'prompt') p = await desk.permissions.request(['menu-bar']).catch(e => { note(e.message); return p; });
    note('after asking: full access ' + p['full-access'] + ', clock icon ' + p['menu-bar']);
    if (p['menu-bar'] === 'denied') error('HC-16', 'The clock icon is not allowed, so closing the window stops the app');
    if (p['full-access'] !== 'granted') { say('bad', 'Needs your OK'); needAccess(); return; }
    if (set.keys) useKeys(true);
    startHelper().then(h => h.isReady).then(() => bootState('state'), e => note(e.message));
    await startEngine(); await startMic();
    live = true; settle(); note('listening'); tuckAfterSignIn();
  } catch (e) {
    note(e.name + ' ' + e.message); stopMic();
    if (e.name === 'NotAllowedError') { say('', 'Waiting for the microphone'); await wait(5000); // the page reloads by itself right after the first Allow
      say('bad', 'No microphone access'); trouble('HC-02|Windows does not let this app use the microphone. In Windows Settings, turn on Microphone access and Let desktop apps access your microphone.', 'Open Windows settings', () => desk.permissions.manage().catch(x => note(x.message))); }
    else if (e.name === 'NotFoundError') { say('bad', 'No microphone'); trouble('HC-03|Windows does not see a microphone. Plug one in, then turn this on again.'); }
    else if (/^EPERM/.test(e.message)) { say('bad', 'Needs your OK'); needAccess(); }
    else { say('bad', 'Not listening'); trouble('HC-04|The listener could not start: ' + e.message, 'Try again', () => { trouble(''); turnOn(); }); }
  } finally { starting = false; $('power').disabled = false; paint(); }
};

// ---- learning the owner's voice: five times "Hey Claude", boiled down to 256 numbers that stay on this PC ----
let lessons = null; const NEED = 5;
const tellOwner = () => worker?.postMessage({ type: 'owner', v: set.only ? set.print : null });
const paintVoice = () => {
  $('only').checked = !!lessons || set.only; $('again').hidden = !set.print || !!lessons; $('teach').hidden = !live || !!set.print || !!lessons || !!set.later; $('lesson').hidden = !lessons;
  $('onlyNote').textContent = set.print ? 'Taught, and kept on this PC. A very similar voice can still get in' : 'Say "Hey Claude" five times to teach it';
  if (lessons) { $('lessonText').textContent = 'Say "Hey Claude" the way you normally would. ' + (NEED - lessons.length) + ' to go'; [...$('dots').children].forEach((d, i) => d.classList.toggle('done', i < lessons.length)); }
};
const teach = () => { if (!live) return turnOn().then(() => live && teach()); go('home'); lessons = []; worker.postMessage({ type: 'learn', on: true }); say('live', 'Learning your voice'); $('say').textContent = ''; paintVoice(); };
const learned = v => {
  if (!lessons) return; lessons.push(v); heard(); chime(); if (lessons.length < NEED) return paintVoice();
  const sum = v => { let n = 0; for (const x of v) n += x * x; n = Math.sqrt(n); return v.map(x => x / n); }, mean = L => sum(L[0].map((_, i) => L.reduce((t, l) => t + l[i], 0)));
  const fit = lessons.map((l, i) => { const m = mean(lessons.filter((_, j) => j !== i)); return l.reduce((t, x, k) => t + x * m[k], 0); }), ok = Math.min(...fit) > .42; note('voice lesson, fits ' + fit.map(x => x.toFixed(2)).join(' '));
  if (ok) { set.print = Array.from(mean(lessons), x => +x.toFixed(4)); set.only = true; }
  endLesson(); if (ok) setTimeout(() => live && !talking && settle(), 6000); if (ok) say('live', 'Got it. Only your voice wakes it now'); else trouble('HC-15|Those five did not sound alike enough to learn from. Try again in a quieter moment.', 'Teach it again', () => { trouble(''); teach(); });
};
const endLesson = () => { lessons = null; keep(); worker?.postMessage({ type: 'learn', on: false }); tellOwner(); settle(); paintVoice(); };
$('only').onchange = e => { if (e.target.checked && !set.print) return teach(); if (lessons) return endLesson(); set.only = e.target.checked; keep(); tellOwner(); paintVoice(); };
$('teachDo').onclick = $('again').onclick = teach; $('teachLater').onclick = () => { set.later = true; keep(); paintVoice(); }; $('lessonStop').onclick = endLesson;

// ---- your own words: to open it, to finish, to start over and to go back ----
const KINDS = ['open', 'end', 'new', 'back'], MOST = 5; set.own = Object.assign({ open: [], end: [], new: [], back: [] }, set.own);
const WHY = { short: 'Too short, it would go off all the time. Take two words or more', letters: 'Only English letters here, please', common: 'People say that all the time, so it would go off by mistake. Add another word', long: 'A bit long. Six words at most', twice: 'That one is there already', full: 'Five is the most. Remove one first', slow: 'Still getting ready. Try again in a moment' };
const tellOwn = () => { tell('own clear'); for (const k of KINDS.slice(1)) for (const p of set.own[k]) tell('own ' + k + ' ' + p.replace(/\\/g, '').replace(/[^\x20-\x7e]/g, c => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'))); };
const openOwn = () => worker?.postMessage({ type: 'open', phrases: set.own.open });
const plainly = s => s.toLowerCase().replace(/\u2019/g, "'").replace(/[^\p{L}\p{N}' ]+/gu, ' ').replace(/\s+/g, ' ').trim();
let asked = null; const canOpen = async text => { try { await startEngine(); } catch { return 'slow'; } return Promise.race([new Promise(r => { asked = m => { if (m.text === text) r(m.why); }; worker.postMessage({ type: 'check', text }); }), wait(4000).then(() => 'slow')]); };
const paintOwn = () => { for (const f of document.querySelectorAll('.say')) { const k = f.dataset.k, ul = f.querySelector('ul'); ul.textContent = ''; set.own[k].forEach((p, i) => {
  const li = document.createElement('li'), t = document.createElement('span'), x = document.createElement('button'); t.textContent = p; x.type = 'button'; x.setAttribute('aria-label', 'Remove ' + p); x.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 7l10 10M17 7L7 17"/></svg>';
  x.onclick = () => { set.own[k].splice(i, 1); keep(); paintOwn(); k === 'open' ? openOwn() : tellOwn(); f.querySelector('input').focus(); }; li.append(t, x); ul.append(li); }); } };
for (const f of document.querySelectorAll('.say')) f.onsubmit = async e => {
  e.preventDefault(); const k = f.dataset.k, i = f.querySelector('input'), b = f.querySelector('.btn'), why = f.querySelector('.why'), text = i.value.replace(/\s+/g, ' ').replace(/^[\s"]+|[\s".,!?]+$/g, ''), p = plainly(text); why.textContent = ''; if (!p) return i.focus();
  let no = KINDS.some(q => set.own[q].some(o => plainly(o) === p)) ? 'twice' : set.own[k].length >= MOST ? 'full' : p.split(' ').length > (k === 'open' ? 6 : 8) ? 'long' : k !== 'open' && p.length < 2 ? 'short' : '';
  if (!no && k === 'open') { b.disabled = true; no = await canOpen(p); b.disabled = false; if (no === 'ok') no = ''; }
  if (no) { why.textContent = WHY[no] || WHY.short; return i.focus(); }
  set.own[k].push(text); keep(); i.value = ''; paintOwn(); k === 'open' ? openOwn() : tellOwn(); if (k === 'open' && !p.includes(' ')) why.textContent = 'Added. One word alone can go off when somebody just says it, two are safer.'; i.focus();
};
paintOwn();

// ---- starting with Windows ----
const bootState = async what => {
  const r = new Promise(ok => { startupReply = ok; }); await order('startup ' + what); const s = await Promise.race([r, wait(15000).then(() => 'slow')]); startupReply = null;
  $('boot').checked = s === 'on'; $('bootNote').textContent = s === 'missing' && !error('HC-13', 'No Start menu shortcut found for starting with Windows') ? 'Could not find this app in the Start menu. Pin it there first, then try again' : ''; return s;
};
$('boot').onchange = e => bootState(e.target.checked ? 'on' : 'off').catch(x => { e.target.checked = !e.target.checked; note(x.message); needAccess(); });
// Opened by Windows at sign-in? Then step out of the way, once.
const tuckAfterSignIn = async () => {
  if (desk.standalone) return;   // it starts hidden by itself at sign-in
  try { if (sessionStorage.getItem('tucked')) return; sessionStorage.setItem('tucked', '1'); } catch { return; }
  let touched = false; addEventListener('pointerdown', () => { touched = true; }, { once: true });
  await wait(9000); if (touched || !live || !$('boot').checked || sinceSignIn < 0 || sinceSignIn > 180) return;
  tuck();
};

// ---- Ctrl + Shift + Space ----
const KEYS = 'Control+Shift+Space'; let keysOn = false;
const useKeys = async ask => {
  const s = $('keysNote'), base = ''; s.textContent = base; $('keys').checked = set.keys;
  if (!desk?.globalShortcut) return; if (!set.keys) { keysOn = false; desk.globalShortcut.unregister(KEYS).catch(() => {}); return; } if (keysOn) return;
  try {
    let p = await desk.permissions.state('shortcuts'); if (p === 'prompt' && ask) p = (await desk.permissions.request(['shortcuts'])).shortcuts;
    if (p !== 'granted') { if (ask) { set.keys = false; keep(); $('keys').checked = false; } s.textContent = ask ? 'Not allowed yet. Turn this on and press Allow' : 'Turn this off and on once to allow it again after an update'; return; }
    keysOn = true; if (await desk.globalShortcut.register(KEYS, () => { note('shortcut'); wake(false); })) return; keysOn = false;
    s.textContent = 'Another program already uses these keys'; note('the shortcut is taken');
  } catch (e) { keysOn = false; s.textContent = 'Could not set the shortcut'; note('shortcut: ' + e.message); }
};
$('keys').onchange = e => { set.keys = e.target.checked; keep(); useKeys(true); };

// ---- one press to try everything ----
let checking = false, checkDone = null;
const PARTS = { access: ['Allowed to work with Claude', 'Not allowed to work with Claude'], icon: ['Stays open by the clock when you close it', 'Closing the window stops the app. Allow the clock icon in Permissions'], ear: ['Hears your microphone', 'No sound from the microphone. Turn listening on, or pick another one'],
  helper: ['The Windows part runs', 'The Windows part did not start'], window: ['Finds Claude', 'Could not find Claude. Open it and sign in'], read: ['Sees Claude\'s buttons', 'Could not see Claude\'s buttons'], idle: ['No voice chat in the way', 'You are in a voice chat. Press Stop in Claude, then check again'], hide: ['Keeps Claude\'s window out of sight', 'Could not keep Claude\'s window out of sight'],
  newchat: ['Opens a new chat', 'Could not open a new chat'], write: ['Writes in Claude\'s message box', 'Could not write in Claude\'s message box by itself, so Claude may flash up when you type'], voice: ['Starts voice mode', 'Could not start voice mode'], hangup: ['Hangs up', 'Could not hang up'], sound: ['Hears when Claude is talking', 'Could not hear Claude'], back: ['Puts everything back', 'Did not put Claude\'s window back'], error: ['', 'Something went wrong'] };
const result = (name, ok, more) => {
  const p = PARTS[name] || [name, name], li = document.createElement('li'), t = document.createElement('span'); li.className = ok ? 'ok' : 'bad'; li.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="' + (ok ? 'M5 12.5l4.5 4.5L19 7.5' : 'M7 7l10 10M17 7L7 17') + '"/></svg>';
  t.textContent = p[ok ? 0 : 1] + (ok ? '' : ''); li.append(t); $('results').append(li); li.scrollIntoView({ block: 'nearest' }); if (name !== 'note') note('check ' + name + ' ' + (ok ? 'ok' : 'BAD') + (more ? ' (' + more + ')' : ''));
};
$('test').onclick = async () => {
  if (checking) return; if (talking) tell('stop'); checking = true; const b = $('test'); b.disabled = true; b.textContent = 'Checking'; $('results').textContent = ''; $('results').hidden = false; say(live ? 'live' : '', 'Checking everything');
  try {
    const p = await desk.permissions.state(); result('access', p['full-access'] === 'granted'); result('icon', p['menu-bar'] === 'granted'); result('ear', live && Date.now() - lastSound < 3000);
    if (p['full-access'] === 'granted') { let up = true; try { await startHelper(); await Promise.race([helper.isReady, wait(20000).then(() => { throw new Error('too slow'); })]); } catch (e) { up = false; note(e.message); } result('helper', up);
      if (up) { const end = new Promise(ok => { checkDone = ok; }); tell('check'); await Promise.race([end, wait(75000)]); } }
  } catch (e) { note(e.message); result('error', false, e.message); }
  checkDone = null; checking = false; b.disabled = false; b.textContent = 'Check everything'; const bad = $('results').querySelectorAll('.bad').length, li = document.createElement('li'); li.style.display = 'block';
  li.textContent = bad ? 'Press Copy report below, and send it to whoever gave you this app.' : 'Everything works.'; $('results').append(li); li.scrollIntoView({ block: 'nearest' }); settle(); if (!live) say('', 'Paused');
};

// ---- window, tray and controls ----
const paint = () => {
  $('power').setAttribute('aria-pressed', live); $('power').title = live ? 'Pause' : 'Start listening'; $('asks').hidden = live || !!kept.ran; $('nav').hidden = $('modes').hidden = $('now').hidden = !live && !kept.ran;
  paintVoice();
  settle();
  if (live && !kept.ran) { kept.ran = set.ran = true; keep(); $('nav').hidden = $('modes').hidden = $('now').hidden = false; }
  // never ask for the clock icon just because the window opened: only show it once it is allowed
  desk?.permissions?.state('menu-bar').then(s => s === 'granted' && desk.tray.set({ icon: icon(live), iconIsTemplate: false, toolTip: live ? 'Listening for "Hey Claude"' : 'Paused', click: openApp }).catch(e => note('tray: ' + e.message))).catch(() => {});   // no menu here: with one, a press would open the menu and not the app
};
// One press or two on the icon by the clock opens the app. The helper lends a hand, because a minimized window can stay down.
let openedAt = 0; const openApp = () => { if (Date.now() - openedAt < 800) return; openedAt = Date.now(); note('opened from the clock'); desk.window.show().catch(e => note('show: ' + e.message)); tell('me show'); setTimeout(() => tell('me show'), 400); };
$('power').onclick = () => live ? turnOff() : turnOn();
$('try').onclick = () => wake(false);
const tuck = () => helper ? tell('me hide') : desk.window.hide().catch(e => note(e.message));   // the helper minimizes it, so it keeps listening; hiding would make it start over when it opens again
$('tuck').onclick = tuck;
const paintShow = () => {
  if (set.type && set.show === 'quiet') { set.show = 'bar'; keep(); }   // nothing to type into in the background
  for (const r of document.getElementsByName('show')) { r.checked = r.value === set.show; r.disabled = set.type && r.value === 'quiet'; }
  for (const r of document.getElementsByName('how')) r.checked = (r.value === 'type') === set.type; settle();
};
for (const r of document.getElementsByName('show')) r.onchange = () => { set.show = r.value; keep(); paintShow(); };
for (const r of document.getElementsByName('how')) r.onchange = () => { set.type = r.value === 'type'; keep(); paintShow(); };
for (const r of document.getElementsByName('waves')) { r.checked = r.value === set.waves; r.onchange = () => { set.waves = r.value; keep(); window.waves?.style(set.waves); }; } window.waves?.style(set.waves);
for (const r of document.getElementsByName('theme')) r.onchange = () => { set.theme = r.value; keep(); window.heyApp.theme(); };
windowsLight.onchange = () => window.heyApp.theme();
const paintBar = () => { $('bar').style.setProperty('--see', set.solid / 100); $('bar').style.setProperty('--big', Math.min(1.3, set.size / 100)); };
for (const id of ['quiet', 'fresh', 'chime', 'tray', 'simple']) { $(id).checked = set[id]; $(id).onchange = e => { set[id] = e.target.checked; keep(); if (id === 'quiet') window.meter?.quiet(); if (id === 'chime' && set.chime) chime(); if (id === 'tray') order('tray ' + (set.tray ? 'on' : 'off')).catch(x => note(x.message)); }; }
for (const id of ['solid', 'size']) { $(id).value = set[id]; fill($(id)); $(id).oninput = e => { set[id] = +e.target.value; keep(); fill(e.target); paintBar(); order(look()).catch(x => note(x.message)); if (!talking) order('place').catch(() => {}); }; }
paintBar();
const paintHang = () => { $('hang').value = set.hang; fill($('hang')); $('hangText').textContent = set.hang + ' seconds'; };
$('hang').oninput = e => { set.hang = +e.target.value; keep(); paintHang(); tell('hang ' + set.hang); }; paintHang();
const paintIdle = () => { $('idle').value = set.idle || 65; fill($('idle')); $('idleText').textContent = set.idle ? set.idle + ' seconds' : 'Never'; };   // how long the typing pop-up waits; all the way to the right: it stays
$('idle').oninput = e => { set.idle = +e.target.value > 60 ? 0 : +e.target.value; keep(); paintIdle(); tell('idle ' + set.idle); }; paintIdle();
$('move').onclick = () => order('place').catch(x => note(x.message));
$('back').onclick = () => { set.spot = ''; keep(); order('spot none').then(() => order('place')).catch(x => note(x.message)); };
$('ease').value = set.ease; fill($('ease')); $('ease').oninput = e => { set.ease = +e.target.value; keep(); fill(e.target); worker?.postMessage({ type: 'ease', ease: set.ease }); };
$('mic').onchange = e => { set.mic = e.target.value; keep(); if (live) restartMic(); };
document.addEventListener('visibilitychange', () => { worker?.postMessage({ type: 'seen', seen: !document.hidden }); tellSeen(); });

const boot = async () => {
  desk = await window.claude?.use?.('desktop');
  if (!desk?.fs) { // seen beside the chat or in a browser: offer to install it
    say('', 'Not installed yet'); $('asks').hidden = false; const b = $('install'), st = await desk?.install?.state().catch(() => '');
    const offer = s => {
      if (s === 'installed' && desk.install.open) { b.hidden = false; b.textContent = 'Open the app'; b.onclick = () => desk.install.open().catch(() => {}); say('', 'Installed on this PC'); }
      else if (s === 'available') { b.hidden = false; b.onclick = () => desk.install.request().then(r => { if (r !== 'cancelled') offer(r); }, e => { $('say').textContent = 'Could not install: ' + e.message; }); }
      else { b.hidden = true; say('', 'Preview'); $('say').textContent = 'This is only a preview. If you have installed the app, open Hey Claude from the Start menu. If not, open this page in the Claude desktop app and pick Install as app from its menu.'; }
    };
    return offer(st);
  }
  desk.app.dock.setIcon(icon(true)).catch(() => {});
  desk.window.setOptions({ width: 900, height: 700, minWidth: 340, minHeight: 480, backgroundColor: '#26173a' }).then(async r => { if (r.reloading || set.wide) return; if (innerWidth < 780) await desk.window.place({ anchor: 'center', width: 900, height: 700 }); set.wide = true; keep(); }).catch(e => note('size: ' + e.message));   // once: from then on the size is the person's own
  if (await desk.os.platform().catch(() => '') !== 'win32') { say('bad', 'Windows only'); $('say').textContent = 'This app is made for Windows.'; return; }
  // stopped last time while it was listening, with no sign of a normal close?
  if (set.on && before.length && Date.now() - aliveAt > 90000 && !before.slice(-4).some(l => /closed or reloaded|paused/.test(l))) error('HC-11', 'The app stopped by itself or the PC was shut off; ' + before.at(-1));
  $('power').hidden = false; paint(); paintShow(); paintRecent(); watchOut(); useKeys(false); say('', set.on ? 'Getting ready' : 'Paused'); if (set.on) $('say').textContent = '';
  // the taskbar part works while paused too, and the listener warms up at once, so it is deaf for as short as possible
  if (await desk.permissions.state('full-access').catch(() => '') === 'granted') startHelper().catch(e => note(e.message));
  if (!set.on) return; startEngine().catch(() => {});
  for (let i = 0; i < 40; i++) { // it can take a moment after sign-in before the app knows what it is allowed
    const s = await desk.permissions.state('full-access').catch(() => 'unavailable');
    if (s === 'granted') return turnOn();
    if (s !== 'unavailable') break; await wait(1500);
  }
  say('bad', 'Needs your OK'); $('say').textContent = 'Press the button, then Allow. After an update, Claude checks with you once more.'; note('waiting for your OK after an update');
};
paintErrors();
boot();
}
