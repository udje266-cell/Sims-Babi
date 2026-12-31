"""Les tenues de travail : police, hôpital, mairie, tribunal, université, cuisine, atelier…

Usage : UMA=<dossier d'UMA> python3 metiers.py <dossier de sortie> [noms…]
Le dossier de sortie est celui de soin.py, tailleur.py et couturier.py, à lancer avant : ces tenues reprennent leurs coupes.
Les images et les coupes finies vont dans le jeu (Personnage/metier) ; la liste est lue par Game/Uniforms.cs.
D'après les vraies tenues (sources : Docs/LIEUX_TRAVAIL.md), sans écusson, ni grade, ni insigne réel.
"""
import os
import shutil
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

import couturier
import etoffes
import soin
import tissus
import vestiaire as v
from etoffes import Piece, trait
from soin import N
from tissus import C, flou

JEU = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'SimsBabi', 'Resources')
POLICE = next((p for p in ('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf') if os.path.exists(p)), None)
HAUT = {'h': 'male_tshirt_white', 'f': 'tshirt_turquoise'}
VESTE = {'h': 'male_jacket_hive', 'f': 'jacket_hive.001'}
BAS = {'h': 'male_sportpants_alt_black', 'f': 'sportwear_pants_granit'}


# --- Dessins posés sur l'étoffe ---------------------------------------------

def met(c, k, teinte):
    k = np.clip(k, 0, 1)[..., None]
    return c * (1 - k) + np.array(C(teinte)) * k


def net(d, bord=.0012):
    """1 dedans, 0 dehors, d'après une distance signée négative dedans."""
    return np.clip(-d / bord + .5, 0, 1)


def mot(p, c, texte, x, y, large, teinte, dos=False):
    """Un mot, lisible de face ou dans le dos."""
    police = ImageFont.truetype(POLICE, 96)
    l, t, r, b = police.getbbox(texte)
    A = Image.new('L', (r - l + 8, b - t + 8), 0)
    ImageDraw.Draw(A).text((4 - l, 4 - t), texte, fill=255, font=police)
    A = np.asarray(A, float) / 255
    H, W = A.shape
    sens = 1 if dos else -1  # face à nous, sa gauche est à notre droite
    a, b_ = (p.x - x) * sens / large + .5, (y - p.y) / (large * H / W) + .5
    face = p.P[..., 5] < -.1 if dos else p.devant
    ok = face & (a > 0) & (a < 1) & (b_ > 0) & (b_ < 1)
    k = A[(np.clip(b_, 0, .9999) * H).astype(int), (np.clip(a, 0, .9999) * W).astype(int)] * ok
    return met(c, k, teinte)


def rectangle(p, x, y, l, h, dos=False):
    return np.where((p.P[..., 5] < -.1) if dos else p.devant, np.maximum(np.abs(p.x - x) - l / 2, np.abs(p.y - y) - h / 2), 1)


def bandes(teinte='e9edf0', milieu='d7e23a', y=(1.12,), manches=(.30,)):
    """Bandes réfléchissantes autour du buste et des manches."""
    def f(p, u, w, manche, c):
        for h in y:
            d = np.where(manche, 1, np.abs(p.y - h))
            c = met(met(c, net(d - .026), milieu), net(d - .014), teinte)
        for h in manches:
            d = np.where(manche, np.abs(w - h), 1)
            c = met(met(c, net(d - .024), milieu), net(d - .013), teinte)
        return c
    return f


def suite(*dessins):
    def f(p, u, w, manche, c):
        for d in dessins:
            c = d(p, u, w, manche, c)
        return c
    return f


def texte(mots, x, y, large, teinte, dos=False):
    return lambda p, u, w, manche, c: mot(p, c, mots, x, y, large, teinte, dos)


def badge(x, y, fond='f4f1ea', bord='2f6fd0'):
    """Une carte de service pincée à la poche."""
    def f(p, u, w, manche, c):
        c = met(c, net(rectangle(p, x, y, .040, .054)), fond)
        c = met(c, net(rectangle(p, x, y + .019, .040, .014)), bord)
        c = met(c, net(rectangle(p, x - .008, y - .002, .016, .018)), '8a8f98')
        return met(c, net(rectangle(p, x, y - .019, .028, .004)), '55595f')
    return f


def epaulettes(teinte, galon=None):
    """Une patte sur chaque épaule, avec un simple galon : aucun vrai grade."""
    def f(p, u, w, manche, c):
        dessus = p.P[..., 4] > .55
        d = np.where(dessus & (p.y > 1.38), np.maximum(np.abs(p.z + .02) - .026, np.abs(p.ax - .150) - .055), 1)
        c = met(c, net(d), teinte)
        return met(c, net(np.where(d < -.003, np.abs(p.ax - .180) - .004, 1)), galon) if galon else c
    return f


def poches(teinte=.86, y=1.395, x=.085):
    def f(p, u, w, manche, c):
        for s in (-1, 1):
            d = rectangle(p, s * x, y, .088, .100)
            r = rectangle(p, s * x, y + .040, .092, .030)
            k = trait(d, .0022) + trait(r, .0022)
            c = c * (1 - (1 - teinte) * 2 * np.clip(k, 0, 1))[..., None]
        return c
    return f


def croix(x, y, l, teinte='1f9d55'):
    def f(p, u, w, manche, c):
        return met(c, np.maximum(net(rectangle(p, x, y, l, l / 3)), net(rectangle(p, x, y, l / 3, l))), teinte)
    return f


def gilet(teinte, bord, ouvert=.030):
    """Un gilet sans manches peint par-dessus la chemise, ouvert devant."""
    def f(p, u, w, manche, c):
        d = np.maximum(p.ax - .158, np.where(p.devant, ouvert + .20 * np.clip(p.y - 1.30, 0, 1) - p.ax, -1))
        d = np.where(manche, 1, d)
        return met(met(c, net(d), teinte), trait(d + .005, .005), bord)
    return f


def tablier(teinte, bord):
    """La bavette et ses bretelles."""
    def f(p, u, w, manche, c):
        d = np.where(p.devant & ~manche, np.maximum(p.ax - .118, p.y - 1.43), 1)
        b = np.where(~manche & (p.y >= np.where(p.devant, 1.42, 1.08)), np.abs(p.ax - .085) - .013, 1)
        t = np.where(manche, 1, np.abs(p.y - 1.08) - .014)
        c = met(c, net(np.minimum(np.minimum(d, b), t)), teinte)
        return met(c, trait(d + .005, .003), bord)
    return f


def cambouis(p, u, w, manche, c):
    k = np.clip((soin.nappe(u / .045, w / .05, 31) - .75) * 2.2, 0, 1) * .55
    return c * (1 - .55 * k)[..., None]


def carreaux(teinte, pas=.022):
    def f(p, u, w, manche, c):
        k = trait(np.abs(u / pas % 1 - .5) * pas, .0014) + trait(np.abs(w / pas % 1 - .5) * pas, .0014)
        return met(c, .55 * np.clip(k, 0, 1), teinte)
    return f


def tour_de_cou(teinte, bout=1.31):
    """Un cordon autour du cou, avec la carte au bout."""
    def f(p, u, w, manche, c):
        d = np.where(p.devant & (p.y > bout), np.abs(p.ax - .010 - .30 * np.clip(p.y - bout, 0, 1)) - .0065, 1)
        return badge(0, bout - .030)(p, u, w, manche, met(c, net(d), teinte))
    return f


# --- Coupes -----------------------------------------------------------------

def peint(faire, dessin):
    """Fait un vêtement des autres lots, et pose notre dessin juste avant de l'écrire."""
    vrai = Piece.fini

    def fini(p, sortie, couleur, *r):
        bras = p.m & (p.ax > .195) & (p.y > 1.352 - .42 * (p.ax - .20))
        # Un pantalon ou une robe n'a pas de manche à dérouler.
        u, w, manche = v.patron(p) if bras.sum() > 500 and not isinstance(p, couturier.Toile) else (p.x, p.y, np.zeros((N, N), bool))
        return vrai(p, sortie, dessin(p, u, w, manche, v.pose(couleur if not np.isscalar(couleur) else np.full(3, couleur))), *r)
    Piece.fini = fini
    try:
        return faire()
    finally:
        Piece.fini = vrai


def uni(sortie, sexe, piece, teinte, dessin=None):
    """Haut à manches courtes : « chemise » boutonnée ou « tee » à encolure en V."""
    faire = {'chemise': lambda: chemisette(sortie, sexe), 'tee': lambda: etoffes.tee(sortie, HAUT[sexe], .86, cou='v')}[piece]
    return peint(faire, lambda p, u, w, manche, c: (dessin or (lambda *a: a[-1]))(p, u, w, manche, c / .86 * np.array(C(teinte))))


def chemisette(sortie, sexe):
    p = Piece(HAUT[sexe], etoffes.haut_f if sexe == 'f' else 'chemise', .8)
    dm, db, cou = p.bord(etoffes.MANCHE), p.bord(etoffes.BAS), tissus.encolure(p.P)
    p.calme(dm, .04)
    p.ourlet(dm, .016)
    p.ourlet(db, .016)
    p.v *= 1 - .18 * p.devant * trait(p.ax - .015, .0018)
    for k in range(5):
        p.bouton(np.where(p.devant, np.hypot(p.x, p.y - (cou - .035 - .072 * k)), 1), .0050)
    return p.fini(sortie, .86, .02)


def longue(sortie, sexe, coupe, teinte, dessin=None, boutons='e8ecef', matiere='lin'):
    """Manches longues : « mao » boutonnée jusqu'au cou, ou « blazer » à revers."""
    m = {'coton': coton, 'laine': v.laine}[matiere if matiere != 'lin' else 'coton']
    faire = lambda: v.veste(sortie, sexe, coupe, m, (teinte,), mou=.22, poches=None if coupe == 'mao' else 'plaquees', boutons=boutons)
    return peint(faire, dessin or (lambda *a: a[-1]))


def coton(p, u, w, c):
    return v.pose(c) * (1 + .018 * v.grain(4, .9))[..., None]


def zippe(sortie, sexe, teinte, cotes, dessin=None, fermeture='3a3d42'):
    return peint(lambda: v.blouson(sortie, sexe, v.nylon, (teinte,), mou=.45, cotes=cotes, fermeture=fermeture), dessin or (lambda *a: a[-1]))


def pantalon(sortie, sexe, teinte, bande=None, carreau=None, genou=None):
    def f(p, u, w, manche, c):
        c = c / .80 * np.array(C(teinte))
        if carreau:
            k = ((np.floor(p.P[..., 0] / .012) + np.floor(p.y / .012)) % 2) * (p.y < 1.25)
            c = met(c, .85 * k, carreau)
        if genou:
            c = met(c, net(np.where(p.devant, np.maximum(np.abs(p.y - .53) - .075, np.abs(p.ax - .145) - .055), 1)), genou)
        if bande:
            d = np.abs(p.y - .30)
            c = met(met(c, net(d - .026), bande[1]), net(d - .014), bande[0])
        return c
    return peint(lambda: etoffes.pantalon(sortie, BAS[sexe], .80), f)


def robe_noire(sortie, sexe, juge):
    """La robe de justice : noire, à larges manches, le rabat blanc plissé ; pour le magistrat, l'épitoge bordée de fourrure blanche."""
    def f(p, u, w, manche, c):
        haut = p.y[p.m & p.devant & (p.ax < .02)].max()
        # Deux parements satinés le long de l'ouverture, et les boutons.
        d = np.where(p.devant, np.abs(p.ax - .036) - .018, 1)
        c = met(c, .8 * net(d), '26262c')
        b = np.where(p.devant, np.hypot(p.x, (p.y - haut + .30) % .070 - .035), 1)
        c = met(c, net(b - .0065) * (p.y < haut - .26), '3a3a42')
        # Le rabat : un peu plus large en bas, plissé.
        h = haut + .004 - p.y
        r = np.where(p.devant & (h > -.03), np.maximum(p.ax - .026 - .10 * np.clip(h, 0, 1), h - .235), 1)
        c = met(c, net(r), 'f6f4ee')
        c = c * (1 - .16 * net(r) * (np.sin(p.x * 2 * np.pi / .011) > .35))[..., None]
        if juge:
            # Sur l'épaule gauche, deux rangs de fourrure sur une bande noire.
            e = np.where(p.x < 0, np.abs(p.ax - .135) - .034, 1)
            c = met(c, net(e) * (p.y > 1.27), '1f1f26')
            for y in (1.30, 1.37):
                t = np.maximum(e, np.abs(p.y - y) - .016)
                c = met(c, net(t, .004), 'f1eee6')
        return c
    return peint(lambda: couturier.im_boubou(sortie, sexe, 'laine', ('17171c',), style='plastron', teinte='17171c', mou=1.1), f)


TENUES = {
    # nom : (images à faire, morceaux portés). Un morceau : coupe;image;couleur.
    'Police': dict(
        haut=(longue, 'mao', '9cc4ea', suite(epaulettes('22355c', 'e9edf0'), poches(), texte('POLICE', .085, 1.440, .062, '1c2c50')), 'dfe8f2'), bas=('1f2d4d',), chaussures='#1b1c20', cravate='1f2d4d', col='#9cc4ea'),
    'Guard': dict(haut=(zippe, '23262d', '17191e', suite(bandes(y=(1.10,), manches=()), texte('SÉCURITÉ', 0, 1.43, .24, 'f4c430', True), texte('SÉCURITÉ', -.085, 1.43, .085, 'f4c430'))), bas=('23262d',), chaussures='#1b1c20'),
    'Nurse': dict(haut=(longue, 'mao', 'e3e8ea', badge(-.085, 1.41), 'cfd8df'), bas=('e3e8ea',), chaussures='#f4f6f7'),
    'Doctor': dict(haut=(longue, 'blazer', 'e4e9eb', badge(-.110, 1.40), 'd3dade'), dessous='#b9d3ea', bas=('4a5563',), chaussures='#2a2c31'),
    'Aide': dict(haut=(uni, 'tee', '3fa7a3', badge(-.085, 1.41)), bas=('3fa7a3',), chaussures='#f4f6f7'),
    'Ambulance': dict(haut=(zippe, '1f335c', '17264a', suite(bandes(), texte('SECOURS', 0, 1.43, .24, 'f4f6f7', True), texte('SECOURS', -.085, 1.43, .080, 'f4f6f7'))), bas=('1f335c', ('e9edf0', 'd7e23a')), chaussures='#1b1c20'),
    'Pharmacist': dict(haut=(longue, 'blazer', 'e4e9eb', croix(-.110, 1.40, .050), 'd3dade'), dessous='#cfe8d6', bas=('5b6b62',), chaussures='#2a2c31'),
    'TownHall': dict(haut=(uni, 'chemise', 'e6dfcd', tour_de_cou('e8792b')), bas=('2f5d4a',), chaussures='#3a2a20', col='#e6dfcd'),
    'Lawyer': dict(robe=(robe_noire, False), bas=('1d1e23',), chaussures='#1b1c20'),
    'Magistrate': dict(robe=(robe_noire, True), bas=('1d1e23',), chaussures='#1b1c20'),
    'Office': dict(haut=(longue, 'blazer', '3b4252', None, '1c1f28', 'laine'), dessous='#f2efe8', cravate='7a2330', bas=('3b4252',), chaussures='#1b1c20'),
    'Teacher': dict(haut=(uni, 'chemise', 'cfdce8', carreaux('7d9cc0')), bas=('b59a72',), chaussures='#5a3d28', col='#cfdce8'),
    'Cashier': dict(haut=(uni, 'chemise', 'e6e2d8', suite(gilet('c8372d', '8f2119'), badge(-.090, 1.41))), bas=('2a2c31',), chaussures='#1b1c20', col='#e6e2d8'),
    'Cook': dict(haut=(longue, 'mao', 'e8e8e4', suite(lambda p, u, w, manche, c: met(c, sum(net(np.where(p.devant & ~manche, np.hypot(p.ax - .062, (p.y % .075) - .037), 1) - .0075) * (p.y > 1.14) * (p.y < 1.44) for _ in (0,)), '24262b')), 'e8e8e4'), bas=('dcdcd8', None, '3b3e45'), chaussures='#1b1c20'),
    'Mechanic': dict(haut=(zippe, '2c5c94', '244c7b', suite(poches(.80), cambouis)), bas=('2c5c94',), chaussures='#4a3324'),
    'Gardener': dict(haut=(uni, 'tee', '7fae5a', tablier('4b6b3c', '33492a')), bas=('6b5a40', None, None, '5a4a33'), chaussures='#4a3324'),
    'Rider': dict(haut=(zippe, 'e8792b', '26282d', suite(bandes(), texte('LIVRAISON', 0, 1.43, .24, '26282d', True))), bas=('2b3444',), chaussures='#26282d'),
    'Barber': dict(haut=(uni, 'tee', '26282d', tablier('8a5a3c', '5f3b26')), bas=('26282d',), chaussures='#f4f6f7'),
    'Firefighter': dict(haut=(zippe, '22283a', '181d2b', suite(bandes(y=(1.21,)), texte('POMPIER', 0, 1.43, .24, 'd8412f', True), texte('POMPIER', -.085, 1.43, .080, 'd8412f'))), bas=('22283a',), chaussures='#1b1c20'),
    'Worker': dict(haut=(uni, 'tee', 'e8792b', bandes(y=(1.21,), manches=())), bas=('2f4a6b',), chaussures='#4a3324'),
}


def fait(a):
    sexe, nom = a
    t, faites = TENUES[nom], []

    def image(genre, f, *r):
        n = '%s_t_%s_%s' % (sexe, nom.lower(), genre)
        f(n, sexe, *r)
        faites.append(n)
        return n
    if 'robe' in t:
        L = [('metier/%s/boubou' % sexe, image('robe', *t['robe']), '')]
    else:
        f, *r = t['haut']
        genre = r[0] if f in (uni, longue) else 'zippe'
        coupe = {'mao': 'metier/%s/veste_mao', 'blazer': 'metier/%s/veste_blazer', 'zippe': '%s/' + VESTE[sexe]}.get(genre, '%s/' + HAUT[sexe]) % sexe
        L = [(coupe, image('haut', f, *r), '')]
        if 'dessous' in t:
            blanc = image('dessous', lambda n, s: chemisette(n, s))
            L += [('metier/%s/plastron' % sexe, blanc, t['dessous'])]
            if sexe == 'h':
                L += [('metier/h/col', blanc, t['dessous'])]
        elif 'col' in t and sexe == 'h':
            blanc = image('col', lambda n, s: chemisette(n, s))
            L += [('metier/h/col', blanc, t['col'])]
        if 'cravate' in t and sexe == 'h':
            L += [('metier/h/cravate', image('cravate', lambda n, s: v.cravate(n, 'cravate', ('uni', t['cravate'], t['cravate'], t['cravate']))), '')]
    L += [('%s/%s' % (sexe, BAS[sexe]), image('bas', pantalon, *t['bas']), '')]
    L += [('%s/%s' % (sexe, {'h': 'male_shoe_low_white.001', 'f': 'shoe_low_white'}[sexe]), sexe + '_chaussures_' + ('2' if t['chaussures'] == '#f4f6f7' else '4'), t['chaussures'])]
    for n in faites:
        i = Image.open(os.path.join(soin.OUT, n + '_soin.png')).convert('RGB')
        # Sans relief dans ce style : on garde l'ombre des plis dans l'image.
        r = np.asarray(Image.open(os.path.join(soin.OUT, n + '_relief.png')).convert('RGB').resize(i.size), float) / 255
        ombre = np.clip(1 + .55 * (r[..., 1] - np.median(r[..., 1])) + .25 * (r[..., 0] - np.median(r[..., 0])), .72, 1.12)
        Image.fromarray((np.clip(np.asarray(i, float) * ombre[..., None], 0, 255)).astype('uint8')).resize((512, 512) if not n.endswith(('col', 'cravate', 'dessous')) else (128, 128), Image.LANCZOS).quantize(128).save(os.path.join(JEU, 'Textures', 'Personnage', n + '.png'), optimize=True)
    return 'tenue|%s|%s|%s' % (nom, sexe, '|'.join(';'.join(m) for m in L))


if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    voulu = sys.argv[2:] or list(TENUES)
    if any('robe' in TENUES[n] for n in voulu):
        # Un seul calcul des corps, partagé par tous les processus.
        for s in 'hf':
            couturier.enveloppe(s, True), couturier.enveloppe(s, False)
    for s, L in (('h', ('veste_mao', 'veste_blazer', 'plastron', 'col', 'cravate', 'boubou')), ('f', ('veste_mao', 'veste_blazer', 'plastron', 'boubou'))):
        os.makedirs(os.path.join(JEU, 'Personnage', 'metier', s), exist_ok=True)
        for n in L:
            shutil.copy(os.path.join(soin.OUT, 'soin', s, n + '.bytes'), os.path.join(JEU, 'Personnage', 'metier', s, n + '.bytes'))
    chemin = os.path.join(JEU, 'Personnage', 'tenues_metier.txt')
    lignes = {tuple(l.split('|')[1:3]): l for l in open(chemin, encoding='utf-8').read().splitlines()} if os.path.exists(chemin) else {}
    with ProcessPoolExecutor(4) as x:
        for l in x.map(fait, [(s, n) for n in voulu for s in 'hf']):
            lignes[tuple(l.split('|')[1:3])] = l
            print(l, flush=True)
    open(chemin, 'w', encoding='utf-8').write('\n'.join(lignes[n, s] for n in TENUES for s in 'hf' if (n, s) in lignes) + '\n')
