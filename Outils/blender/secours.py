"""Matériel de secours : le brancard. La tête du patient est vers -z, le dessus du matelas à 0,62 m."""
from atelier import Model
from mobilier import curve, tube


def stretcher():
    """Brancard roulant : matelas bleu sur cadre clair, pieds croisés, quatre roulettes, barrières basses."""
    m = Model('brancard', 512, 35, .15)
    m.block('Blue', 0, .545, .1, .56, .075, 1.72, .03, 2)
    with m.at(0, .02, 0):
        m.block('White', 0, .60, -.62, .42, .06, .3, .025, 2)
    m.block('Orange', 0, .56, .0, .575, .066, .06, .01)
    m.block('Orange', 0, .56, .55, .575, .066, .06, .01)
    for x in (-.29, .29):
        m.beam('Tin', (x, .52, -.92), (x, .52, 1.04), .035, .035)
        tube(m, 'Tin', curve([(x, .54, -.45), (x, .76, -.4), (x, .78, .0), (x, .76, .4), (x, .54, .45)], 3), .024)
        m.beam('Tin', (x, .51, -.62), (x * .93, .11, .55), .03, .03)
        m.beam('Tin', (x, .51, .62), (x * .93, .11, -.55), .03, .03)
        for z in (-.55, .55):
            m.lathe('Black', (x * .93, .07, z), [(.02, -.018), (.07, -.018), (.07, .018), (.02, .018)], 14, axis='x')
    for z in (-.92, 1.04):
        m.beam('Tin', (-.29, .52, z), (.29, .52, z), .035, .035)
    for z in (-.55, .55):
        m.beam('Tin', (-.27, .11, z), (.27, .11, z), .025, .025)
    m.save()


MODELS = {'brancard': stretcher}
