"""Essai, hors du jeu : tissus et peau des enfants. Usage : tissus_enfants.py <dossier déjà rempli par soin.py et couturier.py>"""
import sys; S=sys.argv[1].rstrip('/')+'/'; import os; sys.path.insert(0,os.path.join(os.path.dirname(os.path.abspath(__file__)),'..'))
import numpy as np, couturier as c, vestiaire as v, etoffes, soin
from PIL import Image
C=v.C
def vichy(p,u,w,a='1f3a7a',pas=.022):
    x,y=(u/pas%1<.5)*1.,(w/pas%1<.5)*1.
    k=(x+y)[...,None]/2
    r=np.array(C('f6f5f1'))*(1-k)+np.array(C(a))*k
    fil=.03*np.sin(u*2*np.pi/.0016)*np.sin(w*2*np.pi/.0016)
    return r+fil[...,None]
def uni(p,u,w,a='1f2c55'):
    return np.ones(u.shape+(3,))*np.array(C(a))*(1+.03*v.grain(3,1.2))[...,None]
def ligne(p,u,w,a='f2b53a',b='2f8f83',d='f7f1e2'):
    y=w%.12
    r=np.ones(u.shape+(3,))*np.array(C(a)); r[y<.040]=C(b); r[(y>.046)&(y<.054)]=C(d); return r
v.vichy,v.uni,v.ligne=vichy,uni,ligne
def tee(n,mat,*args):
    def peint(p):
        u,w,m=v.patron(p); return getattr(v,mat)(p,u,w,*args)
    return etoffes.tee(n,'male_tshirt_white',peint)
def fait(i):
    if i==0: tee('e_v_tee_vichy','vichy')
    if i==1: c.im_pan('e_v_jupe_vichy','f','jupe_midi','vichy')
    if i==2: c.im_pan('e_v_jupe_marine','f','jupe_midi','uni')
    if i==3: tee('e_v_tee_rayures','ligne')
    if i==4: tee('e_v_tee_palmes','feuillage','f4ead0','c23b2e','1d6b4f','17233f')
    if i==5: peau()
    return i
def peau():
    a=np.asarray(Image.open(S+'peau_soin_h.png').convert('RGB'),float); H,W=a.shape[:2]
    y,x=np.mgrid[0:H,0:W]; x,y=(x+.5)/W*900,(y+.5)/H*450
    ton=np.median(a[(np.abs(x-225)<25)&(np.abs(y-120)<12)],0)
    k=np.zeros((H,W))
    def o(cx,cy,rx,ry,f):
        global_=np.clip(1.7-1.7*np.hypot((x-cx)/rx,(y-cy)/ry),0,1)*f; np.maximum(k,global_,out=k)
    for cx in (115,335): o(cx,332,70,50,.95)
    o(225,349,40,14,.9); o(225,304,52,20,.42); o(225,250,34,38,.45)
    for cx in (169,280): o(cx,212,48,34,.62)
    r=a+(ton-a)*k[...,None]
    # Des joues un peu plus chaudes.
    for cx in (125,325):
        g=np.exp(-((x-cx)/38)**2-((y-275)/26)**2)[...,None]; r=r*(1-.10*g)+np.array([214,104,84])*.10*g
    Image.fromarray(r.clip(0,255).round().astype('uint8')).save(S+'peau_jeune_soin.png')
from concurrent.futures import ProcessPoolExecutor
with ProcessPoolExecutor(3) as x: print(list(x.map(fait,range(6))))
