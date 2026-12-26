"""Garde-robe d'essai : textures préparées, corps caché sous les vêtements, personnages."""
import os
from perso import *; from rendu import rendu,img
T=U+'Textures/';O=TRAVAIL+'tex/';os.makedirs(O,exist_ok=True)
CORPS=['UMA30_Body_UDIM100%d'%i for i in(1,2,3,4,5)]
def prepare():
    a=np.asarray(Image.open(T+'Fem_Eyes_base_desaturated.png').convert('RGB').resize((512,512),Image.LANCZOS),float)/255
    s=a.max(2)-a.min(2);bl=np.clip((a[:,:,2]-a[:,:,0])*4,0,1)[:,:,None];g=a.mean(2,keepdims=True);b=np.clip(g*np.array([.62,.36,.20]),0,1);Image.fromarray((np.clip(a*(1-bl)+b*bl,0,1)*255).astype('uint8')).save(O+'yeux.png')
prepare()
W_=U+'Wearables/Textures/'
def efface(nom,rects,mode='copie'):
    # rects en 400e de la texture : (x0,y0,x1,y1,dx,dy) = zone à recouvrir, et décalage du tissu voisin recopié
    a=np.asarray(Image.open(W_+nom+'.png').convert('RGB').resize((1024,1024),Image.LANCZOS)).copy();k=1024/400
    for x0,y0,x1,y1,dx,dy in rects:
        x0,y0,x1,y1,dx,dy=[round(q*k) for q in(x0,y0,x1,y1,dx,dy)]
        if dx or dy: a[y0:y1,x0:x1]=a[y0+dy:y1+dy,x0+dx:x1+dx]
        else: a[y0:y1,x0:x1]=np.median(np.r_[a[y0-3:y0,x0:x1].reshape(-1,3),a[y1:y1+3,x0:x1].reshape(-1,3)],axis=0)
    Image.fromarray(a).save(O+nom+'.png');return O+nom+'.png'
PROPRE={'tanktop_yellow':efface('tanktop_yellow_D',[(65,24,78,50,16,0)]),'skirt_turquoise':efface('skirt_turquoise_D',[(206,226,252,238,0,-14)]),
 'shoe_low_white':efface('shoe_low_white_D',[(152,168,188,194,0,0)]),'male_shorts_black_cotton':efface('shorts_black_cotton_D',[(331,322,344,360,-16,0)]),
 'tshirt_turquoise':efface('tshirt_turquoise_D',[(266,202,294,214,0,16)]),'male_shoes_tall_turquoise':efface('shoes_tall_turquoise_D',[(186,321,216,350,0,0)]),'shoes_tall_turquoise.001':O+'shoes_tall_turquoise_D.png'}
def coudre(m):
    return np.unique(np.round(m['v'],4),axis=0,return_inverse=True)[1].ravel()
def dos(P,vet,d=.035):
    """Cache les sommets du corps recouverts par un tissu : rayon vers l'extérieur qui rencontre un vêtement."""
    C=[m for m in P if m['nom'] in vet]
    if not C: return
    haut=C[0]
    for m in P:
        bas=len(C)>1 and m is C[1]
        if not bas and (m['nom'] not in CORPS or m['nom'].endswith('1001')): continue
        if bas and m['nom'].startswith(('skirt','dress')): continue
        v,n=m['v'],m['n'];cv=np.concatenate([np.r_[x['v'],x['v'][x['t0']].mean(1)] for x in ([haut] if bas else C)]);cv=cv[(cv>v.min(0)-.05).all(1)&(cv<v.max(0)+.05).all(1)]
        if not len(cv): continue
        c=np.zeros(len(v),bool)
        for i in range(0,len(v),400):
            D=cv[None]-v[i:i+400,None];l=(D*n[i:i+400,None]).sum(2);p=np.linalg.norm(D-l[...,None]*n[i:i+400,None],axis=2);k=(l>-.015)&(l<d)&(p<.02);
            # il faut du tissu de plusieurs côtés, sinon on est au bord d'une manche ou d'un col
            near=(np.linalg.norm(D,axis=2)<.035);q=D-l[...,None]*n[i:i+400,None];t1=np.cross(n[i:i+400],[.3,.9,.2]);t1/=np.linalg.norm(t1,axis=1,keepdims=True);t2=np.cross(n[i:i+400],t1)
            a=(q*t1[:,None]).sum(2);b=(q*t2[:,None]).sum(2);c[i:i+400]=k.any(1)&((near&(a>.004)).any(1)&(near&(a<-.004)).any(1)&(near&(b>.004)).any(1)&(near&(b<-.004)).any(1))
        rentre=c.copy()
        for _ in range(1):
            ok=c[m['t']].all(1);b=np.zeros(len(v),bool);b[m['t'][~ok].ravel()]=True;co=coudre(m)
            bb=np.zeros(co.max()+1,bool);np.logical_or.at(bb,co,b|~c);c=c&~bb[co]
        m['cache']=c;m['v']=v-n*(.02 if not bas else .012)*rentre[:,None]
def peau(ton):
    return {b:T+'AlternateSkins/UMA_AA_BaseColor.100%d.png'%(i+1) for i,b in enumerate(CORPS)},{b:ton for b in CORPS}
def perso(homme,ton,cheveux,coul,vet,reglages={},formes={},lod=0,sourcils='Eyebrows_Average',bras=None,lodc=None,extra=()):
    tx,te=peau(ton);noms=CORPS+['UMA30_Eyes',sourcils]+([cheveux] if cheveux else [])+list(extra)+[v if isinstance(v,str) else v[0] for v in vet]
    tx['UMA30_Eyes']=O+'yeux.png'
    tx.update(PROPRE)
    if cheveux and cheveux.startswith('Hair'): tx[cheveux]=T+'Hair/HairAtlasDiffuse_New2.png';te[cheveux]=coul
    tx[sourcils]=SRC;te[sourcils]=coul
    for v in vet:
        if not isinstance(v,str): te[v[0]]=v[1]
    P,K,W=assemble(noms,homme=homme,tex=tx,teinte=te,reglages=reglages,formes=formes,lod=lod,lods={cheveux:lod if lodc is None else lodc},bras=bras)
    N=[v if isinstance(v,str) else v[0] for v in vet]
    for m in P:
        if m['nom']==cheveux or m['nom'].startswith(('Eyebrow','Beard','Must')): m.update(poil=True,coupe=.35,mono=True,brillant=.10)
        if m['nom']=='UMA30_Eyelashes': m.update(poil=True,coupe=.4,c=(.05,.04,.04),mono=True,brillant=0)
        if m['nom']=='UMA30_Eyes': m.update(brillant=.5)
        if m['nom'] in N: m.update(brillant=.03)
        if m['nom'] in N and not isinstance(vet[N.index(m['nom'])],str) and len(vet[N.index(m['nom'])])>2: m['mono']=True
    dos(P,N);return P
import glob
SRC=[p for p in glob.glob(U+'**/HDEyeBrows*.png',recursive=True) if 'Icon' not in p][0]
