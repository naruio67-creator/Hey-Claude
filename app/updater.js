// Looks for a newer version in Rad's public GitHub project and fetches only the files that changed.
// This is the only part of the app that goes online, and it only ever reads from this one address.
const fs = require('fs'), path = require('path'), https = require('https'), crypto = require('crypto');
const HOST = 'raw.githubusercontent.com', PROJECT = '/naruio67-creator/Hey-Claude/', FEED = PROJECT + 'main/updates/latest.json';
const { DIR, newer, read, save } = global.heyVersions, mine = require('./package.json').version;
const get = (p, max) => new Promise((ok, no) => {
  const q = https.get({ host: HOST, path: p, headers: { 'user-agent': 'Hey-Claude' }, timeout: 20000 }, r => {
    if (r.statusCode !== 200) { r.resume(); return no(new Error('answer ' + r.statusCode)); } const parts = []; let n = 0;
    r.on('data', d => { n += d.length; if (n > max) q.destroy(new Error('too big')); else parts.push(d); }); r.on('end', () => r.complete ? ok(Buffer.concat(parts)) : no(new Error('cut off'))); r.on('error', no);
  }); q.on('timeout', () => q.destroy(new Error('too slow'))); q.on('error', no);
});
const hash = b => crypto.createHash('sha256').update(b).digest('hex');
const NAME = /^(?!.*\.\.)[\w-][\w.-]*(\/[\w-][\w.-]*)*$/;
async function check() { // what is online, if it is newer than this
  const f = JSON.parse(await get(FEED + '?t=' + Date.now(), 200000));
  if (!/^\d+\.\d+\.\d+$/.test(f.version) || !/^[0-9a-f]{40}$/.test(f.commit) || !f.files?.['main.js']) throw new Error('unreadable');
  if (!newer(f.version, mine) || read().bad.includes(f.version)) return null;
  return f;
}
async function fetchAll(f) { // builds the whole new version next to this one, every file checked, and only then picks it for the next start
  const to = path.join(DIR, f.version), work = to + '.part'; fs.rmSync(work, { recursive: true, force: true });
  for (const [name, sum] of Object.entries(f.files)) {
    if (!NAME.test(name) || !/^[0-9a-f]{64}$/.test(sum)) throw new Error('bad file name');
    let b = null; try { b = await fs.promises.readFile(path.join(__dirname, name)); } catch {}
    if (!b || hash(b) !== sum) { b = await get(PROJECT + f.commit + '/app/' + name, 60e6); if (hash(b) !== sum) throw new Error(name + ' did not arrive whole'); }
    const out = path.join(work, name); await fs.promises.mkdir(path.dirname(out), { recursive: true }); await fs.promises.writeFile(out, b);
  }
  fs.rmSync(to, { recursive: true, force: true }); fs.renameSync(work, to);
  const s = read(); s.prev = s.use === mine ? mine : ''; s.use = f.version; s.tries = 0; s.notes = { [mine]: (s.notes || {})[mine], [f.version]: String(f.notes || '').slice(0, 300) }; save(s);
}
const good = () => { // this version came up fine: remember that, and clear out older ones
  const s = read(); if (s.use === mine) { s.tries = 0; save(s); }
  try { for (const d of fs.readdirSync(DIR)) if (/^\d/.test(d) && d !== s.use && d !== mine) fs.rmSync(path.join(DIR, d), { recursive: true, force: true }); } catch {}
};
module.exports = { check, fetchAll, good, mine, notes: () => { const s = read(); return s.use === mine && (s.notes || {})[mine] || ''; } };
