// Hey Claude for Windows. The page in web/ does the listening and the screens; this file owns the window, the icon by the clock,
// the shortcut, starting with Windows, and the helper that works Claude's window. Only updater.js goes online.
const { app, BrowserWindow, Tray, Menu, nativeImage, nativeTheme, globalShortcut, ipcMain, protocol, session, shell } = require('electron');
const path = require('path'), fs = require('fs'), { spawn } = require('child_process');
const WEB = path.join(__dirname, 'web'), HOME = 'hey://app/index.html', HIDDEN = '--hidden', KEYS = 'Control+Shift+Space';
const says = x => process.argv.includes(x);

app.setAppUserModelId('ca.rad.heyclaude');
// it has to keep listening while its window is out of sight, and start listening at sign-in without a click
for (const s of ['disable-renderer-backgrounding', 'disable-background-timer-throttling', 'disable-backgrounding-occluded-windows']) app.commandLine.appendSwitch(s);
app.commandLine.appendSwitch('autoplay-policy', 'no-user-gesture-required');
// the page has no business online: every address fails for it. Only updater.js, which does not go through here, can fetch
app.commandLine.appendSwitch('host-resolver-rules', 'MAP * ~NOTFOUND'); app.commandLine.appendSwitch('no-proxy-server');
protocol.registerSchemesAsPrivileged([{ scheme: 'hey', privileges: { standard: true, secure: true, supportFetchAPI: true, stream: true } }]);

let win = null, tray = null, helper = null, quitting = false, offBar = true, live = false, away = false;   // away: put away by the clock, so only you can bring it back

// ---- the few things it remembers itself: where the window was, and whether you know that closing keeps it listening ----
const FILE = () => path.join(app.getPath('userData'), 'window.json');
let kept = {}; const keep = () => { try { fs.writeFileSync(FILE(), JSON.stringify(kept)); } catch {} };

// ---- why the window closed, hid or restarted: the last 40 times, for the report ----
let life = [], loaded = false; const LIFE = () => path.join(app.getPath('userData'), 'life.json');
const wrote = t => { life.push(new Date().toLocaleString() + '  ' + t); life = life.slice(-40); try { fs.writeFileSync(LIFE(), JSON.stringify(life)); } catch {} };
process.on('uncaughtException', e => wrote('a fault, still running: ' + String(e && e.stack || e).slice(0, 300)));
app.on('child-process-gone', (e, d) => wrote('a part of the program stopped: ' + d.type + ', ' + d.reason));
const ground = () => kept.ground || (nativeTheme.shouldUseDarkColors ? '#26173a' : '#f5eff8'), paintWindow = () => { nativeTheme.themeSource = kept.ground ? kept.light ? 'light' : 'dark' : { light: 'light', auto: 'system' }[kept.theme] || 'dark'; win?.setBackgroundColor(ground()); };   // ground: the colour of a theme, if one is worn

// ---- the window ----
const send = (what, ...a) => { if (win && !win.isDestroyed()) win.webContents.send('hey-' + what, ...a); };
const show = why => { if (!win) return; if (!win.isVisible() || win.isMinimized()) wrote('opened: ' + why); away = false; if (win.isMinimized()) win.restore(); win.show(); win.focus(); };
// Out of sight, by the clock. The keyboard goes back to the window behind it: Windows would leave it with the hidden one.
const tuck = why => { wrote('hidden: ' + why); away = true; win.hide(); try { helper?.c.stdin.write('front\n'); } catch {} };
const stayAway = () => { if (away && win && !win.isDestroyed() && win.isVisible()) { wrote('came up by itself, hidden again'); win.hide(); try { helper?.c.stdin.write('front\n'); } catch {} } };
const seen = () => send('seen', win.isVisible() && !win.isMinimized());
// On a screen larger than full HD the page grows with the window, instead of standing small in the middle of it.
const grow = () => { if (!win || win.isDestroyed()) return; const [w, h] = win.getContentSize(), z = Math.max(1, Math.min(2, Math.round(Math.min(w / 1920, h / 1000) * 20) / 20)); if (Math.abs(win.webContents.getZoomFactor() - z) > .01) win.webContents.setZoomFactor(z); };
const spot = () => { // the last place, if a screen is still there
  const b = kept.bounds; if (!b) return { width: 900, height: 700 };
  const { screen } = require('electron'), ok = screen.getAllDisplays().some(({ workArea: w }) => b.x + 80 < w.x + w.width && b.x + b.width - 80 > w.x && b.y >= w.y - 10 && b.y + 40 < w.y + w.height);
  return ok ? b : { width: b.width, height: b.height };
};
const open = hidden => {
  win = new BrowserWindow({ ...spot(), minWidth: 340, minHeight: 480, show: false, title: 'Hey Claude', icon: path.join(__dirname, 'icon.ico'), backgroundColor: ground(),
    webPreferences: { preload: path.join(__dirname, 'preload.js'), contextIsolation: true, sandbox: true, nodeIntegration: false, backgroundThrottling: false, spellcheck: false } });
  win.setMenu(null); if (kept.max) win.maximize(); if (hidden) { away = true; win.hide(); } else win.once('ready-to-show', () => show('it started'));
  win.on('close', e => { const b = win.getNormalBounds(); kept.bounds = b; kept.max = win.isMaximized(); keep(); if (quitting) return; e.preventDefault(); tuck('the X or Alt+F4'); tellOnce(); });
  win.on('session-end', () => wrote('Windows is shutting down or signing out')); win.on('unresponsive', () => wrote('the window froze')); win.on('responsive', () => wrote('the window came back'));
  win.on('minimize', () => { if (offBar) { tuck('minimized, kept off the taskbar'); tellOnce(); } });
  win.on('focus', stayAway); win.on('restore', stayAway); setInterval(stayAway, 700);
  for (const x of ['show', 'hide', 'minimize', 'restore']) win.on(x, seen);
  win.on('enter-full-screen', () => send('full', true)); win.on('leave-full-screen', () => send('full', false)); win.on('resize', grow); win.webContents.on('did-finish-load', grow);
  win.webContents.setWindowOpenHandler(() => ({ action: 'deny' })); win.webContents.on('will-navigate', e => e.preventDefault());
  win.webContents.on('did-start-navigation', d => { if (d.isMainFrame && !d.isSameDocument) stopHelper(); });
  win.webContents.on('render-process-gone', (e, d) => { wrote('the screen part stopped and starts again: ' + d.reason + ' ' + d.exitCode); if (!quitting) setTimeout(() => win && !win.isDestroyed() && win.loadURL(HOME), 1000); });
  win.webContents.on('did-finish-load', seen); win.loadURL(HOME);
};
// The first time the window is closed, say that it is still listening, and where it went.
const tellOnce = () => { if (kept.told || !tray) return; kept.told = true; keep(); try { tray.displayBalloon({ title: live ? 'Still listening' : 'Still here', content: 'Hey Claude is by the clock. Click its icon to open it, or right-click it to exit.', iconType: 'none' }); } catch {} };

// ---- the icon by the clock ----
const picture = url => { const big = nativeImage.createFromDataURL(url), out = nativeImage.createEmpty(); for (const s of [1, 1.25, 1.5, 2, 3]) out.addRepresentation({ scaleFactor: s, buffer: big.resize({ width: 16 * s, height: 16 * s, quality: 'best' }).toPNG() }); return out; };
const menu = () => tray?.setContextMenu(Menu.buildFromTemplate([
  { label: 'Open Hey Claude', click: () => show('the menu by the clock') }, { label: live ? 'Pause listening' : 'Start listening', click: () => send('menu', 'power') }, { label: 'Talk or type now', click: () => send('menu', 'try') }, { type: 'separator' }, { label: 'Exit', click: () => quit('Exit in the menu by the clock') }]));

// ---- the helper: Windows' own PowerShell, running helper.ps1. It works Claude's window and draws the pop-up ----
const BOOT = "$l=New-Object Collections.Generic.List[string];while(($x=[Console]::In.ReadLine()) -ne '#RUN#'){$l.Add($x)};. ([scriptblock]::Create($l -join [char]10))";
const POWERSHELL = process.platform === 'win32' ? path.join(process.env.SystemRoot || 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe') : 'powershell.exe';
const startHelper = id => {
  // Windows ends every program that this one started the moment this one is gone, also after a crash. The helper has to outlive that: it hangs up, puts Claude's window back and starts this program again. One step further away (below a cmd.exe) it does
  stopHelper(); const how = ['-NoLogo', '-NoProfile', '-NonInteractive', '-InputFormat', 'None', '-Command'];
  const c = process.platform === 'win32' ? spawn(path.join(process.env.SystemRoot || 'C:\\Windows', 'System32', 'cmd.exe'), ['/d', '/s', '/c', '""' + POWERSHELL + '" ' + how.join(' ') + ' "' + BOOT + '""'], { windowsHide: true, windowsVerbatimArguments: true }) : spawn(POWERSHELL, [...how, BOOT], { windowsHide: true }); const me = helper = { id, c };
  c.stdout.setEncoding('utf8'); c.stderr.setEncoding('utf8'); c.stdin.on('error', () => {});
  c.stdout.on('data', d => send('helper', id, 'out', d)); c.stderr.on('data', d => send('helper', id, 'err', d));
  c.on('error', e => { if (helper === me) helper = null; send('helper', id, 'error', e.message); });
  c.on('exit', code => { if (helper === me) helper = null; me.done?.(); send('helper', id, 'exit', code); });
  c.stdin.write(fs.readFileSync(path.join(__dirname, 'helper.ps1'), 'utf8').replace(/\r/g, '').replace('%%TITLE%%', 'Hey Claude') + '\n#RUN#\n' + (process.platform === 'win32' ? 'guard ' + process.execPath + '\n' : ''));   // if the app ever stops without a goodbye, the helper brings it back
};
// It ends when its input does: it hangs up and puts Claude's window back first. Only if that takes too long is it stopped.
const stopHelper = (ms = 6000) => { const h = helper; if (!h) return Promise.resolve(); helper = null; return new Promise(ok => { const t = setTimeout(() => { try { h.c.kill(); } catch {} ok(); }, ms); h.done = () => { clearTimeout(t); ok(); }; try { h.c.stdin.write('guard off\n'); h.c.stdin.end(); } catch { ok(); } }); };

// ---- starting with Windows ----
const login = { path: '"' + process.execPath + '"', args: [HIDDEN] };   // in quotes, because the folder's name has a space
const startup = want => { if (want !== 'state') app.setLoginItemSettings({ ...login, openAtLogin: want === 'on' }); return app.getLoginItemSettings(login).openAtLogin ? 'on' : 'off'; };

// ---- what the page may ask for, and nothing else ----
const asks = {
  'helper-start': id => startHelper(+id), 'helper-write': (id, t) => { if (helper?.id === +id) helper.c.stdin.write(String(t)); }, 'helper-stop': id => { if (helper?.id === +id) stopHelper(); },
  startup: want => startup(want === 'on' || want === 'off' ? want : 'state'), show: () => show('its own screen asked'), hide: () => tuck('Hide by the clock'), life: () => life, theme: (t, g, l) => { kept.theme = ['light', 'auto'].includes(t) ? t : 'dark'; kept.ground = /^#[0-9a-f]{6}$/.test(g) ? g : ''; kept.light = !!l; keep(); paintWindow(); }, 'off-taskbar': on => { offBar = !!on; }, full: on => { if (win.isVisible()) win.setFullScreen(on === undefined ? !win.isFullScreen() : !!on); },
  tray: o => { live = /^Listening/.test(o.tip); if (/^data:image\/png;base64,/.test(o.icon)) tray?.setImage(picture(o.icon)); tray?.setToolTip('Hey Claude\n' + String(o.tip).slice(0, 60)); menu(); return true; },
  shortcut: on => { globalShortcut.unregister(KEYS); return on ? globalShortcut.register(KEYS, () => send('shortcut')) : false; },
  'open-claude': () => shell.openExternal('claude://claude.ai/new'), 'mic-settings': () => shell.openExternal('ms-settings:privacy-microphone')
};
// ---- updates ----
const updater = require('./updater.js'); let upd = { state: '', version: '', at: 0 }, checking = false, lastCheck = 0;
const updState = () => ({ ...upd, auto: kept.auto !== false, news: kept.seen !== updater.mine && updater.notes() ? { version: updater.mine, notes: updater.notes() } : null });
const upSay = u => { upd = { ...upd, ...u }; send('update', updState()); };
const upCheck = async byHand => {
  if (checking || upd.state === 'ready' || !byHand && kept.auto === false) return; checking = true; lastCheck = Date.now(); upSay({ state: 'checking' });
  try {
    const f = await updater.check();
    if (!f) upSay({ state: 'none', at: Date.now() });
    else if (f.engine > parseInt(process.versions.electron, 10)) upSay({ state: 'engine', version: f.version });
    else { upSay({ state: 'getting', version: f.version }); await updater.fetchAll(f); upSay({ state: 'ready' }); }
  } catch { upSay({ state: 'offline' }); lastCheck = Date.now() - 23 * 3600e3; }   // tries again in an hour
  checking = false;
};
const upApply = async () => {
  if (quitting || upd.state !== 'ready') return; const args = process.argv.slice(1).filter(a => a !== HIDDEN && a !== '--back'); if (!win.isVisible()) args.push(HIDDEN);
  app.relaunch({ args }); await quit('restarting for version ' + upd.version);
};
Object.assign(asks, { 'update-state': updState, 'update-check': () => { upCheck(true); }, 'update-apply': () => { upApply(); }, 'update-auto': on => { kept.auto = !!on; keep(); if (on) upCheck(); }, 'news-seen': () => { kept.seen = updater.mine; keep(); } });
// ---- the meter: how much of the Claude plan is left ----
const meter = require('./meter.js'); meter.hear((tag, text) => { if (tag === 'open') show('the meter\'s menu'); send('meter', tag, text); });
const meterOn = on => { kept.meter = !!on; keep(); return meter.turn(kept.meter); };
Object.assign(asks, {
  'meter-state': async () => ({ there: meter.there(), on: !!kept.meter, old: await meter.old(), later: !!kept.meterLater, ...meter.last }), 'meter-on': on => { meterOn(on); }, 'meter-tell': line => meter.tell(String(line)), 'meter-later': () => { kept.meterLater = true; keep(); },
  'meter-move': async () => { const how = await meter.retire(); wrote('the separate Claude Meter: ' + how); if (how === 'gone' || how === 'none') meterOn(true); return how; }
});
ipcMain.handle('hey', (e, what, ...a) => { if (e.senderFrame?.url.startsWith('hey://app/') && Object.hasOwn(asks, what)) return asks[what](...a); });

const quit = async why => { if (quitting) return; quitting = true; wrote('ended: ' + why); if (loaded) updater.good(); win?.hide(); await Promise.all([stopHelper(), meter.stop()]); app.quit(); };
const TYPES = { '.html': 'text/html', '.js': 'text/javascript', '.mjs': 'text/javascript', '.json': 'application/json', '.wasm': 'application/wasm', '.txt': 'text/plain', '.woff2': 'font/woff2' };
const CSP = "default-src 'none'; script-src 'self' 'wasm-unsafe-eval'; worker-src 'self' blob:; connect-src 'self' blob: data:; style-src 'self' 'unsafe-inline'; font-src 'self'; img-src 'self' data: blob:; media-src 'self' data: blob:";

if (!app.requestSingleInstanceLock()) app.exit(0);      // already running: that copy gets the message below
else if (says('--quit')) app.exit(0);                   // the installer asks a running copy to close; there is none
else {
  app.on('second-instance', (e, argv) => { if (argv.includes('--quit')) quit('the setup file asked it to'); else if (!argv.includes(HIDDEN)) show('it was started again' + argv.slice(1).filter(a => /^--?[a-z-]+$/.test(a)).map(a => ' ' + a).join('')); });
  app.on('window-all-closed', () => {}); app.on('before-quit', e => { if (!quitting) { e.preventDefault(); quit('Windows or another program asked it to'); } }); app.on('will-quit', () => globalShortcut.unregisterAll());
  app.whenReady().then(() => {
    session.defaultSession.setSpellCheckerEnabled(false);   // it would fetch a dictionary
    try { kept = JSON.parse(fs.readFileSync(FILE(), 'utf8')) || {}; } catch {}
    try { life = JSON.parse(fs.readFileSync(LIFE(), 'utf8')) || []; } catch {}
    if (life.length && !/  (ended|Windows is)/.test(life.at(-1))) wrote('last time it stopped without a goodbye: a crash, a forced close or the power');
    wrote('started, version ' + require('./package.json').version + (says('--back') ? ', brought back after it stopped' : says(HIDDEN) ? ', hidden' : '')); paintWindow();
    protocol.handle('hey', async r => {
      const f = path.join(WEB, path.normalize(decodeURIComponent(new URL(r.url).pathname))); if (!f.startsWith(WEB + path.sep)) return new Response('', { status: 403 });
      try { return new Response(await fs.promises.readFile(f), { headers: { 'content-type': TYPES[path.extname(f)] || 'application/octet-stream', 'content-security-policy': CSP } }); } catch { return new Response('', { status: 404 }); }
    });
    const sound = d => !(d?.mediaTypes || []).includes('video') && d?.mediaType !== 'video';   // the microphone and copying a report: nothing else
    session.defaultSession.setPermissionRequestHandler((w, p, yes, d) => yes(p === 'clipboard-sanitized-write' || p === 'media' && sound(d)));
    session.defaultSession.setPermissionCheckHandler((w, p, o, d) => p === 'clipboard-sanitized-write' || p === 'media' && sound(d));
    try { tray = new Tray(path.join(__dirname, 'icon.ico')); tray.setToolTip('Hey Claude'); tray.on('click', () => show('the icon by the clock')); tray.on('double-click', () => show('the icon by the clock')); menu(); } catch {}
    open(says(HIDDEN)); if (kept.meter) meter.turn(true);
    win.webContents.once('did-finish-load', () => { loaded = true; setTimeout(() => { if (!quitting && !win.webContents.isCrashed()) updater.good(); }, 12000); setTimeout(upCheck, 15000); });
    setInterval(() => { if (Date.now() - lastCheck > 24 * 3600e3) upCheck(); }, 600e3);
  });
}
