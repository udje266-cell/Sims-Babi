"""Jupe d'une seule pièce, construite autour des hanches et des cuisses : pas de panneau séparé, un ourlet régulier."""
import numpy as np
HAUT,OURLET=1.17,.66
class Tour:
    """Rayon du tissu autour du corps, selon la hauteur et l'angle. Il ne rentre jamais entre les jambes et s'évase vers le bas."""
    A=96
    def __init__(s,B,haut=HAUT,bas=OURLET,evase=.026):
        ok=np.array(['Leg' in x or 'Glut' in x or x.startswith(('Hips','LowerBack')) for x in B.os[:,0]]);v=B.v[ok];s.y=np.linspace(haut,bas,40);a=np.arange(s.A)/s.A*2*np.pi;D=np.c_[np.sin(a),np.cos(a)];R=[]
        s.cz=v[(v[:,1]>.95)&(v[:,1]<1.1),2].mean()
        for y in s.y:
            q=v[np.abs(v[:,1]-y)<.022][:,[0,2]]-[0,s.cz];h=(q@D.T).max(0)
            # du support de l'enveloppe à son rayon
            c=np.cos(a[:,None]-a[None]);R.append(np.where(c>.05,h[None]/np.maximum(c,.05),9).min(1))
        R=np.array(R);hanche=np.argmin(np.abs(s.y-1.0))
        for i in range(hanche,len(R)): R[i]=np.maximum(R[i],R[i-1])
        for _ in range(6): R=(np.roll(R,1,1)+2*R+np.roll(R,-1,1))/4
        for _ in range(4): R[1:-1]=(R[:-2]+2*R[1:-1]+R[2:])/4
        t=np.clip((1.02-s.y)/(1.02-bas),0,1)[:,None];s.R=R+.008+t*(evase+.005*t*np.cos(9*a+.6*np.sin(2*a)))
    def __call__(s,y,a):
        i=np.clip((s.y[0]-y)/(s.y[0]-s.y[-1])*(len(s.y)-1),0,len(s.y)-1.001);j=(a/(2*np.pi)%1)*s.A;i0,j0=i.astype(int),j.astype(int);u,w=i-i0,j-j0;j0%=s.A;j1=(j0+1)%s.A
        return (s.R[i0,j0]*(1-w)+s.R[i0,j1]*w)*(1-u)+(s.R[i0+1,j0]*(1-w)+s.R[i0+1,j1]*w)*u
def normales(V,T,co):
    n=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);N=np.zeros((co.max()+1,3));[np.add.at(N,co[T[:,k]],n) for k in range(3)];N=N[co];return N/(np.linalg.norm(N,axis=1,keepdims=True)+1e-9)
def tissu(B):
    """Sommets, normales, coordonnées de texture et trois niveaux de détail. Dehors, puis ourlet retourné vers l'intérieur."""
    t=Tour(B);V=[];U=[];T=[];C=[];o=0;oc=0
    for col,lig in((64,18),(32,9),(16,4)):
        ys=np.r_[np.linspace(HAUT,OURLET,lig+1),OURLET+.002,OURLET+.16];e=np.r_[np.zeros(lig+1),.006,.008];L=[]
        a=np.linspace(0,2*np.pi,col+1);n=len(ys)
        for k,(y,d) in enumerate(zip(ys,e)):
            r=t(np.full(col+1,y),a)-d;V.append(np.c_[r*np.sin(a),np.full(col+1,y),r*np.cos(a)+t.cz]);U.append(np.c_[a/(2*np.pi)*.98+.01,np.full(col+1,(y-OURLET)/(HAUT-OURLET)*.96+.02)]);C.append(oc+k*col+np.arange(col+1)%col)
        i,j=np.meshgrid(np.arange(n-1),np.arange(col),indexing='ij');p=(i*(col+1)+j).ravel()+o;q=p+col+1;T.append(np.r_[np.c_[p,q,p+1],np.c_[p+1,q,q+1]]);o+=n*(col+1);oc+=n*col
    V,U,co=np.concatenate(V),np.concatenate(U),np.concatenate(C);f=T[0][5];d=V[f].mean(0)-[0,V[f].mean(0)[1],t.cz]
    if np.cross(V[f[1]]-V[f[0]],V[f[2]]-V[f[0]])@d<0: T=[x[:,::-1] for x in T]
    return V,normales(V,np.concatenate(T),co),U,T
def arrondit(m,B):
    """Le bas d'une robe reprend le même tour : ses coutures de côté faisaient des pointes à l'ourlet."""
    x,y,z=m.v.T;z=z-B.v[(B.v[:,1]>.95)&(B.v[:,1]<1.1)&(np.abs(B.v[:,0])<.2),2].mean();a=np.arctan2(x,z)
    # l'ourlet d'origine descend sur les côtés : on le remet à la même hauteur partout
    g=np.linspace(-np.pi,np.pi,49);o=np.array([y[np.abs((a-c+np.pi)%(2*np.pi)-np.pi)<.16].min() for c in g]);o=np.convolve(np.r_[o[-3:-1],o,o[1:3]],[.1,.2,.4,.2,.1],'valid');bas=float(np.median(o));q=y<1.10;y=np.where(q,np.maximum(1.10-(1.10-y)*(1.10-bas)/(1.10-np.interp(a,g,o)),bas),y);m.v[:,1]=y
    t=Tour(B,bas=bas,evase=.022);x,y,z=m.v.T;z=z-t.cz;a=np.arctan2(x,z);r=np.hypot(x,z);k=np.clip((1.10-y)/.10,0,1);k=k*k*(3-2*k)
    dehors=(m.n[:,0]*np.sin(a)+m.n[:,2]*np.cos(a))>-.2;R=t(y,a)-np.where(dehors,0,.006);r=r*(1-k)+R*k;m.v=np.c_[r*np.sin(a),y,r*np.cos(a)+t.cz]
    b=k>.3;T=np.unique(np.concatenate(m.niv),axis=0);co=np.unique(np.round(np.c_[m.v,dehors*.1],4),axis=0,return_inverse=True)[1].ravel();n=normales(m.v,T,co);m.n[b]=n[b];return m
def fond(B,bas,evase,uv):
    """Doublure fermée à l'intérieur, au-dessus de l'ourlet : assis, on ne voit pas sous la jupe."""
    y=bas+.09;t=Tour(B,bas=bas,evase=evase);a=np.linspace(0,2*np.pi,24,endpoint=False);r=t(np.full(24,y),a)-.007;V=np.r_[[[0,y+.05,t.cz]],np.c_[r*np.sin(a),np.full(24,y),r*np.cos(a)+t.cz]];i=np.arange(24);T=np.c_[np.zeros(24,int),1+(i+1)%24,1+i];return V,np.tile([0.,-1,0],(25,1)),np.tile(uv,(25,1)),[T]*3
