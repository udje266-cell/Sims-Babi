"""Formes du corps (corpulence, ventre, muscles, hanches) et transfert du corps vers ce qu'il porte.

UMA grossit une personne en étirant ses os. Chaque os gonfle alors aussi en longueur : la cuisse déborde sur le mollet
et le torse sur le bras. Ici, une forme est un déplacement continu de la peau. Les vêtements, cheveux et barbes
reprennent le déplacement et les attaches de la peau qu'ils recouvrent : ils la suivent donc sans la traverser.
"""
import numpy as np
CORPS=['Rond','Ventre','Muscles','Hanches']
# épaisseur ajoutée autour de chaque os, en mètres, pour un corps de 1,99 m et une force de 1
ROND=dict(LowerBack=.070,Spine=.062,Spine1=.046,Shoulder=.034,Trapezius=.030,Arm=.036,ForeArm=.022,Hand=.004,Neck=.020,Head=.003,UpLeg=.054,Leg=.030,Foot=.004,ToeBase=.001,Gluteus=.050,Breast=.052,Hips=.060)
MUSCLES=dict(LowerBack=.006,Spine=.010,Spine1=.022,Shoulder=.024,Trapezius=.024,Arm=.022,ForeArm=.014,Hand=.002,Neck=.014,Head=0,UpLeg=.020,Leg=.014,Foot=0,ToeBase=0,Gluteus=.012,Breast=.008,Hips=.010)
def groupe(n):
    n=n.replace('Left','').replace('Right','').replace('Adjust','').replace('Twist','')
    return {'LowerBackBelly':'LowerBack','OuterBreast':'Breast','InnerBreast':'Breast'}.get(n,n if n in ROND else 'Hand' if n.startswith('Hand') else 'Head')
def soude(v,T):
    """Réunit les sommets doublés aux coutures. Renvoie le numéro de point de chaque sommet et les arêtes."""
    co=np.unique(np.round(v,4),axis=0,return_inverse=True)[1].ravel();t=co[T];e=np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]);return co,np.concatenate([e,e[:,::-1]])
def lisse(x,co,e,tours):
    """Moyenne avec les voisins, le long de la surface."""
    n=co.max()+1;k=np.bincount(co,minlength=n)[:,None];y=np.stack([np.bincount(co,x[:,i],n) for i in range(x.shape[1])],1)/k;d=np.bincount(e[:,0],minlength=n)[:,None]
    for _ in range(tours):
        s=np.stack([np.bincount(e[:,0],y[e[:,1],i],n) for i in range(x.shape[1])],1);y=np.where(d>0,.4*y+.6*s/np.maximum(d,1),y)
    return y[co]
def formes_du_corps(m):
    """Ajoute les formes au corps complet m."""
    v=m.v;co,e=soude(v,m.niv[0]);m.formes={f:lisse(d,co,e,0) for f,d in m.formes.items()};g=np.vectorize(groupe)(m.os);n=lisse(m.n,co,e,14);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
    def epaisseur(D): return lisse((np.vectorize(lambda b:D.get(b,0.),otypes=[float])(g)*m.w).sum(1)[:,None],co,e,30)
    x,y,z=v.T;tronc=np.isin(g,['LowerBack','Spine','Spine1','Hips','Gluteus','UpLeg','Breast']);tronc=(tronc*m.w).sum(1)
    pose=lambda d,t=12:lisse(d,co,e,t)
    m.formes['Rond']=pose(n*epaisseur(ROND))
    devant=np.clip(n[:,2]*1.1+.25,0,1);a=np.exp(-((y-1.215)/.125)**2-(x/.17)**2)*devant*tronc
    m.formes['Ventre']=pose(a[:,None]*np.array([0,-.018,.115])+a[:,None]*n*[.05,0,0],20)
    m.formes['Muscles']=pose(n*epaisseur(MUSCLES))
    cote=np.exp(-((y-1.02)/.13)**2)*tronc;derriere=np.exp(-((y-1.03)/.10)**2)*np.clip(-n[:,2],0,1)*tronc
    m.formes['Hanches']=pose((cote*.030)[:,None]*n*[1,0,.3]+derriere[:,None]*[0,0,-.030],16)
    return m
class Peau:
    """Le corps nu, pour y lire la peau la plus proche d'un point."""
    def __init__(s,m):
        s.m=m;s.co,s.e=soude(m.v,m.niv[0]);s.n=lisse(m.n,s.co,s.e,2);s.n/=np.linalg.norm(s.n,axis=1,keepdims=True);s.u=np.unique(m.niv[0])
    def proches(s,v,n=None,k=10):
        """Les k points de peau les plus proches de chaque sommet, avec leurs parts."""
        I=np.zeros((len(v),k),int);P=np.zeros((len(v),k));V=s.m.v[s.u];N=s.n[s.u];g=np.floor(v/.12).astype(int);cases=np.unique(g,axis=0,return_inverse=True)[1].ravel();o=np.argsort(cases,kind='stable')
        for J in np.split(o,np.nonzero(np.diff(cases[o]))[0]+1):
            q=v[J];z=np.nonzero(((V>q.min(0)-.15)&(V<q.max(0)+.15)).all(1))[0]
            if len(z)<60: z=np.arange(len(V))
            for i in range(0,len(J),500):
                L=J[i:i+500];d=np.linalg.norm(v[L][:,None]-V[z][None],axis=2)
                # un bras frôle parfois la taille : la peau qui regarde ailleurs compte moins
                if n is not None: d=d+.035*np.clip(-(n[L]@N[z].T)+.1,0,1.1)
                j=np.argpartition(d,k,1)[:,:k];e=np.take_along_axis(d,j,1);m=e.min(1)[:,None];w=np.exp(-((e-m)/np.maximum(m,.010))**2*1.5);I[L]=s.u[z[j]];P[L]=w/w.sum(1,keepdims=True)
        return I,P
def ecarte(m,p,mini):
    """Pousse hors de la peau le tissu qui la touche ou la traverse, y compris au milieu de ses triangles."""
    T=np.unique(m.niv[0],axis=0);co,e=soude(m.v,T);A=np.concatenate([T,np.repeat(np.unique(T)[:,None],3,1)])
    for _ in range(4):
        q=m.v[A].mean(1);nq=m.n[A].sum(1);nq/=np.linalg.norm(nq,axis=1,keepdims=True)+1e-9
        I,P=p.proches(q,None,6);b=(p.m.v[I]*P[...,None]).sum(1);n=(p.n[I]*P[...,None]).sum(1);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
        # la doublure et les ourlets regardent vers la peau : on les laisse
        h=((q-b)*n).sum(1);d=np.where((np.linalg.norm(q-b,axis=1)>.04)|((nq*n).sum(1)<.3),0,np.clip(mini-h,0,.010));x=np.zeros(co.max()+1);N=np.zeros((co.max()+1,3))
        for k in range(3): np.maximum.at(x,co[A[:,k]],d);np.add.at(N,co[A[:,k]],n)
        N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9;x=x[co];m.v=m.v+np.maximum(x*.8,lisse(x[:,None],co,e,3)[:,0])[:,None]*N[co]
        if d.max()<1e-3: break
    return m
def suivre(m,p,attaches=None):
    """Donne à m les formes de la peau p ; attaches : part, par sommet, des poids d'os pris à la peau."""
    I,P=p.proches(m.v,m.n);co,e=soude(m.v,np.concatenate(m.niv));m.formes={}
    for f,d in p.m.formes.items():
        x=lisse((d[I]*P[...,None]).sum(1),co,e,2)
        if np.abs(x).max()>4e-4: m.formes[f]=x
    if attaches is not None:
        noms=sorted(set(p.m.os[p.m.w>0])|set(m.os[m.w>0]));ix={n:i for i,n in enumerate(noms)};num=np.vectorize(lambda n:ix.get(n,0))
        A=np.zeros((len(p.m.v),len(noms)));np.add.at(A,(np.arange(len(A))[:,None],num(p.m.os)),p.m.w);B=np.zeros((len(m.v),len(noms)));np.add.at(B,(np.arange(len(B))[:,None],num(m.os)),m.w)
        C=lisse((A[I]*P[...,None]).sum(1),co,e,2);a=np.asarray(attaches,float).reshape(-1,1);C=C*a+B*(1-a);o=np.argsort(-C,1)[:,:4];w=np.take_along_axis(C,o,1);w[w<.012]=0;w/=w.sum(1,keepdims=True);m.os=np.array(noms,object)[o];m.w=w
    return m
def bouche(c,m,taille=140):
    """Une petite île de peau « visible » au milieu du tissu n'est pas une ouverture : on la cache aussi."""
    co,e=soude(m.v,m.niv[0]);n=co.max()+1;vu=np.zeros(n,bool);vu[co[~c]]=True;L=[[] for _ in range(n)]
    for a,b in e:
        if vu[a] and vu[b]: L[a].append(b)
    fait=np.zeros(n,bool);cache=np.zeros(n,bool)
    for i in np.nonzero(vu)[0]:
        if fait[i]: continue
        P=[i];fait[i]=True;G=[]
        while P:
            a=P.pop();G.append(a)
            for b in L[a]:
                if not fait[b]: fait[b]=True;P.append(b)
        if len(G)<taille: cache[G]=True
    return c|cache[co]
def recoud(m,ecart=.012,tours=3):
    """Ferme les fentes entre les morceaux du corps : un sommet du bord rejoint le bord d'en face, sommet ou arête."""
    from collections import Counter
    for _ in range(tours):
        co=np.unique(np.round(m.v,4),axis=0,return_inverse=True)[1].ravel();P=np.zeros((co.max()+1,3));P[co]=m.v;c=Counter()
        for t in co[m.niv[0]]:
            for a,b in((t[0],t[1]),(t[1],t[2]),(t[2],t[0])):
                if a!=b: c[tuple(sorted((a,b)))]+=1
        E=np.array([e for e,n in c.items() if n==1]);A,B=P[E[:,0]],P[E[:,1]];D=B-A;l=(D*D).sum(1);fait=0
        for x in np.unique(E):
            t=np.clip(((P[x]-A)*D).sum(1)/l,0,1);q=A+D*t[:,None];d=np.linalg.norm(q-P[x],axis=1);d[(E==x).any(1)]=9;i=d.argmin()
            if d[i]>ecart or d[i]<1e-5: continue
            # près d'un sommet, on le rejoint tout à fait
            p=q[i]
            for z in E[i]:
                if np.linalg.norm(P[z]-p)<.004: p=P[z]
            m.v[co==x]=p;P[x]=p;A,B=P[E[:,0]],P[E[:,1]];D=B-A;l=np.maximum((D*D).sum(1),1e-12);fait+=1
        if not fait: break
    return m
def lie(m):
    """Les deux bords d'une couture bougent ensemble : mêmes os et mêmes formes, même quand un sommet tombe au milieu d'une arête."""
    from collections import Counter
    co=np.unique(np.round(m.v,4),axis=0,return_inverse=True)[1].ravel();n=co.max()+1;k=np.bincount(co)[:,None];P=np.zeros((n,3));P[co]=m.v
    noms=sorted(set(m.os[m.w>0]));ix={x:i for i,x in enumerate(noms)};W=np.zeros((len(m.v),len(noms)));np.add.at(W,(np.arange(len(W))[:,None],np.vectorize(lambda x:ix.get(x,0))(m.os)),m.w)
    X=[W]+list(m.formes.values());moy=[]
    for x in X: y=np.zeros((n,x.shape[1]));np.add.at(y,co,x);moy.append(y/k)
    c=Counter()
    for t in co[m.niv[0]]:
        for a,b in((t[0],t[1]),(t[1],t[2]),(t[2],t[0])):
            if a!=b: c[tuple(sorted((a,b)))]+=1
    E=np.array([e for e,q in c.items() if q==1]);A,D=P[E[:,0]],P[E[:,1]]-P[E[:,0]];l=(D*D).sum(1)
    for _ in range(2):
        for x in np.unique(E):
            t=np.clip(((P[x]-A)*D).sum(1)/l,0,1);d=np.linalg.norm(A+D*t[:,None]-P[x],axis=1);d[(E==x).any(1)]=9;i=d.argmin()
            if d[i]<.0008:
                for y in moy: y[x]=y[E[i,0]]*(1-t[i])+y[E[i,1]]*t[i]
    C=moy[0][co];o=np.argsort(-C,1,kind='stable')[:,:4];w=np.take_along_axis(C,o,1);w/=w.sum(1,keepdims=True);m.os=np.array(noms,object)[o];m.w=w
    for f,y in zip(list(m.formes),moy[1:]): m.formes[f]=y[co]
    return m
