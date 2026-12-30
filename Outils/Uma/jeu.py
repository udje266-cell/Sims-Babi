"""Relit les fichiers du jeu (.bytes) et assemble un personnage comme le fera le C#."""
import struct
import numpy as np,functools
from perso import Squelette,Q,qm
import fabrique as fb
class R:
    def __init__(s,p): s.d=open(p,'rb').read();s.i=0
    def u(s,f): r=struct.unpack_from('<'+f,s.d,s.i);s.i+=struct.calcsize('<'+f);return r if len(r)>1 else r[0]
    def a(s,t,n): t=np.dtype(t);r=np.frombuffer(s.d,t,n,s.i);s.i+=n*t.itemsize;return r
    def t(s): n=s.u('B');s.i+=n;return s.d[s.i-n:s.i].decode()
@functools.lru_cache(None)
def morceau(p):
    r=R(p if p.endswith('.bytes') else fb.OUT+p+'.bytes');m={};m['os']=[r.t() for _ in range(r.u('B'))];n,*b=r.u('H6f');lo,e=np.array(b[:3]),np.array(b[3:])
    m['v']=lo+r.a('<u2',3*n).reshape(-1,3)/65535*e;m['n']=r.a('i1',3*n).reshape(-1,3)/127;m['uv']=r.a('<u2',2*n).reshape(-1,2)/65535;m['bi']=r.a('u1',4*n).reshape(-1,4);m['bw']=r.a('u1',4*n).reshape(-1,4)/255
    m['niv']=[r.a('<u2',3*r.u('H')).reshape(-1,3) for _ in range(3)];m['formes']={}
    for _ in range(r.u('B')): k,c,s=r.u('BHf');I=r.a('<u2',c);m['formes'][k]=(I,r.a('i1',3*c).reshape(-1,3)*s)
    m['masques']={}
    for _ in range(r.u('B')): t=r.t();q=r.u('H');m['masques'][t]=np.unpackbits(r.a('u1',q),bitorder='little')[:].astype(bool)
    assert r.i==len(r.d);return m
@functools.lru_cache(None)
def reg():
    r=R(fb.OUT+'reglages.bytes');N=[r.t() for _ in range(r.u('B'))];C=[]
    for _ in range(r.u('B')):
        g,d,k=r.u('BBB');E=[]
        for _ in range(k):
            t=r.u('BB3f9fB');E.append((t[0],t[1] if t[0]==4 else N[t[1]],np.array(t[2:5]),t[5:14],[(lambda q:(N[q[0]],np.array(q[1:4]),np.array(q[4:8]),np.array(q[8:11])))(r.u('B10f')) for _ in range(t[14])]))
        C.append((g,d,E))
    return C
def liste(sexe,val):
    """Curseurs, poids, puis réglages fixes du sexe."""
    C=reg();return list(zip(C[:-2],val))+[(C[-2+'fh'.index(sexe)],.5)]
def regle(K,sexe,val):
    for (g,d,E),x in liste(sexe,val):
        for k,b,v,l,P in E:
            if k==4: continue
            q=x*8;i=min(int(q),7);y=l[i]+(l[i+1]-l[i])*(q-i)
            if abs(y)<1e-4: continue
            if k==3:
                for n,p,r,s in P:
                    if n not in K.i: continue
                    b=K.b[K.i[n]];b['p']=b['p']+p*y;a=np.array([0,0,0,1.])*(1-y)+r*y;b['r']=qm(b['r'],a/np.linalg.norm(a));b['s']=b['s']*(1+(s-1)*y)
                continue
            if b not in K.i: continue
            b=K.b[K.i[b]]
            if k==0: b['s']=b['s']*(1+v*y)
            elif k==1: b['p']=b['p']+v*y
            else: a=np.linalg.norm(v)*y/2;b['r']=qm(b['r'],np.r_[v/np.linalg.norm(v)*np.sin(a),np.cos(a)])
def sommes(m,v):
    """Normales des faces, ajoutées par point ; les sommets doublés aux coutures partagent le même (BodyPart.SumNormals)."""
    _,ou=np.unique(np.round(m['v'],5),axis=0,return_inverse=True);ou=ou.ravel();T=m['niv'][0];f=np.cross(v[T[:,1]]-v[T[:,0]],v[T[:,2]]-v[T[:,0]]);s=np.zeros((ou.max()+1,3))
    for i in range(3): np.add.at(s,ou[T[:,i]],f)
    return s[ou]/(np.linalg.norm(s[ou],axis=1,keepdims=True)+1e-12)
def assemble(P,sexe,val,niveau=1,pose=None,remodele=None):
    """P : liste (chemin, matière). Renvoie les morceaux prêts à dessiner. remodele : dernière retouche des points au repos (ChildBody.Remodel)."""
    K,W0=fb.monde_repos();import copy;K=copy.copy(K);K.b={h:dict(b) for h,b in K.b.items()}
    bind={K.b[h]['name']:np.linalg.inv(W0[h]) for h in K.b};regle(K,sexe,val)
    if pose: pose(K)
    W=K.monde();sol=min(W[K.i[c+'Foot']][1,3] for c in('Left','Right'))-min(W0[K.i[c+'Foot']][1,3] for c in('Left','Right')) if not pose else 0;out=[]
    corps=morceau(sexe+'/corps');cache={}
    for p,_ in P:
        for t,b in morceau(p)['masques'].items():
            if t=='corps' or any(q==sexe+'/'+t for q,_ in P): k=p if t!='corps' else sexe+'/corps';cache[k]=cache.get(k,0)|b
    for p,mat in P:
        m=morceau(p);v=m['v'].copy();n=m['n'];c=cache.get(p)
        for (g,d,E),x in liste(sexe,val):
            for f,w in[(g,max(0,(.5-x)*2)),(d,max(0,(x-.5)*2))]+[(b,np.interp(x*8,range(9),l)) for k,b,_,l,_ in E if k==4]:
                if w and f in m['formes']: I,D=m['formes'][f];v[I]+=D*w
        if remodele:
            v=remodele(v,p)
            if not mat.get('poil'): n=n+sommes(m,v)-sommes(m,m['v']);n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9
        T=m['niv'][niveau]
        if c is not None: c=c[:len(v)];v=v-n*(.006 if 'corps' in p else .012)*c[:,None];T=T[~c[T].all(1)]
        M=np.array([W[K.i[b]]@bind[b] for b in m['os']]);B=np.einsum('ij,ijkl->ikl',m['bw'],M[m['bi']]);q=np.einsum('ikl,il->ik',B,np.c_[v,np.ones(len(v))])[:,:3]-[0,sol,0];r=np.einsum('ikl,il->ik',B[:,:3,:3],n);r/=np.linalg.norm(r,axis=1,keepdims=True)+1e-9
        out.append(dict(nom=p,v=q,n=r,uv=m['uv'],t=T,**mat))
    return out,K,W
