// Gives the page the same small set of tools it has when it runs inside Claude, so both versions share one code.
{
const hey = window.hey, all = { 'full-access': 'granted', 'menu-bar': 'granted', shortcuts: 'granted' }, helpers = new Map(); let n = 0, pressed = null, away = false;
hey.on('helper', (id, kind, data) => { const h = helpers.get(id); if (!h) return; if (kind === 'exit') helpers.delete(id); h[kind].forEach(f => f(kind === 'error' ? new Error(data) : data)); });
hey.on('menu', id => document.getElementById(id)?.click()); hey.on('shortcut', () => pressed?.());
Object.defineProperty(document, 'hidden', { get: () => away }); hey.on('seen', on => { away = !on; document.dispatchEvent(new Event('visibilitychange')); });
const spawn = () => {
  const id = ++n, h = { out: [], err: [], error: [], exit: [] }; helpers.set(id, h); hey.call('helper-start', id).catch(e => h.error.forEach(f => f(e)));
  const mine = { startup: w => hey.call('startup', w).then(s => h.out.forEach(f => f('startup\t' + s + '\n'))), me: w => hey.call(w === 'hide' ? 'hide' : 'show'), tray: w => hey.call('off-taskbar', w === 'on') };   // Windows things that main.js does itself
  const write = async t => { if (t.endsWith('\n#RUN#\n')) return; const [a, b] = t.trim().split(' '); return Object.hasOwn(mine, a) ? mine[a](b) : hey.call('helper-write', id, t); };
  return { pid: Promise.resolve(id), stdout: { on: (e, f) => h.out.push(f) }, stderr: { on: (e, f) => h.err.push(f) }, stdin: { write, end: () => hey.call('helper-stop', id) }, on: (e, f) => { h[e]?.push(f); }, kill: () => hey.call('helper-stop', id) };
};
const desktop = {
  standalone: true, theme: t => hey.call('theme', t), life: () => hey.call('life'), fs: {}, install: { state: async () => 'installed' }, os: { platform: async () => 'win32' }, app: { dock: { setIcon: async () => ({}) } },
  window: { setOptions: async () => ({ reloading: false }), place: async () => ({}), show: () => hey.call('show'), hide: () => hey.call('hide') },
  permissions: { state: async k => k ? all[k] : { ...all }, request: async () => ({ ...all }), manage: () => hey.call('mic-settings') },
  tray: { set: o => hey.call('tray', { icon: o.icon, tip: o.toolTip }) },
  globalShortcut: { register: (k, f) => { pressed = f; return hey.call('shortcut', true); }, unregister: () => { pressed = null; return hey.call('shortcut', false); } },
  childProcess: { spawn, exec: () => hey.call('open-claude') }
};
window.claude = { use: async k => k === 'desktop' ? desktop : null };
}
