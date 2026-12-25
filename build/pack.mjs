// pack.mjs <engine folder> <output folder>: engine + app = "Hey Claude.exe" with its own icon and name
import fs from 'fs'; import path from 'path'; import * as ResEdit from 'resedit'; import { flipFuses, FuseVersion, FuseV1Options } from '@electron/fuses';
const [from, to] = process.argv.slice(2), exe = path.join(to, 'Hey Claude.exe'), S = path.resolve('app');
fs.rmSync(to, { recursive: true, force: true }); fs.cpSync(from, to, { recursive: true });
fs.renameSync(path.join(to, 'electron.exe'), exe); fs.rmSync(path.join(to, 'resources/default_app.asar'), { force: true }); fs.rmSync(path.join(to, 'version'), { force: true });
for (const f of fs.readdirSync(path.join(to, 'locales'))) if (!/^(en-US|en-GB|fr)\.pak$/.test(f)) fs.rmSync(path.join(to, 'locales', f));
fs.cpSync(S, path.join(to, 'resources/app'), { recursive: true }); fs.renameSync(path.join(to, 'LICENSE'), path.join(to, 'LICENSE.electron.txt')); fs.copyFileSync('THIRD-PARTY.txt', path.join(to, 'THIRD-PARTY.txt'));
const pe = ResEdit.NtExecutable.from(fs.readFileSync(exe), { ignoreCert: true }), res = ResEdit.NtExecutableResource.from(pe);
const ico = ResEdit.Data.IconFile.from(fs.readFileSync(S + '/icon.ico')), groups = ResEdit.Resource.IconGroupEntry.fromEntries(res.entries);
ResEdit.Resource.IconGroupEntry.replaceIconsForResource(res.entries, groups[0].id, groups[0].lang, ico.icons.map(i => i.data));
const v = ResEdit.Resource.VersionInfo.fromEntries(res.entries)[0], lang = v.getAllLanguagesForStringValues()[0]; const ver = JSON.parse(fs.readFileSync(S + '/package.json', 'utf8')).version, V = [...ver.split('.').map(Number), 0]; v.setFileVersion(...V); v.setProductVersion(...V);
v.setStringValues(lang, { ProductName: 'Hey Claude', FileDescription: 'Hey Claude', CompanyName: 'Rad', LegalCopyright: 'Made by Rad. Not made by Anthropic.', OriginalFilename: 'Hey Claude.exe', InternalName: 'Hey Claude', FileVersion: ver, ProductVersion: ver }); v.outputToResourceEntries(res.entries);
res.outputResource(pe); fs.writeFileSync(exe, Buffer.from(pe.generate()));
await flipFuses(exe, { version: FuseVersion.V1, [FuseV1Options.RunAsNode]: false, [FuseV1Options.EnableNodeOptionsEnvironmentVariable]: false, [FuseV1Options.EnableNodeCliInspectArguments]: false });
console.log('packed', to);
