// The update part of the Settings screen, and the note after an update.
{
const hey = window.hey, $ = id => document.getElementById(id); let ready = false, now = false;
const show = u => {
  $('auto').checked = u.auto; ready = u.state === 'ready'; const at = u.at ? new Date(u.at).toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' }) : '';
  $('updNote').textContent = { checking: 'Looking for a new version', getting: 'Getting version ' + u.version, ready: 'Version ' + u.version + ' is ready', engine: 'Version ' + u.version + ' needs a new setup file. Ask whoever gave you this app', offline: 'Could not check. It tries again later', none: 'Up to date' + (at ? ', checked at ' + at : '') }[u.state] || 'Checks when it starts and once a day';
  if (ready) $('updatesNow').textContent = u.version + ' is ready'; $('upd').textContent = ready ? 'Update now' : 'Check now'; $('upd').disabled = u.state === 'checking' || u.state === 'getting';
  if (u.news) { $('newsText').textContent = 'Updated to version ' + u.news.version.replace(/\.0$/, '') + (u.news.notes ? '. ' + u.news.notes : ''); $('news').hidden = false; }
};
hey.on('update', show); hey.call('update-state').then(show);
$('newsOk').onclick = () => { $('news').hidden = true; hey.call('news-seen'); };
$('auto').onchange = e => hey.call('update-auto', e.target.checked);
$('upd').onclick = () => { if (ready) hey.call('update-apply'); else hey.call('update-check'); };
// It restarts by itself only when nothing is going on: no conversation, no voice lesson, no check running, for half a minute.
let calm = 0; setInterval(() => {
  const busy = !/^(Listening|Paused|Needs your OK|Not listening|No microphone.*)$/.test($('stateText').textContent) || !$('lesson').hidden || $('test').disabled || !document.hidden && document.hasFocus();
  calm = busy ? 0 : calm + 1; if (ready && calm >= 6 && $('auto').checked) { ready = false; hey.call('update-apply'); }
}, 5000);
}
