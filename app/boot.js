// Starts the newest good version: the one the installer put here, or a newer one that came in as an update.
// If an update does not come up properly twice, it is set aside for good and the version from the installer runs.
const { app } = require('electron'), fs = require('fs'), path = require('path');
const DIR = path.join(app.getPath('userData'), 'versions'), FILE = path.join(DIR, 'state.json');
const newer = (a, b) => { const x = a.split('.').map(Number), y = b.split('.').map(Number); for (let i = 0; i < 3; i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) > (y[i] || 0); return false; };
const read = () => { try { return Object.assign({ use: '', tries: 0, bad: [] }, JSON.parse(fs.readFileSync(FILE, 'utf8'))); } catch { return { use: '', tries: 0, bad: [] }; } };
const save = s => { try { fs.mkdirSync(DIR, { recursive: true }); fs.writeFileSync(FILE + '.new', JSON.stringify(s)); fs.renameSync(FILE + '.new', FILE); } catch {} };
const mine = require('./package.json').version; let home = __dirname;
if (!process.argv.includes('--quit')) {
  const s = read(), at = path.join(DIR, s.use || '-');
  if (s.use && newer(s.use, mine) && !s.bad.includes(s.use) && fs.existsSync(path.join(at, 'main.js'))) {
    if (s.tries >= 2) { s.bad.push(s.use); s.use = s.prev !== s.use && s.prev || ''; s.prev = ''; s.tries = 0; save(s); } else { s.tries++; save(s); home = at; }
  }
}
global.heyVersions = { DIR, newer, read, save };
try { require(path.join(home, 'main.js')); }
catch (e) { if (home === __dirname) throw e; const s = read(); s.bad.push(s.use); s.use = s.prev !== s.use && s.prev || ''; s.prev = ''; s.tries = 0; save(s); app.relaunch(); app.exit(0); }
