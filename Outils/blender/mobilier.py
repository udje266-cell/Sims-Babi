"""Mobilier du style « Stylized Premium » : banc, table de terrasse, lampadaire et monument du Plateau, en crème, bronze et bois."""
import math

from atelier import Model


def curve(points, steps=6):
    """Passe en douceur par les points (Catmull-Rom)."""
    out = []
    for i in range(len(points) - 1):
        a, b, c, d = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, len(points) - 1)]
        for k in range(steps):
            t = k / steps
            out.append(tuple(.5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t ** 3) for p, q, r, s in zip(a, b, c, d)))
    return out + [tuple(points[-1])]


def tube(m, paint, points, width):
    for a, b in zip(points, points[1:]):
        m.beam(paint, a, b, width, width)


def bench():
    """Assise et dossier en lames de bois, d'un seul mouvement, sur deux arceaux de bronze."""
    m = Model('banc_chic', 512, 35, .15)
    profile = curve([(-.25, .4), (-.1, .425), (.08, .41), (.19, .5), (.25, .68), (.27, .84)], 3)
    places = [0, 2, 4, 6, 8.4, 10.4, 12.4, 14.4]
    for at in places:
        i = min(int(at), len(profile) - 2)
        (z0, y0), (z1, y1) = profile[i], profile[i + 1]
        z, y = z0 + (z1 - z0) * (at - i), y0 + (y1 - y0) * (at - i)
        m.box('Wood', (0, y, z), (1.94, .028, .078), .008, 1, (0, -math.degrees(math.atan2(y1 - y0, z1 - z0)), 0))
    for x in (-.72, .72):
        tube(m, 'Bronze', [(x, y - .035, z) for z, y in profile], .045)
        tube(m, 'Bronze', curve([(x, .37, -.24), (x, .2, -.2), (x, .02, -.25)], 3), .045)
        tube(m, 'Bronze', curve([(x, .39, .12), (x, .2, .17), (x, .02, .25)], 3), .045)
        m.block('Bronze', x, 0, 0, .06, .025, .56, .006)
        tube(m, 'Bronze', curve([(x, .39, -.24), (x, .62, -.2), (x, .64, .05), (x, .63, .23)], 4), .035)
    m.save()


def terrace():
    """Guéridon crème sur pied de bronze et quatre fauteuils cannés."""
    m = Model('tablee_chic', 1024, 35, .1)
    m.lathe('Travertine', (0, 0, 0), [(0, .7), (.43, .7), (.45, .715), (.45, .735), (.43, .75), (0, .75)], 28)
    m.lathe('Bronze', (0, 0, 0), [(.25, 0), (.25, .02), (.06, .05), (.035, .12), (.035, .6), (.12, .7)], 16)
    for x, z, paint in ((.16, .1, 'Cream'), (-.18, -.08, 'Salmon')):
        m.lathe(paint, (x, .75, z), [(.02, 0), (.034, .015), (.04, .075), (.034, .075), (.03, .02)], 10)
    for i in range(4):
        with m.at(0, 0, 0, i * 90 + 45):
            with m.at(0, 0, .82):
                m.block('Beige', 0, .42, 0, .46, .035, .44, .015, 1)
                m.block('Salmon', 0, .455, 0, .41, .04, .39, .018, 1)
                arc = [(math.sin(a) * .245, math.cos(a) * .235) for a in (math.radians(d) for d in range(-105, 106, 30))]
                for y in (.62, .75):
                    for (x0, z0), (x1, z1) in zip(arc, arc[1:]):
                        m.beam('Beige', (x0, y, z0), (x1, y, z1), .012, .1)
                for (x0, z0), (x1, z1) in zip(arc, arc[1:]):
                    m.beam('Bronze', (x0, .835, z0), (x1, .835, z1), .026, .026)
                for x, z in ((-.2, -.18), (.2, -.18), (-.2, .18), (.2, .18)):
                    m.beam('Bronze', (x, .43, z), (x * 1.12, 0, z * 1.12), .026, .026)
                for k in (0, 7):
                    m.beam('Bronze', (arc[k][0], .43, arc[k][1]), (arc[k][0], .835, arc[k][1]), .022, .022)
    m.save()


def lamp():
    """Mât fuselé de bronze, crosse souple, lanterne plate. La lumière reste où elle était : (0 ; 5,92 ; -1,5)."""
    m = Model('lampadaire_chic', 512, 40, .15)
    m.lathe('Travertine', (0, 0, 0), [(.2, 0), (.2, .16), (.17, .2), (.1, .2)], 14)
    m.lathe('Bronze', (0, 0, 0), [(.12, .2), (.12, .3), (.09, .36), (.085, .9), (.095, .93), (.095, .98), (.07, 1.02), (.05, 5.2)], 10)
    tube(m, 'Bronze', curve([(0, 5.15, 0), (0, 5.75, -.12), (0, 6.12, -.62), (0, 6.12, -1.15), (0, 6.03, -1.45)], 4), .075)
    tube(m, 'Copper', curve([(0, 4.9, 0), (0, 5.35, -.3), (0, 5.85, -.72)], 4), .03)
    m.lathe('Bronze', (0, 0, -1.5), [(0, 6.06), (.14, 6.04), (.3, 5.97), (.32, 5.93), (.28, 5.93)], 18)
    m.lathe('Lamp', (0, 0, -1.5), [(.28, 5.935), (.24, 5.89), (0, 5.87)], 18)
    # Porte-bannière.
    m.beam('Bronze', (0, 4.3, .05), (0, 4.3, .72), .03, .03)
    m.beam('Bronze', (0, 2.95, .05), (0, 2.95, .72), .03, .03)
    m.box('Salmon', (0, 3.62, .4), (.018, 1.26, .56), .004)
    m.box('Cream', (0, 3.62, .4), (.022, .5, .4), .004)
    m.save()


def monument():
    """Le même arc et le même soleil d'or, sur des marches de granit bordées de bronze."""
    m = Model('monument_chic', 1024, 35, .25)
    m.block('Stone', 0, 0, 0, 6, .16, 6, .03, 2)
    m.block('Travertine', 0, .16, 0, 5.3, .16, 5.3, .03, 2)
    m.block('Bronze', 0, .32, 0, 4.66, .035, 4.66, .01)
    m.block('Travertine', 0, .355, 0, 4.6, .345, 4.6, .04, 2)
    for side in (-1, 1):
        # Deux jambes fuselées, légèrement cambrées.
        at = curve([(side * 1.55, .7), (side * 1.22, 2.4), (side * .72, 4.4), (side * .3, 6.2)], 4)
        for i, ((x0, y0), (x1, y1)) in enumerate(zip(at, at[1:])):
            w0, w1 = .46 - .2 * i / 12, .46 - .2 * (i + 1) / 12
            d0, d1 = .4 - .1 * i / 12, .4 - .1 * (i + 1) / 12
            points = [(x + sx * w, y, sz * d) for x, y, w, d in ((x0, y0, w0, d0), (x1, y1, w1, d1)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            m.mesh('White', points, [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)] + ([(0, 1, 2, 3)] if i == 0 else []) + ([(4, 5, 6, 7)] if i == 11 else []))
        m.block('Bronze', side * 1.55, .7, 0, 1.06, .07, .94, .015)
    m.lathe('Copper', (0, 0, 0), [(.26, 5.75), (.3, 6.), (.62, 6.32), (.96, 6.5), (.98, 6.56), (.9, 6.56)], 24)
    m.dome('Ochre', 0, 6.52, 0, .9, .95, 24)
    m.save()


MODELS = {'banc_chic': bench, 'tablee_chic': terrace, 'lampadaire_chic': lamp, 'monument_chic': monument}
