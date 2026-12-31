"""Ce que l'on tient en cuisinant (CookTools.cs). L'origine est là où se pose la main ; l'avant du jeu est -z, les manches partent donc vers l'arrière."""
import math

from atelier import Model


def tool(name, draw):
    def build():
        m = Model(name, 256, 35, 0)
        draw(m)
        m.save()
    return build


def board(m):
    m.box('Wood', (0, 0, 0), (.34, .022, .24), .006)
    # Un oignon coupé, des rondelles de tomate et des bâtonnets de gombo.
    for k in range(4):
        m.lathe('RedLamp', (-.03 + k * .022, .011, -.05 + .008 * (k % 2)), [(.026, 0), (.026, .008), (0, .008)], 12)
    for x, z in ((-.1, .03), (-.12, -.02), (-.075, .055)):
        m.beam('Leaf3', (x, .017, z), (x + .05, .017, z + .02), .012, .012)
    m.dome('White', .08, .011, .03, .034, .03, 12)


def knife(m):
    m.beam('Black', (0, 0, .055), (0, 0, -.055), .02, .028)
    m.prism('Rim', [(-.055, .014), (-.22, .012), (-.25, -.012), (-.2, -.026), (-.055, -.026)][::-1], -.0015, .0015)


def bowl(m):
    m.lathe('White', (0, -.05, 0), [(0, 0), (.045, 0), (.09, .045), (.105, .09), (.1, .09), (.085, .05), (.04, .012), (0, .012)], 20)
    m.lathe('Yellow', (0, .012, 0), [(.086, 0), (0, .001)], 20)


def whisk(m):
    m.beam('Rim', (0, .07, 0), (0, -.05, 0), .017, .017)
    for k in range(4):
        a = k * math.pi / 4
        c, s = math.cos(a), math.sin(a)
        path = [(r * c, y, r * s) for r, y in ((.006, -.05), (.026, -.1), (.03, -.135), (0, -.165), (-.03, -.135), (-.026, -.1), (-.006, -.05))]
        for p, q in zip(path, path[1:]):
            m.beam('Rim', p, q, .004, .004)


def pan(m):
    m.beam('Black', (0, 0, .07), (0, -.005, -.17), .024, .016)
    m.lathe('Black', (0, -.03, -.31), [(0, 0), (.115, 0), (.145, .045), (.138, .045), (.11, .008), (0, .008)], 24)


def omelette(m):
    m.lathe('Yellow', (0, -.008, 0), [(0, 0), (.095, 0), (.103, .008), (.095, .016), (0, .018)], 20)
    m.lathe('Ochre', (.02, .008, .02), [(.04, 0), (0, .003)], 12)


def pot(m):
    m.lathe('Rim', (0, -.08, 0), [(0, 0), (.125, 0), (.135, .012), (.135, .14), (.142, .145), (.13, .145), (.125, .02), (0, .015)], 24)
    m.lathe('Orange', (0, .02, 0), [(.126, 0), (0, .001)], 24)
    for x in (-1, 1):
        m.beam('Black', (x * .13, .035, -.03), (x * .175, .035, -.03), .014, .014)
        m.beam('Black', (x * .13, .035, .03), (x * .175, .035, .03), .014, .014)
        m.beam('Black', (x * .175, .035, -.037), (x * .175, .035, .037), .016, .016)


def spoon(m):
    m.beam('Wood', (0, .1, 0), (0, -.15, 0), .016, .012)
    m.lathe('Wood', (0, -.19, 0), [(0, 0), (.018, .008), (.026, .03), (.014, .055), (0, .056)], 10, squash=.45)


def canari(m):
    clay = 'Brick'
    m.lathe(clay, (0, -.12, 0), [(0, 0), (.07, 0), (.13, .06), (.145, .12), (.12, .18), (.085, .205), (.1, .22), (0, .22)], 22)
    m.lathe(clay, (0, .1, 0), [(.105, 0), (.09, .02), (.03, .04), (.022, .06), (0, .062)], 20)


def mortar(m):
    m.lathe('Wood', (0, 0, 0), [(0, 0), (.15, 0), (.15, .035), (.1, .09), (.11, .16), (.17, .27), (.18, .43), (.15, .43), (.135, .3), (0, .24)], 20)


def pestle(m):
    m.lathe('Wood', (0, -.62, 0), [(0, 0), (.036, .012), (.04, .14), (.022, .3), (.02, .75), (.034, .9), (.034, 1.02), (0, 1.03)], 14)


MODELS = {name: tool(name, draw) for name, draw in (
    ('cuisine_planche', board), ('cuisine_couteau', knife), ('cuisine_bol', bowl), ('cuisine_fouet', whisk), ('cuisine_poele', pan), ('cuisine_crepe', omelette),
    ('cuisine_marmite', pot), ('cuisine_cuillere', spoon), ('cuisine_canari', canari), ('cuisine_mortier', mortar), ('cuisine_pilon', pestle))}
