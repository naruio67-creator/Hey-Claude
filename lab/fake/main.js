// Test stand-in, not the real app. It has the window title, the button names and the kind of page that the helper looks for,
// so the test can run where there is no Claude. Every page comes from this folder; nothing goes online.
const { app, BrowserWindow, Tray, nativeImage, session } = require('electron'); const fs = require('fs'), path = require('path'), http = require('http');
const OUT = process.env.LAB_OUT || path.join(require('os').tmpdir(), 'lab'); const log = t => { try { fs.appendFileSync(path.join(OUT, 'stand-in.log'), Date.now() + ' ' + t + '\n'); } catch {} };
process.on('uncaughtException', e => log('ERR ' + e.stack));
app.commandLine.appendSwitch('force-renderer-accessibility'); app.commandLine.appendSwitch('host-resolver-rules', 'MAP * ~NOTFOUND'); app.commandLine.appendSwitch('use-fake-device-for-media-stream'); app.disableHardwareAcceleration();
const KEEP = !!process.env.LAB_KEEP; if (KEEP) { app.commandLine.appendSwitch('disable-backgrounding-occluded-windows'); app.commandLine.appendSwitch('disable-features', 'CalculateNativeWinOcclusion'); }   // goes on drawing when another window covers it
const link = argv => argv.map(String).find(a => a.startsWith('claude://'));
if (!app.requestSingleInstanceLock()) app.quit(); else {
  let w, tray, quitting = false; const first = link(process.argv), js = c => w.webContents.executeJavaScript(c);
  const follow = u => { log('link ' + u); if (w.isMinimized()) w.restore(); w.show(); w.focus(); const p = u.replace(/^claude:\/\/claude\.ai/, '') || '/new'; setTimeout(() => js(`go(${JSON.stringify(p)})`), 350); };   // the real one comes to the front for a link, too
  app.on('second-instance', (e, argv) => { const u = link(argv); if (u) follow(u); else { w.show(); w.focus(); } });
  app.whenReady().then(async () => {
    app.setAccessibilitySupportEnabled(true);
    session.defaultSession.protocol.handle('https', r => { const f = new URL(r.url).pathname.endsWith('.js') ? 'page.bundle.js' : 'page.html'; return new Response(fs.readFileSync(path.join(__dirname, f)), { headers: { 'content-type': f.endsWith('js') ? 'text/javascript' : 'text/html' } }); });
    w = new BrowserWindow({ x: 760, y: 40, width: 1100, height: 720, show: false, title: 'Claude', backgroundColor: '#1f1f1e', webPreferences: { backgroundThrottling: !KEEP, spellcheck: false } }); w.setMenu(null);
    w.on('close', e => { if (!quitting) { e.preventDefault(); w.hide(); log('hidden to tray'); } });
    for (const ev of ['focus', 'blur', 'minimize', 'restore', 'show', 'hide']) w.on(ev, () => log('window ' + ev));
    w.on('page-title-updated', e => e.preventDefault()); await w.loadURL('https://claude.ai/new'); w.setTitle('Claude'); w.show();
    tray = new Tray(nativeImage.createFromBitmap(Buffer.alloc(16 * 16 * 4, 0x90), { width: 16, height: 16 })); tray.setToolTip('Test stand-in'); tray.on('click', () => { w.show(); w.focus(); });
    http.createServer(async (rq, rs) => { const u = new URL(rq.url, 'http://x'); let body = '', r = ''; for await (const c of rq) body += c;
      try {
        if (u.pathname === '/js') r = JSON.stringify(await js(body)) ?? 'null'; else if (u.pathname === '/info') r = JSON.stringify({ url: await js('location.pathname'), voice: await js('st.voice'), visible: w.isVisible(), min: w.isMinimized(), focused: w.isFocused(), b: w.getBounds(), vis: await js('document.visibilityState'), ax: app.accessibilitySupportEnabled });
        else if (u.pathname === '/win') { w[u.searchParams.get('do')](); } else if (u.pathname === '/quit') { quitting = true; setTimeout(() => app.exit(0), 50); }
      } catch (e) { r = JSON.stringify({ error: e.message }); } rs.end(r); }).listen(8797, '127.0.0.1', () => log('up'));
    if (first) follow(first);
  });
}
