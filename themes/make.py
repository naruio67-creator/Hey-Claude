# python3 themes/make.py: writes the themes into the app (app/web/themes.js) and into the meter (meter/ThemesNew.cs, meter/ThemesMore.cs), and checks that everything on them can be read.
import re, json, os, sys
sys.path.insert(0, os.path.dirname(__file__)); from new import S, SHAPES, GLYPHS
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); WHITE, BLACK = (255, 255, 255), (0, 0, 0)
rgb = lambda h: tuple(int(h.lstrip('#')[i:i + 2], 16) for i in (0, 2, 4)); hx = lambda c: '#%02x%02x%02x' % tuple(round(max(0, min(255, x))) for x in c); mix = lambda a, b, k: tuple(x + (y - x) * k for x, y in zip(a, b))
def lum(c): r = [x / 255 for x in c]; r = [x / 12.92 if x <= .03928 else ((x + .055) / 1.055) ** 2.4 for x in r]; return .2126 * r[0] + .7152 * r[1] + .0722 * r[2]
def ratio(a, b): x, y = lum(a), lum(b); return (max(x, y) + .05) / (min(x, y) + .05)
def need(c, on, r): # moves a colour towards white or black until it can be read on all of these
    light = max(lum(b) for b in on) < .3; k = 0
    while min(ratio(mix(c, WHITE if light else BLACK, k), b) for b in on) < r and k < 1: k += .02
    return mix(c, WHITE if light else BLACK, k)

# ---- the older ones keep their colours and signs in the meter; for the window their colours are taken from there, and their movement is said here
OLD = {
  'Imperium': 'fog n=4 z=26-46 v=5 a=.16 c=2; rise s=spark n=24 z=.7-1.9 v=6,-10 w=3 h=.4 a=1 c=12 e=1',
  'Ultramarines': 'rays n=8 p=80 a=.12 c=2 x=.5 y=-.3; sweep p=6 d=1.1 w=26 a=.26 c=2 k=.7; twinkle s=star4 n=11 z=1-2.4 p=4 a=.9 c=2',
  'Blood Angels': 'fog n=4 z=26-44 v=4 a=.2 c=1; fall s=drop n=12 z=2-4 v=0,22 a=.85 c=1',
  'Dark Angels': 'fog n=4 z=26-46 v=5 a=.16 c=3; fall s=feather n=9 z=5-9 v=8,7 w=6 h=.16 r=.4 a=.75 c=2',
  'Space Wolves': 'fog n=3 z=30-50 v=9 a=.16 c=2; fall s=dot n=26 z=.6-1.3 v=16,12 a=.8 c=2; fall s=snow n=15 z=2-4.4 v=10,8 w=3 h=.18 r=.4 a=.95 c=2',
  'Adeptus Mechanicus': 'trace n=6 p=4 a=.6 c=2; glyph n=12 z=3-5 p=4 a=.8 c=1; rise s=spark n=10 z=.7-1.5 v=8,-8 a=.9 c=2 e=1',
  'Adepta Sororitas': 'fog n=3 z=26-44 v=5 a=.14 c=1; fall s=petal n=14 z=3-5.6 v=9,8 w=4 h=.2 r=.6 f=1 a=.95 c=1',
  'Astra Militarum': 'fog n=4 z=26-46 v=12 a=.16 c=2; streak k=1 n=7 l=16-32 v=230 g=-4 t=1.2 a=.95 c=1',
  'Imperial Fists': 'wave n=2 m=4 l=60 v=1 t=1.2 a=.3 c=1 y=.88 g=5 b=1; rise s=spark n=26 z=.7-1.9 v=7,-13 w=3 h=.4 a=1 c=12 e=1',
  'Black Templars': 'fog n=4 z=26-46 v=5 a=.14 c=2; fall s=page n=8 z=4-7 v=12,3 w=4 h=.16 r=.4 f=1 a=.7 c=2',
  'Salamanders': 'wave n=3 m=6 l=46 v=1.3 t=1.4 a=.34 c=1 y=.86 g=5 b=1; rise s=spark n=26 z=.8-2 v=5,-14 w=3 h=.5 a=1 c=12 e=1',
  'Adeptus Custodes': 'rays n=9 p=70 a=.14 c=2 x=.5 y=-.3; twinkle s=dot n=30 z=.7-1.7 p=5 w=9 a=.95 c=2',
  'Necrons': 'grid y=.4 p=3 a=.3 c=1; bolt p=3.4 a=1 c=1; rise s=spark n=10 z=.6-1.4 v=0,-9 a=.9 c=1 e=1',
  'Orks': 'fog n=6 z=14-30 v=20 a=.2 c=2; fall s=gear n=8 z=3-6 v=16,10 r=2.2 a=.75 c=2; rise s=spark n=12 z=.8-1.8 v=14,-9 a=1 c=1 e=1',
  'Chaos': 'wave n=4 m=9 l=70 v=.9 t=1.4 a=.42 c=1 y=.6 g=6; rise s=spark n=20 z=.8-1.9 v=3,-13 w=4 h=.5 a=1 c=12 e=1; bolt p=5.3 a=.9 c=1',
  'Hidden Leaf': 'wave n=2 m=5 l=120 v=.6 t=1 a=.22 c=2 y=.5 g=10; fall s=leaf n=13 z=3-6 v=28,8 w=5 h=.24 r=1.1 f=1 a=.85 c=12',
  'Super Saiyan': 'rays n=10 p=30 a=.14 c=1 x=dial; rise s=spark n=30 z=.7-1.9 v=1,-28 a=1 c=12 e=1; bolt p=2.9 a=1 c=2',
  'Straw Hat': 'fall s=cloud n=4 z=8-15 v=6,0 a=.35 c=2; fall s=bird n=4 z=3-5 v=15,-1 w=3 h=.2 a=.8 c=2; wave n=4 m=4 l=84 v=.8 t=1.4 a=.42 c=3 y=.84 g=5 b=1',
  'Survey Corps': 'fall s=cloud n=5 z=9-17 v=7,0 a=.3 c=2; fall s=bird n=9 z=3-6 v=24,-1 w=5 h=.2 a=.9 c=2',
  'Demon Slayer': 'wave n=3 m=6 l=90 v=.8 t=1.2 a=.34 c=2 y=.5 g=6; fall s=petal n=16 z=2.6-4.6 v=10,9 w=4 h=.22 r=.7 f=1 a=.9 c=12',
  'Cursed Energy': 'fog n=5 z=26-48 v=6 a=.2 c=3; rise s=wisp n=10 z=4-8 v=4,-8 w=5 h=.25 a=.9 c=12 e=1; bolt p=5.1 a=.9 c=1',
  'Unit-01': 'twinkle s=hex n=15 z=3-6.4 p=3 a=.75 c=2; sweep p=4.4 d=.8 w=20 a=.3 c=2 k=.6; streak n=4 l=16-34 v=170 g=0 t=1.1 a=.8 c=1',
}
# what they got on top of their own movement in the meter, faint and behind it: smoke, light and depth
MORE = {
  'Imperium': 'fog n=4 z=24-44 v=6 a=.2 c=2; twinkle s=spark n=7 z=.7-1.3 p=4 w=5 a=.7 c=2; sweep p=9 d=1.3 w=22 a=.16 c=2 k=.6',
  'Ultramarines': 'rays n=7 p=70 a=.16 c=0 x=.5 y=-1.4; twinkle s=star4 n=10 z=1.2-2.6 p=3.6 a=.95 c=2',
  'Blood Angels': 'fog n=4 z=24-44 v=5 a=.24 c=1; rise s=spark n=9 z=.7-1.4 v=4,-7 a=.8 c=2 e=1',
  'Dark Angels': 'fog n=5 z=26-46 v=6 a=.16 c=0; sweep p=7 d=1.4 w=26 a=.15 c=2 k=.6',
  'Space Wolves': 'fog n=4 z=26-46 v=12 a=.16 c=0; fall s=dot n=22 z=.5-1.1 v=22,12 a=.8 c=0',
  'Adeptus Mechanicus': 'trace n=5 p=3 a=.5 c=1; rise s=spark n=9 z=.7-1.4 v=8,-8 a=.9 c=2 e=1',
  'Adepta Sororitas': 'fog n=4 z=26-46 v=5 a=.14 c=2; twinkle s=dot n=13 z=.6-1.3 p=4 a=.8 c=2',
  'Astra Militarum': 'fog n=5 z=22-42 v=14 a=.17 c=2; rise s=spark n=8 z=.7-1.4 v=12,-7 a=.9 c=1 e=1',
  'Imperial Fists': 'sweep p=6 d=1.3 w=30 a=.24 c=0 k=.6; rise s=spark n=13 z=.7-1.6 v=7,-12 a=.95 c=0 e=1',
  'Black Templars': 'fog n=5 z=26-46 v=5 a=.15 c=2; rise s=spark n=10 z=.7-1.5 v=4,-8 a=.9 c=1 e=1',
  'Salamanders': 'wave n=2 m=4 l=44 v=1.4 t=1.2 a=.36 c=1 y=.9 g=4 b=1; rise s=spark n=15 z=.7-1.7 v=5,-14 w=2 h=.5 a=1 c=12 e=1',
  'Adeptus Custodes': 'rays n=8 p=60 a=.18 c=2 x=.5 y=-1.4; twinkle s=star4 n=9 z=1-2.3 p=3.4 a=.95 c=2',
  'Necrons': 'grid y=.45 p=3 a=.26 c=1; fog n=3 z=26-46 v=5 a=.16 c=1',
  'Orks': 'fog n=6 z=14-28 v=22 a=.22 c=2; rise s=spark n=13 z=.8-1.7 v=14,-9 a=1 c=1 e=1',
  'Chaos': 'fog n=4 z=24-44 v=8 a=.2 c=1; wave n=3 m=7 l=64 v=.9 t=1.1 a=.28 c=1 y=.55 g=5; rise s=spark n=10 z=.7-1.5 v=3,-11 a=.95 c=2 e=1',
  'Hidden Leaf': 'wave n=3 m=5 l=110 v=.7 t=1 a=.28 c=0 y=.5 g=8; fall s=dot n=12 z=.6-1.2 v=30,3 a=.7 c=2',
  'Super Saiyan': 'rays n=9 p=26 a=.16 c=1 x=dial; rise s=spark n=24 z=.7-1.7 v=1,-30 a=1 c=12 e=1',
  'Straw Hat': 'fall s=cloud n=3 z=7-12 v=6,0 a=.3 c=0; fall s=bird n=3 z=3-4.6 v=15,-1 w=3 h=.2 a=.85 c=0; sweep p=8 d=1.6 w=30 a=.14 c=2 k=.6',
  'Survey Corps': 'fall s=cloud n=4 z=8-14 v=8,0 a=.24 c=0; sweep p=7 d=1.4 w=26 a=.14 c=2 k=.6; fall s=dot n=12 z=.6-1.2 v=24,2 a=.6 c=2',
  'Demon Slayer': 'wave n=3 m=6 l=84 v=.9 t=1.2 a=.32 c=2 y=.5 g=6; twinkle s=dot n=12 z=.7-1.5 p=4 w=6 a=.9 c=2',
  'Cursed Energy': 'fog n=5 z=24-44 v=7 a=.24 c=2; rise s=spark n=13 z=.7-1.6 v=4,-9 w=4 h=.3 a=1 c=12 e=1',
  'Unit-01': 'twinkle s=hex n=9 z=3-5.4 p=2.6 a=.65 c=2; sweep p=3.8 d=.6 w=14 a=.42 c=2 k=.6',
}
def old():
    for f in ('Themes.cs', 'ThemesWarhammer.cs', 'ThemesAnime.cs'):
        for b in re.findall(r'new Theme\s*\{(.*?)\n\s*\}[;,]?', open(f'{root}/meter/{f}', encoding='utf-8').read(), re.S):
            n = re.search(r'Name = "([^"]+)", About = "([^"]+)"', b)
            if not n or n[1].startswith('Hey Claude'): continue
            g = lambda k: tuple(int(x) for x in re.search(r'\b' + k + r' = Rgb\(([^)]*)\)', b)[1].split(',')); top, low, ink, arc, trim, good = (g(k) for k in ('PlateTop', 'PlateBottom', 'Ink', 'Arc', 'TrimLight', 'Good'))
            while lum(top) > .07: top = mix(top, BLACK, .05)      # as a whole window the bright plates would be too much
            while lum(low) > .02: low = mix(low, BLACK, .05)
            if ratio(arc, top) < 3: arc = need(arc, [top], 3)
            yield n[1], dict(set='Anime' if 'Anime' in f else 'Warhammer', about=n[2], c=[hx(x)[1:] for x in (top, low, ink, arc, trim, good)], sign=[], tex='', scene=OLD[n[1]], light=0)

# where the ring's red would only give a pale pink button, the window takes the metal's colour instead
ACCENT = {'Imperium': 'e0b45c', 'Blood Angels': 'f3c75a', 'Dark Angels': 'e6dcb6', 'Black Templars': 'eae4d6', 'Adeptus Custodes': 'ffd564'}
def window(c, light, accent=None):
    top, low, ink, one, two, three = c; one = rgb(accent) if accent else one; g = mix(top, low, .35 if light else .55); edge = [top, low, g]
    if light: card, card2, line, off, sel = mix(top, WHITE, .72), mix(low, one, .07), mix(low, ink, .05), mix(low, ink, .24), mix(low, one, .2)
    else: card, card2, line, off, sel = mix(g, ink, .085), mix(g, ink, .18), mix(g, ink, .16), mix(g, ink, .28), mix(mix(g, ink, .14), one, .3)
    under = [mix(card, x, .12) for x in (top, low)] + ([] if light else [mix(card, g, .8)])      # what a chosen field lies on: a card that lets a little through, or the darker field in a card
    for _ in range(40):      # it has to stand out, as long as its words can be read well
        if min(ratio(sel, x) for x in under) >= (1.4 if light else 1.7): break
        more = mix(sel, one if light else ink, .03)
        if ratio(ink, more) < 5: break
        sel = more
    while not light and ratio(ink, sel) < 4.9: sel = mix(sel, BLACK, .04)      # a warm red with a bright accent would make it too light for its words
    on = edge + [card, card2]; acc = need(one, edge + [card], 4.6); deep = low if ratio(low, acc) >= 5 and not light else WHITE if ratio(WHITE, acc) > ratio(BLACK, acc) else mix(BLACK, one, .1)
    v = dict(ground=g, card=card, card2=card2, line=line, off=off, sel=sel, ink=need(ink, on, 6), soft=need(mix(ink, g, .16), on, 5), dusk=need(mix(ink, g, .34), on, 4.6), acc=acc, deep=deep, tabs=WHITE if light else mix(low, top, .3), glass=mix(top, low, .4), edge=mix(top, one, .4), said=need(mix(ink, g, .08), on, 5), rose=acc, desk=mix(top, ink, .3))
    for a, b, r in (('ink', 'ground', 6), ('dusk', 'card', 4.5), ('dusk', 'card2', 4.5), ('ink', 'sel', 4.8), ('acc', 'card', 4.5), ('deep', 'acc', 4.5), ('said', 'glass', 4.5)): assert ratio(v[a], v[b]) >= r, (a, b, ratio(v[a], v[b]))
    return v

ORDER = 'ground card card2 line off sel ink soft dusk acc deep tabs glass edge said rose desk'.split()
every = {**S, **dict(old())}; js = []; cs = []
for name, t in every.items():
    c = [rgb(x) for x in t['c']]
    try: v = window(c, t['light'], ACCENT.get(name))
    except AssertionError as e: print(name, 'cannot be read:', e); raise
    js.append(dict(n=name, s=t['set'], a=t['about'], l=t['light'], c=['#' + x for x in t['c']], v=' '.join(hx(v[k])[1:] for k in ORDER), g=t['sign'], x=t['tex'], m=t['scene']))
open(f'{root}/app/web/themes.js', 'w', encoding='utf-8').write('// Made by themes/make.py; do not change it here. n: name, s: group, a: a line about it, l: light, c: its colours, v: the colours of the window, g: its sign, x: what its walls are made of, m: how it moves.\n'
  + 'window.THEME_VARS = ' + json.dumps(ORDER, separators=(',', ':')) + ';\nwindow.THEMES = [\n' + ',\n'.join(json.dumps(x, ensure_ascii=False, separators=(',', ':')) for x in js) + '\n];\nwindow.SHAPES = ' + json.dumps({k: [[a, b] for a, b in v] for k, v in SHAPES.items()}, separators=(',', ':')) + ';\nwindow.GLYPHS = ' + json.dumps(GLYPHS, separators=(',', ':')) + ';\n')
print(len(js), 'themes in the window;', os.path.getsize(f'{root}/app/web/themes.js') // 1024, 'kB')

# ---- the same for the meter
def meter(name, t):
    top, low, ink, one, two, three = (rgb(x) for x in t['c']); day = t['light']; metal = mix(top, low, .55); r = lambda c: 'Rgb(%d, %d, %d)' % tuple(round(x) for x in c); q = lambda x: json.dumps(x, ensure_ascii=False)
    faded = need(mix(ink, top, .3), [top, low, metal], 4.6); good = need(one, [top, low, metal], 4.6); warn, bad = (need(c, [top, low], 4.6) for c in (((150, 84, 0), (190, 36, 48)) if day else ((255, 190, 70), (255, 120, 110))))
    k = dict(TrimLight=ink, Trim=mix(top, one, .5), TrimDark=mix(low, one, .32), PlateTop=top, PlateBottom=low, Metal=metal, Button=mix(metal, ink, .15), Accent=mix(metal, one, .36), AccentDark=mix(metal, one, .26), Ink=ink, Faded=faded, Good=good, Arc=need(one, [top, low], 3),
      Well=low, Warn=warn, Bad=bad, Asleep=need(mix(ink, top, .45), [top], 3.2), Digits=ink, Wave=good, Mark=good, Track=mix(top, ink, .2), Field=mix(top, WHITE, .6) if day else mix(low, top, .25))
    for a in (ink, faded, good, warn, bad): assert min(ratio(a, top), ratio(a, low)) >= 4.5, name
    return f"""            yield return new Theme
            {{
                Name = {q(name)}, About = {q(t['about'])}, Set = {q(t['set'])}, Modern = true, Clean = true, Fresh = true,{' Day = true,' if day else ''} Motion = Motion.Scenery, Corner = Corner.Soft, Emblem = Emblem.Sign, Rim = Rim.None, Finish = Finish.Plain, Token = Token.Gear,
                {', '.join(a + ' = ' + r(b) for a, b in k.items())},
                Tones = new[] {{ {', '.join('Hex(' + q(x) + ')' for x in t['c'][2:])} }}, Walls = {q(t['tex'])},
                Scene = {q(t['scene'])},
                Sign = new[] {{ {', '.join(q(str(i) + d) for i, d in t['sign'])} }}
            }};
"""
two = {0: '0', 1: '1', -1: '2'}
open(f'{root}/meter/ThemesNew.cs', 'w', encoding='utf-8').write("""// Made by themes/make.py; do not change it here. The 50 newer themes: every name, sign and movement was made up for this app.
using System.Collections.Generic;

namespace ClaudeMeter
{
    partial class Theme
    {
        static IEnumerable<Theme> New()
        {
""" + ''.join(meter(n, t) for n, t in S.items()) + """        }
    }

    // What the older themes got on top of their own movement: smoke, light and depth, faint and behind the words.
    static class ThemeMore
    {
        public static readonly Dictionary<string, string> All = new Dictionary<string, string>
        {
""" + ',\n'.join('            { ' + json.dumps(k) + ', ' + json.dumps(v) + ' }' for k, v in MORE.items()) + """
        };
    }

    // The shapes that fly about, 10 in each direction from their middle. In front of each outline: 0 its own colour, 1 lighter, 2 darker.
    static class ThemeShapes
    {
        public static readonly string[] Glyphs = { """ + ', '.join(json.dumps(g) for g in GLYPHS) + """ };
        public static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>
        {
""" + ',\n'.join('            { ' + json.dumps(k) + ', new[] { ' + ', '.join(json.dumps(two[a] + b) for a, b in v) + ' } }' for k, v in SHAPES.items()) + """
        };
    }
}
""")
print(len(S), 'themes in the meter')
