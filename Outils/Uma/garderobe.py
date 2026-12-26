"""Ce que le joueur peut choisir : modèle d'UMA, texture, et ce qu'on peut teinter."""
from tissus import *
A=C
# nom affiché, morceau d'UMA, motif (None = uni, teinté dans le jeu), zones à lisser
HAUTS_F=[('Débardeur','tanktop_yellow',None,()),('Tee-shirt','tshirt_turquoise',None,()),
 ('Tee-shirt rayé','tshirt_turquoise',lambda P,m,f:rayures(P),()),
 ('Haut en pagne','tshirt_turquoise',lambda P,m,f:wax(P,C('f3ead2'),C('1f3f86'),C('e2571e'),C('f2b01e')),()),
 ('Robe','dress_tennis_granit',None,()),('Robe en pagne','dress_tennis_granit',lambda P,m,f:wax(P,C('12355b'),C('f2b01e'),C('d9344a'),C('f7f3e8')),()),
 ('Haut court','sportswear_top',None,()),('Sweat à capuche','Hoodie_turquoise',None,()),('Veste zippée','jacket_hive.001',None,()),
 ('Chemisier','tshirt_turquoise',chemise,()),('Robe de soirée','dress_tennis_granit',soiree(C('1b1220'),C('d9b45a')),()),
 ('Robe en bazin','dress_tennis_granit',bazin(C('5b2a86'),C('f0cf72')),()),('Blazer','jacket_hive.001',costume(C('efe9dc'),None),())]
BAS_F=[('Jean','sportwear_pants_granit',jean,()),('Pantalon','sportwear_pants_granit',None,()),('Jupe','jupe',None,()),
 ('Jupe en pagne','jupe',lambda P,m,f:wax(P,C('7a1f2b'),C('f2b01e'),C('1d6f6a'),C('f7f3e8'),2*np.pi*.17/9,9),()),
 ('Legging','tights_gray',None,()),('Short','shorts_turquoise',None,()),
 ('Pantalon à pinces','sportwear_pants_granit',pinces,()),('Jean déchiré','sportwear_pants_granit',dechire,()),('Jupe plissée','jupe',plisse,())]
HAUTS_H=[('Tee-shirt','male_tshirt_white',None,()),('Tee-shirt rayé','male_tshirt_white',lambda P,m,f:rayures(P),()),
 ('Maillot de foot','male_tshirt_white',lambda P,m,f:maillot(P,C('1f8a5b'),C('f4f1ea')),()),
 ('Haut en pagne','male_tshirt_white',lambda P,m,f:wax(P,C('14304f'),C('e9a21b'),C('f4f1ea'),C('c8402a')),()),
 ('Débardeur','male_tanktop_yellow',None,[(275,70,335,395)]),('Sweat à capuche','male_hoodie_blue',None,()),
 ('Sweat zippé','male_hoodie_grey',None,()),('Veste','male_jacket_hive',None,()),
 ('Chemise','male_tshirt_white',chemise,()),('Polo','male_tshirt_white',polo,()),
 ('Costume bleu nuit','male_jacket_hive',costume(C('1c2742'),C('a5232d')),()),('Costume sable','male_jacket_hive',costume(C('b49a74'),None),()),
 ('Chemise en bazin','male_tshirt_white',bazin(C('1f5fa8'),C('f3e3b0')),())]
BAS_H=[('Jean','male_sportpants_grey',jean,()),('Pantalon','male_sportpants_alt_black',None,()),('Jogging','male_sweatpants_black',None,()),
 ('Jogging à bande','male_sportpants_blueWhite',lambda P,m,f:bande(P,C('20242c'),C('f1f1ee')),()),('Short','male_shorts_black_cotton',None,()),('Short de sport','male_shorts_hive',None,()),
 ('Pantalon à pinces','male_sportpants_grey',pinces,()),('Jean déchiré','male_sportpants_grey',dechire,())]
CHAUSSURES_F=[('Pieds nus',None),('Claquettes','claquettes'),('Baskets basses','shoe_low_white'),('Baskets montantes','shoes_tall_turquoise.001'),('Chaussures de ville','shoe_low_white')]
CHAUSSURES_H=[('Pieds nus',None),('Claquettes','claquettes'),('Baskets basses','male_shoe_low_white.001'),('Baskets montantes','male_shoes_tall_turquoise'),('Chaussures de ville','male_shoe_low_white.001')]
COIFFURES=[('Rasé',None),('Très court','Hair_VeryShort'),('Afro court','afro_court'),('Afro rond','afro'),('Afro libre','Hair_Poofy'),('Chignon haut','Hair_UpwardBun'),('Tresses longues','tresses'),('Tresses au carré','tresses_carre'),('Nattes collées','nattes'),
 ('Locks courtes','locks'),('Chignon bas','Hair_Bun'),('Queue de cheval','HairPonytail'),('Couettes','HairPigtails'),('Carré','Hair_Bob'),('Lisse long','Hair_Straight'),('Lisse tiré','Hair_PulledBack'),
 ('Bouts rentrés','Hair_CurveUnder'),('Long sur le côté','Hair_LongSwept'),('Raie à gauche','Hair_LeftPart'),('Mèche coiffée','Hair_MessyPomp'),('Décoiffé','HairMessyUp'),('Pointes','Hair_Pointy')]
BARBES=[('Aucune',()),('Barbe de trois jours',('Beard_Trimmed',)),('Bouc',('Beard_Goatee',)),('Collier',('Beard_Curtain',)),('Barbe ronde',('Beard_Circle',)),('Mouche',('Beard_SoulPatch',)),
 ('Moustache',('Mustache_Small',)),('Moustache fine',('Mustache_Chevron',)),('Barbe et moustache',('Beard_Trimmed','Mustache_Full'))]
SOURCILS=[('Naturels','Eyebrows_Average'),('Arqués','Eyebrows_Arched'),('Épais','Eyebrows_Bushy'),('Fins','Eyebrows_Thin')]
# groupe, nom affiché, réglages d'UMA ou (forme du corps, forces du début à la fin), forme de visage à gauche, à droite,
# part de l'étendue d'UMA qu'on laisse au joueur : au-delà, le visage se déforme
CURSEURS=[('Forme','Rondeur',[],'GauntFace','ChubbyFace',1),('Forme','Largeur du visage',['headWidth'],None,None,.7),('Forme','Pommettes',['cheekPronounced'],None,None,.7),('Forme','Mâchoire',['jawsSize'],None,None,.7),('Forme','Menton',['chinSize'],None,None,.6),('Forme','Oreilles',['earsSize'],None,None,.7),
 ('Regard','Taille des yeux',['eyeSize'],None,None,.7),('Regard','Écart des yeux',['eyeSpacing'],None,None,.6),('Regard','Inclinaison des yeux',['eyeRotation'],None,None,.6),('Regard','Hauteur des sourcils',['BrowPosition'],None,None,.6),
 ('Nez et bouche','Taille du nez',['noseSize'],'SmallNose','BigNose',.7),('Nez et bouche','Largeur du nez',['noseWidth'],None,None,.7),('Nez et bouche','Relief du nez',['nosePronounced'],None,None,.7),('Nez et bouche','Lèvres',[],'ThinLips','FullLips',.7),('Nez et bouche','Largeur de la bouche',['mouthSize'],None,None,.7),
 ('Corps','Ventre',[('Ventre',(-.25,0,.7))],None,None,1),('Corps','Muscles',[('Muscles',(-.4,0,1))],None,None,1),('Corps','Épaules',['shoulderWidth'],None,None,.6),('Corps','Hanches',[('Hanches',(-.5,0,1))],None,None,1)]
# réglé par le poids en kg et non par un curseur
CORPULENCE=[('Rond',(-.25,.02,.32,.65,1)),('Ventre',(0,0,.08,.4,.8))]
# ce qui change toujours, selon le sexe : os (agrandissement en plus), réglages de visage d'UMA (0,5 = neutre), formes
OS_FIXES=dict(f=[('Head',(.12,.12,.12)),('NeckAdjust',(-.12,0,-.12))],h=[('Head',(.10,.10,.10))])
VISAGE_FIXE=dict(f=[('jawsSize',.22),('headWidth',.40),('chinSize',.36),('noseWidth',.34),('noseSize',.36),('eyeSize',.72),('BrowPosition',.62),('cheekPronounced',.60)],
 h=[('eyeSize',.58)])
FORMES_FIXES=dict(f=[('SmallNose',.35),('FullLips',.3)],h=[])
YEUX=[('Noirs',(.055,.036,.028)),('Bruns',(.30,.16,.075)),('Noisette',(.62,.44,.20)),('Verts',(.38,.50,.28)),('Gris',(.45,.55,.62))]
TEINTS=[(.30,.235,.215),(.40,.32,.29),(.52,.42,.385),(.65,.54,.49),(.78,.66,.60),(.90,.79,.72),(1,.93,.87)]
POILS=[(.075,.062,.058),(.15,.10,.08),(.28,.17,.11),(.45,.22,.12),(.62,.44,.25),(.62,.60,.58),(.40,.10,.12),(.14,.20,.42)]
TISSUS=[(1,1,1),(.16,.17,.19),(.52,.54,.57),(.80,.20,.18),(.95,.52,.14),(.98,.80,.25),(.22,.55,.30),(.12,.55,.55),(.20,.38,.78),(.13,.18,.36),(.52,.27,.62),(.95,.52,.66),(.52,.33,.20),(.90,.83,.70)]
def catalogue():
    """La liste lue par le jeu. Colonnes : liste | nom | morceaux | texture | teintable | robe | image."""
    L=[];c=lambda n,x:L.append(n+'|'+' '.join('%g'%v for v in x))
    for n,X in(('teint',TEINTS),('poil',POILS),('tissu',TISSUS)): [c(n,x) for x in X]
    for g,n,*_ in CURSEURS: L.append('curseur|%s|%s'%(g,n))
    for i,(n,_) in enumerate(YEUX): L.append('yeux|%s||Personnage/yeux_%d|0|0|'%(n,i))
    for i,(n,m) in enumerate(COIFFURES): L.append('coiffure|%s|%s||1|0|coiffure_%d'%(n,m or '',i))
    for i,(n,m) in enumerate(BARBES): L.append('barbe|%s|%s||1|0|barbe_%d'%(n,','.join(m),i))
    for i,(n,m) in enumerate(SOURCILS): L.append('sourcils|%s|%s||0|0|sourcils_%d'%(n,m,i))
    for s,H,B,S in(('f',HAUTS_F,BAS_F,CHAUSSURES_F),('h',HAUTS_H,BAS_H,CHAUSSURES_H)):
        for r,X in(('haut',H),('bas',B)):
            for i,x in enumerate(X): L.append('%s_%s|%s|%s|Personnage/%s_%s_%d|%d|%d|%s_%s_%d'%(r,s,x[0],x[1],s,r,i,x[2] is None or hasattr(x[2],'teinte'),x[0].startswith('Robe'),s,r,i))
        for i,(n,m) in enumerate(S): L.append('chaussures_%s|%s|%s|Personnage/%s_chaussures_%d|%d|0|%s_chaussures_%d'%(s,n,m or '',s,i,m is not None,s,i))
    return '\n'.join(L)+'\n'
