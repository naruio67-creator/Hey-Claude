# Hey Claude for Windows

Say "Hey Claude" and talk or type to Claude from anywhere on the PC, and see how much of the Claude plan is left. This page is for whoever (or whichever Claude) works on the app next.

## What the owner wants from it

1. It wakes only for the owner's voice, every time "Hey Claude" is said.
2. Nothing jumps up that was not asked for: not this app's window, not Claude's.
3. Closed or minimized, only the icon by the clock is left. It never stops by itself.
4. If Claude's window is in view already, for example on a second monitor, it stays right there. It only must not take the keyboard.
5. When a conversation ends, the person is back in the window they were in.
6. Three ways to show (Pop-up, Background, Full Claude) and two ways to use it (Talk, Type).
7. "New chat each time" off: every mode goes on in the last Hey Claude chat. On: every wake starts a new one, which then is the last one.
8. It hangs up when told to, or after a quiet moment. The typing pop-up closes some seconds after the last key press (15, or what the owner sets), empty or half written, never while an answer is on the way. Claude's microphone is never left on out of sight.
9. Nothing is ever said twice: "Hey Claude, what's the weather?" in one breath works, and so does waiting for the chime.
10. The owner can add his own words to open it, to finish, to start over and to go back (page "What you can say"). The class `Own` in `engine.js` hears the opening ones; the helper matches the others as whole sentences (`Own-Order`).
11. When Claude's usage runs out it stays quiet until it is back.
12. As easy as a phone, in dark and light. Purple, few things on each screen, short plain words. Show the owner a picture before changing the look.
13. An update goes out only after the owner says OK.
14. The meter is a part of this app, not a second one: one icon by the clock, one update, one start with Windows. It is off until the person switches it on, because it needs Claude Code, signed in.
15. The purple theme comes first. All others stay: 50 made up for this app, and 22 older fan tributes. For those 22, work on light, movement and sharpness is welcome, but their emblems stay as they are, never move closer to the real ones, and are drawn nowhere but in the meter. New themes are always invented: no name, sign or character out of a real show, film or game.
16. "Hey Claude, how much do I have left?" is answered by the app itself, without Claude, also while the plan is used up. In the middle of a talk only a sentence that names Claude's usage counts, because there "how much do I have left?" can be about anything.
17. While he types in the pop-up he can always type on, also during an answer. Sending cuts the answer off.
18. One theme for everything: a click dresses the window, the pop-up and the meter at once. Words come first: whatever moves stays behind them and faint.
19. A big window shows more, not the same thing larger: button in the middle, meter and last answers beside it, Settings with its list next to the page.

## How it is put together

| Part | What it does |
|---|---|
| `app/boot.js` | Starts the newest good version: the installed one, or a newer one that came in as an update. An update that fails to start twice is set aside |
| `app/main.js` | The window, the icon by the clock, the shortcut, starting with Windows, and the helper |
| `app/updater.js` | The only part that goes online: reads `updates/latest.json` here and fetches the files that changed, each checked by its fingerprint |
| `app/web/` | The page: listening (`engine.js`, on the PC itself), the screens (`index.html`, `app.js`), `desk.js` (what the page may ask of Windows), `update.js` |
| `app/web/ears.js` | The careful ears: a small speech model that writes down properly what was said before Claude could hear, or what Claude missed. Loaded at the wake, closed after ten minutes without a talk |
| `app/web/waves.js` | The sound waves on Home: rings around the big button and strands that run through it (Settings, Look: Around, Across, Both, Off). Draws only while the window is open, and only as often as it must |
| `app/web/themes.js`, `meter/ThemesNew.cs` | Every theme: colours, sign, walls and one line that says how it moves. Both are written by `python3 themes/make.py` out of `themes/new.py`; never change them by hand. It also checks that words can be read on every theme |
| `app/web/scene.js` | Draws walls, sign and movement in the window. `meter/Scenes.cs` does the same with the same lines in the meter, `Bar.Moving` in the helper does a few of them in the pop-up |
| `app/web/wear.js` | Puts a theme on: the page's colours, the moving background, the pop-up (orders `paint` and `drift`), the meter (`theme`). The Themes page, and a new theme every few hours |
| `app/meter.js`, `app/meter/HeyClaudeMeter.exe` | The meter, a small program of its own. `meter.js` starts it with `--host`, sends it orders as single lines and gets lines back (`usage`, `look`, `low`, `spoke`, `open`). It ends when Hey Claude ends |
| `app/web/meter.js` | The Meter page, the line on Home, the words for the answer, spoken warnings, and quiet until the exact reset |
| `meter/` | The source of the meter (C# 7, .NET Framework 4.8, drawn with GDI+). `Host.cs`: its life inside this app. `Meter.cs`: reading the numbers, warnings, settings, windows. `Painter.cs`, `Motion.cs`, `Sheet.cs`, `Themes*.cs`: how it looks and moves. `sh meter/build.sh <folder> [test]` builds it with mono's `mcs`; copy the .exe to `app/meter/` |
| `app/helper.ps1` | Runs in Windows PowerShell 5.1 and works Claude's window through Windows UI Automation. Holds two C# parts: `Hc` (windows and keyboard) and `Bar` (paints the pop-up). C# 5 only, plain ASCII only |
| `build/` | Packs the app and makes the setup file. The version number comes from `app/package.json` |
| `lab/` | The glitch test: a stand-in for the Claude app, a watcher that writes down every 10 ms where all windows are, and about 120 checks. Runs on GitHub's real Windows machines when something is pushed to the branch `lab` with the app to test in `app/`; `lab/which.txt` says which checks (`all` for all) |
| `updates/latest.json` | What every installed copy looks at: version, notes, the commit that holds the files, and their fingerprints |

Things that are easy to get wrong:
- Electron hides a window without giving the front to another one, so a hidden window can still be the "front" window. Never bring back a window without checking that it is really shown (`Hc.Shown`, `Hc.Back`).
- A link from outside (`claude://`) pulls Claude to the front. Press the chat in Claude's sidebar first, and use a link only when that fails.
- While the helper works Claude's window, that window is see-through and lies on top of everything. It must not be covered: a covered Chromium window stops updating, and the helper then never sees that voice mode started or that an answer came.
- Pressing a button or filling a box through UI Automation gives Claude's window the keyboard, for 2 to 100 ms. Letters typed in that moment are lost. The older accessibility (`IAccessible`, class `Quiet`) does not, so `Press` and `Fill-Box` try it first, look whether it worked, and only then go the usual way. The button is found by its place on the screen and checked by its name. Enter goes the quiet way too (`Quiet.Enter`): the message box is chosen first, which only counts inside Claude's own window, and then the key is put into that window's post. Without choosing the box first, nothing happens.
- An answer that is being written changes faster than it can be walked through word by word, so a long one broke off at the start (300 of 2800 letters, for 14 seconds). `One-Go` takes its whole text in one call instead. The walk through the words stays as the way back, and `Whole-Reply` never lets an answer get shorter for a moment.
- `SetWindowPos` to the top can say yes and do nothing, mostly after another window was maximized over Claude. `Hc.Lift` looks and asks again with 0x200. In view and then fully covered, Claude's window goes on see-through until what covers it changes (`Mind-Front`, `sunk`).
- If Claude's microphone ever wants its window in front, voice mode started quietly would wait for ever. `Start-Voice` gives it the front once after two seconds and remembers (`$needFront`).
- A PowerShell function sees the variables of whoever called it. A helper function such as `Now` must read `$script:` names that nobody else uses.
- Claude's microphone button shows right after the press, but Claude hears nothing until its Stop button and "Listening" are there, 0.3 to 3 seconds later. Never say "ok" (the go-ahead chime) before that. If someone is talking already at that moment, Claude's microphone is switched off until the sentence is over, and the app types the whole sentence (`Pass-On`).
- Two chimes: a soft low one when "Hey Claude" was heard, the bright rising one when Claude can hear you. Each is written in the report. A new `AudioContext` for each chime, because an old one can go silent when another program opens the microphone.
- PowerShell gives `-and` and `-or` the same rank and reads them from left to right. Always write brackets when both stand in one condition.
- The meter reads the numbers by asking Claude Code (`claude -p /usage`), which is signed in already. This app never sees a password or a token.
- The meter keeps its settings in `%APPDATA%\ClaudeMeter`, where the separate Claude Meter had them. That is why everything is still there after moving in. Its .exe has another name than the old one, so that the old one can be told apart and closed.
- `GetAsyncKeyState` makes virus scanners nervous. Do not use it.
- The window leads and the meter follows with the theme. Only once, right after the update, the window takes over what the meter had (`wear.meter`).
- A page in full screen covers the whole screen like a game does. Both checks for "something fills the screen" leave this app's own window out.
- The page may not reach the internet at all. Keep it that way.
- No personal details, email addresses or voice samples in this project. It is public.

## Putting out a new version

1. Change the files in `app/` and raise the version in `app/package.json` and in `app/web/app.js`. If `meter/` changed, build it and copy `HeyClaudeMeter.exe` to `app/meter/`.
2. Test it. The workflow "Glitch test" runs the known trouble cases on a real Windows machine.
   The branch `lab-3` tries the update itself before it is online: `build/five.mjs` installs the version people have, points it to another feed (`updates/six.json` on that branch), and watches it turn into the new one with the meter on. Its pictures showed what no other check had: a rule with an id inside `:is()` counts as strong as the id, so the buttons on cards had lost their colour in every theme.
3. Commit `app/` and note that commit's id.
4. Run `python3 build/feed.py <that commit> "<what is new, one or two short sentences>"`, commit `updates/latest.json` and push. Installed copies pick it up within a day, or at once with Settings, Check now.
5. Write `docs/releases/v<version>.md`. "Make the setup file" builds and tries the installer. Then the owner presses Run workflow under Actions, "Put out the release": it posts the release with that text and that setup file.
