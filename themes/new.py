# The 50 themes of 5.2. Every name, sign and movement here is made up for this app: they have the feel of anime and TV, and are taken from no show.
# name: set, a line about it, colours (top, bottom, letters, first, second, third), sign, texture, movement
from draw import *
S = {}
def T(name, sort, about, colours, sign, tex, scene, light=0): S[name] = dict(set=sort, about=about, c=colours.split(), sign=sign, tex=tex, scene=scene, light=light)
ell = lambda x, y, a, b, w, h, a0, a1, t: turn(poly(*[z for i in range(25) for z in (x + a * math.cos(math.radians(a0 + (a1 - a0) * i / 24)), y + b * math.sin(math.radians(a0 + (a1 - a0) * i / 24)))], *[z for i in range(24, -1, -1) for z in (x + (a - w) * math.cos(math.radians(a0 + (a1 - a0) * i / 24)), y + (b - h) * math.sin(math.radians(a0 + (a1 - a0) * i / 24)))]), t, x, y)

# ---- battle
T('Paper Ronin', 'Battle', 'Ink, rice paper and one red stroke', 'f6f0e2 e6dbc3 2b2420 b5302a 4a3d34 8a7a66', [(1, circle(50, 38, 27)), (2, path('M2 66 Q30 50 46 26 Q50 21 54 26 Q70 50 98 66 Q50 84 2 66Z')), (0, both(line(2.2, 50, 28, 26, 66) + line(2.2, 50, 28, 42, 72))), (2, both(line(4, 24, 74, 44, 92)))], 'fibre',
  'wave n=3 m=6 l=95 v=.25 t=1.2 a=.2 c=2 y=.55 g=6; fall s=paper n=9 z=3-6 v=14,4 w=4 h=.15 r=.5 f=1 a=.5 c=2; sweep p=6 d=.9 w=20 a=.2 c=1 k=.6', 1)
T('Crimson Dojo', 'Battle', 'Red lacquer and golden dust', '74161f 2a070d fff1e0 ffbe57 ff7a68 ffe6b0', [(1, path('M8 24 Q50 12 92 24 L89 35 Q50 24 11 35Z') + rect(27, 32, 10, 58, 2) + rect(63, 32, 10, 58, 2)), (2, rect(18, 44, 64, 8, 2))], 'planks',
  'fog n=4 z=26-46 v=5 a=.2 c=2; twinkle s=dot n=24 z=.7-1.7 p=5 w=9 a=.8 c=13; sweep p=5.5 d=.55 w=9 a=.5 c=3 k=1.2')
T('Moonlit Shinobi', 'Battle', 'Silver stars in the fog', '1d2850 080b1c eef3ff a4c4ff dfe8f8 7f95d6', [(1, around(path('M50 6 Q66 28 58 44 L42 44 Q45 26 50 6Z'), 4) + back(circle(50, 50, 8)))], 'stars',
  'twinkle s=dot n=18 z=.5-1.1 p=4 a=.8 c=3; fog n=5 z=26-50 v=7 a=.16 c=1; fall s=shuriken n=4 z=4-6.5 v=95,9 r=9 a=.85 c=2')
T('Steel Koi', 'Battle', 'Armour grey and an orange fish', '3a4753 12181e f1f6fa ff9448 a9c3d6 ffd0a0', [(1, path('M10 52 C22 26 52 24 68 46 L92 28 L85 50 L92 74 L68 58 C52 78 22 78 10 52Z')), (3, path('M34 30 C44 26 54 30 60 38 C50 42 40 40 34 30Z')), (0, circle(25, 48, 4) + arc(28, 52, 14, -60, 60, 3))], 'waves',
  'wave n=2 m=3 l=70 v=.5 t=1 a=.3 c=2 y=.72 g=6; rings n=5 p=5 d=30 t=1 a=.55 c=2; fall s=fish n=3 z=7-10 v=16,0 w=5 h=.25 a=.85 c=1')
T('Storm Katana', 'Battle', 'Rain, steel and lightning', '30237a 0c0826 f4f1ff 8fb0ff ffe45c c9b8ff', [(1, path('M50 4 L57 16 L57 60 L43 60 L43 16Z') + rect(29, 60, 42, 8, 4) + rect(45, 68, 10, 20, 2) + circle(50, 91, 6)), (2, poly(82, 14, 66, 42, 76, 42, 66, 70, 92, 36, 81, 36, 90, 14) + mirror(poly(82, 14, 66, 42, 76, 42, 66, 70, 92, 36, 81, 36, 90, 14)))], 'lines',
  'fog n=4 z=30-50 v=9 a=.2 c=1; streak n=24 l=8-16 v=150 g=102 t=.9 a=.4 c=1; bolt p=3.7 a=1 c=2')
T('Autumn Duel', 'Battle', 'Red leaves at dusk', '7a3218 240d08 fff0de ff9d4d ffd670 ff6b45', [(1, poly(50, 6, 58, 25, 71, 18, 68, 36, 90, 35, 79, 48, 92, 59, 70, 63, 73, 76, 54, 69, 53, 94, 47, 94, 46, 69, 27, 76, 30, 63, 8, 59, 21, 48, 10, 35, 32, 36, 29, 18, 42, 25)), (0, line(2.4, 50, 26, 50, 70) + both(line(2.2, 50, 58, 31, 44) + line(2, 50, 66, 34, 60)))], 'none',
  'wave n=2 m=4 l=110 v=.4 t=1 a=.18 c=2 y=.5 g=9; fall s=maple n=11 z=4-7 v=22,9 w=5 h=.2 r=.9 f=1 a=.9 c=123')
T('Ember Fist', 'Battle', 'Slow coals, quick sparks', '45170f 100505 fff0e6 ff7a35 ffcb45 ff4b2e', [(1, path('M52 4 C58 24 84 36 82 62 C81 82 67 95 50 95 C33 95 19 82 18 62 C17 46 30 40 34 26 C41 32 44 40 43 48 C52 38 56 22 52 4Z')), (2, path('M51 50 C59 60 66 66 65 76 C64 85 58 90 50 90 C42 90 36 85 35 76 C34 67 46 62 51 50Z'))], 'none',
  'wave n=3 m=6 l=42 v=1.4 t=1.4 a=.34 c=13 y=.86 g=5 b=1; rise s=spark n=28 z=.8-2.2 v=5,-16 w=3 h=.5 a=1 c=12 e=1')
T('Bamboo Style', 'Battle', 'Green stalks after the rain', '21543a 081a12 f0fbf0 96e58f dcf27c 5fbf7a', [(1, rect(43, 4, 14, 28, 4) + rect(43, 35, 14, 28, 4) + rect(43, 66, 14, 30, 4)), (2, path('M57 33 Q74 12 96 16 Q86 38 57 39Z') + path('M43 64 Q26 44 4 48 Q14 70 43 70Z'))], 'none',
  'sweep p=8 d=1.6 w=40 a=.12 c=2 k=.8; fall s=bleaf n=12 z=4-8 v=13,8 w=4 h=.2 r=.7 f=1 a=.8 c=12')
T('Snow Sentinel', 'Battle', 'One guard, one long winter', '30506f 0c1826 f4faff aee0ff ffffff 7fb2dd', [(1, poly(4, 86, 37, 20, 53, 50, 64, 32, 96, 86)), (2, poly(37, 20, 24, 46, 32, 42, 38, 50, 45, 43, 51, 47) + poly(64, 32, 55, 46, 62, 45, 66, 51, 72, 46))], 'none',
  'fog n=3 z=30-50 v=8 a=.16 c=1; fall s=dot n=24 z=.6-1.3 v=12,12 a=.8 c=2; fall s=snow n=15 z=2-4.4 v=7,8 w=3 h=.18 r=.4 a=.95 c=2')
T('Bronze Arena', 'Battle', 'Sun, sand and a round shield', '64421f 1d1108 fff3df edb060 ffdf9a c97f3c', [(1, ring(50, 50, 39, 10) + circle(50, 50, 7)), (2, star(8, 30, 11) + back(circle(50, 50, 9)))], 'none',
  'rays n=9 p=60 a=.2 c=2 x=dial; fall s=dot n=30 z=.6-1.4 v=26,-1 w=3 h=.3 a=.7 c=2')
T('Night Kite', 'Battle', 'A line of light over dark roofs', '10464f 04151a eafbfa eef56a 67e8d8 2ea99c', [(1, poly(50, 4, 82, 36, 50, 74, 18, 36)), (0, line(3, 50, 8, 50, 70) + line(3, 22, 36, 78, 36)), (2, line(4.5, 50, 74, 60, 80, 44, 87, 56, 95))], 'none',
  'wave n=4 m=8 l=120 v=.7 t=1.2 a=.42 c=21 y=.5 g=5; fall s=kite n=3 z=6-9 v=12,-1 w=6 h=.14 r=.12 a=.85 c=1')
T('Festival Drums', 'Battle', 'Every beat rings outwards', '832032 2a0812 fff4e8 ff9a7c ffeecb ffc36b', [(1, circle(50, 50, 42) + back(circle(50, 50, 30))), (2, circle(50, 50, 28)), (0, around(circle(50, 14, 3), 12)), (1, circle(50, 50, 10) + around(path('M50 26 Q58 30 56 38 L44 38 Q42 30 50 26Z'), 3))], 'none',
  'rings n=4 p=2 d=90 t=1.7 a=.55 c=12 x=dial; fall s=confetti n=13 z=2-3.4 v=6,9 r=2 f=1 a=.8 c=123')
T('Obsidian Blade', 'Battle', 'Black glass with a pink edge', '2a2036 08060c f8f0ff ff6db8 9a88ff ffc0e4', [(1, poly(50, 97, 36, 42, 64, 42) + rect(25, 34, 50, 9, 4) + rect(44, 14, 12, 21, 3)), (2, poly(50, 97, 50, 42, 64, 42) + circle(50, 10, 8))], 'none',
  'fall s=shard n=13 z=3-7 v=10,5 r=.8 f=1 a=.65 c=12; sweep p=4.6 d=.5 w=8 a=.6 c=1 k=1')

# ---- space, robots, cyber city
T('Neon Rainfall', 'Space', 'Wet streets, pink light', '2b1656 090416 f6eeff ff5cba 3de8f4 a877ff', [(1, rect(8, 46, 17, 44) + rect(28, 26, 18, 64) + rect(66, 14, 17, 76)), (2, rect(48, 38, 15, 52) + rect(85, 52, 9, 38)), (0, ''.join(rect(32 + 6 * i, 33 + 11 * j, 3.6, 6) for i in range(2) for j in range(4)) + ''.join(rect(70 + 6 * i, 22 + 11 * j, 3.4, 6) for i in range(2) for j in range(5)) + rect(12, 54, 9, 4) + rect(12, 64, 9, 4))], 'none',
  'fog n=5 z=20-40 v=3 a=.3 c=12; streak n=32 l=6-13 v=120 g=96 t=.8 a=.45 c=2; bars k=1 n=2 p=5 a=.35 c=1')
T('Orbit Nine', 'Space', 'A small planet far out', '14225a 04060f eef4ff ffb873 93bcff ffe0b8', [(2, ell(50, 50, 47, 15, 9, 5, 180, 360, -22)), (1, circle(50, 50, 25)), (3, path('M30 38 C40 30 60 28 70 36 C60 40 42 42 30 38Z')), (2, ell(50, 50, 47, 15, 9, 5, 0, 180, -22))], 'stars',
  'twinkle s=dot n=36 z=.4-1.3 p=4 a=.95 c=3; streak n=2 l=20-34 v=90 g=10 t=.9 a=.6 c=2; orbit n=3 s=planet z=2.2-4 d=40-120 p=30 a=1 c=12 e=.16')
T('Hangar Zero', 'Space', 'Steel walls, yellow lines', '414a53 14171b f5f7f8 ffcf3d a9bac6 ff8f3d', [(1, rect(20, 26, 60, 50, 11) + rect(8, 40, 9, 22, 3) + rect(83, 40, 9, 22, 3) + rect(47.5, 12, 5, 16)), (0, rect(28, 40, 44, 14, 7) + rect(36, 63, 28, 4.5, 2)), (2, circle(50, 10, 6)), (3, circle(60, 47, 4.6))], 'none',
  'bars k=2 n=12 p=10 a=.13 c=1; sweep p=6 d=1.3 w=24 a=.22 c=2 k=0; rise s=spark n=16 z=.7-1.7 v=12,-10 a=1 c=13 e=1')
T('Cyber Lotus', 'Space', 'A flower that runs on light', '123d4b 05121a e9fdff ff84ce 46f0d4 ffc4e8', [(2, both(path('M4 46 C26 42 45 56 50 78 C28 84 10 70 4 46Z'))), (3, both(path('M22 26 C42 32 51 54 50 78 C30 72 20 52 22 26Z'))), (1, path('M50 10 C64 32 64 58 50 80 C36 58 36 32 50 10Z')), (2, line(4, 28, 90, 72, 90))], 'none',
  'trace n=7 p=3.2 a=.8 c=2; fall s=petal n=7 z=4-6.5 v=9,6 w=4 h=.2 r=.5 f=1 a=.9 c=13')
T('Red Planet Radio', 'Space', 'Somebody out there answers', '77301d 220b07 ffefe4 ffaa82 ffe3ae ff7f50', [(1, path('M16 26 C4 58 42 94 76 82Z') + poly(38, 78, 28, 96, 58, 96, 50, 82)), (2, line(5, 46, 54, 66, 34) + circle(67, 33, 7) + arc(67, 33, 17, -78, -12, 5) + arc(67, 33, 28, -78, -12, 5))], 'none',
  'fog n=4 z=26-44 v=7 a=.2 c=1; rings n=4 p=4.4 d=190 t=1.2 a=.5 c=2 x=dial; fall s=dot n=22 z=.6-1.4 v=20,1 w=2 h=.2 a=.65 c=2')
T('Comet Courier', 'Space', 'Fast mail between stars', '172f6e 050a1e f1f6ff ffd66b 86d4ff ffffff', [(2, path('M52 24 L4 74 L28 70 L20 95 L78 50 C66 56 52 42 52 24Z')), (1, circle(67, 34, 19)), (3, circle(71, 30, 8))], 'stars',
  'twinkle s=star4 n=18 z=1-2.6 p=3.4 a=.95 c=23; streak k=1 n=5 l=34-66 v=110 g=11 t=1.7 a=.95 c=1')
T('Laser Highway', 'Space', 'A striped sun that never sets', '451268 10031f ffefff 44ebff ff66b0 ffc861', [(2, circle(50, 46, 37)), (0, rect(8, 48, 84, 4.5) + rect(8, 58, 84, 5.5) + rect(8, 69, 84, 6.5) + rect(8, 81, 84, 8)), (1, line(5, 10, 92, 90, 92))], 'none',
  'grid y=.34 p=1.3 a=.62 c=2; streak n=4 l=16-30 v=140 g=0 t=1.1 a=.8 c=1')
T('Drift Station', 'Space', 'White rooms, quiet orbit', 'eef5fb d3e2ee 142632 0f6c94 c9571f 5b8ba6', [(1, around(line(7, 50, 30, 50, 12), 6) + star(6, 24, 20.8, turn=0) + back(circle(50, 50, 13))), (2, around(circle(50, 10, 7.5), 6) + circle(50, 50, 8))], 'dots',
  'fall s=ring n=8 z=2-5 v=6,-2 w=3 h=.1 a=.5 c=3; orbit n=6 s=dot z=1.5-2.5 d=30-170 p=32 a=.85 c=12 e=.14; twinkle s=cross n=8 z=1.5-2.6 p=5 a=.6 c=1', 1)
T('Glitch Idol', 'Space', 'Hearts, noise and an encore', '35185f 0c0420 fff3ff ff74d6 55f3ff ffec6b', [(2, shift(path('M50 88 C16 62 8 44 16 27 C25 12 44 15 50 32 C56 15 75 12 84 27 C92 44 84 62 50 88Z'), -5, -2)), (1, shift(path('M50 88 C16 62 8 44 16 27 C25 12 44 15 50 32 C56 15 75 12 84 27 C92 44 84 62 50 88Z'), 4, 2)), (0, rect(4, 44, 92, 4) + rect(14, 60, 72, 3)), (3, star(4, 12, 3.4, 78, 20))], 'lines',
  'bars k=1 n=4 p=2.6 a=.5 c=12; rise s=heart n=9 z=3-5.4 v=5,-11 w=3 h=.3 a=.95 c=12 e=1; twinkle s=star4 n=10 z=1-2.4 p=2.4 a=1 c=3')
T('Deep Signal', 'Space', 'Green light under the ice', '083f37 020f0d e6fff4 4af5a8 c3ff6b 1f9f78', [(1, ring(50, 50, 40, 6) + ring(50, 50, 23, 4.5) + circle(50, 50, 6)), (3, poly(50, 50, 50, 13, 66, 16, 80, 28)), (2, circle(33, 37, 6) + circle(66, 66, 4))], 'grid',
  'rings n=3 p=5 d=190 t=1 a=.35 c=1 x=dial; radar p=5 a=.42 c=1; twinkle s=dot n=10 z=1.2-2.2 p=5 a=1 c=2')
T('Solar Forge', 'Space', 'Hammered out of sunlight', '6a2a0a 1c0802 fff3e2 ffb63a ffe78a ff7d2e', [(1, circle(50, 50, 21)), (2, around(poly(50, 4, 58, 24, 42, 24), 8)), (3, circle(50, 50, 11))], 'none',
  'rays n=12 p=40 a=.24 c=2 x=dial; wave n=2 m=5 l=64 v=1 t=1.2 a=.32 c=3 y=.82 g=6 b=1; rise s=spark n=22 z=.7-1.9 v=14,-8 a=1 c=12 e=1')
T('Quantum Cat', 'Space', 'Here, there, and both at once', '362069 0d0722 f7f2ff bfff6b b99aff ffffff', [(1, path('M18 12 L38 31 Q50 27 62 31 L82 12 L85 52 Q83 88 50 90 Q17 88 15 52Z')), (0, circle(35, 54, 7, 9) + circle(65, 54, 7, 9) + both(line(2.4, 24, 72, 8, 68) + line(2.4, 24, 77, 9, 80))), (2, circle(35, 54, 2.6, 7) + circle(65, 54, 2.6, 7) + poly(44, 68, 56, 68, 50, 75))], 'none',
  'wave n=2 m=6 l=50 v=1.1 t=.9 a=.32 c=1 y=.5 g=3; twinkle s=paw n=6 z=3.6-5.4 p=6 a=.6 c=2; orbit n=6 s=dot z=1.3-2.3 d=24-100 p=8 a=1 c=12 e=.2')
T('Moon Garage', 'Space', 'Old rockets, new paint', '454a5c 13151c f4f5fa ff9e66 ced5e6 ffd3a8', [(2, both(path('M35 46 L14 74 L36 71Z'))), (1, path('M50 3 C68 18 70 46 63 69 L37 69 C30 46 32 18 50 3Z')), (0, circle(50, 34, 10)), (2, circle(50, 34, 6.4)), (3, path('M40 74 L60 74 L50 98Z'))], 'stars',
  'twinkle s=dot n=20 z=.4-1.1 p=4 a=.85 c=2; fog n=5 z=20-38 v=6 a=.18 c=2; rise s=spark n=15 z=.8-2.1 v=10,-7 a=1 c=13 e=1')

# ---- magic, spirits, fantasy
T('Lantern Spirits', 'Magic', 'Small lights that find their way', '1a3262 060c1c fff6e6 ffbe5c ff8f68 ffe7b5', [(2, rect(33, 6, 34, 9, 3) + rect(35, 80, 30, 8, 3) + line(4.5, 50, 86, 50, 97)), (1, path('M30 18 C10 32 10 62 30 77 L70 77 C90 62 90 32 70 18Z')), (0, rect(16, 34, 68, 3) + rect(14, 46, 72, 3) + rect(16, 58, 68, 3))], 'stars',
  'twinkle s=dot n=16 z=.5-1.1 p=4 a=.8 c=3; fog n=4 z=22-40 v=4 a=.24 c=1; rise s=lantern n=8 z=5-8 v=4,-6 w=3 h=.12 a=1 c=1')
T('Prism Witch', 'Magic', 'Cold crystals, warm spells', '41226f 120726 faf1ff 88f2e8 dfb0ff ffffff', [(1, poly(50, 3, 64, 22, 64, 72, 50, 88, 36, 72, 36, 22)), (2, poly(50, 3, 64, 22, 64, 72, 50, 88) + poly(20, 34, 30, 46, 30, 78, 20, 88, 10, 78, 10, 46)), (1, poly(80, 40, 90, 52, 90, 80, 80, 89, 70, 80, 70, 52)), (3, poly(42, 26, 46, 20, 46, 62, 42, 66))], 'none',
  'twinkle s=star4 n=15 z=1-3 p=2.6 a=1 c=3; fall s=gem n=9 z=3.4-6.4 v=7,-3 w=4 h=.15 r=.4 f=1 a=.9 c=12')
T('Shrine Bells', 'Magic', 'Blossoms and one clear tone', '99322a 2e0b0a fff5ee ffdcac ffbccb ff9d86', [(2, ring(50, 11, 7, 5) + circle(50, 86, 9)), (1, path('M50 14 C71 14 75 36 77 57 C78 67 87 70 87 79 L13 79 C13 70 22 67 23 57 C25 36 29 14 50 14Z')), (0, rect(22, 57, 56, 4))], 'waves',
  'rings n=2 p=5 d=120 t=1.1 a=.4 c=1 x=dial; fall s=petal n=15 z=3-5.6 v=13,7 w=4 h=.22 r=.7 f=1 a=.95 c=23')
T('Star Wand', 'Magic', 'Pink sky, a wish in it', 'fff2f8 f9d8e8 4a1e3c bb2f82 c07600 e58abf', [(2, line(8, 18, 92, 52, 48)), (1, star(5, 33, 14, 63, 33)), (3, star(4, 12, 3.4, 22, 34) + star(4, 10, 3, 84, 78))], 'dots',
  'wave n=3 m=5 l=80 v=.5 t=1.1 a=.28 c=3 y=.5 g=4; rise s=heart n=8 z=2.6-4.4 v=6,-7 w=3 h=.2 a=.75 c=13 e=1; twinkle s=star5 n=10 z=2-4.4 p=3 a=.95 c=2', 1)
T('Teahouse at Dawn', 'Magic', 'Steam, moss and first light', '365a45 101e16 fbf6e6 f6cd7c a9e5b9 ffefc4', [(1, circle(47, 62, 31, 26) + path('M72 62 C86 60 82 42 95 36 L98 43 C90 50 94 72 72 78Z') + arc(17, 60, 12, 60, 300, 6)), (2, path('M24 42 Q47 24 70 42Z') + circle(47, 28, 6)), (3, line(4, 36, 18, 32, 11, 38, 4) + line(4, 56, 18, 52, 11, 58, 4))], 'none',
  'rays n=7 p=80 a=.14 c=1 x=.94 y=1.1; fog n=7 z=12-26 v=4 a=.22 c=3; fall s=bleaf n=7 z=3-5.4 v=9,5 w=4 h=.18 r=.5 f=1 a=.8 c=2')
T('Ghost Library', 'Magic', 'The books read themselves', '204652 08161b eafbff 9bf3e4 eedfb2 5fb8b4', [(1, path('M50 30 C39 19 20 18 6 23 L6 80 C20 75 39 76 50 87 C61 76 80 75 94 80 L94 23 C80 18 61 19 50 30Z')), (0, rect(48.4, 30, 3.2, 54) + both(line(3, 17, 37, 39, 42) + line(3, 17, 49, 39, 54) + line(3, 17, 61, 39, 66))), (2, path('M50 2 C56 10 60 14 58 20 C56 26 44 26 42 20 C41 15 47 11 50 2Z'))], 'none',
  'twinkle s=dot n=16 z=.5-1.1 p=5 w=4 a=.7 c=2; rise s=wisp n=6 z=4-7.4 v=7,-4 w=4 h=.2 a=.85 c=1 e=1; fall s=page n=7 z=4-7 v=9,-3 w=4 h=.16 r=.4 f=1 a=.7 c=2')
T('Forest Oracle', 'Magic', 'Old trees, small lights', '35522a 0e180a f6fbe8 dcf47a 9ddb7c fff6b0', [(3, rect(44, 60, 12, 36, 3)), (2, circle(28, 48, 20) + circle(72, 48, 20)), (1, circle(50, 32, 27)), (0, circle(40, 30, 3.4) + circle(57, 24, 3) + circle(54, 42, 3.4))], 'none',
  'fog n=3 z=26-44 v=5 a=.16 c=2; fall s=leaf n=7 z=3-6 v=10,6 w=4 h=.2 r=.7 f=1 a=.75 c=2; twinkle s=spark n=22 z=1-2.4 p=4 w=8 a=1 c=13')
T('Winter Phoenix', 'Magic', 'It burns, and still it snows', '264d7c 08142a f2f9ff ffa66d a8e6ff ffe0c2', [(1, path('M50 42 C58 20 78 10 98 14 C95 40 80 58 60 62 L68 95 L50 79 L32 95 L40 62 C20 58 5 40 2 14 C22 10 42 20 50 42Z')), (2, circle(50, 33, 9) + path('M50 82 L57 88 L50 99 L43 88Z')), (3, both(path('M62 44 C70 32 80 26 88 24 C84 38 74 48 62 50Z')))], 'none',
  'fall s=dot n=22 z=.6-1.4 v=9,9 a=.8 c=2; rise s=spark n=12 z=.7-1.7 v=6,-9 a=1 c=1 e=1; fall s=feather n=8 z=5-9 v=10,6 w=6 h=.16 r=.4 a=.9 c=12')
T('Potion Club', 'Magic', 'It should not bubble like that', '3d276b 110826 f8f2ff bff55f ff9add e0ffb0', [(1, path('M38 4 L62 4 L62 11 L58 11 L58 37 L86 82 Q92 96 76 96 L24 96 Q8 96 14 82 L42 37 L42 11 L38 11Z')), (0, path('M47 38 L53 38 L66 60 L34 60Z')), (2, path('M31 65 L69 65 L79 83 Q83 91 75 91 L25 91 Q17 91 21 83Z')), (3, circle(42, 78, 4.6) + circle(58, 82, 5.4) + circle(53, 71, 3))], 'none',
  'wave n=2 m=3 l=60 v=.9 t=1.2 a=.4 c=1 y=.86 g=5 b=1; rise s=bubble n=19 z=1.8-4.8 v=1,-10 w=2 h=.5 a=.95 c=12 e=1')
T('Sky Whale', 'Magic', 'Slow, blue and very high up', 'e6f4ff c0ddf5 12314d 1566a5 b8561a ffffff', [(1, path('M6 54 C8 28 40 22 62 34 C73 40 78 48 83 43 C86 36 82 28 91 22 C100 32 99 48 88 57 C82 76 58 86 37 82 C18 78 6 70 6 54Z')), (3, path('M11 64 C26 74 46 74 64 67 C54 80 26 84 11 64Z') + circle(27, 51, 4)), (2, line(4.5, 42, 24, 42, 14) + arc(34, 14, 8, 180, 360, 4.5) + arc(50, 14, 8, 180, 360, 4.5))], 'none',
  'fall s=cloud n=7 z=9-18 v=8,0 w=1 h=.1 a=.85 c=3; wave n=2 m=4 l=120 v=.35 t=1.1 a=.25 c=1 y=.6 g=8; fall s=bird n=4 z=3-5 v=17,-1 w=3 h=.2 a=.7 c=1', 1)
T('Standing Stones', 'Magic', 'Blue marks on grey rock', '3d4653 12151a f1f5fa 88ceff c3cedb 5aa3e0', [(2, path('M12 92 L16 36 L32 34 L35 92Z') + path('M65 92 L69 35 L85 36 L88 92Z') + path('M5 14 L92 10 L95 28 L6 31Z')), (1, poly(50, 42, 60, 58, 50, 74, 40, 58) + rect(38, 84, 24, 7, 3)), (0, circle(50, 58, 4))], 'none',
  'fog n=4 z=26-46 v=6 a=.18 c=2; twinkle s=dot n=12 z=.6-1.3 p=5 a=.8 c=1; glyph n=9 z=4.4-6.6 p=6 a=.95 c=1')
T('Masked Carnival', 'Magic', 'Nobody knows who is dancing', '5a154b 180414 fff0fa ffd15f ff82c0 8fe3ff', [(2, path('M46 40 C36 22 40 8 52 2 C58 14 58 28 53 40Z') + path('M53 40 C56 22 68 10 82 10 C82 24 72 36 57 42Z') + path('M46 41 C40 26 28 14 14 16 C16 28 28 38 43 42Z')), (1, path('M4 42 C22 32 40 36 50 46 C60 36 78 32 96 42 C96 70 80 84 62 76 C56 73 52 66 50 64 C48 66 44 73 38 76 C20 84 4 70 4 42Z')), (0, both(path('M18 52 C28 44 38 48 42 58 C34 64 22 64 18 52Z')))], 'none',
  'sweep p=6 d=1 w=24 a=.16 c=1 k=.6; fall s=confetti n=26 z=1.8-3.4 v=5,12 w=2 h=.4 r=3 f=1 a=.95 c=123')

# ---- TV
T('Harbor Homicide', 'TV', 'Rain, fog and one good clue', '2b3d4e 0b1117 f1f5f8 f6ba5c 93b4cc ffe2ae', [(2, line(13, 62, 62, 87, 87)), (1, ring(41, 41, 30, 10)), (3, arc(41, 45, 17, 205, 335, 4) + arc(41, 45, 10, 200, 340, 4) + line(4, 41, 44, 41, 52))], 'none',
  'fog n=4 z=30-52 v=6 a=.2 c=2; sweep p=8 d=2.4 w=46 a=.22 c=1 k=.2; streak n=28 l=6-12 v=130 g=104 t=.7 a=.36 c=2')
T('Dust Creek', 'TV', 'High noon, nobody blinks', '8a5529 2a160a fff2dc ffd67d ffa766 ffeec0', [(1, star(6, 38, 20) + around(circle(50, 11, 7), 6)), (0, circle(50, 50, 15)), (2, star(5, 12.5, 5.4))], 'none',
  'rays n=8 p=90 a=.15 c=1 x=.86 y=.95; fall s=dot n=32 z=.5-1.4 v=40,0 w=2 h=.3 a=.7 c=3; fall s=tumble n=2 z=7-10 v=34,0 w=5 h=.8 r=3 a=.9 c=2')
T('Static House', 'TV', 'The set was off a minute ago', '272e2a 080a09 eff7ee bcf7c8 d8e0d7 6fae84', [(1, line(5, 50, 28, 30, 6) + line(5, 50, 28, 70, 6) + rect(8, 26, 84, 58, 11) + rect(22, 84, 10, 9, 2) + rect(68, 84, 10, 9, 2)), (0, rect(16, 34, 50, 42, 8)), (2, rect(20, 41, 30, 3.4) + rect(34, 48, 28, 3.4) + rect(20, 55, 20, 3.4) + rect(44, 62, 18, 3.4) + rect(20, 68, 26, 3.4)), (0, circle(79, 45, 6) + circle(79, 63, 6))], 'lines',
  'noise n=70 a=.6 c=2; bars k=1 n=2 p=3.4 a=.35 c=1; roll p=5 w=12 a=.24 c=1')
T('Route 9 Diner', 'TV', 'Open all night, pie at two', '174f55 04161a f3fffc ff7d74 6cefe2 ffd7a6', [(1, path('M12 36 L72 36 L68 78 Q67 86 58 86 L26 86 Q17 86 16 78Z') + arc(72, 54, 13, -80, 85, 7)), (2, rect(6, 90, 76, 6, 3)), (3, line(5, 30, 29, 25, 20, 33, 12, 28, 4) + line(5, 52, 29, 47, 20, 55, 12, 50, 4))], 'none',
  'bars k=3 n=2 p=4 a=.8 c=12; fog n=6 z=10-20 v=3 a=.2 c=3; twinkle s=star4 n=9 z=1.2-2.6 p=3 a=.95 c=12')
T('Velvet Heist', 'TV', 'Eleven minutes, one diamond', '5e152d 19040b fff0ee f8d189 ff9dac ffffff', [(1, poly(26, 18, 74, 18, 96, 42, 50, 92, 4, 42)), (2, poly(34, 42, 66, 42, 50, 92)), (3, poly(38, 20, 50, 40, 30, 40) + poly(62, 20, 72, 40, 52, 40)), (0, line(2.4, 5, 41.4, 95, 41.4))], 'none',
  'laser n=4 p=7 a=.75 c=2; twinkle s=gem n=11 z=1.7-3.8 p=3 a=1 c=13')
T('Crown and Raven', 'TV', 'Cold halls, long memories', '39363c 0d0c0e f5efe2 ebc672 b7c3d2 fff0c8', [(1, path('M12 74 L6 30 L30 50 L50 14 L70 50 L94 30 L88 74Z') + rect(12, 79, 76, 10, 3)), (2, circle(50, 11, 7) + circle(6, 26, 6) + circle(94, 26, 6)), (0, circle(50, 60, 6) + circle(29, 64, 4) + circle(71, 64, 4))], 'none',
  'fog n=5 z=26-50 v=5 a=.18 c=2; rise s=spark n=9 z=.7-1.5 v=6,-8 a=.95 c=1 e=1; fall s=feather n=9 z=5-9.4 v=8,7 w=5 h=.16 r=.5 a=.8 c=2')
T('Night Ward', 'TV', 'Three in the morning, steady pulse', '144a5c 04141a edfcff 6ce5ec ff8a94 c8fbff', [(1, path(rect(35, 6, 30, 88, 7)) + rect(6, 35, 88, 30, 7)), (0, line(6, 10, 50, 32, 50, 41, 30, 53, 70, 61, 50, 90, 50))], 'grid',
  'twinkle s=cross n=9 z=1.7-3.2 p=4 a=.6 c=2; pulse p=3 m=15 t=1.6 a=1 c=1')
T('Signal Lost', 'TV', 'The last message, on repeat', '33240c 0a0702 fff1d6 ffbe45 ff815e ffe3a0', [(1, turn(rect(39, 36, 22, 28, 4), 45)), (2, turn(rect(4, 41, 31, 18, 2) + rect(65, 41, 31, 18, 2), 45)), (0, turn(rect(13, 41, 2.4, 18) + rect(23, 41, 2.4, 18) + rect(75, 41, 2.4, 18) + rect(85, 41, 2.4, 18), 45)), (3, arc(50, 50, 44, -30, 2, 5) + arc(50, 50, 32, -28, 0, 5))], 'lines',
  'noise n=30 a=.35 c=1; glyph n=14 z=3-4.8 p=3 a=.85 c=1; bars k=1 n=3 p=3 a=.35 c=12')
T('Swamp Lights', 'TV', 'Do not follow them', '30421f 0b1009 f3f8e4 cff56c cdaaff 7fa84f', [(2, path(circle(58, 32, 27)) + back(circle(71, 25, 23))), (1, line(5, 26, 92, 32, 44) + circle(33, 34, 7, 16) + line(5, 46, 92, 45, 62) + circle(45, 54, 6.4, 14) + line(5, 66, 92, 70, 66) + circle(71, 59, 6, 13)), (3, line(5, 10, 94, 90, 94))], 'none',
  'fog n=6 z=24-48 v=5 a=.2 c=3; twinkle s=dot n=12 z=.7-1.5 p=4 w=8 a=.9 c=1; rise s=wisp n=7 z=4-8.4 v=5,-4 w=6 h=.15 a=.95 c=12 e=1')
T('Floodlight Finals', 'TV', 'Last minute, all to play for', '1a6239 051a0f f2fff3 faf57c a8f7be ffffff', [(3, circle(50, 50, 42)), (0, star(5, 15, 12.2, turn=-90) + around(line(4.5, 50, 36, 50, 22), 5)), (0, around(poly(39, 9, 61, 9, 57, 21, 50, 25, 43, 21), 5)), (1, ring(50, 50, 43, 6))], 'none',
  'rays n=6 p=24 a=.2 c=1 x=.5 y=-.5; fall s=confetti n=20 z=1.8-3.4 v=4,11 r=3 f=1 a=.95 c=123')
T('Midnight Sax', 'TV', 'Blue room, golden horn', '1a2a66 050818 f3f4ff fbcf6e 9db3ff ffe9b8', [(1, circle(25, 80, 15, 11) + circle(72, 70, 15, 11) + rect(34, 18, 6.5, 62) + rect(81, 8, 6.5, 62)), (2, poly(34, 18, 87.5, 5, 87.5, 24, 34, 37))], 'none',
  'wave n=4 m=6 l=90 v=.8 t=1.1 a=.4 c=2 y=.5 g=4; rise s=note n=9 z=4.6-7.6 v=9,-6 w=4 h=.25 r=.1 a=.95 c=12 e=1')
T('Saturday Cereal', 'TV', 'Pyjamas on, volume up', 'fff7da ffe08e 3a2468 6a3ac8 d63a24 137fb2', [(2, ring(28, 36, 10, 8) + ring(68, 38, 10, 8)), (3, ring(48, 30, 10, 8)), (1, path('M6 46 L94 46 C94 76 74 92 50 92 C26 92 6 76 6 46Z')), (0, path('M16 54 L84 54 L83 59 L17 59Z'))], 'dots',
  'fall s=loop n=15 z=3-5.4 v=6,8 w=3 h=.3 r=1.4 a=.9 c=123; twinkle s=star5 n=8 z=2-4.4 p=2.4 a=.95 c=3', 1)
assert len(S) == 50, len(S)

# ---- the shapes that fly about, around 0, 0 and 10 in each direction: which colour (0 its own, 1 lighter, -1 darker), and the outline
z = lambda d: shift(d, -10, -10, .2)
SHAPES = {
  'petal': [(0, path('M0 -10 C7 -6 8 4 0 10 C-8 4 -7 -6 0 -10Z')), (1, path('M0 -7 C2 -2 2 4 0 8 C-1 4 -1 -2 0 -7Z'))],
  'maple': [(0, z(S['Autumn Duel']['sign'][0][1])), (-1, z(S['Autumn Duel']['sign'][1][1]))],
  'bleaf': [(0, path('M-10 0 C-4 -4 4 -3.4 10 0 C4 3.4 -4 4 -10 0Z')), (1, path('M-9 0 C-3 -.6 4 -.6 9 0 C4 .6 -3 .6 -9 0Z'))],
  'leaf': [(0, path('M0 -10 C8 -4 7 6 0 9 C-7 6 -8 -4 0 -10Z')), (-1, path('M-.5 -7 L.5 -7 L.6 10 L-.6 10Z'))],
  'paper': [(0, path('M-8 -6 L7 -8 L9 6 L-7 8Z')), (1, path('M-8 -6 L7 -8 L1 1Z'))],
  'shuriken': [(0, z(S['Moonlit Shinobi']['sign'][0][1]))],
  'fish': [(0, z(S['Steel Koi']['sign'][0][1])), (1, z(S['Steel Koi']['sign'][1][1]))],
  'snow': [(0, around(line(1.5, 0, 0, 0, -9.4) + line(1.2, 0, -5.4, 3, -8) + line(1.2, 0, -5.4, -3, -8), 6, 0, 0))],
  'kite': [(0, z(S['Night Kite']['sign'][0][1])), (-1, path('M-.4 -9 L.4 -9 L.4 5 L-.4 5Z M-6 -3.2 L6 -3.2 L6 -2.4 L-6 -2.4Z'))],
  'confetti': [(0, rect(-9, -5, 18, 10, 2))],
  'shard': [(0, poly(-2, -10, 7, -2, 3, 10, -6, 3)), (1, poly(-2, -10, 7, -2, 0, 1))],
  'planet': [(0, circle(0, 0, 8)), (1, path('M-6 -4 C-3 -7 3 -8 6 -5 C3 -3 -3 -2 -6 -4Z'))],
  'ring': [(0, ring(0, 0, 8, 2))], 'loop': [(0, ring(0, 0, 6.6, 6)), (1, arc(0, 0, 6.6, 200, 290, 1.6))],
  'cross': [(0, rect(-2, -9, 4, 18, 1.4) + rect(-9, -2, 18, 4, 1.4))],
  'heart': [(0, z(path('M50 88 C16 62 8 44 16 27 C25 12 44 15 50 32 C56 15 75 12 84 27 C92 44 84 62 50 88Z'))), (1, circle(-4, -4, 1.8, 1.4))],
  'star4': [(0, path('M0 -10 C1 -3 3 -1 10 0 C3 1 1 3 0 10 C-1 3 -3 1 -10 0 C-3 -1 -1 -3 0 -10Z'))],
  'star5': [(0, star(5, 10, 4.4, 0, 0))],
  'paw': [(0, circle(0, 3.4, 5, 4.2) + circle(-6.4, -1.6, 2.2, 3) + circle(6.4, -1.6, 2.2, 3) + circle(-2.4, -5.8, 2.2, 3) + circle(2.4, -5.8, 2.2, 3))],
  'lantern': [(0, z(S['Lantern Spirits']['sign'][1][1])), (-1, z(S['Lantern Spirits']['sign'][0][1])), (1, circle(0, 0, 3.4, 4.6))],
  'gem': [(0, poly(0, -10, 5.6, -3, 0, 10, -5.6, -3)), (1, poly(0, -10, 5.6, -3, 0, -1))],
  'page': [(0, path('M-7 -9 L4 -9 L8 -5 L8 9 L-7 9Z')), (-1, rect(-4, -3, 8, 1.2) + rect(-4, 0, 8, 1.2) + rect(-4, 3, 6, 1.2))],
  'wisp': [(0, path('M1 -10 C5 -3 7 1 6 5 C5 9 -5 9 -6 5 C-7 0 0 -3 1 -10Z')), (1, circle(0, 4, 2.4))],
  'feather': [(0, path('M0 -10 C6 -5 5.6 3 1 8 L.5 10 L-.5 10 L-1 8 C-5.6 3 -6 -5 0 -10Z')), (-1, path('M-.4 -8 L.4 -8 L.5 10 L-.5 10Z'))],
  'bubble': [(0, ring(0, 0, 8, 1.6)), (1, arc(0, 0, 5, 195, 265, 1.6))],
  'cloud': [(0, circle(-4.6, 1.6, 4.4) + circle(1, -1.4, 5.6) + circle(6, 2, 4) + rect(-6, 1.6, 13, 4.4, 2.2))],
  'tumble': [(0, ring(0, 0, 8.4, 1.3) + ring(-1.4, 1, 5.4, 1.2) + ring(2, -1.4, 5.2, 1.1) + line(1, -7, -4, 6, 5) + line(1, 5, -7, -5, 6))],
  'note': [(0, circle(-3.4, 6.4, 3.8, 2.8) + rect(-1, -9, 1.7, 15.6) + path('M-1 -9 C1 -5 6 -4 6 1 C4.6 -2 2 -3 .7 -3.2Z'))],
  'bird': [(0, path('M-10 -3 C-6 -7 -2 -5 0 0 C2 -5 6 -7 10 -3 C6 -4 3 -1 0 4 C-3 -1 -6 -4 -10 -3Z'))],
  'drop': [(0, path('M0 -10 C3 -3 6 1 6 4.6 C6 8 3.4 10 0 10 C-3.4 10 -6 8 -6 4.6 C-6 1 -3 -3 0 -10Z')), (1, circle(-2.2, 4.4, 1.4, 2))],
  'hex': [(0, star(6, 10, 8.66, 0, 0) + back(star(6, 7.8, 6.75, 0, 0)))], 'gear': [(0, circle(0, 0, 6.6) + around(rect(-1.8, -10, 3.6, 5, .8), 8, 0, 0) + back(circle(0, 0, 3)))],
}
# signs nobody can read, for walls and screens
GLYPHS = [arc(0, 0, 6.4, 40, 320, 2) + circle(0, 0, 1.8), line(2, -6, -8, 6, -8, 6, 0, -6, 8, 6, 8), line(2, 0, -9, -6, 0, 0, 9, 6, 0, 0, -9) + circle(0, 0, 1.8), line(2, -6, 8, -6, -8, 6, 8, 6, -8),
  line(2, 0, -8, 7, 6, -7, 6, 0, -8), line(2, -5, -8, -5, 8) + line(2, 5, -8, 5, 8) + circle(0, 0, 2), line(2, -6, -6, 6, -6, 6, 6, -3, 6, -3, -1, 1.6, -1), arc(0, 1, 6, 180, 360, 2) + line(2, -6, 1, -6, 8) + line(2, 6, 1, 6, 8) + circle(0, 4, 1.7)]
