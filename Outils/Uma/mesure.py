"""Volume du corps selon les curseurs : sert à relier les kilos à la corpulence."""
from jeu import *
from garderobe import CURSEURS
import numpy as np
from concurrent.futures import ProcessPoolExecutor as PX
N=len(CURSEURS)+1
def m(a):
    s,V=a;P,K,W=assemble([(s+'/corps',{})],s,V,0);p=P[0];q=p['v'];t=p['t'];T=q[t]-q.mean(0);return abs(np.einsum('ij,ij->i',T[:,0],np.cross(T[:,1],T[:,2])).sum()/6)*985,(q[:,1].max()-q[:,1].min())*100
def tables():
    J=[];r=np.random.default_rng(1)
    for s in 'fh':
        for i in list(range(15,19))+[19]:
            for x in np.linspace(0,1,9): V=[.5]*N;V[i]=x;J.append((s,V))
    E=[('fh'[k%2],[.5]*15+list(r.uniform(.1,.9,5))) for k in range(16)]
    with PX(4) as x: R=list(x.map(m,J+E))
    T=np.array([q[0] for q in R[:len(J)]]).reshape(2,5,9);B=T[:,0,4];F=T/B[:,None,None]
    er=[]
    for (s,V),(kg,_) in zip(E,R[len(J):]): k='fh'.index(s);e=B[k]*np.prod([np.interp(V[15+i],np.linspace(0,1,9),F[k,i]) for i in range(5)]);er.append(e/kg-1)
    return B,F,R[0][1],er
if __name__=='__main__':
    B,F,H,er=tables();print(B,H);print(F.round(3));print('erreur',np.round(er,3))
