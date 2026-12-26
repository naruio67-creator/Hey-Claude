// The meter's page in Settings, the line on Home, and what the app does with the numbers: it answers "how much do I have left?",
// says a warning out loud, and stays quiet until the exact minute at which Claude is there again. The numbers come from the meter itself (meter.js outside).
{
const hey = window.hey, hc = window.heyApp, $ = id => document.getElementById(id), set = hc.set;
let on = false, there = true, old = 'none', use = null, look = {}, moving = false;
const main = l => l.kind === 'session' || l.kind === 'weekly_all', name = l => l.kind === 'session' ? 'Session' : l.kind === 'weekly_all' ? 'Weekly' : l.name;
const left = l => Math.max(0, Math.min(100, Math.round(100 - l.used))), shown = l => look.used ? 100 - left(l) : left(l), word = () => look.used ? 'used' : 'left';
const fresh = () => (use?.limits || []).filter(l => !l.resets || l.resets > Date.now()), firsts = () => fresh().filter(main);
const when = ms => { const d = new Date(ms), t = d.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }), days = Math.round((new Date(d).setHours(0, 0, 0, 0) - new Date().setHours(0, 0, 0, 0)) / 864e5); return days < 1 ? 'at ' + t : days < 2 ? 'tomorrow at ' + t : d.toLocaleDateString([], { weekday: 'long' }) + ' at ' + t; };
const aged = () => use?.at && Date.now() - use.at > 9e5 ? 'This was at ' + new Date(use.at).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }) + '.' : '';

// ---- the words: for the pop-up, and for saying it ----
const lines = () => fresh().map(l => name(l) + ': ' + shown(l) + '% ' + word() + (l.resets ? ', starts over ' + when(l.resets) : ''));
const spoken = () => {
  const [a, b] = firsts(), of = l => l.kind === 'session' ? 'this session' : 'this week', part = l => (look.used ? 'You have used ' + shown(l) + ' percent of ' + of(l) : left(l) ? 'You have ' + left(l) + ' percent of ' + of(l) + ' left' : 'You have used up ' + of(l));
  return [a, b].filter(Boolean).map(l => part(l) + '.' + (l.resets ? ' It starts over ' + when(l.resets) + '.' : '')).join(' ');
};
const why = () => ({ Loading: 'Reading the numbers', NotInstalled: 'It reads the numbers through Claude Code, which is not on this PC yet', SignedOut: 'Claude Code is not signed in, so there are no numbers', NoPlanData: 'Claude gave no numbers for this account. They are there with a Pro or Max plan', Failed: 'Could not read the numbers just now. It tries again by itself' })[use?.state || 'Loading'] || '';

// ---- the page and the line on Home ----
const paint = () => {
  const list = fresh(), ok = on && list.length > 0, setUp = on && /^(NotInstalled|SignedOut)$/.test(use?.state);
  $('meterNow').textContent = !on ? 'Off' : firsts()[0] ? shown(firsts()[0]) + '% ' + word() : ''; $('mOn').checked = on || moving; $('mOn').disabled = moving || !there; $('mRest').hidden = !on;
  $('mNote').textContent = !there ? 'The meter part is missing. A virus scanner may have taken it' : moving ? 'Moving your Claude Meter in here' : on ? ok ? aged() : why() : had() ? 'Takes over from your Claude Meter with all its settings, and removes the old app' : 'Needs Claude Code, signed in to your account';
  $('mSetup').hidden = !setUp; $('mRest').classList.toggle('bare', setUp); $('mBars').hidden = !ok; $('homeNote').textContent = ok ? '' : on ? why() : 'Switch it on to see here how much of your Claude plan is left.';
  for (const box of [$('mBars'), $('homeBars')]) { box.textContent = ''; for (const l of ok ? list : []) {
    const d = document.createElement('div'), t = document.createElement('p'), v = document.createElement('span'), b = document.createElement('i'), s = document.createElement('small'), n = left(l); d.className = 'limit' + (n <= 10 ? ' low' : ''); b.style.setProperty('--left', shown(l) + '%');
    t.textContent = name(l); v.textContent = shown(l) + '% ' + word(); t.append(v); s.textContent = l.resets ? 'Starts over ' + when(l.resets) : ''; d.append(t, b, s); box.append(d);
  } }
  for (const r of document.getElementsByName('where')) r.checked = r.value === look.show; $('mUsed').checked = !!look.used; $('mSay').checked = set.sayLow !== false;
  const h = $('left'), f = firsts(); h.hidden = !on || !f.length; h.textContent = f.map(l => name(l) + ' ' + shown(l) + '%').join('  \u00b7  ') + ' ' + word();
  $('moveIn').hidden = !moving && (!had() || later); hc.tell('left ' + (ok && firsts().length ? lines().concat(aged() || []).join('\x1f').replace(/[^\x1f\x20-\x7e]/g, ' ') : ''));   // the helper answers with this, without a round trip
};
const had = () => /^(installed|running)$/.test(old);   // the separate Claude Meter is still on this PC
let later = false, turn = 0;   // turn: the moment at which the next limit starts over

// ---- quiet until the exact minute ----
const spent = () => { // Claude is used up when the session or the week is, and there is no extra usage left to go on with
  const full = firsts().filter(l => l.used >= 99.95 && l.resets), x = use?.extra; return full.length && !(x && (!x.limit || x.used < x.limit)) ? Math.max(...full.map(l => l.resets)) + 5000 : 0;
};

// ---- what the meter reports ----
const got = (tag, text) => {
  let m = {}; try { m = JSON.parse(text); } catch { }
  if (tag === 'usage') { const was = use?.state; use = m; if (m.state !== was) hc.note('meter: ' + m.state + (m.detail && m.state !== 'Ready' ? ', ' + m.detail : '')); hc.usedUp(spent()); paint(); clearTimeout(turn); const next = Math.min(...fresh().map(l => l.resets || Infinity)); if (next < Date.now() + 864e5) turn = setTimeout(() => { paint(); window.meter.refresh(); }, next - Date.now() + 1500); }
  else if (tag === 'look') { look = m; paint(); window.wear?.meter(m.theme, m.turn, m.animate !== false); if (!told) { told = true; tellQuiet(); } hc.tell('seen ' + (document.hidden && !window.meter.waving() ? 'off' : 'on')); }
  else if (tag === 'low') { hc.note('meter warned: ' + (m.lines || []).join(' ')); if (set.sayLow !== false && !(m.full && set.quiet)) { hold = 'Claude is running low. ' + firsts().filter(l => (m.lines || []).some(t => t.startsWith(l.kind === 'session' ? 'Session' : 'Weekly'))).map(l => left(l) + ' percent of this ' + (l.kind === 'session' ? 'session' : 'week') + ' is left.' + (l.resets ? ' It starts over ' + when(l.resets) + '.' : '')).join(' '); if (!hc.talking()) speakHeld(); } }   // not into a talk: then it waits until that is over
  else if (tag === 'open') { hc.go(text === 'themes' ? 'themes' : 'meter'); setTimeout(() => hc.tell('me show'), 150); }   // main.js opens the window; the helper sees to it that it is in front of the others
  else if (tag === 'spoke') { if (text !== 'yes' && asked === 'quiet') hc.tell('say ' + lines().join('. ').replace(/[^\x20-\x7e]/g, ' ')); }
  else if (tag === 'note' || tag === 'gone') { told = false; hc.note(text); if (tag === 'gone') hc.error('HC-20', 'The meter stopped several times, so I left it off for now'); }
};
let told = false; const tellQuiet = () => hey.call('meter-tell', 'quiet ' + (set.quiet ? 'on' : 'off'));   // whether warnings wait while a program fills the screen
let hold = ''; const speakHeld = () => { if (hold) hey.call('meter-tell', 'say ' + hold); hold = ''; };
let asked = '', at = 0, mine = 0, its = 0;
window.meter = {
  quiet: tellQuiet,
  on: () => on, look: () => look, ready: paint, spent, waving: () => on && look.show !== 'none' && look.animate !== false, report: () => 'Meter: ' + (!there ? 'not here' : !on ? 'off' + (old !== 'none' ? ', old one ' + old : '') : (use?.state || 'no numbers yet') + ', ' + fresh().map(l => name(l) + ' ' + Math.round(l.used) + '% used').join(', ') + ', shown as ' + look.show + ', theme ' + look.theme),
  asked: view => { asked = view; if (view !== 'type') hey.call('meter-tell', 'say ' + (spoken() || why())); },
  refresh: () => { if (on) hey.call('meter-tell', 'refresh'); },
  wave: (v, claude) => { // how loud you or Claude are while you talk, for the purple theme's wave
    if (claude) its = v; else mine = v; const n = Date.now(); if (!window.meter.waving() || n - at < 90 && v) return; at = n; hey.call('meter-tell', 'level ' + Math.max(0, Math.min(1, Math.max(mine, its))).toFixed(2));
  }, calm: () => { setTimeout(() => { if (!hc.talking()) speakHeld(); }, 1500); if (mine || its) { mine = its = 0; at = 0; window.meter.wave(0); } }
};

// ---- switches and rows ----
const moveIn = async () => {
  moving = true; paint(); $('moveText').textContent = 'Moving it in. This takes a few seconds.'; $('moveDo').disabled = $('moveLater').disabled = true; const how = await hey.call('meter-move').catch(e => e.message); moving = false; hc.note('moving the old meter in: ' + how); $('moveDo').disabled = $('moveLater').disabled = false;
  if (how === 'gone' || how === 'none') { on = true; old = 'none'; use = null; told = false; } else { later = true; hc.trouble('HC-21|I could not remove the old Claude Meter by myself. Remove "Claude Meter" in Windows Settings, Apps, then switch the meter on again.'); } paint();
};
$('moveDo').onclick = moveIn; $('moveLater').onclick = () => { later = true; hey.call('meter-later'); paint(); };
$('mOn').onchange = async e => { if (e.target.checked && had()) return moveIn(); on = e.target.checked; told = false; window.wear?.meter(''); if (!on) { use = null; hc.usedUp(0); } paint(); await hey.call('meter-on', on); };
for (const r of document.getElementsByName('where')) r.onchange = () => hey.call('meter-tell', 'show ' + r.value);
for (const b of document.querySelectorAll('[data-open]')) b.onclick = () => hey.call('meter-tell', 'open ' + b.dataset.open);
$('mUsed').onchange = e => hey.call('meter-tell', 'used ' + (e.target.checked ? 'on' : 'off'));
$('mSay').onchange = e => { set.sayLow = e.target.checked; hc.keep(); };
hey.on('meter', got); setInterval(() => { if (on) paint(); }, 60000);   // times such as "tomorrow at" change by themselves
hey.call('meter-state').then(s => { on = s.on; there = s.there; old = s.old; later = s.later; for (const k of ['look', 'usage']) if (s[k]) got(k, s[k]); paint(); });
}
