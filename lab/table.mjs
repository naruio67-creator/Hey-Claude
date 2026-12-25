// node lab/table.mjs <folder with the parts>: one table of all checks
import fs from 'fs'; import path from 'path';
const dir = process.argv[2], all = fs.readdirSync(dir).filter(d => /^lab-\d+$/.test(d)).sort().flatMap(d => { try { return JSON.parse(fs.readFileSync(path.join(dir, d, 'results.json'), 'utf8')).map(r => ({ ...r, part: d.slice(4) })); } catch { return [{ name: 'part ' + d.slice(4), status: 'CANNOT', saw: 'it left no results', seconds: 0, part: d.slice(4) }]; } });
let version = ''; for (const d of fs.readdirSync(dir)) try { version ||= fs.readFileSync(path.join(dir, d, 'version.txt'), 'utf8').trim(); } catch {}
all.sort((a, b) => a.name.localeCompare(b.name, 'en', { numeric: true })); const wide = Math.max(10, ...all.map(r => r.name.length)), n = s => all.filter(r => r.status === s).length;
console.log((version ? version + ': ' : '') + n('ok') + ' ok, ' + n('FAIL') + ' FAIL, ' + n('CANNOT') + ' could not be done\n'); for (const r of all) console.log((r.status + '      ').slice(0, 7) + r.name.padEnd(wide) + '  ' + r.saw);
