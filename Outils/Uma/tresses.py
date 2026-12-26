"""Coiffures absentes d'UMA, dessinées ici : tresses, nattes collées, locks."""
import numpy as np
from perso import slot
def debout(a): return np.c_[a[:,0],a[:,2],-a[:,1]]
def crane():
    s=slot('ScalpSimpler');return debout(s.v),debout(s.n),s.lod(1),s
def racines(pas,graine=1):
    v,n,t,_=crane();r=np.random.default_rng(graine);c=v[t].mean(1);m=n[t].mean(1);o=r.permutation(len(c));g=[]
    for i in o:
        if all(np.linalg.norm(c[i]-c[j])>pas for j in g): g.append(i)
    return c[g],m[g]/np.linalg.norm(m[g],axis=1,keepdims=True)
TETE=np.array([0,1.865,-.02])
def chemin(p,n,long,k=10,graine=0):
    """Part vers l'arrière en suivant le crâne, puis pend dans le dos ou devant l'épaule."""
    L=[p+n*.003];s=long/k;av=p[2]>.0;cote=np.sign(p[0]) or 1.
    # les mèches de devant contournent le visage : elles filent sur le côté avant de tomber
    d=np.array([cote*(.75 if av else .35),.10 if av else -.2,-.75 if av else -.35]);d/=np.linalg.norm(d)
    for i in range(k):
        q=L[-1]+d*s;h=q-TETE;e=h/np.array([.098,.128,.122]);r=np.linalg.norm(e)
        if r<1.04+.012*(graine%3): q=TETE+h/r*(1.05+.012*(graine%3))
        if q[1]<1.80 and q[2]>.0 and abs(q[0])<.088: q[0]=cote*.088
        if q[1]<1.70:
            m=np.hypot(q[0]/.105,(q[2]+.03)/.11)
            if m<1: q[[0,2]]=np.array([0,-.03])+(q[[0,2]]-[0,-.03])/max(m,.2)
        if q[1]<1.62: c=np.clip((1.62-q[1])/.10,0,1);q[2]=q[2]*(1-c)+c*((-.165-.008*(graine%3)) if not av or graine%2 else (.125+.008*(graine%3)))
        # devant, les mèches s'arrêtent au-dessus de la poitrine : plus bas, elles la traverseraient
        if av and graine%2==0 and q[1]<1.63: break
        L.append(q);d=.55*d+np.array([0,-.62,0]);d/=np.linalg.norm(d)
    L=np.array(L)
    for _ in range(2): L[1:-1]=(L[:-2]+2*L[1:-1]+L[2:])/4
    return L
def tube(L,r0,r1,cotes=5,anneaux=1.):
    n=len(L);V=[];N=[];U=[];T=[];lon=np.r_[0,np.cumsum(np.linalg.norm(np.diff(L,axis=0),axis=1))]
    for i,p in enumerate(L):
        t=L[min(i+1,n-1)]-L[max(i-1,0)];t/=np.linalg.norm(t)+1e-9;a=np.cross(t,[0,0,1.] if abs(t[2])<.8 else [1.,0,0]);a/=np.linalg.norm(a);b=np.cross(t,a);r=r0+(r1-r0)*i/(n-1)
        for c in range(cotes+1): w=2*np.pi*c/cotes;m=np.cos(w)*a+np.sin(w)*b;V.append(p+m*r);N.append(m);U.append((c/cotes,lon[i]/.05*anneaux))
    for i in range(n-1):
        for c in range(cotes): q=i*(cotes+1)+c;T+=[(q,q+1,q+cotes+1),(q+1,q+cotes+2,q+cotes+1)]
    return np.array(V),np.array(N),np.array(U),np.array(T)
def assemble(parts):
    o=0;V=[];N=[];U=[];T=[]
    for v,n,u,t in parts: V.append(v);N.append(n);U.append(u);T.append(t+o);o+=len(v)
    return np.concatenate(V),np.concatenate(N),np.concatenate(U),np.concatenate(T)
def meches(pas,long,r0,r1,k,cotes,graine=1):
    P,N=racines(pas,graine);r=np.random.default_rng(graine);return assemble([tube(chemin(p,n,long*r.uniform(.92,1.04),k,graine=i),r0,r1,cotes) for i,(p,n) in enumerate(zip(P,N))])
def nattes(n=13,k=18,cotes=4):
    """Nattes plaquées du front à la nuque, serrées contre le crâne."""
    v,m,t,_=crane();u=(v-TETE)/np.linalg.norm(v-TETE,axis=1,keepdims=True);out=[]
    for a in np.linspace(-1.42,1.42,n):
        L=[]
        for b in np.linspace(.62+.10*abs(a),2.30-.12*abs(a),k):
            d=np.array([np.sin(a)*np.sin(b),np.cos(a)*np.sin(b),np.cos(b)]);w=np.exp((u@d-1)*260);w/=w.sum();L.append((v*w[:,None]).sum(0)+d*.0055)
        L=np.array(L);out.append(tube(np.r_[L,[L[-1]+[0,-.022*j,-.003*j] for j in(1,2,3)]],.0088,.0062,cotes,1.6))
    return assemble(out)
def coques(R,couches,plein=.82,etage=1):
    """Cheveux crépus : des couches de plus en plus clairsemées autour du crâne. Renvoie aussi la densité voulue par sommet."""
    v,n,_,s=crane();t=s.lod(etage);d=v-TETE;r=np.linalg.norm(d,axis=1,keepdims=True);d/=r;P=[]
    x=np.arccos(np.clip(d[:,1],-1,1));a=np.arctan2(d[:,2],d[:,0]);uv=np.c_[.5+x*np.cos(a)/4.4,.5+x*np.sin(a)/4.4]
    # le bord du front et des tempes reste près de la peau
    e=np.clip((x-.95)/1.0,0,1)[:,None];h=R*(1-.35*e)
    for i in range(couches): f=i/(couches-1);P.append((v+d*(.002+h*f)+[0,0,-.10*R*f],d,uv,t,0 if f<plein*.55 else 1 if f<plein*.85 else 2 if f<1 else 3))
    return P
