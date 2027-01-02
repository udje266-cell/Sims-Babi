"""Fabrique la planche des émojis (Resources/Icones/emojis_planche.png) et leur liste (Resources/emojis.txt), à partir de la police libre Noto Color Emoji.

Usage : python3 emojis.py   (il faut Pillow avec raqm, et la police dans /usr/share/fonts/truetype/noto)
"""
import os
import json
from PIL import Image, ImageDraw, ImageFont
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','Assets','SimsBabi','Resources')
F=ImageFont.truetype('/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf',109)
ONE=F.getlength('😂')
def single(s):
    if abs(F.getlength(s)-ONE)>1: return False
    return True
miss=F.getmask('\U0001FBFF',mode='RGBA').getbbox()
def drawn(s):
    im=Image.new('RGBA',(136,128)); ImageDraw.Draw(im).text((0,0),s,font=F,embedded_color=True)
    return im if im.getbbox() else None
base=[]
rng=list(range(0x203C,0x3300))+list(range(0x1F000,0x1FB00))+[0xA9,0xAE]
for c in rng:
    if 0x1F1E6<=c<=0x1F1FF or 0x1F3FB<=c<=0x1F3FF or c in (0x200D,0x20E3,0xFE0F): continue
    s=chr(c)
    try: b=F.getmask(s,mode='RGBA').getbbox()
    except Exception: continue
    if b and single(s): base.append(s)
print('base',len(base),miss)
V='\uFE0F'; Z='\u200D'
keys=[k+V+'\u20E3' for k in '0123456789#*']
RI=[chr(0x1F1E6+i) for i in range(26)]
flags=[a+b for a in RI for b in RI if single(a+b)]
extra=['🏴'+''.join(chr(0xE0000+ord(c)) for c in t)+'\U000E007F' for t in ('gbeng','gbsct','gbwls')]
prof=['⚕'+V,'⚖'+V,'✈'+V,'🌾','🍳','🍼','🎓','🎤','🎨','🏫','🏭','💻','💼','🔧','🔬','🚀','🚒','🦯','🦼','🦽','🦰','🦱','🦳','🦲','🎄']
z=[p+Z+q for p in '👨👩🧑' for q in prof]
g='👮🕵💂👷👳👱🙍🙎🙅🙆💁🙋🧏🙇🤦🤷💆💇🚶🧍🧎🏃👯🧖🧗🏌🏄🚣🏊⛹🏋🚴🚵🤸🤼🤽🤾🤹🧘🧙🦸🦹🧚🧛🧜🧝🧞🧟🤵👰🧔'
z+=[p+(V if p in '🕵🏌⛹🏋' else '')+Z+q+V for p in g for q in '♂♀']
z+=['❤'+V+Z+'🔥','❤'+V+Z+'🩹','👁'+V+Z+'🗨'+V,'😮‍💨','😵‍💫','😶‍🌫️','🏳️‍🌈','🏳️‍⚧️','🏴‍☠️','🐕‍🦺','🐈‍⬛','🐻‍❄️','🐦‍⬛','🐦‍🔥','🍋‍🟩','🍄‍🟫','⛓️‍💥','🙂‍↔️','🙂‍↕️','🧑‍🤝‍🧑','👨‍👩‍👦','👨‍👩‍👧','👨‍👩‍👧‍👦','👩‍❤️‍👨','👩‍❤️‍💋‍👨','👨‍👦','👩‍👦','👨‍👧','👩‍👧']
z=[s for s in dict.fromkeys(z) if single(s)]
tones=[chr(0x1F3FB+i) for i in range(5)]
t=[]
im0={}
for s in base:
    if single(s+tones[3]) and len(F.getmask(s+tones[3],mode='RGBA'))>=0:
        t+= [s+k for k in tones]
print('keys',len(keys),'flags',len(flags),'zwj',len(z),'tones',len(t),'total',len(base)+len(keys)+len(flags)+len(z)+len(t)+3)
d=dict(base=base,keys=keys,flags=flags+extra,zwj=z,tones=t)
codes='AC AD AE AF AG AI AL AM AO AQ AR AS AT AU AW AX AZ BA BB BD BE BF BG BH BI BJ BL BM BN BO BQ BR BS BT BV BW BY BZ CA CC CD CF CG CH CI CK CL CM CN CO CP CR CU CV CW CX CY CZ DE DG DJ DK DM DO DZ EA EC EE EG EH ER ES ET EU FI FJ FK FM FO FR GA GB GD GE GF GG GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU IC ID IE IL IM IN IO IQ IR IS IT JE JM JO JP KE KG KH KI KM KN KP KR KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD ME MF MG MH MK ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT PW PY QA RE RO RS RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN SO SR SS ST SV SX SY SZ TA TC TD TF TG TH TJ TK TL TM TN TO TR TT TV TW TZ UA UG UM UN US UY UZ VA VC VE VG VI VN VU WF WS XK YE YT ZA ZM ZW'.split()
flags=[''.join(chr(0x1F1E6+ord(c)-65) for c in x) for x in codes]
al=d['base']+d['keys']+flags+d['flags'][-3:]+d['zwj']+d['tones']
CELL=40; N=51
print(len(al)); assert len(al)<=N*N
A=Image.new('RGBA',(2048,2048))
for i,s in enumerate(al):
    im=Image.new('RGBA',(136,136)); ImageDraw.Draw(im).text((0,4),s,font=F,embedded_color=True)
    im=im.convert('RGBa').resize((CELL-2,CELL-2),Image.LANCZOS).convert('RGBA')
    A.paste(im,((i%N)*CELL+1,(i//N)*CELL+1))
A.save(os.path.join(ROOT,'Icones','emojis_planche.png'),optimize=True)
# sans U+FE0F : la recherche l'ignore
open(os.path.join(ROOT,'emojis.txt'),'w',encoding='utf-8').write('\n'.join(s.replace('\uFE0F','') for s in al))
