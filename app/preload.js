// The page can only ask main.js for the things listed there, and hear back from it.
const { contextBridge, ipcRenderer } = require('electron');
const HEARS = ['helper', 'seen', 'menu', 'shortcut', 'update', 'meter', 'full'];
contextBridge.exposeInMainWorld('hey', { call: (what, ...a) => ipcRenderer.invoke('hey', what, ...a), on: (what, f) => { if (HEARS.includes(what)) ipcRenderer.on('hey-' + what, (e, ...a) => f(...a)); } });
