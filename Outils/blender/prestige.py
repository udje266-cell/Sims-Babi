"""Véhicules de prestige : ce que `voiture.py` ne savait pas faire. Coupés bas à deux portes (moteur central, avant ou
arrière), prises d'air, ailerons, diffuseur, étriers de frein, baquets. Dessins originaux, aucun modèle réel recopié.

Repère du gabarit : largeur et longueur de la Karité (demi-largeur .89, essieux à -1.36 et 1.34), mais hauteurs réelles.
"""
import math
from types import SimpleNamespace

import bpy
import numpy as np

from carrosserie import Skin, cushion, flat, inside, joined, lathe, normals, rounded, tube, welded

V = None  # le module `voiture`, donné par lui-même


def rows(*lines):
    return [tuple(line) for line in lines]


# Cages : z du flanc, x et y des lignes 0 à 4, puis lignes 5 à 8 (voir `voiture.body`).
# Trois supercars, trois profils : courbes tendues et ailes saillantes ; goutte à cabine en bulle ; coin à facettes.
TENDUE = rows(
    (-2.02, (.74, .80, .82, .80, .75), (.13, .22, .34, .46, .54), ((.68, .565, -2.10), (.52, .545, -2.20), (.27, .535, -2.26), (0, .53, -2.275))),
    (-1.74, (.80, .875, .892, .885, .83), (.115, .22, .40, .60, .71), ((.74, .745, -1.74), (.56, .655, -1.80), (.29, .605, -1.85), (0, .595, -1.86))),
    (-1.36, (.80, .88, .90, .90, .85), (.11, .22, .44, .70, .82), ((.76, .865, -1.36), (.58, .765, -1.36), (.30, .685, -1.40), (0, .675, -1.41))),
    (-1.02, (.80, .86, .865, .885, .84), (.11, .20, .40, .66, .785), ((.77, .835, -1.0), (.62, .79, -1.06), (.32, .745, -1.14), (0, .74, -1.16))),
    (-.72, (.80, .845, .805, .866, .825), (.11, .19, .36, .635, .765), ((.775, .805, -.74), (.66, .83, -.86), (.38, .82, -1.02), (0, .815, -1.07))),
    (-.16, (.80, .84, .775, .865, .825), (.11, .18, .34, .63, .77), ((.77, .82, -.18), (.50, 1.085, -.10), (.29, 1.118, -.18), (0, 1.128, -.20))),
    (.22, (.80, .845, .77, .875, .835), (.11, .18, .35, .655, .795), ((.775, .845, .22), (.50, 1.105, .24), (.29, 1.142, .22), (0, 1.152, .22))),
    (.68, (.80, .87, .855, .895, .86), (.11, .20, .40, .72, .86), ((.79, .935, .68), (.46, 1.045, .66), (.28, 1.09, .66), (0, 1.10, .66))),
    (1.08, (.80, .89, .90, .91, .875), (.12, .22, .46, .78, .935), ((.795, .995, 1.10), (.50, .965, 1.10), (.30, 1.0, 1.10), (0, 1.01, 1.10))),
    (1.50, (.79, .885, .905, .905, .87), (.14, .26, .48, .78, .925), ((.785, .985, 1.46), (.55, .89, 1.52), (.31, .905, 1.55), (0, .91, 1.55))),
    (1.88, (.77, .865, .885, .88, .845), (.20, .32, .50, .74, .86), ((.77, .905, 1.90), (.56, .85, 1.93), (.31, .84, 1.96), (0, .84, 1.97))),
    (2.10, (.74, .835, .855, .85, .82), (.25, .36, .52, .73, .855), ((.76, .91, 2.14), (.55, .895, 2.20), (.29, .89, 2.24), (0, .888, 2.25))))
GOUTTE = rows(
    (-2.02, (.72, .79, .815, .80, .75), (.14, .23, .35, .47, .545), ((.68, .575, -2.09), (.51, .575, -2.19), (.27, .57, -2.25), (0, .57, -2.265))),
    (-1.74, (.79, .865, .885, .88, .83), (.12, .23, .41, .62, .73), ((.735, .77, -1.75), (.55, .70, -1.82), (.29, .67, -1.87), (0, .665, -1.88))),
    (-1.36, (.80, .875, .895, .895, .845), (.115, .23, .44, .70, .82), ((.75, .86, -1.36), (.57, .80, -1.42), (.30, .765, -1.47), (0, .76, -1.49))),
    (-1.06, (.79, .855, .86, .875, .83), (.11, .21, .40, .66, .79), ((.75, .835, -1.05), (.61, .825, -1.13), (.33, .815, -1.25), (0, .812, -1.29))),
    (-.80, (.79, .835, .815, .84, .80), (.11, .19, .35, .61, .745), ((.745, .79, -.82), (.645, .86, -.95), (.39, .90, -1.12), (0, .905, -1.18))),
    (-.26, (.79, .825, .775, .815, .785), (.11, .18, .32, .59, .735), ((.73, .785, -.28), (.50, 1.085, -.22), (.30, 1.15, -.32), (0, 1.17, -.35))),
    (.16, (.79, .83, .78, .835, .805), (.11, .18, .33, .62, .765), ((.745, .815, .16), (.485, 1.115, .16), (.29, 1.18, .12), (0, 1.20, .11))),
    (.64, (.80, .86, .85, .89, .85), (.115, .20, .40, .71, .845), ((.77, .885, .62), (.44, 1.06, .56), (.27, 1.125, .56), (0, 1.14, .56))),
    (1.06, (.80, .885, .905, .91, .87), (.125, .23, .46, .76, .885), ((.78, .92, 1.05), (.47, .985, 1.02), (.28, 1.03, 1.02), (0, 1.042, 1.02))),
    (1.48, (.79, .88, .905, .90, .855), (.145, .27, .48, .755, .875), ((.765, .905, 1.48), (.53, .895, 1.48), (.31, .91, 1.50), (0, .915, 1.50))),
    (1.86, (.76, .85, .875, .865, .82), (.21, .33, .50, .72, .835), ((.74, .865, 1.86), (.55, .855, 1.90), (.31, .855, 1.93), (0, .855, 1.94))),
    (2.06, (.72, .81, .835, .83, .79), (.27, .38, .53, .72, .84), ((.73, .89, 2.10), (.54, .90, 2.16), (.29, .905, 2.20), (0, .905, 2.21))))
COIN = rows(
    (-2.02, (.76, .83, .85, .82, .74), (.12, .20, .31, .40, .455), ((.66, .475, -2.10), (.50, .465, -2.22), (.26, .46, -2.28), (0, .455, -2.295))),
    (-1.74, (.80, .88, .895, .885, .82), (.11, .21, .38, .565, .655), ((.74, .68, -1.74), (.55, .60, -1.80), (.29, .56, -1.85), (0, .55, -1.86))),
    (-1.36, (.80, .88, .90, .90, .845), (.11, .21, .42, .67, .765), ((.76, .785, -1.36), (.575, .715, -1.40), (.31, .665, -1.46), (0, .655, -1.48))),
    (-1.04, (.80, .86, .87, .885, .835), (.105, .19, .38, .645, .765), ((.765, .80, -1.04), (.62, .785, -1.13), (.34, .75, -1.27), (0, .74, -1.32))),
    (-.78, (.80, .85, .83, .87, .82), (.105, .18, .34, .64, .765), ((.765, .812, -.80), (.66, .835, -.96), (.40, .805, -1.16), (0, .795, -1.23))),
    (-.24, (.80, .845, .81, .872, .82), (.105, .175, .32, .665, .80), ((.765, .832, -.26), (.50, 1.065, -.24), (.30, 1.09, -.30), (0, 1.095, -.32))),
    (.14, (.80, .85, .81, .88, .83), (.105, .175, .33, .685, .815), ((.77, .858, .14), (.485, 1.09, .12), (.29, 1.115, .10), (0, 1.12, .10))),
    (.60, (.80, .87, .86, .905, .855), (.11, .19, .38, .745, .87), ((.785, .905, .60), (.45, 1.045, .52), (.27, 1.072, .52), (0, 1.078, .52))),
    (1.04, (.80, .89, .91, .918, .865), (.12, .215, .45, .79, .905), ((.79, .94, 1.04), (.48, .98, 1.0), (.29, 1.0, 1.0), (0, 1.005, 1.0))),
    (1.48, (.79, .885, .91, .912, .86), (.15, .26, .47, .79, .91), ((.785, .94, 1.48), (.53, .895, 1.48), (.31, .91, 1.50), (0, .912, 1.50))),
    (1.90, (.77, .86, .885, .885, .84), (.24, .34, .50, .765, .88), ((.77, .90, 1.90), (.55, .865, 1.94), (.31, .87, 1.96), (0, .87, 1.97))),
    (2.10, (.73, .82, .85, .86, .82), (.32, .41, .54, .76, .875), ((.76, .895, 2.14), (.55, .885, 2.18), (.29, .89, 2.20), (0, .89, 2.205))))
# 4x4 carré à quatre portes, dans le repère de la Karité.
CAISSE = rows(
    (-2.08, (.82, .855, .865, .865, .85), (.21, .34, .56, .80, .925), ((.80, .965, -2.16), (.56, .975, -2.205), (.29, .98, -2.22), (0, .982, -2.225))),
    (-1.76, (.84, .87, .876, .88, .865), (.20, .33, .56, .81, .94), ((.82, .985, -1.76), (.57, .998, -1.80), (.30, 1.003, -1.80), (0, 1.005, -1.80))),
    (-1.36, (.84, .872, .878, .882, .868), (.20, .33, .56, .815, .95), ((.825, .995, -1.36), (.58, 1.008, -1.38), (.31, 1.014, -1.38), (0, 1.016, -1.38))),
    (-1.02, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.83, 1.0, -1.0), (.62, 1.014, -1.05), (.33, 1.02, -1.08), (0, 1.022, -1.09))),
    (-.70, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.845, 1.0, -.71), (.745, 1.02, -.76), (.42, 1.028, -.86), (0, 1.03, -.89))),
    (-.46, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.85, 1.0, -.46), (.745, 1.425, -.46), (.42, 1.465, -.55), (0, 1.47, -.58))),
    (.20, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.85, 1.0, .20), (.755, 1.43, .20), (.42, 1.472, .20), (0, 1.478, .20))),
    (.80, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.85, 1.0, .80), (.755, 1.43, .80), (.42, 1.472, .80), (0, 1.478, .80))),
    (1.30, (.84, .872, .878, .882, .87), (.20, .33, .56, .82, .955), ((.85, 1.0, 1.30), (.755, 1.43, 1.30), (.42, 1.47, 1.30), (0, 1.476, 1.30))),
    (1.74, (.84, .872, .878, .882, .87), (.21, .34, .56, .82, .955), ((.85, 1.0, 1.74), (.75, 1.425, 1.74), (.42, 1.465, 1.74), (0, 1.47, 1.74))),
    (2.06, (.83, .865, .872, .876, .865), (.24, .36, .57, .82, .955), ((.845, 1.0, 2.08), (.74, 1.41, 2.07), (.41, 1.45, 2.115), (0, 1.455, 2.125))),
    (2.16, (.81, .85, .86, .862, .85), (.25, .37, .58, .82, .955), ((.80, 1.0, 2.20), (.60, 1.02, 2.235), (.30, 1.022, 2.245), (0, 1.022, 2.248))))
GT = rows(
    (-2.01, (.77, .83, .85, .84, .80), (.16, .28, .44, .60, .685), ((.715, .71, -2.10), (.54, .715, -2.21), (.28, .715, -2.265), (0, .715, -2.275))),
    (-1.72, (.80, .87, .888, .886, .835), (.14, .27, .46, .67, .775), ((.745, .80, -1.75), (.56, .80, -1.83), (.29, .80, -1.86), (0, .80, -1.87))),
    (-1.36, (.80, .875, .893, .895, .845), (.13, .27, .47, .72, .84), ((.755, .87, -1.36), (.575, .855, -1.41), (.30, .86, -1.43), (0, .865, -1.43))),
    (-.95, (.80, .865, .875, .888, .845), (.13, .25, .46, .72, .855), ((.765, .89, -.92), (.60, .89, -.97), (.32, .905, -1.0), (0, .912, -1.01))),
    (-.45, (.80, .86, .86, .878, .84), (.13, .24, .46, .72, .86), ((.785, .895, -.45), (.69, .93, -.56), (.40, .955, -.73), (0, .962, -.78))),
    (.16, (.80, .86, .85, .875, .838), (.13, .23, .45, .725, .865), ((.785, .90, .14), (.545, 1.205, .24), (.31, 1.245, .14), (0, 1.258, .11))),
    (.58, (.80, .863, .855, .88, .845), (.13, .23, .46, .735, .875), ((.79, .915, .58), (.55, 1.22, .60), (.32, 1.265, .58), (0, 1.277, .58))),
    (.98, (.80, .872, .878, .892, .862), (.13, .24, .48, .76, .895), ((.80, .935, .98), (.53, 1.175, .96), (.31, 1.225, .98), (0, 1.238, .99))),
    (1.34, (.80, .88, .897, .90, .865), (.14, .26, .50, .775, .905), ((.795, .945, 1.33), (.52, 1.075, 1.32), (.31, 1.125, 1.36), (0, 1.138, 1.37))),
    (1.70, (.79, .872, .892, .888, .845), (.17, .29, .52, .775, .89), ((.765, .935, 1.70), (.54, .985, 1.72), (.32, 1.01, 1.78), (0, 1.018, 1.80))),
    (1.93, (.77, .85, .872, .865, .82), (.20, .32, .53, .76, .875), ((.75, .92, 1.94), (.56, .945, 1.98), (.31, .96, 2.02), (0, .965, 2.03))),
    (2.08, (.735, .815, .84, .832, .79), (.24, .35, .54, .745, .865), ((.70, .91, 2.12), (.54, .935, 2.18), (.29, .95, 2.22), (0, .955, 2.23))))
ARRIERE = rows(
    (-2.01, (.77, .83, .85, .84, .80), (.16, .28, .44, .60, .69), ((.715, .715, -2.09), (.54, .70, -2.20), (.28, .685, -2.25), (0, .68, -2.26))),
    (-1.72, (.80, .87, .888, .886, .84), (.14, .27, .47, .71, .825), ((.755, .845, -1.74), (.56, .78, -1.80), (.29, .755, -1.84), (0, .75, -1.85))),
    (-1.36, (.80, .872, .89, .893, .85), (.13, .27, .48, .75, .865), ((.765, .89, -1.36), (.57, .84, -1.40), (.30, .825, -1.42), (0, .822, -1.43))),
    (-.98, (.80, .862, .87, .882, .848), (.13, .25, .46, .735, .865), ((.775, .895, -.97), (.60, .885, -1.02), (.32, .885, -1.06), (0, .885, -1.07))),
    (-.60, (.80, .858, .855, .872, .842), (.13, .24, .46, .73, .865), ((.79, .90, -.62), (.69, .935, -.73), (.40, .96, -.90), (0, .965, -.95))),
    (.0, (.80, .858, .85, .87, .842), (.13, .23, .45, .73, .87), ((.79, .905, -.02), (.55, 1.215, .08), (.31, 1.26, -.02), (0, 1.272, -.05))),
    (.42, (.80, .862, .857, .878, .85), (.13, .23, .46, .745, .885), ((.795, .92, .42), (.555, 1.245, .44), (.32, 1.287, .42), (0, 1.298, .42))),
    (.86, (.80, .875, .882, .895, .868), (.13, .24, .48, .77, .90), ((.80, .935, .86), (.54, 1.185, .84), (.32, 1.235, .86), (0, 1.248, .87))),
    (1.26, (.80, .885, .90, .905, .872), (.14, .26, .50, .785, .91), ((.805, .945, 1.25), (.525, 1.06, 1.24), (.32, 1.115, 1.28), (0, 1.128, 1.29))),
    (1.66, (.79, .875, .897, .893, .85), (.17, .29, .51, .765, .88), ((.775, .93, 1.66), (.55, .955, 1.67), (.32, .98, 1.72), (0, .99, 1.74))),
    (1.93, (.77, .85, .872, .862, .815), (.20, .32, .52, .73, .835), ((.745, .875, 1.93), (.56, .885, 1.97), (.31, .89, 2.01), (0, .893, 2.02))),
    (2.08, (.735, .815, .84, .83, .78), (.24, .35, .53, .69, .785), ((.70, .82, 2.12), (.54, .825, 2.18), (.29, .83, 2.215), (0, .83, 2.22))))

# Par silhouette : cage, rang où finit le toit, hauteurs des boucliers, repères de hauteur, puis tout ce qui suit la cabine.
# `inner` : passage de l'habitacle de la Karité à celui-ci (y = a·y + b ; z = c·z + d).
FAMILIES = {
    'tendue': SimpleNamespace(rows=TENDUE, end=7, face=(.13, .22, .34, .47), back=(.27, .37, .52, .74), heights=(0, .11, .80, 1.15),
        glass=[(-.70, .862), (-.42, .945), (-.16, 1.03), (.02, 1.06), (.26, 1.063), (.46, 1.03), (.60, .972), (.52, .93), (.2, .876)],
        door=[(-.80, .17), (-.815, .42), (-.80, .79), (-.45, .938), (-.16, 1.04), (.02, 1.071), (.30, 1.076), (.40, .95), (.45, .70), (.40, .40), (.30, .17)],
        screen=[(.585, .868), (.45, 1.05), (.24, 1.09), (-.24, 1.09), (-.45, 1.05), (-.585, .868), (-.3, .85), (.3, .85)],
        rear=[(.42, .935), (.38, 1.02), (.22, 1.055), (-.22, 1.055), (-.38, 1.02), (-.42, .935), (-.2, .93), (.2, .93)],
        folds=[(1, 3, 8, 1), (3, 0, 11, 1), (5, 0, 4, .55), (5, 8, 11, .8)], cross=[(11, 3, 8, 1)],
        header=-.08, rear_from=.62, pillar=.36, hinge=-.78, sill=.865, lining=(.88, .62), inner=(.80, -.04, .94, -.17), wall=.47, mirror=(-.03, -.175, -.10),
        post=[(.80, .14), (.812, .42), (.80, .78), (.66, .95), (.50, 1.05)], post_z=.39, floor=.135, hood=-1.15, lid=1.36, wiper=(.855, -1.03)),
    'goutte': SimpleNamespace(rows=GOUTTE, end=7, face=(.14, .23, .35, .48), back=(.29, .39, .53, .73), heights=(0, .11, .80, 1.19),
        glass=[(-.77, .862), (-.52, .955), (-.28, 1.03), (-.06, 1.065), (.18, 1.068), (.40, 1.03), (.53, .96), (.44, .905), (.1, .848)],
        door=[(-.86, .17), (-.875, .40), (-.86, .78), (-.55, .945), (-.28, 1.042), (-.06, 1.077), (.22, 1.082), (.33, .95), (.40, .70), (.36, .40), (.26, .17)],
        screen=[(.575, .895), (.44, 1.06), (.24, 1.125), (-.24, 1.125), (-.44, 1.06), (-.575, .895), (-.3, .93), (.3, .93)],
        rear=[(.40, .97), (.36, 1.045), (.20, 1.085), (-.20, 1.085), (-.36, 1.045), (-.40, .97), (-.2, .965), (.2, .965)],
        folds=[(1, 3, 8, 1), (3, 6, 11, .6), (3, 0, 3, .5)], cross=[(11, 3, 8, 1)],
        header=-.20, rear_from=.56, pillar=.28, hinge=-.84, sill=.85, lining=(.87, .56), inner=(.83, -.045, .92, -.23), wall=.40, mirror=(-.045, -.20, -.18),
        post=[(.79, .14), (.80, .42), (.79, .76), (.60, .95), (.44, 1.04)], post_z=.31, floor=.135, hood=-1.27, lid=1.36, wiper=(.94, -1.12)),
    'coin': SimpleNamespace(rows=COIN, end=7, face=(.12, .20, .31, .405), back=(.34, .42, .54, .77), heights=(0, .11, .80, 1.12),
        glass=[(-.74, .858), (-.30, 1.02), (-.1, 1.045), (.14, 1.05), (.36, 1.022), (.50, .965), (.40, .92), (.1, .872)],
        door=[(-.86, .17), (-.87, .42), (-.85, .80), (-.32, 1.033), (-.1, 1.056), (.2, 1.062), (.32, .95), (.42, .72), (.34, .40), (.22, .17)],
        screen=[(.572, .878), (.455, 1.035), (.24, 1.063), (-.24, 1.063), (-.455, 1.035), (-.572, .878), (-.3, .828), (.3, .828)],
        rear=[(.42, .945), (.38, 1.0), (.22, 1.035), (-.22, 1.035), (-.38, 1.0), (-.42, .945), (-.2, .945), (.2, .945)],
        folds=[(0, 0, 11, 1), (1, 0, 11, 1), (2, 3, 8, .7), (3, 0, 11, 1), (4, 0, 11, .8), (5, 0, 11, 1), (6, 0, 11, 1), (7, 0, 4, .7)], cross=[(0, 3, 8, 1), (4, 5, 8, 1), (5, 5, 8, .7), (7, 5, 8, 1), (11, 0, 8, 1), (2, 3, 6, .6), (8, 1, 5, .7)],
        header=-.22, rear_from=.52, pillar=.26, hinge=-.84, sill=.86, lining=(.875, .52), inner=(.785, -.04, .93, -.22), wall=.40, mirror=(-.03, -.19, -.17),
        post=[(.80, .14), (.812, .42), (.80, .78), (.66, .95), (.49, 1.04)], post_z=.29, floor=.135, hood=-1.24, lid=1.36, wiper=(.835, -1.12)),
    'gt': SimpleNamespace(rows=GT, end=7, face=(.16, .28, .44, .61), back=(.24, .35, .55, .77), heights=(0, .13, .88, 1.28),
        glass=[(-.42, .925), (-.14, 1.065), (.16, 1.165), (.38, 1.192), (.72, 1.19), (1.0, 1.13), (1.20, 1.035), (1.10, .975), (.6, .94)],
        door=[(-.48, .20), (-.50, .50), (-.48, .86), (-.14, 1.045), (.16, 1.17), (.38, 1.203), (.77, 1.202), (.80, 1.0), (.83, .78), (.79, .45), (.68, .20)],
        screen=[(.62, .965), (.49, 1.19), (.24, 1.218), (-.24, 1.218), (-.49, 1.19), (-.62, .965), (-.3, .978), (.3, .978)],
        rear=[(.50, 1.045), (.44, 1.15), (.22, 1.185), (-.22, 1.185), (-.44, 1.15), (-.50, 1.045), (-.2, 1.055), (.2, 1.055)],
        folds=[(1, 3, 8, 1), (3, 0, 11, 1), (5, 0, 4, .5)], cross=[(11, 4, 8, 1)],
        header=.26, rear_from=.95, pillar=.79, hinge=-.46, sill=.915, lining=(.945, 1.45), inner=(.94, -.045, 1., .20), wall=None, mirror=(0, -.09, .22),
        post=[(.80, .17), (.812, .50), (.805, .85), (.68, 1.02), (.52, 1.165)], post_z=.80, floor=.155, hood=-.85, lid=1.72, wiper=(.975, -.68)),
    'arriere': SimpleNamespace(rows=ARRIERE, end=7, face=(.16, .28, .44, .59), back=(.24, .35, .52, .68), heights=(0, .13, .88, 1.30),
        glass=[(-.60, .93), (-.31, 1.07), (-.01, 1.175), (.22, 1.208), (.56, 1.208), (.84, 1.14), (1.03, 1.035), (.95, .975), (.45, .945)],
        door=[(-.65, .20), (-.665, .50), (-.645, .87), (-.31, 1.05), (-.01, 1.18), (.22, 1.219), (.60, 1.22), (.63, 1.0), (.66, .78), (.61, .45), (.50, .20)],
        screen=[(.62, .97), (.50, 1.20), (.24, 1.235), (-.24, 1.235), (-.50, 1.20), (-.62, .97), (-.3, .982), (.3, .982)],
        rear=[(.51, 1.04), (.45, 1.155), (.22, 1.20), (-.22, 1.20), (-.45, 1.155), (-.51, 1.04), (-.2, 1.06), (.2, 1.06)],
        folds=[(1, 3, 8, 1), (3, 0, 3, .7), (3, 5, 11, 1), (5, 0, 4, .5)], cross=[(11, 4, 8, .6)],
        header=.10, rear_from=.85, pillar=.61, hinge=-.625, sill=.92, lining=(.95, 1.30), inner=(.95, -.045, 1., .03), wall=None, mirror=(0, -.08, .05),
        post=[(.80, .17), (.812, .50), (.805, .85), (.68, 1.03), (.53, 1.18)], post_z=.62, floor=.155, hood=-1.12, lid=1.45, wiper=(.98, -.86)),
}

# Silhouette à quatre portes qui remplace la cage de la Karité et ses contours.
BOXES = {
    'cube': SimpleNamespace(rows=CAISSE, end=10, low=(.21, .34, .55, .74), high=(.25, .37, .58, .82),
        face=[(.60, -2.225), (.48, -2.245), (.26, -2.255), (0, -2.257)], back=[(.60, 2.235), (.50, 2.25), (.27, 2.258), (0, 2.26)],
        glass=[(-.60, 1.045), (-.46, 1.36), (-.40, 1.385), (.5, 1.387), (1.2, 1.385), (1.83, 1.375), (1.88, 1.33), (1.89, 1.05), (.6, 1.035)],
        door=[(-.665, .285), (-.665, 1.0), (-.51, 1.385), (-.46, 1.402), (.40, 1.404), (.402, .285)],
        rear_door=[(.408, .285), (.412, 1.404), (1.12, 1.404), (1.135, 1.0), (1.08, .80), (.98, .62), (.90, .285)],
        screen=[(.70, 1.06), (.68, 1.385), (.3, 1.425), (-.3, 1.425), (-.68, 1.385), (-.70, 1.06), (-.3, 1.068), (.3, 1.068)],
        rear=[(.585, 1.08), (.575, 1.35), (.3, 1.385), (-.3, 1.385), (-.575, 1.35), (-.585, 1.08), (-.3, 1.075), (.3, 1.075)],
        folds=[(0, 0, 11, 1), (1, 0, 11, .8), (3, 0, 11, 1), (4, 0, 11, .6), (5, 0, 11, .75), (6, 4, 10, .9), (6, 0, 4, .5)],
        cross=[(0, 0, 8, .8), (4, 5, 8, 1), (5, 5, 8, .9), (10, 0, 8, .85), (11, 0, 8, .7)]),
}

# Phares, feux, calandres et jantes propres à ces modèles : mêmes conventions que `voiture.py`.
LAMPS = {
    'lame': ([(.50, .535), (.50, .565), (.74, .635), (.98, .715), (1.12, .745), (1.06, .68), (.90, .60), (.70, .54)], (.572, .33), [(.68, .578, .024), (.78, .607, .024), (.88, .64, .022)]),
    'eclair': ([(.50, .425), (.54, .455), (.84, .54), (1.12, .615), (1.34, .675), (1.26, .61), (1.02, .515), (.74, .435)], (.49, .30), [(.74, .468, .016), (.85, .497, .016), (.96, .528, .015)]),
    'larme': ([(.52, .47), (.54, .54), (.68, .605), (.88, .655), (1.02, .668), (1.00, .60), (.84, .50), (.66, .455)], (.535, .25), [(.64, .515, .03), (.755, .55, .026)]),
    'bille': ([(.655 + .105 * math.cos(a), .725 + .088 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)], (.775, 0), [(.655, .71, .048)]),
    'amande_gt': ([(.50, .60), (.50, .655), (.74, .715), (1.02, .775), (1.22, .80), (1.12, .725), (.92, .645), (.70, .60)], (.665, .16), [(.64, .635, .028), (.75, .662, .028)]),
    'bandeau': ([(.52, .70), (.52, .80), (.70, .81), (.96, .81), (1.02, .79), (1.0, .715), (.90, .695), (.70, .69)], (.785, 0), [(.60, .738, .026), (.69, .738, .026)]),
    'rond': ([(.645 + .115 * math.cos(a), .70 + .115 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)], (9, 0), [(.645, .70, .080)]),
    'quatre': ([(.42, .67), (.40, .75), (.50, .80), (.76, .825), (.96, .81), (1.0, .74), (.90, .66), (.62, .64)], (.86, 0), [(.51, .725, .045), (.70, .732, .062)]),
}
# Dessinés de face, et non déroulés autour de l'aile.
FRONTAL = ('bille', 'rond')
TAILS = {
    'jumeaux': [(.44, .655), (.42, .73), (.50, .785), (.70, .80), (.88, .785), (.95, .72), (.88, .65), (.62, .63)],
    'fleche': [(.40, .69), (.40, .755), (.70, .80), (1.02, .81), (.97, .74), (.86, .625), (.76, .615), (.70, .675)],
    'croissant': [(.50, .60), (.62, .76), (.80, .82), (1.10, .82), (1.00, .79), (.84, .74), (.74, .64), (.66, .54)],
    'ruban': [(-.2, .745), (-.2, .775), (.50, .785), (1.05, .80), (1.16, .775), (.98, .72), (.70, .715), (.50, .74)],
    'virgule': [(.46, .775), (.47, .82), (.74, .85), (1.10, .86), (1.02, .80), (.88, .70), (.78, .67), (.70, .76)],
    'colonne': [(.655, .56), (.645, .92), (.70, .955), (.80, .96), (.88, .93), (.89, .60), (.83, .55), (.72, .54)],
    'ovale': [(.52, .74), (.50, .84), (.60, .91), (.86, .92), (1.08, .90), (1.10, .82), (.98, .74), (.72, .71)],
    'bloc': [(.66, .60), (.66, .86), (.71, .875), (.86, .875), (.89, .85), (.89, .62), (.85, .59), (.72, .585)],
}
GRILLES = {
    'gueule': ([(.36, .16), (.44, .30), (.34, .37), (.15, .385), (-.15, .385), (-.34, .37), (-.44, .30), (-.36, .16)], 'x', 4),
    'becs': ([(.30, .15), (.34, .22), (.22, .27), (.10, .275), (-.10, .275), (-.22, .27), (-.34, .22), (-.30, .15)], 'x', 2),
    'levre': ([(.40, .15), (.46, .20), (.30, .245), (.1, .255), (-.1, .255), (-.30, .245), (-.46, .20), (-.40, .15)], 'x', 2),
    'accent': ([(.40, .20), (.52, .31), (.50, .37), (.2, .39), (-.2, .39), (-.50, .37), (-.52, .31), (-.40, .20)], 'x', 3),
    'cloche': ([(.42, .24), (.56, .36), (.50, .50), (.24, .60), (-.24, .60), (-.50, .50), (-.56, .36), (-.42, .24)], 'y', 13),
    'portail': ([(.40, .42), (.41, .74), (.34, .82), (.16, .85), (-.16, .85), (-.34, .82), (-.41, .74), (-.40, .42)], 'y', 15),
    'tamis': ([(.34, .40), (.39, .58), (.33, .77), (.18, .80), (-.18, .80), (-.33, .77), (-.39, .58), (-.34, .40)], 'xy', 9),
    'persienne': ([(.42, .56), (.43, .80), (.30, .82), (.1, .825), (-.1, .825), (-.30, .82), (-.43, .80), (-.42, .56)], 'x', 3),
}
RIMS = {'etoile': (True, 5, (.017, .013, .011, .016)), 'mono': (False, 5, (.040, .030, .024, .046)), 'helice': (False, 9, (.018, .017, .017, .026), .34),
        'fourche': (True, 6, (.013, .011, .010, .018)), 'cinq_fer': (False, 5, (.036, .040, .042, .040)), 'persan': (True, 10, (.009, .009, .009, .012)),
        'soleil': (False, 20, (.008, .009, .011, .014)), 'bloc': (True, 5, (.024, .022, .020, .024))}
# Prises d'air du bouclier avant (abscisse déroulée, y), du flanc (z, y) et grille arrière (x, y).
INTAKES = {
    'becs': [(.42, .16), (.50, .34), (.62, .42), (.94, .40), (.98, .34), (.90, .22), (.74, .155), (.55, .145)],
    'levre': [(.56, .155), (.56, .27), (.68, .34), (.90, .36), (1.02, .31), (.94, .20), (.80, .15), (.66, .145)],
    'larme': [(.50, .15), (.53, .29), (.64, .37), (.82, .39), (.92, .34), (.88, .23), (.76, .16), (.62, .14)],
    'crocs': [(.36, .14), (.50, .30), (.70, .385), (1.02, .395), (.96, .27), (.82, .14)],
    'accent': [(.62, .20), (.66, .32), (.76, .37), (.90, .37), (.98, .32), (.92, .23), (.82, .195), (.72, .19)],
}
SCOOPS = {
    'ouie': [(.50, .42), (.56, .62), (.68, .76), (.88, .80), (.91, .70), (.87, .54), (.76, .40), (.60, .35)],
    'coin': [(.48, .25), (.60, .60), (.80, .855), (.95, .87), (.90, .66), (.90, .42), (.80, .23)],
    'virgule': [(.45, .44), (.43, .62), (.56, .75), (.78, .835), (.94, .84), (.97, .74), (.91, .56), (.80, .43), (.60, .38)],
    'branchie': [(-.86, .52), (-.84, .68), (-.76, .73), (-.60, .735), (-.57, .70), (-.62, .56), (-.68, .49), (-.78, .48)],
}
VENTS = {
    'nid': [(.60, .36), (.62, .56), (.44, .60), (.2, .60), (-.2, .60), (-.44, .60), (-.62, .56), (-.60, .36)],
    'large': [(.70, .34), (.66, .60), (.40, .70), (.2, .70), (-.2, .70), (-.40, .70), (-.66, .60), (-.70, .34)],
    'fente': [(.52, .655), (.52, .70), (.3, .705), (.1, .705), (-.1, .705), (-.3, .705), (-.52, .70), (-.52, .655)],
}


# Ouïes du capot avant, vues de dessus (x, z).
NOSTRILS = {
    'narines': [(.06, -1.56), (.08, -1.42), (.18, -1.33), (.32, -1.30), (.34, -1.36), (.26, -1.43), (.18, -1.52), (.11, -1.58)],
}


# ---------------------------------------------------------------- retouches de la cage, d'un modèle à l'autre

def waist(x, y, z):
    """Hanches : la taille se pince à la porte."""
    if .35 < y < .8 and -.2 < z < .75:
        x -= .018
    return x, y, z


SCULPTS = {'hanches': waist}


# ---------------------------------------------------------------- arêtes

# Bas de caisse, ligne d'épaule, bords du capot et de la malle, sur les modèles sans plis à eux.
FOLDS = [(1, 3, 9, 1), (3, 0, 11, 1), (5, 0, 4, .8), (5, 9, 11, .6)]
CROSS = [(11, 3, 8, 1), (0, 4, 8, .6)]


def fold(crease, index):
    """Lignes de caractère : (ligne, du rang, au rang, force), puis les plis en travers (rang, de la ligne, à la ligne, force)."""
    F = FAMILIES.get(V.P.family) or BOXES.get(V.P.family)
    for k, a, b, force in F.folds if F else FOLDS:
        for i in range(a, b):
            crease(index[i, k], index[i + 1, k], force)
    for i, a, b, force in F.cross if F else CROSS:
        for k in range(a, b):
            crease(index[i, k], index[i, k + 1], force)


def crisp(s, base):
    """Éclairage net : de part et d'autre d'un pli franc, chaque face garde son côté. Le reste demeure lisse."""
    # Éventails de `base` : autour d'un sommet, les faces reliées sans passer par un pli partagent une normale.
    face = np.cross(base.v[base.t[:, 1]] - base.v[base.t[:, 0]], base.v[base.t[:, 2]] - base.v[base.t[:, 0]])
    around, edges = {}, {}
    for f, tri in enumerate(base.t):
        for a in tri:
            around.setdefault(a, []).append(f)
        for a, b in ((tri[0], tri[1]), (tri[1], tri[2]), (tri[2], tri[0])):
            edges.setdefault((min(a, b), max(a, b)), []).append(f)
    corner = base.n[base.t].copy()
    touched = {a for e in base.sharp for a in e}
    for a in touched & set(around):
        left = set(around[a])
        while left:
            group, queue = set(), [left.pop()]
            while queue:
                f = queue.pop()
                group.add(f)
                for b in base.t[f]:
                    e = (min(a, b), max(a, b))
                    if b != a and e not in base.sharp:
                        for g in edges[e]:
                            if g in left:
                                left.discard(g)
                                queue.append(g)
            n = face[list(group)].sum(0)
            n /= max(np.linalg.norm(n), 1e-12)
            if (n * base.n[a]).sum() < 0:
                n = -n
            for f in group:
                if base.v[a][0] < 1e-6:
                    n = n * (0, 1, 1) / max(np.linalg.norm(n * (0, 1, 1)), 1e-9)
                corner[f][base.t[f] == a] = n
    # Chaque petit triangle découpé reprend la normale du grand triangle où il se trouve.
    first, u, w = base.v[base.t[:, 0]], base.v[base.t[:, 1]] - base.v[base.t[:, 0]], base.v[base.t[:, 2]] - base.v[base.t[:, 0]]
    uu, uw, ww = (u * u).sum(1), (u * w).sum(1), (w * w).sum(1)
    det = np.maximum(uu * ww - uw * uw, 1e-14)
    flat_n = face / np.maximum(np.linalg.norm(face, axis=1), 1e-12)[:, None]
    result = np.zeros((len(s.t), 3, 3))
    for i, tri in enumerate(s.t):
        middle = s.v[tri].mean(0) - first
        pu, pw = (middle * u).sum(1), (middle * w).sum(1)
        b, c = (ww * pu - uw * pw) / det, (uu * pw - uw * pu) / det
        off = np.maximum.reduce([-b, -c, b + c - 1, np.zeros(len(b))]) + 8 * np.abs((middle * flat_n).sum(1))
        f = off.argmin()
        p = s.v[tri] - first[f]
        pu, pw = p @ u[f], p @ w[f]
        b, c = np.clip((ww[f] * pu - uw[f] * pw) / det[f], 0, 1), np.clip((uu[f] * pw - uw[f] * pu) / det[f], 0, 1)
        n = (1 - b - c)[:, None] * corner[f][0] + b[:, None] * corner[f][1] + c[:, None] * corner[f][2]
        result[i] = n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
    # Sommets communs regroupés tant que leurs normales s'accordent.
    seen, v, n, count, t = {}, [], [], [], []
    for i, tri in enumerate(s.t):
        out = []
        for a, normal in zip(tri, result[i]):
            for k in seen.setdefault(a, []):
                if (n[k] / count[k]) @ normal > .985:
                    n[k] = n[k] + normal
                    count[k] += 1
                    break
            else:
                k = len(v)
                seen[a].append(k)
                v.append(s.v[a])
                n.append(normal)
                count.append(1)
            out.append(k)
        t.append(out)
    n = np.array(n)
    s.v, s.n, s.t = np.array(v), n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None], np.array(t)
    s.fixed = np.ones(len(v), bool)
    welded(s)


# ---------------------------------------------------------------- découpes d'un coupé

def thinned(s, ratio=.15):
    """Fond noir d'une prise d'air : peu de triangles suffisent."""
    if len(s.t) < 40:
        return s
    data = bpy.data.meshes.new('fond')
    data.from_pydata(s.v.tolist(), [], s.t.tolist())
    item = bpy.data.objects.new('fond', data)
    bpy.context.scene.collection.objects.link(item)
    item.modifiers.new('leger', 'DECIMATE').ratio = ratio
    out = item.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out.calc_loop_triangles()
    v, t = np.array([p.co[:] for p in out.vertices]), np.array([p.vertices[:] for p in out.loop_triangles])
    bpy.data.objects.remove(item)
    n = normals(v, t)
    return Skin(v, n if (n.sum(0) * s.n.sum(0)).sum() > 0 else -n, t)


def relief(whole, points, ahead, make=False):
    """Profondeur lissée de la face avant ou arrière : une surface du second degré, sans les à-coups des mailles."""
    p = np.asarray(points, float)
    v = whole.v
    low, high = p.min(0), p.max(0)
    side = (v[:, 2] < 0) == ahead
    end = np.abs(v[:, 2]) > 1.75
    box = side & end & (np.abs(whole.n[:, 2]) > .5) & (v[:, 0] < np.abs(p[:, 0]).max() + .10) & (v[:, 1] > low[1] - .07) & (v[:, 1] < high[1] + .07)
    base = lambda x, y: np.stack([np.ones(len(x)), y, y * y, y ** 3, x * x, x ** 4, x * x * y], 1)
    k = np.linalg.lstsq(base(v[box, 0], v[box, 1]), v[box, 2], rcond=1e-6)[0]
    find = lambda q: base(np.asarray(q, float)[:, 0], np.asarray(q, float)[:, 1]) @ k
    return find if make else find(p)


def arch_lining(s, axle, center, depth, top):
    """Passage de roue tendu depuis le bord même de la tôle : aucun jour autour des grandes roues."""
    edges = {}
    for a, b, c in s.t if s.weld is None else s.weld[s.t]:
        for e in ((a, b), (b, c), (c, a)):
            edges[tuple(sorted(e))] = edges.get(tuple(sorted(e)), 0) + 1
    real = V.SHAPE(s.v)
    on_arch = np.abs(np.hypot(real[:, 2] - axle, real[:, 1] - V.P.wheel) - V.P.wheel - .047) < .03
    v, n, t = [(depth, center[1] * .8, center[2])], [(1., 0, 0)], []
    for (a, b), count in edges.items():
        if count > 1 or not (on_arch[a] and on_arch[b]) or s.v[a][0] < .5:
            continue
        k = len(v)
        for i in (a, b):
            x, y, z = s.v[i]
            way = np.array([0, center[1] - y, center[2] - z])
            way /= np.linalg.norm(way)
            # Resserré vers le fond : passe devant la tranche et la garniture de la porte.
            # Une aile basse se creuse vers le capot : la garniture passe dessous.
            skin = min(s.whole.top(k, z) for k in (depth, .68, .74)) - .06 if y > center[1] + .2 else 9
            v += [(x, y, z), (depth, min(y + way[1] * .03, top, skin), z + way[2] * .03)]
            n += [way, way]
        t += [(k, k + 2, k + 3), (k, k + 3, k + 1)]
    # Joue intérieure : un éventail sur les mêmes points.
    for k in range(1, len(v), 4):
        a = len(v)
        v += [v[k + 1], v[k + 3]]
        n += [(1., 0, 0)] * 2
        t.append((0, a, a + 1))
    return Skin(v, n, t)


def finer(s, contour, u, keep, gap=(.17, .06), flat=False, high=lambda x, y, z: y, least=1):
    """Resserre les mailles autour d'un feu : un trait fin sur de grands triangles sort en dents de scie."""
    if V.DETAIL < least:
        return
    if V.DETAIL < 2 and not flat:
        gap = gap[0] * 2.2, gap[1] * 2.2
    a, b = contour.min(0) - .02, contour.max(0) + .02
    if flat:  # contour dessiné de dessus : toutes les hauteurs
        a, b = np.array([a[0], .4]), np.array([b[0], 1.])
    s.cut(lambda x, y, z: np.maximum.reduce([np.abs(u(x, z) - (a[0] + b[0]) / 2) - (b[0] - a[0]) / 2, np.abs(high(x, y, z) - (a[1] + b[1]) / 2) - (b[1] - a[1]) / 2, keep(x, y, z)]), 'pres', ['corps'])
    for k in np.linspace(a[1], b[1], 2 + math.ceil((b[1] - a[1]) / gap[1]))[1:-1]:
        s.cut(lambda x, y, z: high(x, y, z) - k, None, ['pres'])
    for k in np.linspace(a[0], b[0], 2 + math.ceil((b[0] - a[0]) / gap[0]))[1:-1]:
        s.cut(lambda x, y, z: u(x, z) - k, None, ['pres'])
    for k in np.linspace(contour[:, 1].min(), contour[:, 1].max(), 6)[1:-1] if flat else ():
        s.cut(lambda x, y, z: z - k, None, ['pres'])
    s.tag[s.tag == 'pres'] = 'corps'


def lamp_edge(x, y, z):
    """Le phare reste sur l'aile : passé le museau, il ne déborde pas sur le capot."""
    return np.maximum(z + 1.45, .60 - .22 * np.clip((-1.9 - z) / .25, 0, 1) - x)


def corner(a, b, r=.06):
    """Intersection de deux demi-espaces, à l'angle arrondi : pas d'éclat au coin d'un capot."""
    return np.minimum(np.maximum(a, b) + r, 0) + np.hypot(np.maximum(a + r, 0), np.maximum(b + r, 0)) - r


def weave(s, x0, z0, r=.11):
    """Resserre les mailles au coin d'un capot, vu de dessus, pour que le trait tourne sans se rompre."""
    if V.DETAIL < 2:
        return
    s.cut(lambda x, y, z: np.maximum.reduce([np.abs(x - x0) - r, np.abs(z - z0) - r, .5 - y]), 'pres', ['corps'])
    for k in (-.04, .03):
        s.cut(lambda x, y, z: x - x0 - k, None, ['pres'])
        s.cut(lambda x, y, z: z - z0 - k, None, ['pres'])
    s.tag[s.tag == 'pres'] = 'corps'


def carve(s, arch):
    P, F, side, limited = V.P, FAMILIES[V.P.family], V.side, V.limited
    for z in V.SHAPE.axles:
        s.cut(lambda x, y, zz, z=z: np.maximum(arch(x, y, zz, z), .66 + .11 * np.clip((y - .58) / .08, 0, 1) - x), 'passage')
    s.drop('passage')
    flat_x, flat_y = lambda x, y, z: x, lambda x, y, z: y
    s.cut(side(V.GLASS), 'vitre')
    s.cut(limited(V.SCREEN, flat_x, flat_y, lambda x, y, z: z - F.header), 'parebrise')
    s.cut(limited(V.REAR_SCREEN, flat_x, flat_y, lambda x, y, z: F.rear_from - z), 'lunette')
    finer(s, V.LAMP, V.lamp_u, lamp_edge, high=V.lamp_v)
    finer(s, V.TAIL, V.rear_u, lambda x, y, z: 1.75 - z, (.17, .06) if P.corner else (.26, .11), least=0 if P.family == 'goutte' else 1)
    s.cut(limited(V.LAMP, lambda x, y, z: V.lamp_u(x, z), V.lamp_v, lamp_edge), 'phare')
    s.cut(limited(V.TAIL, lambda x, y, z: V.rear_u(x, z), flat_y, lambda x, y, z: 1.75 - z), 'cerne')
    s.cut(lambda x, y, z: inside(V.TAIL, V.rear_u(x, z), y) + P.tail_edge, 'feu', ['cerne'])
    s.cut(lambda x, y, z: inside(V.TAIL, V.rear_u(x, z), y) + P.tail_edge + P.tail_ring, 'cerne', ['feu'])
    s.cut(limited(V.GRILLE, flat_x, flat_y, lambda x, y, z: z + 1.9), 'calandre')
    if P.intake:
        contour = rounded(INTAKES[P.intake], P.corner)
        s.cut(limited(contour, lambda x, y, z: V.front_u(x, z), flat_y, lambda x, y, z: z + 1.75), 'prise', ['corps'])
    if P.scoop:
        contour = rounded(SCOOPS[P.scoop], P.corner)
        if P.corner:  # une ouïe à arêtes droites se découpe bien sur les grandes mailles
            finer(s, contour, lambda x, z: z, lambda x, y, z: .5 - x, (.14, .12))
        s.cut(side(contour), 'ouie', ['corps'])
    if P.vent:
        s.cut(limited(rounded(VENTS[P.vent], P.corner), flat_x, flat_y, lambda x, y, z: 1.9 - z), 'aeration', ['corps'])
    if P.nostril:
        contour = rounded(NOSTRILS[P.nostril], 2)
        finer(s, contour, lambda x, z: x, lambda x, y, z: np.maximum(np.maximum(contour[:, 1].min() - .02 - z, z - contour[:, 1].max() - .02), .5 - y), (.12, 9), True)
        s.cut(lambda x, y, z: np.maximum(inside(contour, x, z), .5 - y), 'narine', ['corps'])
    if P.canopy:
        s.cut(lambda x, y, z: np.maximum.reduce([F.heights[2] + .085 + .10 * np.clip(z - .1, 0, 1) - y, z - F.rear_from - .02, -.97 - z]), 'bulle', ['corps'])
    low = F.floor
    s.cut(lambda x, y, z: y - np.interp(z, (-2.0, -1.8, 1.7, 2.05), (low + .02, low + .055, low + .055, low + .20)), 'bas', ['corps'])
    door = side(V.FRONT_DOOR)
    s.cut(lambda *p: door(*p) - V.GAP, 'joint', ['corps', 'bas', 'ouie'])
    s.cut(lambda *p: door(*p) + V.GAP, 'porte_avant', ['joint'])
    s.cut(door, 'vitre_avant', ['vitre'])
    # Un triangle dont les trois sommets touchent la ligne resterait joint alors qu'il est en pleine porte.
    middle = door(*s.v[s.t].mean(1).T)
    s.tag[(s.tag == 'joint') & (middle < -2 * V.GAP)] = 'porte_avant'
    # Capot avant, puis capot moteur ou coffre.
    hood = lambda x, y, z: np.maximum.reduce([corner(corner(x - (.60 + .05 * (z + 1.5)), z - F.hood + .5 * x ** 2), -2.10 + .5 * np.maximum(0, x - .1) ** 2 - z), .40 - y])
    turn = F.hood - .5 * .57 ** 2
    weave(s, .57, turn)
    s.band(hood, V.GAP, 'joint', ['corps'])
    lid = lambda x, y, z: np.maximum.reduce([corner(x - .60, F.lid - .15 * x ** 2 - z), z - 2.12, F.heights[2] - .06 - y])
    weave(s, .60, F.lid - .05)
    s.band(lid, V.GAP, 'joint', ['corps'])
    s.lid = lid
    middle = s.v[s.t].mean(1).T
    s.tag[(s.tag == 'joint') & (np.minimum.reduce([np.abs(f(*middle)) for f in (door, hood, lid)]) > 3 * V.GAP)] = 'corps'
    s.cut(lambda x, y, z: np.maximum(np.hypot(z - 1.12, y - F.heights[2] - .03) - .055, .5 - x), 'trappe', ['corps'])


def fittings(car, s):
    """Tout ce qui se pose sur un coupé : prises d'air, plaques, aileron, diffuseur, échappements."""
    P, F = V.P, FAMILIES[V.P.family]
    for zone, by in (('prise', (-.03, 0, .09)), ('ouie', (-.15, 0, .10) if P.scoop == 'virgule' else (-.085, 0, .05)), ('aeration', (0, 0, -.05)), ('narine', (0, -.045, .02))):
        hole = s.take(zone)
        if len(hole.t):
            deep = hole.moved(by)
            car.add('caisse', 'noir', thinned(deep), hole.rim(deep))
    whole = s.whole
    car.add('caisse', 'brillant', s.take('cerne'), s.take('bulle'))
    fine = V.DETAIL > 1
    if P.vent and V.DETAIL:
        contour = rounded(VENTS[P.vent], P.corner)
        grid = np.linspace(-.72, .72, 73)
        low, high = contour[:, 1].min(), contour[:, 1].max()
        back = relief(whole, np.concatenate([contour, contour[:, :1]], 1), False, True)
        for y in np.arange(low + .035, high - .01, .042):
            inner = grid[inside(contour, grid, np.full(73, y)) < -.01]
            if len(inner):
                car.add('caisse', 'jante_creux', tube([(x, y, back([(x, y)])[0] - .016) for x in np.linspace(inner[0], inner[-1], 7)], .007, 3), both=False)
    if P.intake and V.DETAIL:
        # Une lame de carrosserie en travers de chaque prise d'air.
        contour = rounded(INTAKES[P.intake], P.corner)
        height = contour[:, 1].mean() - .005
        path = [(x, height + .06 * (x - .6), whole.at(x, height, True) + .012) for x in np.linspace(.50 if P.intake == 'becs' else .60, .80, 7)]
        car.add('caisse', 'brillant', blade(path, .055, .012))
    if P.scoop and P.scoop != 'branchie' and V.DETAIL:
        near = lambda z, y: whole.v[np.argmin((whole.v[:, 2] - z) ** 2 + (whole.v[:, 1] - y) ** 2 + 9 * (whole.v[:, 0] < .6)), 0]
        for y in (.60, .68):
            car.add('caisse', 'brillant', cushion((near(.74, y) - .05, y, .75), (.05, .010, .16), 0, 0))
    # Plaques, emblèmes et nom.
    front, rear = whole.at(0, P.plate_y[0], True), whole.at(0, P.plate_y[1], False)
    plate = lambda: cushion((0, 0, 0), (.44, .095, .010), 0, -1, .96)
    car.add('caisse', 'plaque', V.turned_front(plate()).moved((0, P.plate_y[0], front - .010)), plate().moved((0, P.plate_y[1], rear + .012)), both=False)
    if V.DETAIL:
        text = V.words(P.plate, .054, .38).moved((0, 0, .0075))
        car.add('caisse', 'encre', V.turned_front(text).moved((0, P.plate_y[0], front - .010)), text.moved((0, P.plate_y[1], rear + .012)), both=False)
    badge = V.emblem(.042, .004)
    near = np.argsort(whole.v[:, 0] + 3 * np.abs(whole.v[:, 1] - P.badge) + 9 * (whole.v[:, 2] > -1.4))[0]
    lean = math.atan2(whole.n[near][1], -whole.n[near][2])
    c, d = math.cos(-lean), math.sin(-lean)
    tip = np.array([[1, 0, 0], [0, c, -d], [0, d, c]])
    front_badge = V.turned_front(badge)
    car.add('caisse', 'chrome', Skin(front_badge.v @ tip.T + whole.v[near] * (0, 1, 1) + whole.n[near] * .004, front_badge.n @ tip.T, front_badge.t), both=False)
    if fine:
        for label, height, x, y in ((P.name.upper(), .040, P.name_x, P.name_y), (P.brand.upper(), .046, -P.name_x, P.name_y)):
            letters = V.words(label, height, P.name_wide).moved((x, y, 0))
            letters.v[:, 2] = relief(whole, letters.v, False) + .004
            car.add('caisse', 'lettrage', letters, both=False)
        xs = np.linspace(.42, -.40, 7)
        zs = F.hood + .12 + .55 * xs * xs
        ys = np.polyval(np.polyfit(xs, [crest(s, abs(x), z) for x, z in zip(xs, zs)], 2), xs) + .016
        car.add('caisse', 'noir', tube(np.stack([xs, ys, zs], 1), .007, 4), both=False)
    skirt(car, s, F)
    if P.wing:
        WINGS[P.wing](car, s, F)
    for x, y, radius in P.exhaust:
        pipe(car, x, y, radius, whole.at(abs(x), y, False))
    if F.wall:
        engine(car, s)


def crest(s, x, z):
    """Hauteur du dessus de la carrosserie."""
    v = s.whole.v
    return v[np.argsort((v[:, 0] - x) ** 2 + (v[:, 2] - z) ** 2 - .02 * v[:, 1])[:3], 1].mean()


def lenses(car, lamp, spots):
    """Blocs lumineux couchés sur la surface du phare : (abscisse déroulée, y, rayon)."""
    if not V.DETAIL:
        return
    u = V.lamp_u(lamp.v[:, 0], lamp.v[:, 2])
    for a, y, radius in spots:
        near = np.argsort((u - a) ** 2 + (V.lamp_v(*lamp.v.T) - y) ** 2)[:3]
        center, n = lamp.v[near].mean(0), lamp.n[near].mean(0)
        n /= np.linalg.norm(n)
        side = np.cross(n, (0, 1., 0))
        side /= np.linalg.norm(side)
        up = np.cross(side, n)
        turn = np.linspace(0, 2 * math.pi, 16 if V.DETAIL > 1 else 8, endpoint=False)
        ring = [center - n * .010 + radius * (side * math.cos(k) + up * math.sin(k)) for k in turn]
        car.add('caisse', 'phare', Skin([center - n * .004] + ring, np.tile(n, (len(ring) + 1, 1)), [(0, 1 + i, 1 + (i + 1) % len(ring)) for i in range(len(ring))]))
        if V.DETAIL > 1:
            car.add('caisse', 'chrome', tube(ring, .004, 3, True))


def blade(path, deep, thick):
    """Lame : une bande plate qui suit un chemin, `deep` vers l'intérieur de la voiture."""
    v, t = [], []
    for x, y, z in path:
        v += [(x, y - thick / 2, z), (x, y + thick / 2, z), (x, y + thick / 2, z + deep), (x, y - thick / 2, z + deep)]
    for i in range(len(path) - 1):
        for k in range(4):
            a, b = i * 4 + k, i * 4 + (k + 1) % 4
            t += [(a, b, b + 4), (a, b + 4, a + 4)]
    n = len(v) - 4
    t += [(0, 1, 2), (0, 2, 3), (n, n + 1, n + 2), (n, n + 2, n + 3)]
    return outside(Skin(v, np.zeros((len(v), 3)), t))


def outside(s):
    """Facettes nettes tournées vers l'extérieur du volume, estimé tranche par tranche."""
    s = flat(s)
    face = s.v.reshape(-1, 3, 3).mean(1)
    for i in range(len(face)):
        close = s.v[np.argsort(((s.v - face[i]) ** 2).sum(1))[:60]].mean(0)
        if ((face[i] - close) * s.n[3 * i]).sum() < 0:
            s.n[3 * i:3 * i + 3] *= -1
    return s


def skirt(car, s, F):
    """Lame avant, bas de caisse et diffuseur."""
    whole, low = s.whole, F.floor
    xs = np.linspace(-.72, .72, 15 if V.DETAIL > 1 else 7)
    front = [(x, low + .004, whole.at(abs(x), low + .03, True) - .045) for x in xs]
    car.add('caisse', 'brillant', blade(front, .30, .018), both=False)
    car.add('caisse', 'brillant', cushion((.845, low + .012, 0), (.085, .035, 1.75), 0, 0))
    # Diffuseur : un bloc noir sous le bouclier, fuyant vers l'avant, et ses dérives.
    top = F.back[0] + .05
    back = whole.at(.2, top, False)
    v = [(d * x, y, z) for d in (1, -1) for x, y, z in ((.66, top, back - .03), (.62, low + .10, back - .07), (.56, low + .01, back - .55), (.60, top, back - .55))]
    t = [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6)] + [f for a in range(4) for b in [(a + 1) % 4] for f in ((a, b, b + 4), (a, b + 4, a + 4))]
    car.add('caisse', 'noir', outside(Skin(v, np.zeros((8, 3)), t)), both=False)
    for x in (.16, .36, .54) if V.DETAIL else ():
        car.add('caisse', 'brillant', strip([(x, low + .085, z) for z in (back - .40, back - .035)], .13, .014))


def pipe(car, x, y, radius, z):
    if V.DETAIL:
        turn = lambda q: Skin(q.v[:, [2, 1, 0]] + (x, y, z), q.n[:, [2, 1, 0]], q.t)
        sides = 14 if V.DETAIL > 1 else 10
        out = turn(V.outward(lathe([(-.10, radius), (.035, radius), (.045, radius - .006)], sides), None))
        bore = turn(V.outward(lathe([(.045, radius - .006), (-.06, radius - .010)], sides), 'in'))
        car.add('caisse', 'chrome', out)
        car.add('caisse', 'noir', bore, turn(Skin([(.012, 0, 0)] + [(.012, radius * math.cos(a), radius * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 12, endpoint=False)],
                np.tile([1., 0, 0], (13, 1)), [(0, 1 + i, 1 + (i + 1) % 12) for i in range(12)])))


def airfoil(half, chord, thick, center, sweep=0., rise=0., steps=13):
    """Aile en travers de la voiture, profil arrondi à l'avant et fin à l'arrière."""
    profile = [(-.5, 0), (-.42, .55), (-.15, 1.), (.2, .8), (.5, .15), (.5, -.05), (.1, -.25), (-.35, -.3)]
    v, t, c = [], [], len(profile)
    for x in np.linspace(-half, half, steps):
        k = abs(x / half)
        for a, b in profile:
            v.append((x, center[1] + b * thick + a * -.10 * chord * -1 + rise * k ** 3, center[2] + a * chord * (1 - .25 * k ** 4) + sweep * k ** 2))
    for i in range(steps - 1):
        for j in range(c):
            a, b = i * c + j, i * c + (j + 1) % c
            t += [(a, b, b + c), (a, b + c, a + c)]
    v, t = np.array(v), np.array(t)
    n = normals(v, t)
    middle = v.reshape(steps, c, 3).mean(1).repeat(c, 0)
    if ((v - middle) * n).sum() < 0:
        n = -n
    return Skin(v, n, t)


def wing_high(car, s, F):
    """Aileron haut sur deux mâts, dérives aux bouts."""
    y, z = F.heights[2] + .30, 1.98
    car.add('caisse', 'brillant', airfoil(.80, .30, .030, (0, y, z), .05), both=False)
    car.add('caisse', 'peinture', cushion((.805, y - .015, z + .05), (.016, .13, .32), 0, 0))
    deck = crest(s, .42, 1.90)
    lean = lambda v: v + np.stack([0 * v[:, 0], 0 * v[:, 0], v[:, 1] * .35], 1)
    car.add('caisse', 'brillant', cushion((.42, (deck + y) / 2, z - .05), (.022, y - deck + .03, .13), 0, 0, .7, 0, lean))


def wing_low(car, s, F):
    """Aileron actif, à demi levé."""
    deck = crest(s, .3, 1.98)
    car.add('caisse', 'peinture', airfoil(.66, .20, .026, (0, deck + .085, 2.05), -.05), both=False)
    car.add('caisse', 'brillant', cushion((.34, deck + .03, 2.03), (.03, .11, .07), 0, 0))


def ducktail(car, s, F):
    """Béquet posé sur le bord du coffre."""
    deck = min(crest(s, .2, 2.02), crest(s, .2, 2.10) + .008)
    car.add('caisse', 'brillant', airfoil(.70, .17, .035, (0, deck + .022, 2.09), -.11), both=False)


WINGS = {'haut': wing_high, 'bas': wing_low, 'bequet': ducktail}


def engine(car, s):
    """Moteur visible sous sa vitre, et lames de refroidissement."""
    if V.P.louver:
        for z in np.linspace(.90, 1.20, 5) if V.DETAIL else ():
            half = .40 - .10 * (z - .9)
            path = [(x, crest(s, abs(x), z) + .016, z) for x in np.linspace(-half, half, 7)]
            car.add('caisse', 'brillant', blade(path, .045, .008), both=False)
    if V.DETAIL < 2:
        return
    car.add('caisse', 'moquette', Skin([(-.60, .55, .66), (.60, .55, .66), (.60, .55, 1.75), (-.60, .55, 1.75)], np.tile([0, 1., 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]), both=False)
    car.add('caisse', 'jante_creux', cushion((0, .66, 1.10), (.42, .28, .62), 0, 0), both=False)
    car.add('caisse', 'orange', cushion((.17, .82, 1.08), (.13, .07, .56), 0, 0))
    car.add('caisse', 'chrome', cushion((0, .86, 1.08), (.16, .06, .50), 0, 0), both=False)
    for z in np.linspace(.88, 1.28, 5):
        car.add('caisse', 'jante', tube([(.17, .84, z), (.09, .885, z), (0, .875, z)], .016, 6))


def calipers(car):
    """Disques et étriers : fixés à la caisse, vus entre les branches."""
    P, size = V.P, V.P.wheel / .325
    if not P.caliper or not V.DETAIL:
        return
    for i, z in enumerate(V.SHAPE.axles):
        x = car.pivots[f'roue_{("avant", "arriere")[i]}_gauche'][0] + .092 * (P.tread[i] - 1) + .026
        piece = cushion((0, 0, 0), (.040, .17 * size, .07), 0, 0).moved((x, P.wheel + .02, z + (.15 if i == 0 else -.15) * size))
        car.add('caisse', 'orange', piece)


def mirror(car, by):
    """Rétroviseur taillé : coque pincée vers l'avant, pied mince, glace encadrée."""
    outline = [(-.095, -.004), (-.045, .036), (.045, .046), (.052, .040), (.052, -.036), (.045, -.042), (-.045, -.030)]
    cuts = [(.885, .62, .018, .0), (.915, .94, .006, .0), (1.02, 1., -.006, .004), (1.062, .80, .004, .010), (1.074, .55, .014, .012)]
    v, t, c = [], [], len(outline)
    for x, k, back, up in cuts:
        v += [(x, 1.045 + up + b * k, -.52 + back + a * k + (x - .9) * .22) for a, b in outline]
    for i in range(len(cuts) - 1):
        for j in range(c):
            a, b = i * c + j, i * c + (j + 1) % c
            t += [(a, b, b + c), (a, b + c, a + c)]
    for i in (0, len(cuts) - 1):
        t += [(i * c, i * c + j, i * c + j + 1) for j in range(1, c - 1)]
    v, t = np.array(v), np.array(t)
    n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    wrong = ((v[t].mean(1) - v.mean(0)) * n).sum(1) < 0
    t[wrong] = t[wrong][:, ::-1]
    shape = Skin(v, normals(v, t), t)
    if V.P.corner < 2:
        shape = flat(shape)
    # La glace : le contour arrière, un peu rentré.
    glass = [(x, 1.045 + up + b * k * .82, -.52 + back + .0525 * k + (x - .9) * .22) for x, k, back, up in cuts[:4] for b in (-.034, .040)]
    q = [f for i in range(3) for f in ((2 * i, 2 * i + 1, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 2))]
    car.add('porte_avant', 'peinture', shape.moved(by))
    car.add('porte_avant', 'miroir', Skin(np.array(glass) + (0, 0, .002), np.tile([-.2, 0, .98], (8, 1)), q).moved(by))
    # Pied : une lame qui sort du haut de porte.
    foot = blade([(.80, .985, -.555), (.86, 1.000, -.545), (.93, 1.022, -.535)], .075, .016)
    car.add('porte_avant', 'brillant', foot.moved(by))


def strip(points, wide, thick):
    """Baguette plate posée sur un flanc : points (x, y, z), largeur en hauteur, épaisseur en largeur."""
    v, t = [], []
    for x, y, z in points:
        v += [(x - .01, y - wide / 2, z), (x + thick, y - wide / 2 + .006, z), (x + thick, y + wide / 2 - .006, z), (x - .01, y + wide / 2, z)]
    for i in range(len(points) - 1):
        for k in range(3):
            a, b = i * 4 + k, i * 4 + k + 1
            t += [(a, b, b + 4), (a, b + 4, a + 4)]
    n = len(v) - 4
    t += [(0, 1, 2), (0, 2, 3), (n, n + 1, n + 2), (n, n + 2, n + 3)]
    return outside(Skin(v, np.zeros((len(v), 3)), t))


def bolted(car, s):
    """Pièces rapportées d'un 4x4 carré : ailes, charnières, baguettes et gouttières."""
    whole, P, shape = s.whole, V.P, V.SHAPE
    near = lambda z, y: whole.v[np.argsort((whole.v[:, 2] - z) ** 2 + (whole.v[:, 1] - y) ** 2 + 9 * (whole.v[:, 0] < .6))[:3], 0].max()
    for axle in shape.axles:
        steps = 15 if V.DETAIL > 1 else 9
        v, t = [], []
        for a in np.linspace(0, math.pi, steps):
            c, d = math.cos(a), math.sin(a)
            # De l'intérieur vers l'extérieur : lèvre, tranche, dessus, retour sur la tôle.
            ring = [(shape.wide * .80, .040), (shape.wide * .915, .040), (shape.wide * .932, .055), (shape.wide * .932, .095), (shape.wide * .865, .115)]
            v += [(x, max(P.clearance - .02, P.wheel + (P.wheel + r) * d), axle + (P.wheel + r) * c) for x, r in ring]
        for i in range(steps - 1):
            for k in range(4):
                a, b = i * 5 + k, i * 5 + k + 1
                t += [(a, b, b + 5), (a, b + 5, a + 5)]
        ends = len(v) - 5
        t += [(0, 1, 2), (0, 2, 3), (0, 3, 4), (ends, ends + 1, ends + 2), (ends, ends + 2, ends + 3), (ends, ends + 3, ends + 4)]
        flare = Skin(shape.back_to_model(v), np.zeros((len(v), 3)), t)
        flare = flat(flare)
        core = shape.back_to_model([(shape.wide * .84, P.wheel, axle)])[0]
        # Normales vers l'extérieur de l'anneau, facette par facette.
        for i in range(0, len(flare.v), 3):
            m = flare.v[i:i + 3].mean(0) - core
            want = np.array([1.2 if m[0] > .055 else 0, m[1], m[2]]) if np.hypot(m[1], m[2]) > .425 else np.array([.2, -m[1], -m[2]])
            if (flare.n[i] * want).sum() < 0:
                flare.n[i:i + 3] *= -1
        car.add('caisse', 'noir', flare)
    # Baguette de flanc, sur chaque porte et sur l'aile arrière.
    for node, a, b in (('caisse', -.90, -.69), ('porte_avant', -.645, .385), ('porte_arriere', .425, .885)):
        car.add(node, 'noir', strip([(near(z, .60), .60, z) for z in (a, b)], .055, .018))
    # Gouttière le long du toit et montants de pare-brise.
    if V.DETAIL:
        rail = [(near2, y, z) for near2, y, z in ((.772, 1.405, -.45), (.782, 1.412, .20), (.782, 1.412, 1.30), (.775, 1.405, 1.95))]
        car.add('caisse', 'noir', tube(rail, .011, 4))
        # Charnières apparentes, une paire par porte et par côté du hayon.
        for y in (.50, .88):
            for z in (-.668, .405):
                x = near(z, y)
                car.add('caisse', 'noir', cushion((x + .008, y, z), (.030, .060, .030), 0, 0), cushion((x + .004, y, z - .055), (.014, .040, .085), 0, -1))
            car.add('caisse', 'noir', cushion((-.605, y - .02, whole.at(.605, y - .02, False) + .008), (.09, .045, .026), 0, 0), both=False)
    # Pare-chocs francs, en avant de la tôle.
    for ahead, y in ((True, .265), (False, .265)):
        car.add('caisse', 'noir', cushion((0, y, whole.at(.3, y, ahead)), (1.70, .105, .15), 0, 0, .985), both=False)


def spare(car):
    """Roue de secours au hayon : ronde aux vraies mesures, housse lisse et cerclée."""
    shape, P = V.SHAPE, V.P
    sides = (14, 28, 44)[V.DETAIL]
    y, z = P.clearance + .67, shape([(0, .6, 2.26)])[0][2]
    profile = [(-.01, .335), (.03, .352), (.10, .362), (.17, .352), (.198, .325), (.206, .29), (.202, .27), (.206, .255), (.215, .10), (.216, 0)]
    body = lathe(profile, sides)
    turned = Skin(body.v[:, [2, 1, 0]], body.n[:, [2, 1, 0]], body.t)
    if (turned.v[:, :2] * turned.n[:, :2]).sum() < 0:
        turned.n = -turned.n
    real = turned.v + (0, y, z)
    back = shape.back_to_model(real)
    # `apply` redresse les normales plus tard : on lui donne celles du gabarit.
    scale = np.array([shape.wide, (P.belt - P.clearance) / .76, 1.])
    n = turned.n * scale
    car.add('caisse', 'brillant', Skin(back, n / np.linalg.norm(n, axis=1)[:, None], turned.t), both=False)


# ---------------------------------------------------------------- habitacle

def bucket(x, z):
    """Baquet : assise basse, dossier couché, appuie-tête d'un seul tenant."""
    taper = lambda v: v * np.stack([1 - .34 * np.clip(v[:, 1] / .42, 0, 1) ** 2, np.ones(len(v)), 1 - .3 * v[:, 1] / .42], 1)
    base = cushion((x, .40, z - .02), (.47, .13, .54), 9, 2, .7, .008)
    back = cushion((x, .80, z + .33), (.45, .86, .13), 21, 2, .75, 0, taper)
    sides = [cushion((x + d * .215, .46, z - .02), (.075, .16, .46), 9, 0) for d in (-1, 1)]
    sides += [cushion((x + d * .205, .74, z + .26), (.085, .50, .15), 21, 0) for d in (-1, 1)]
    sides.append(cushion((x, 1.12, z + .425), (.20, .13, .045), 21, 0))
    foot = cushion((x, .31, z), (.36, .10, .44), 0, 0)
    return joined(base, back), joined(*sides), foot


def settle(s):
    """Pièce de l'habitacle de la Karité, remise à la place qu'elle prend ici."""
    a, b, c, d = FAMILIES[V.P.family].inner
    return Skin(s.v * (1, a, c) + (0, b, d), s.n, s.t)


def place(p):
    a, b, c, d = FAMILIES[V.P.family].inner
    return p[0], p[1] * a + b, p[2] * c + d


def kick_panels(car, s):
    """Joues du plancher, devant et derrière la porte : sans elles, on voit la route."""
    F = FAMILIES.get(V.P.family)
    top, low = (F.sill - .06, F.floor) if F else (.93, .19)
    for a, b in ((-.98, F.hinge + .06), (F.pillar + .02, F.wall or 1.0)) if F else ((-.98, -.62), (.95, 1.45)):
        car.add('habitacle', 'moquette', Skin([(.755, low, a), (.755, low, b), (.755, top, b), (.755, top, a)], np.tile([-1., 0, 0], (4, 1)), [(0, 1, 2), (0, 2, 3)]))
    # Montant de porte, face à l'occupant : l'aile n'a pas d'envers, on verrait la rue entre la joue et la porte.
    z = F.hinge + .012 if F else -.668
    v = s.whole.v
    jamb = []
    for y in np.linspace(low + .02, top + .02, 6):
        near = np.argsort((v[:, 2] - z) ** 2 + (v[:, 1] - y) ** 2 + 9 * (v[:, 0] < .6))[:4]
        jamb += [(.66, y, z), (v[near, 0].min() - .022, y, z)]
    car.add('habitacle', 'moquette', Skin(jamb, np.tile([0, 0, 1.], (12, 1)), [f for i in range(0, 10, 2) for f in ((i, i + 1, i + 3), (i, i + 3, i + 2))]))


def back_of_cabin(car):
    """Cloison devant le moteur, ou plage derrière les sièges."""
    F = FAMILIES[V.P.family]
    if F.wall:
        z = F.wall
        panel = [(-.77, .17, z), (.77, .17, z), (.66, .90, z + .03), (.42, 1.02, z + .06), (-.42, 1.02, z + .06), (-.66, .90, z + .03)]
        n = [(0, 0, -1.)] * 6
        car.add('habitacle', 'tableau', Skin(panel, n, [(0, 1, 2), (0, 2, 5), (2, 3, 4), (2, 4, 5)]), both=False)
        return
    a, b, c, d = F.inner
    # Deux petites places de secours, puis la plage arrière.
    for x in (-.28, .28):
        car.add('habitacle', 'tissu', cushion((x, .42, .78 + d), (.44, .14, .32), 6, 1), cushion((x, .70, .99 + d), (.44, .46, .10), 24, 1), both=False)
    car.add('habitacle', 'tableau', cushion((0, .905, 1.27 + d), (1.10, .03, .42), -4, -1), cushion((0, .52, 1.12 + d), (1.40, .74, .03), 10, -1), both=False)


# ---------------------------------------------------------------- emblèmes, dessins originaux

def nut(leaf, one, pair, w, size):  # écrou rouillé
    for k in range(6):
        a, b = k * math.pi / 3, (k + 1) * math.pi / 3
        one([(math.cos(a) * .5, math.sin(a) * .5), (math.cos(a) * 1.1, math.sin(a) * 1.1), (math.cos(b) * 1.1, math.sin(b) * 1.1), (math.cos(b) * .5, math.sin(b) * .5)], .2)


def boot(leaf, one, pair, w, size):  # botte de pluie
    one(((-.55, 1.1), (.25, 1.1), (.25, -.35), (-.55, -.35)))
    one(((-.55, -.30), (.35, -.30), (1.05, -.55), (1.1, -.95), (-.55, -.95)))
    one(((-.65, 1.2), (.35, 1.2), (.35, 1.0), (-.65, 1.0)), .3)


def tear(leaf, one, pair, w, size):  # deux larmes
    for dx, k in ((-.45, .85), (.55, .6)):
        one([(dx, 1.15 * k)] + [(dx + k * .62 * math.cos(a), k * (.62 * math.sin(a) - .35)) for a in np.linspace(.35, -math.pi - .35, 13)], .22)


def porch(leaf, one, pair, w, size):  # porche de maison
    one(((-1.2, .35), (0, 1.1), (1.2, .35), (1.0, .2), (-1.0, .2)))
    pair(((.62, .2), (.88, .2), (.88, -.8), (.62, -.8)))
    one(((-1.1, -.8), (1.1, -.8), (1.1, -1.0), (-1.1, -1.0)))


def crown(leaf, one, pair, w, size):  # couronne posée sur une roue
    one(((-.95, -.1), (.95, -.1), (.85, -.5), (-.85, -.5)))
    for x, h in ((-.75, .75), (0, 1.05), (.75, .75)):
        one(((x - .3, -.1), (x, h), (x + .3, -.1)), .15)
    one([(math.cos(a) * .55, math.sin(a) * .22 - .85) for a in w], .15)


def snail(leaf, one, pair, w, size):  # escargot
    one([(math.cos(a) * .68 + .2, math.sin(a) * .68 + .15) for a in w], .35)
    one(((-1.25, -.35), (1.2, -.35), (1.0, -.62), (-1.0, -.62)), .15)
    one(((-1.3, -.4), (-.95, -.4), (-.85, .35), (-1.15, .35)), .15)
    for d in (-.14, .10):
        one(((-1.05 + d, .3), (-.95 + d, .3), (-.98 + d * 2, .85), (-1.06 + d * 2, .85)), .1)


def gleam(leaf, one, pair, w, size):  # éclat d'une carrosserie astiquée
    for k, long in ((0, 1.25), (1, .95), (2, 1.25), (3, .95)):
        a = k * math.pi / 2 + math.pi / 2
        one([(math.cos(a) * long, math.sin(a) * long), (math.cos(a + .75) * .3, math.sin(a + .75) * .3), (0, 0), (math.cos(a - .75) * .3, math.sin(a - .75) * .3)], .25)


EMBLEMS = {'Ferraille': nut, 'Lembourbini': boot, 'McLarmes': tear, 'Porchiche': porch, 'Roule-Roi': crown, 'Bentlente': snail, 'Astique-Matin': gleam}
