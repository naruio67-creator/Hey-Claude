# Small helpers to draw signs and shapes as paths. Everything ends as M, L, C and Z with plain numbers, so that the meter and the app's window need no more than that.
import math, re
def f(n): s = f'{n:.1f}'.rstrip('0').rstrip('.'); return '0' if s in ('-0', '') else s
def out(cmds): return ''.join(c + ' '.join(f(x) for x in v) for c, v in cmds)
def circle(x, y, r, ry=None):
    ry = ry or r; k = .5523
    return out([('M', (x + r, y)), ('C', (x + r, y + k * ry, x + k * r, y + ry, x, y + ry)), ('C', (x - k * r, y + ry, x - r, y + k * ry, x - r, y)), ('C', (x - r, y - k * ry, x - k * r, y - ry, x, y - ry)), ('C', (x + k * r, y - ry, x + r, y - k * ry, x + r, y)), ('Z', ())])
def poly(*p): p = list(zip(p[::2], p[1::2])); return out([('M', p[0])] + [('L', q) for q in p[1:]] + [('Z', ())])
def rect(x, y, w, h, r=0):
    if not r: return poly(x, y, x + w, y, x + w, y + h, x, y + h)
    r = min(r, w / 2, h / 2); k = r * .4477
    return out([('M', (x + r, y)), ('L', (x + w - r, y)), ('C', (x + w - k, y, x + w, y + k, x + w, y + r)), ('L', (x + w, y + h - r)), ('C', (x + w, y + h - k, x + w - k, y + h, x + w - r, y + h)), ('L', (x + r, y + h)), ('C', (x + k, y + h, x, y + h - k, x, y + h - r)), ('L', (x, y + r)), ('C', (x, y + k, x + k, y, x + r, y)), ('Z', ())])
def star(n, R, r, x=50, y=50, turn=-90):
    p = []
    for i in range(2 * n): a = math.radians(turn + i * 180 / n); q = r if i % 2 else R; p += [x + q * math.cos(a), y + q * math.sin(a)]
    return poly(*p)
def line(w, *p): # a line of width w through these points, with round ends
    p = list(zip(p[::2], p[1::2])); s = ''
    for (a, b), (c, d) in zip(p, p[1:]):
        l = math.hypot(c - a, d - b) or 1; nx, ny = -(d - b) / l * w / 2, (c - a) / l * w / 2; s += poly(a + nx, b + ny, c + nx, d + ny, c - nx, d - ny, a - nx, b - ny)
    return s + ''.join(circle(a, b, w / 2) for a, b in p)
def arc(x, y, r, a0, a1, w): # a piece of a ring, with round ends
    n = max(2, int(abs(a1 - a0) / 12)); at = lambda q, a: (x + q * math.cos(math.radians(a)), y + q * math.sin(math.radians(a))); s = []
    for i in range(n + 1): s += at(r + w / 2, a0 + (a1 - a0) * i / n)
    for i in range(n, -1, -1): s += at(r - w / 2, a0 + (a1 - a0) * i / n)
    return poly(*s) + circle(*at(r, a0), w / 2) + circle(*at(r, a1), w / 2)
def ring(x, y, r, w): return circle(x, y, r + w / 2) + back(circle(x, y, r - w / 2))
def parse(d): # M L H V C S Q A Z, large and small letters, to M L C Z
    t = re.findall(r'[A-Za-z]|-?\d*\.?\d+(?:e-?\d+)?', d); i = 0; o = []; x = y = sx = sy = 0; cx = cy = None; c = ''
    def num():
        nonlocal i; i += 1; return float(t[i - 1])
    while i < len(t):
        if t[i].isalpha(): c = t[i]; i += 1
        rel = c.islower(); k = c.upper(); bx, by = (x, y) if rel else (0, 0)
        if k == 'M': x, y = num() + bx, num() + by; sx, sy = x, y; o.append(('M', (x, y))); c = 'l' if rel else 'L'
        elif k == 'L': x, y = num() + bx, num() + by; o.append(('L', (x, y)))
        elif k == 'H': x = num() + bx; o.append(('L', (x, y)))
        elif k == 'V': y = num() + by; o.append(('L', (x, y)))
        elif k in 'CS':
            if k == 'C': a, b = num() + bx, num() + by
            else: a, b = (2 * x - cx, 2 * y - cy) if cx is not None else (x, y)
            p, q = num() + bx, num() + by; x2, y2 = num() + bx, num() + by; o.append(('C', (a, b, p, q, x2, y2))); cx, cy, x, y = p, q, x2, y2; continue
        elif k == 'Q': a, b = num() + bx, num() + by; x2, y2 = num() + bx, num() + by; o.append(('C', (x + 2 / 3 * (a - x), y + 2 / 3 * (b - y), x2 + 2 / 3 * (a - x2), y2 + 2 / 3 * (b - y2), x2, y2))); x, y = x2, y2
        elif k == 'Z': o.append(('Z', ())); x, y = sx, sy
        else: raise ValueError(k)
        cx = None
    return o
def path(d): return out(parse(d))
def move(d, fn): return out([(c, tuple(z for i in range(0, len(v), 2) for z in fn(v[i], v[i + 1]))) for c, v in parse(d)])
def turn(d, a, x=50, y=50): a = math.radians(a); c, s = math.cos(a), math.sin(a); return move(d, lambda p, q: (x + (p - x) * c - (q - y) * s, y + (p - x) * s + (q - y) * c))
def mirror(d, x=50): return move(d, lambda p, q: (2 * x - p, q))
def both(d, x=50): return d + mirror(d, x)
def shift(d, dx, dy, k=1): return move(d, lambda p, q: (p * k + dx, q * k + dy))
def around(d, n, x=50, y=50): return ''.join(turn(d, 360 * i / n, x, y) for i in range(n))
def back(d): # the same outline the other way round: a hole in what lies under it
    r = []; cur = []
    for c, v in parse(d):
        if c == 'M': cur = [(v[-2:], None)]
        elif c == 'L': cur.append((v, None))
        elif c == 'C': cur.append((v[4:], (v[0:2], v[2:4])))
        elif c == 'Z':
            p = cur; o = [('M', p[-1][0])]
            for i in range(len(p) - 1, 0, -1):
                h = p[i][1]; o.append(('C', h[1] + h[0] + p[i - 1][0]) if h else ('L', p[i - 1][0]))
            r += o + [('Z', ())]
    return out(r)
