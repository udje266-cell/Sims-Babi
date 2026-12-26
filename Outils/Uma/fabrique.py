"""Fabrique tous les fichiers du personnage lus par le jeu : squelettes, morceaux, réglages et textures.
UMA=<dossier d'UMA> python3 fabrique.py [mailles|textures|squelettes]"""
import io,os,struct,sys
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from PIL import Image
from perso import *
from garderobe import *
from tissus import ecrit as ecrit_t,flou
import tresses,functools,jupes
from formes import CORPS as FORMES_CORPS,formes_du_corps,Peau,ecarte,suivre,bouche,soude,lisse,recoud,lie
RES=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Assets/SimsBabi/Resources'))+'/'
OUT=RES+'Personnage/';TEX=RES+'Textures/Personnage/'
CORPS=['UMA30_Body_UDIM100%d'%i for i in(1,2,3,4,5)]
FORMES_VISAGE=['GauntFace','ChubbyFace','SmallNose','BigNose','ThinLips','FullLips']
FORMES=FORMES_VISAGE+FORMES_CORPS
# place de chaque texture dans la planche du corps (x, y, taille) sur 2x1, et dans celle des cheveux
PLACE_CORPS={0:(0,0,1),1:(1,0,.5),2:(1.5,0,.5),3:(1,.5,.5),4:(1.5,.5,.5)}
PLACE_POILS=dict(cheveux=(0,0,1),sourcils=(1,0,.5),barbe=(1.5,0,.5),tresse=(1,.5,.25),plein=(1.25,.5,.25),crepu=(1.5,.5,.5))
MAPB='Hips LowerBack Spine Spine1 Neck Head LeftShoulder LeftArm LeftForeArm LeftHand LeftUpLeg LeftLeg LeftFoot LeftToeBase RightShoulder RightArm RightForeArm RightHand RightUpLeg RightLeg RightFoot RightToeBase Position'.split()
def planche(uv,p):
    x,y,k=p;u=np.clip(uv[:,0],.001,.999)*k+x;v=(1-np.clip(uv[:,1],.001,.999))*k+y;return np.c_[u/2,1-v]
class Morceau:
    """Sommets debout (y en haut, z devant), trois niveaux de détail, quatre os par sommet."""
    def __init__(s,nom,v,n,uv,os_,poids,niveaux): s.nom,s.v,s.n,s.uv,s.os,s.w,s.niv,s.formes=nom,v,n,uv,os_,poids,niveaux,{}
def monde_repos():
    global _W
    try: return _W
    except NameError: pass
    K=Squelette([slot(n) for n in TOUS]);_W=(K,K.monde());return _W
def tous():
    N=set(CORPS+['UMA30_Eyes'])
    for L in(HAUTS_F,BAS_F,HAUTS_H,BAS_H): N|={x[1] for x in L}
    for L in(CHAUSSURES_F,CHAUSSURES_H,COIFFURES,SOURCILS): N|={x[1] for x in L if x[1] in SL}
    for _,b in BARBES: N|=set(b)
    return sorted(N-{'jupe'})
TOUS=tous()
# les doigts ne bougent dans aucun geste du jeu : la main les porte, et le téléphone suit moins d'os
doigt=lambda n:n[:n.index('Hand')+4] if 'HandFinger' in n else n
def lire(nom,homme=False,niveaux=(1,2,4),formes=False):
    s=slot(nom);K,W=monde_repos();v=s.v.copy();n=s.n.copy()
    if homme and 'MaleBody20' in s.bs: v+=s.bs['MaleBody20'][0];n+=s.bs['MaleBody20'][1] if len(s.bs['MaleBody20'][1]) else 0
    M=np.array([W[h]@b if h in W else np.eye(4) for h,b in zip(s.hash,s.bind)]);B=np.einsum('ij,ijkl->ikl',s.bw,M[s.bi])
    p=np.einsum('ikl,il->ik',B,np.c_[v,np.ones(len(v))])[:,:3];q=np.einsum('ikl,il->ik',B[:,:3,:3],n);q/=np.linalg.norm(q,axis=1,keepdims=True)+1e-9
    nm=np.array([doigt(K.b[h]['name']) if h in K.b else 'Hips' for h in s.hash],object);w=np.where(s.bw>.012,s.bw,0);w/=w.sum(1,keepdims=True)
    m=Morceau(nom,p,q,s.uv.copy(),nm[s.bi],w,[s.lod(k) for k in niveaux])
    if formes:
        for f in FORMES_VISAGE:
            if f in s.bs: m.formes[f]=np.einsum('ikl,il->ik',B[:,:3,:3],s.bs[f][0])
    return m
def colle(L,nom):
    o=0;T=[[],[],[]];F={f:[] for f in FORMES}
    for m in L:
        for k in range(3): T[k].append(m.niv[k]+o)
        for f in FORMES: F[f].append(m.formes.get(f,np.zeros_like(m.v)))
        o+=len(m.v)
    r=Morceau(nom,*[np.concatenate([getattr(m,a) for m in L]) for a in('v','n','uv','os','w')],[np.concatenate(t) for t in T]);r.formes={f:np.concatenate(x) for f,x in F.items() if any(np.abs(q).max()>1e-4 for q in x)};return r
def serre(m,masques=()):
    """Retire les sommets dont aucun niveau ne se sert."""
    u=np.unique(np.concatenate([t.ravel() for t in m.niv]));re=np.zeros(len(m.v),int);re[u]=np.arange(len(u))
    for a in('v','n','uv','os','w'): setattr(m,a,getattr(m,a)[u])
    m.niv=[re[t] for t in m.niv];m.formes={f:d[u] for f,d in m.formes.items()};return m
@functools.lru_cache(None)
def peau(homme): return Peau(corps(homme))
@functools.lru_cache(None)
def corps(homme):
    L=[]
    for i,n in enumerate(CORPS): m=lire(n,homme,formes=True);m.uv=planche(m.uv,PLACE_CORPS[i]);L.append(m)
    return lie(formes_du_corps(recoud(serre(colle(L,'corps')))))
def cuir():
    """Le cuir chevelu sombre sous les cheveux. Dans UMA il est couché et sans os connu : on le redresse et la tête le porte."""
    v,n,_,s=tresses.crane();N=len(v);co,e=soude(v,s.lod(0));n=lisse(n,co,e,1);n/=np.linalg.norm(n,axis=1,keepdims=True);return Morceau('cuir',v,n,planche(np.full((N,2),.5),PLACE_POILS['plein']),np.array([['Head','Hips','Hips','Hips']]*N,object),np.tile([1.,0,0,0],(N,1)),[s.lod(k) for k in(1,2,4)])
def poil(nom,homme=False):
    if nom in('tresses','tresses_carre','nattes','locks'):
        if nom=='nattes': g=[tresses.nattes(13,18,5),tresses.nattes(13,12,4),tresses.nattes(13,7,3)]
        else:
            a={'tresses':(.0185,.52,.0060,.0042),'tresses_carre':(.0185,.26,.0060,.0048),'locks':(.0170,.17,.0078,.0058)}[nom];q={'tresses':((13,4),(8,3),(5,2)),'tresses_carre':((9,4),(6,3),(4,2)),'locks':((7,4),(5,3),(3,2))}[nom];g=[tresses.meches(*a,*k) for k in q]
        sc=tresses.crane();v0,n0=sc[0],sc[1];L=[]
        for k,(v,n,u,t) in enumerate(g):
            y=v[:,1];O=np.array([['Head','Neck','Spine1','Hips']]*len(v),object);a=np.clip((y-1.62)/.12,0,1);b=np.clip((1.62-y)/.14,0,1);W=np.c_[a,(1-a)*(1-b),(1-a)*b,0*a]
            T=[np.zeros((0,3),int)]*3;T[k]=t;L.append(Morceau(nom,v,n,planche(np.c_[u[:,0],(u[:,1]*.25)%1],PLACE_POILS['tresse']),O,W,T))
        # le cuir chevelu sombre sous les tresses
        c=cuir();c.v=c.v+c.n*.0045;L.append(c);return serre(colle(L,nom))
    if nom in('afro','afro_court'):
        R,cs={'afro':(.078,(14,9,6)),'afro_court':(.026,(9,6,4))}[nom];L=[]
        for k,c in enumerate(cs):
            for i,(v,n,u,t,q) in enumerate(tresses.coques(R,c,etage=(1,1,2)[k])):
                w=planche((u*.94+.03)*.5+[(0,.5),(.5,.5),(0,0),(.5,0)][q],PLACE_POILS['crepu']);T=[np.zeros((0,3),int)]*3;T[k]=t;L.append(Morceau(nom,v,n,w,np.array([['Head','Hips','Hips','Hips']]*len(v),object),np.tile([1.,0,0,0],(len(v),1)),T))
        c=cuir();c.v=c.v+c.n*.0045;L.append(c);return serre(colle(L,nom))
    s=slot(nom);z=[int(c)//3 for a,c in s.lods];lim=(9300,4700,1300) if nom.startswith('Hair') else (3000,1600,400);N=[next((i for i,q in enumerate(z) if q<=l),len(z)-1) for l in lim]
    m=lire(nom,niveaux=N);p='cheveux' if nom.startswith('Hair') else 'sourcils' if nom.startswith('Eyebrow') else 'barbe';m.uv=planche(m.uv%1.0001 if p!='sourcils' else m.uv,PLACE_POILS[p])
    if nom.startswith('Hair'): c=cuir();c.v=c.v+c.n*.0035;m=colle([m,c],nom)
    return serre(m)
def claquettes(homme):
    """Semelle taillée sur le contour du pied, et une bride sur le dessus."""
    p=lire(CORPS[4],homme);q=lire(CORPS[3],homme);b=min([p,q],key=lambda m:m.v[:,1].min());L=[]
    for c in(-1,1):
        f=b.v[(np.sign(b.v[:,0])==c)&(b.v[:,1]<.10)];z0,z1=f[:,2].min()-.012,f[:,2].max()+.012;H=[]
        for z in np.linspace(z0,z1,13):
            k=f[np.abs(f[:,2]-np.clip(z,z0+.02,z1-.02))<.014];H.append((k[:,0].min()-.006,k[:,0].max()+.006,z))
        bas=f[:,1].min();g=[(x0,z) for x0,_,z in H]+[(x1,z) for _,x1,z in H[::-1]];g=np.array(g);mid=g.mean(0);g[[0,12,13,25]]=g[[0,12,13,25]]*.55+np.r_[[mid*0+[mid[0],g[0,1]]],[[mid[0],g[12,1]]],[[mid[0],g[12,1]]],[[mid[0],g[0,1]]]]*.45
        n=len(g);V=[];N=[];T=[]
        for y,ny in((bas+.004,1),(bas-.020,-1)):
            o=len(V);V+=[(x,y,z) for x,z in g];N+=[(0,ny,0)]*n
            for i in range(12): a,d=o+i,o+n-1-i;t=[(a,a+1,d),(a+1,d-1,d)];T+=t if ny>0 else [x[::-1] for x in t]
        o=len(V)
        for y in(bas+.004,bas-.020):
            for x,z in g: e=np.array([x,0,z])-[mid[0],0,mid[1]];V.append((x,y,z));N.append(e/np.linalg.norm(e))
        for i in range(n): a,d=o+i,o+(i+1)%n;T+=[(a,a+n,d),(d,a+n,d+n)]
        # bride : un arc au-dessus des orteils
        o=len(V);zs=np.linspace(z0+(z1-z0)*.60,z0+(z1-z0)*.80,4)
        for z in zs:
            k=f[np.abs(f[:,2]-z)<.012];x0,x1=k[:,0].min()-.008,k[:,0].max()+.008;h=k[:,1].max()+.010
            for a in np.linspace(0,np.pi,9): x=(x0+x1)/2-np.cos(a)*(x1-x0)/2;V.append((x,bas+(h-bas)*np.sin(a)**.55,z));N.append((-np.cos(a),np.sin(a),.15))
        for i in range(3):
            for j in range(8): a=o+i*9+j;t=[(a,a+9,a+1),(a+1,a+9,a+10)];T+=t+[x[::-1] for x in t]
        V=np.array(V);N=np.array(N,float);N/=np.linalg.norm(N,axis=1,keepdims=True);T=np.array(T);cote='Left' if (b.v[b.os[:,0]=='LeftFoot'][:,0].mean()*c>0) else 'Right'
        # sens des faces : la normale doit sortir
        e=np.einsum('ij,ij->i',np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]),N[T].mean(1));T[e<0]=T[e<0][:,::-1]
        w=np.clip((V[:,2]-(z0+(z1-z0)*.62))/.06,0,1);uv=np.where(np.arange(len(V))[:,None]>=o,[.75,.5],[.25,.5]);L.append(Morceau('claquettes',V,N,uv.astype(float),np.array([[cote+'Foot',cote+'ToeBase','Hips','Hips']]*len(V),object),np.c_[1-w,w,0*w,0*w],[T]*3))
    return colle(L,'claquettes')
def ecrit(m,chemin,masques=[],teinte=True):
    f=io.BytesIO();N=sorted(set(m.os[m.w>0]));ix={n:i for i,n in enumerate(N)};v=m.v;lo,hi=v.min(0),v.max(0);e=np.maximum(hi-lo,1e-6)
    f.write(struct.pack('<B',len(N)));[f.write(struct.pack('<B',len(n))+n.encode()) for n in N]
    f.write(struct.pack('<H6f',len(v),*lo,*e));f.write(np.round((v-lo)/e*65535).astype('<u2').tobytes());f.write(np.round(m.n*127).clip(-127,127).astype('i1').tobytes());f.write(np.round(m.uv.clip(0,1)*65535).astype('<u2').tobytes())
    I=np.vectorize(lambda n:ix.get(n,0))(m.os).astype('u1');w=np.round(m.w*255).astype(int);w[np.arange(len(w)),w.argmax(1)]+=255-w.sum(1);I[w==0]=0;f.write(I.tobytes());f.write(w.astype('u1').tobytes())
    for t in m.niv: f.write(struct.pack('<H',len(t)));f.write(t.astype('<u2').tobytes())
    f.write(struct.pack('<B',len(m.formes)))
    for n,d in m.formes.items():
        k=np.nonzero(np.abs(d).max(1)>5e-5)[0];s=np.abs(d).max();f.write(struct.pack('<BHf',FORMES.index(n),len(k),s/127));f.write(k.astype('<u2').tobytes());f.write(np.round(d[k]/s*127).astype('i1').tobytes())
    f.write(struct.pack('<B',len(masques)))
    for n,b in masques: q=np.packbits(b,bitorder='little').tobytes();f.write(struct.pack('<B',len(n))+n.encode()+struct.pack('<H',len(q))+q)
    os.makedirs(os.path.dirname(chemin),exist_ok=True);open(chemin,'wb').write(f.getvalue());return len(f.getvalue()),[len(t) for t in m.niv],len(v)
def couvert(v,n,C,d=.035):
    """Vrai là où un tissu passe au-dessus de la peau, avec du tissu tout autour."""
    T=np.concatenate([C.niv[0]]);cv=np.r_[C.v,C.v[T].mean(1)];c=np.zeros(len(v),bool);lo,hi=cv.min(0)-.03,cv.max(0)+.03;I=np.nonzero(((v>lo)&(v<hi)).all(1))[0]
    for i in range(0,len(I),300):
        J=I[i:i+300];q=v[J];z=cv[(cv>q.min(0)-.05).all(1)&(cv<q.max(0)+.05).all(1)]
        if not len(z): continue
        D=z[None]-q[:,None];m=n[J];l=(D*m[:,None]).sum(2);r=D-l[...,None]*m[:,None];p=np.linalg.norm(r,axis=2);k=((l>-.015)&(l<d)&(p<.024)).any(1);near=np.linalg.norm(D,axis=2)<.040
        t1=np.cross(m,[.3,.9,.2]);t1/=np.linalg.norm(t1,axis=1,keepdims=True);t2=np.cross(m,t1);a=(r*t1[:,None]).sum(2);b=(r*t2[:,None]).sum(2);c[J]=k&(near&(a>.004)).any(1)&(near&(a<-.004)).any(1)&(near&(b>.004)).any(1)&(near&(b<-.004)).any(1)
    return c
def dedans(c,v,marge=.035):
    """Garde la peau visible sur quelques centimètres sous le bord du tissu : sinon on voit un vide à l'encolure et aux manches."""
    L=v[~c];r=c.copy();J=np.nonzero(c)[0]
    for i in range(0,len(J),300):
        q=v[J[i:i+300]];z=L[((L>q.min(0)-marge)&(L<q.max(0)+marge)).all(1)]
        if len(z): r[J[i:i+300]]=np.linalg.norm(q[:,None]-z[None],axis=2).min(1)>marge
    return r
def bord(c,v,T):
    """Recule d'un rang la zone cachée, coutures comprises."""
    co=np.unique(np.round(v,4),axis=0,return_inverse=True)[1].ravel();b=np.zeros(len(v),bool);b[T[~c[T].all(1)].ravel()]=True;bb=np.zeros(co.max()+1,bool);np.logical_or.at(bb,co,b|~c);return c&~bb[co]
def piece(nom,V,N,U_,T): return Morceau(nom,V,N,U_,np.array([['Hips','LeftUpLeg','RightUpLeg','Hips']]*len(V),object),np.tile([1.,0,0,0],(len(V),1)),T)
def coupe_jupe(double=True):
    m=piece('jupe',*jupes.tissu(corps(False)));return colle([m,piece('jupe',*jupes.fond(corps(False),jupes.OURLET,.026,[.5,.03]))],'jupe') if double else m
def jupe(m):
    """Sous les hanches, le tissu suit les deux cuisses en douceur : un sommet pris par une seule jambe ferait une pointe."""
    b=m.v[:,1]<1.12;t=np.clip(m.v[:,0]/.28+.5,0,1);t=t*t*(3-2*t);n=np.clip((1.12-m.v[:,1])/.16,0,1);m.os[b]=['LeftUpLeg','RightUpLeg','Hips','Hips'];W=np.c_[(1-t)*.98*n,t*.98*n,1-.98*n,0*t];m.w[b]=W[b];return m
def porte(m,nom,role,h):
    """Ajuste un vêtement au corps : ni dedans, ni flottant. Une jupe garde ses propres attaches sous les hanches."""
    p=peau(h)
    if nom.startswith('dress'): m=jupes.arrondit(m,corps(h));b=m.v[:,1].argmin();m=colle([m,piece(nom,*jupes.fond(corps(h),m.v[b,1],.022,m.uv[b]))],nom)
    m=ecarte(m,p,.003 if role=='chaussures' else .005 if role=='bas' else .008)
    if role=='chaussures': return suivre(m,p)
    y=m.v[:,1]
    if nom.startswith(('jupe','dress')): m=jupe(m)
    return suivre(m,p,np.clip((y-.98)/.10,0,1) if nom.startswith(('jupe','dress')) else np.ones(len(y)))
def habit(a):
    sexe,nom,role,hauts=a;h=sexe=='h'
    B=corps(h);m=claquettes(h) if nom=='claquettes' else coupe_jupe() if nom=='jupe' else lire(nom,h);M=[]
    # la veste à capuche est ouverte : un débardeur clair dessous
    if nom=='Hoodie_turquoise': d=lire('tanktop_yellow');d.uv[:]=[.012,.988];d.v=d.v-d.n*.002;m=colle([m,d],nom)
    m=porte(serre(m),nom,role,h)
    if role=='haut' or role=='bas':
        c=couvert(B.v,B.n,m)
        if role=='bas':
            # un pantalon fait le tour des jambes : entre l'ourlet et la ceinture, rien ne se voit, plis compris
            jambe=np.array(['Leg' in x or x in('Hips','LeftGluteus','RightGluteus') or x.startswith('LowerBack') for x in B.os[:,0]]);y=B.v[:,1];c|=jambe&(y>m.v[:,1].min()+(.14 if nom=='jupe' else .05))&(y<m.v[:,1].max()-.06)
        M.append(('corps',dedans(bouche(c,B),B.v)))
    if role=='chaussures' and nom!='claquettes':
        haut=m.v[:,1].max();ped=np.array(['Foot' in x or 'Toe' in x for x in B.os[:,0]]);M.append(('corps',couvert(B.v,B.n,m)&(B.v[:,1]<haut-.012)|(ped&(B.v[:,1]<haut-.03))))
    if role=='chaussures':
        for t in hauts: M.append((t,couvert(m.v,m.n,porte(serre(lire(t,h)),t,'haut' if role!='chaussures' else 'bas',h),.05)))
    if role=='bas':
        for t in hauts: c=couvert(m.v,m.n,porte(serre(lire(t,h)),t,'haut' if role!='chaussures' else 'bas',h));M.append((t,bord(c,m.v,m.niv[0])))
    return (sexe,nom)+ecrit(m,OUT+sexe+'/'+nom+'.bytes',M)
def tete(n):
    """Coiffure, barbe ou sourcils. Le crâne caché par le cuir chevelu n'est pas dessiné : il ne peut plus traverser."""
    B=corps(False);M=[]
    if not n.startswith(('Beard','Mustache','Eyebrows')):
        c=cuir().v;c=c[np.newaxis] if c.ndim==1 else c;d=np.linalg.norm(B.v[:,None]-c[None],axis=2).min(1) if len(B.v)*len(c)<4e7 else np.concatenate([np.linalg.norm(q[:,None]-c[None],axis=2).min(1) for q in np.array_split(B.v,20)]);tete_=np.array(['Head' in x for x in B.os[:,0]])
        M.append(('corps',bord(tete_&(d<.012),B.v,B.niv[0])))
    return ('tete',n)+ecrit(suivre(poil(n),peau(False)),OUT+'tete/'+n+'.bytes',M)
def nu(s): ecrit(serre(lire('UMA30_Eyes',s=='h')),OUT+s+'/yeux.bytes');return ('corps',s)+ecrit(corps(s=='h'),OUT+s+'/corps.bytes')
def reglages():
    """Ce que fait chaque curseur, puis le poids, puis ce qui distingue une femme et un homme du modèle d'UMA."""
    f=io.BytesIO();N=[]
    def nm(x):
        if x not in N: N.append(x)
        return N.index(x)
    C_=[];X=np.linspace(0,1,9)
    def adn(nom,lut):
        """lut : de la position du curseur à la valeur donnée à UMA, où 0,5 est neutre."""
        E=[]
        for e in dna(nom):
            l=[e['lo']+(hermite(e['curve'],x) if e['curve'] else x)*(e['hi']-e['lo']) for x in lut]
            if e['k']=='BonePose': E.append((3,0,(0,0,0),l,[(nm(q[0]),*q[1],*(q[2] if q[2][3]>=0 else -q[2]),*q[3]) for q in poses(e['pose']) if np.abs(q[1]).max()>1e-6 or np.abs(q[2][:3]).max()>1e-6 or np.abs(q[3]-1).max()>1e-6]))
            else:
                k=dict(BoneScale=0,BoneTranslate=1,BoneRotate=2)[e['k']];v=e['v'] if k<2 else e['v']/np.linalg.norm(e['v'])*np.radians(e['angle']);E.append((k,nm(e['bone']),tuple(v),l,[]))
        return E
    forme=lambda n,l:(4,FORMES.index(n),(0,0,0),list(np.interp(X,np.linspace(0,1,len(l)),l)),[])
    for _,_,D,g,d,plage in CURSEURS: C_.append((FORMES.index(g) if g else 255,FORMES.index(d) if d else 255,[e for r in D for e in ([forme(*r)] if isinstance(r,tuple) else adn(r,.5+(X-.5)*plage))]))
    C_.append((255,255,[forme(n,l) for n,l in CORPULENCE]))
    for s in 'fh': C_.append((255,255,[(0,nm(b),tuple(v),[1.]*9,[]) for b,v in OS_FIXES[s]]+[e for r,x in VISAGE_FIXE[s] for e in adn(r,[x]*9)]+[forme(n,[x]*9) for n,x in FORMES_FIXES[s]]))
    f.write(struct.pack('<B',len(N)));[f.write(struct.pack('<B',len(n))+n.encode()) for n in N];f.write(struct.pack('<B',len(C_)))
    for g,d,E in C_:
        f.write(struct.pack('<BBB',g,d,len(E)))
        for k,b,v,l,P in E:
            f.write(struct.pack('<BB3f9fB',k,b,*v,*l,len(P)));[f.write(struct.pack('<B10f',*p)) for p in P]
    open(OUT+'reglages.bytes','wb').write(f.getvalue());return N
def taches():
    T=[]
    for s,H,B,S in(('f',HAUTS_F,BAS_F,CHAUSSURES_F),('h',HAUTS_H,BAS_H,CHAUSSURES_H)):
        hs=sorted({x[1] for x in H});T+=[(s,n,'haut',()) for n in hs]+[(s,n,'bas',hs) for n in sorted({x[1] for x in B})]+[(s,x[1],'chaussures',sorted({x[1] for x in B if x[0] not in('Short','Short de sport','Jupe','Jupe en pagne')})) for x in S if x[1]]
    return T
def mailles(lot=''):
    os.makedirs(OUT,exist_ok=True);reglages();open(OUT+'catalogue.txt','w').write(catalogue())
    with ProcessPoolExecutor(4) as x:
        for r in list(x.map(nu,'fh' if lot!='habits' else '')): print(r)
        po=[x.submit(tete,n) for n in ([] if lot=='habits' else [c[1] for c in COIFFURES+SOURCILS if c[1]]+sorted({b for _,q in BARBES for b in q}))];ha=[x.submit(habit,t) for t in taches()] if lot!='tetes' else []
        for q in po+ha: print(q.result(),flush=True)
T3=U+'Textures/'
def trouve(n):
    import glob
    return [q for q in glob.glob(U+'**/'+n+'.png',recursive=True)][0]
def tex_corps():
    o=np.zeros((1024,2048,3))
    for i in range(5):
        x,y,k=PLACE_CORPS[i];n=int(1024*k);a=np.asarray(Image.open(T3+'AlternateSkins/UMA_AA_BaseColor.100%d.png'%(i+1)).convert('RGB').resize((n,n),Image.LANCZOS),float)/255;o[int(y*1024):int(y*1024)+n,int(x*1024):int(x*1024)+n]=a
    # éclaircie pour que la teinte choisie puisse aller du plus foncé au plus clair ; le rouge est adouci
    g=o@[.3,.59,.11];o=o*.86+g[...,None]*.14;o=np.clip(o*1.55,0,1);Image.fromarray((o*255).astype('uint8')).save(TEX+'peau.png',optimize=True)
def poils_courts():
    """Les sourcils d'UMA sont des languettes : deux colonnes de cette image, à remplir de poils fins aux deux bouts."""
    q=np.zeros((512,512,2));q[...,0]=.7;r=np.random.default_rng(3);y=np.arange(160,304);t=np.clip((y-164)/134,0,1)
    for x0 in(3,96):
        for k in range(11):
            c=x0+6+k*8+r.uniform(-1.5,1.5);a,b=r.uniform(.12,.24),r.uniform(.70,.84);l=np.sin(np.pi*np.clip((t-a)/(b-a),0,1))**.5*2.6;d=c+3*np.sin(t*2+r.uniform(0,6))
            for i,yy in enumerate(y): x=np.arange(x0,x0+90);m=np.clip(l[i]-np.abs(x-d[i])+.5,0,1);q[yy,x0:x0+90,1]=np.maximum(q[yy,x0:x0+90,1],m);q[yy,x0:x0+90,0]=np.where(m>.5,.55+.03*(k%5),q[yy,x0:x0+90,0])
    return q
def tex_poils():
    o=np.zeros((1024,2048,2))
    def met(cle,a):
        x,y,k=PLACE_POILS[cle];n=int(1024*k);o[int(y*1024):int(y*1024)+n,int(x*1024):int(x*1024)+n]=a
    def poil_(p,n,moy=.80):
        a=np.asarray(Image.open(p).convert('RGBA'),float)/255;l=a[...,:3].mean(2);l=l/(l[a[...,3]>.5].mean()+1e-6)*moy;l=np.clip(l,0,1.);l=np.where(a[...,3]>.2,l,moy);q=np.dstack([l,a[...,3]]);return np.dstack([np.asarray(Image.fromarray((q[...,i]*255).astype('uint8')).resize((n,n),Image.LANCZOS),float)/255 for i in(0,1)])
    met('cheveux',poil_(T3+'Hair/HairAtlasDiffuse_New2.png',1024));met('sourcils',poils_courts());met('barbe',poil_(trouve('beard_fine'),512))
    v,u=np.mgrid[0:256,0:256]/256.;s=v*4;b=np.minimum(np.abs(((u+s)%1)-.5),np.abs(((u-s)%1)-.5));met('tresse',np.dstack([.40+.62*np.clip(b*2.6,0,1),np.ones_like(u)]));met('plein',np.dstack([np.full_like(u,.50),np.ones_like(u)]))
    r=np.random.default_rng(5);g=flou(r.random((256,256)),1.0);g=(g-g.min())/(g.max()-g.min());h=flou(r.random((256,256)),5);h=(h-h.mean())/h.std()*.05;q=np.zeros((512,512,2))
    for i,(x,y,p,l) in enumerate([(0,0,.0,.46),(256,0,42,.62),(0,256,60,.80),(256,256,76,1.)]): z=g+h;q[y:y+256,x:x+256]=np.dstack([np.clip(l*(.75+.5*g),0,1),np.clip((z-np.percentile(z,p))*7+.35,0,1) if p else np.ones_like(z)])
    met('crepu',q)
    a=(np.clip(o,0,1)*255).astype('uint8');Image.fromarray(np.dstack([a[...,0]]*3+[a[...,1]]),'RGBA').save(TEX+'poils.png',optimize=True)
def tex_yeux():
    """L'iris est recoloré, et le blanc un peu assombri par l'ombre des paupières."""
    n=256;a=np.asarray(Image.open(T3+'Fem_Eyes_base_desaturated.png').convert('RGB').resize((n,n),Image.LANCZOS),float)/255;y,x=np.mgrid[0:n,0:n]/n-.5;r=np.hypot(x,y);iris=np.clip((.166-r)*90,0,1)[...,None];g=a.mean(2);g=np.minimum(g/g[(r<.155)&(r>.055)].mean(),1.35)*.62;ombre=1-.28*np.clip((r-.17)/.12,0,1)
    for i,(_,c) in enumerate(YEUX): Image.fromarray((np.clip((a*[.84,.81,.78]*ombre[...,None])*(1-iris)+g[...,None]*np.array(c)*iris,0,1)*255).astype('uint8')).save(TEX+'yeux_%d.png'%i)
# morceaux dont la texture d'origine porte un motif : on repart d'un tissu neuf
MOTIFS={'dress_tennis_granit','sportwear_pants_granit','tights_gray','jacket_hive.001','male_jacket_hive'}
class tissu_jupe:
    """La jupe vue comme une pièce d'UMA, couchée, pour y dessiner les motifs."""
    def __init__(s):
        m=coupe_jupe(False);x,y,z=m.v.T;s.v=np.c_[x,-z,y];x,y,z=m.n.T;s.n=np.c_[x,-z,y];s.uv=m.uv;s.t=m.niv[0]
    def lod(s,k): return s.t
    def tex(s): return None
def tex_habit(a):
    sexe,i,role=a;x={"fhaut":HAUTS_F,"fbas":BAS_F,"hhaut":HAUTS_H,"hbas":BAS_H}[sexe+role][i];s=slot(x[1]) if x[1]!='jupe' else tissu_jupe();P,m=raster(s);t=s.tex();f=plis(t,m,1.7,x[3]) if t and x[1] not in MOTIFS else np.clip(1+(flou(np.random.default_rng(i).random((N,N)),9)-.5)*1.5,.9,1.1);n='%s_%s_%d'%(sexe,role,i)
    if x[2]: ecrit_t(n,x[2](P,m,f)*f[...,None]*.95,m,TEX)
    else:
        if x[1]=='Hoodie_turquoise': f[:14,:14]=1.22;m[:14,:14]=True
        ecrit_t(n,f*.80,m,TEX)
    return n
def tex_chaussure(a):
    sexe,i,nom=a;n='%s_chaussures_%d'%(sexe,i)
    if nom=='claquettes': Image.new('RGB',(32,16),(205,205,205)).save(TEX+n+'.png');im=Image.open(TEX+n+'.png');im.paste((70,70,72),(0,0,16,16));im.save(TEX+n+'.png');return n
    s=slot(nom);P,m=raster(s);i_=Image.open(s.tex()).convert('L').resize((N,N),Image.LANCZOS)
    for r in ({'low':[(150,166,192,198)],'tall':[(182,316,220,354)]}['low' if 'low' in nom else 'tall']):
        q=[int(z*N/400) for z in r];c=np.array(i_);c[q[1]:q[3],q[0]:q[2]]=np.median(c[q[1]:q[3],q[0]:q[2]]);i_=Image.fromarray(c)
    # cuir ciré : une seule matière, semelle comprise
    g=np.asarray(i_,float)/255
    if i==4: g=flou(g,3)*.5+.5*np.median(g[m]);ecrit_t(n,np.clip(g/np.percentile(g[m],60)*.62,.2,.8),m,TEX,256);return n
    ecrit_t(n,np.clip(g/np.percentile(g[m],60)*.80,.25,1),m,TEX,256);return n
def textures():
    os.makedirs(TEX,exist_ok=True);tex_corps();tex_poils();tex_yeux()
    with ProcessPoolExecutor(4) as x:
        T=[(s,i,r,h) for s,r,L in(('f','haut',HAUTS_F),('f','bas',BAS_F),('h','haut',HAUTS_H),('h','bas',BAS_H)) for i,h in enumerate(L)];print(list(x.map(tex_habit,[(s,i,r) for s,i,r,_ in T])));print([tex_chaussure((s,i,c[1])) for s,L in(('f',CHAUSSURES_F),('h',CHAUSSURES_H)) for i,c in enumerate(L) if c[1]])
def squelette(sexe):
    """Les os et les cinq gestes du jeu, sans maillage : le jeu habille ce squelette."""
    from anim import Source,poser,repos,marche,DUREE_REPOS,DUREE_MARCHE
    from export import G
    import glob
    K,_=monde_repos();use=set(MAPB)
    for f in glob.glob(OUT+sexe+'/*.bytes')+glob.glob(OUT+'tete/*.bytes'):
        d=open(f,'rb').read();i=1
        for _ in range(d[0]): use.add(d[i+1:i+1+d[i]].decode());i+=1+d[i]
    d=open(OUT+'reglages.bytes','rb').read();i=1
    for _ in range(d[0]): use.add(d[i+1:i+1+d[i]].decode());i+=1+d[i]
    H={K.i[n] for n in use if n in K.i}
    for h in list(H):
        while K.b.get(h,{}).get('parent') in K.b: h=K.b[h]['parent'];H.add(h)
    L=[h for h in K.b if h in H];ix={h:i for i,h in enumerate(L)};g=G();j=g.j
    for h in L: b=K.b[h];x,y,z,w=b['r'];j['nodes'].append(dict(name=b['name'],translation=[-b['p'][0],b['p'][1],b['p'][2]],rotation=[x,-y,-z,w]))
    R=[]
    for h in L:
        p=K.b[h]['parent']
        if p in ix: j['nodes'][ix[p]].setdefault('children',[]).append(ix[h])
        else: R.append(ix[h])
    j['nodes'].append(dict(name='personnage_'+sexe,children=R));j['scenes'][0].update(name='personnage_'+sexe,nodes=[len(j['nodes'])-1])
    src=Source('homme_tshirt' if sexe=='h' else 'femme_jean')
    for c in('Idle','Walk','Sit','Clap','Jump'):
        d=dict(Idle=DUREE_REPOS,Walk=DUREE_MARCHE).get(c) or src.duree(c);T=np.linspace(0,d,max(2,int(d*(24 if c=='Walk' else 8))+1));P={}
        for t in T:
            k=Squelette([]);k.b={h:dict(b) for h,b in K.b.items()};k.i=K.i
            for b,q in (repos(k,t) if c=='Idle' else marche(k,t) if c=='Walk' else poser(k,src,c,t)).items(): P.setdefault(b,[]).append(q)
        ti=g.ac(T[:,None],'SCALAR',5126,True);A=dict(name=c,channels=[],samplers=[])
        for b,q in P.items():
            q=np.array(q)
            if b=='Hips_p': n,p,a=ix[K.i['Hips']],'translation',g.ac(q*[-1,1,1],'VEC3',5126)
            else:
                for i in range(1,len(q)): q[i]*=np.sign(q[i]@q[i-1]) or 1
                n,p,a=ix[K.i[b]],'rotation',g.ac(q*[1,-1,-1,1],'VEC4',5126)
            A['samplers'].append(dict(input=ti,output=a));A['channels'].append(dict(sampler=len(A['samplers'])-1,target=dict(node=n,path=p)))
        j['animations'].append(A)
    f=RES+'Modeles/personnage_'+sexe+'.glb';g.ecrit(f);return sexe,len(L),'os',os.path.getsize(f)//1024,'Ko'
if __name__=='__main__':
    q=sys.argv[1] if len(sys.argv)>1 else ''
    if q in('','mailles','habits','tetes'): mailles(q)
    if q=='corps': reglages();print([nu(s) for s in 'fh'])
    if q in('','textures'): textures()
    if q=='visage': tex_poils();tex_yeux();reglages()
    if q in('','squelettes'):
        with ProcessPoolExecutor(2) as x: print(list(x.map(squelette,'fh')))
