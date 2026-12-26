"""Rendu logiciel d'un personnage : textures, normales lisses, cheveux découpés, lumière douce."""
import functools,math
import numpy as np
from PIL import Image
@functools.lru_cache(40)
def img(p,n):
    a=np.asarray(Image.open(p).convert('RGBA').resize((n,n),Image.LANCZOS),float)/255.;return a
def rendu(P,W,H,oeil,cible,fov=20,K=2,fond=(.80,.84,.89),tn=1024,soleil=(-.45,.65,.75),alpha=False,masque={}):
    w,h=W*K,H*K;oeil=np.array(oeil,float)*[-1,1,1];soleil=np.array(soleil)*[-1,1,1];f=np.array(cible,float)*[-1,1,1]-oeil;f/=np.linalg.norm(f);r=np.cross(f,[0,1,0]);r/=np.linalg.norm(r);u=np.cross(r,f);R=np.array([r,u,f]);g=h/2/math.tan(math.radians(fov/2))
    im=np.zeros((h,w,3));im[:]=fond;zb=np.full((h,w),0.);L=np.array(soleil)/np.linalg.norm(soleil);nt=0
    for m in P:
        v=(m['v']-oeil)@R.T;X=w/2-v[:,0]/v[:,2]*g;Y=h/2-v[:,1]/v[:,2]*g;Z=1/v[:,2]
        T=m['t'];
        if m.get('cache') is not None: T=T[~m['cache'][T].all(1)]
        nt+=len(T);n=m['n'];V=oeil-m['v'];V/=np.linalg.norm(V,axis=1,keepdims=True);t=img(m['tex'],tn) if m['tex'] else None;c=np.array(m['c'],float);poil=m.get('poil',False);q=m.get('brillant',.12)
        s=np.where((n*V).sum(1)<0,-1,1)[:,None] if poil else 1;N=n*s
        dif=np.clip(N@L*.6+.4,0,1);hemi=.5+.5*N[:,1];E=.30+.22*hemi+.62*dif;Hv=L+V;Hv/=np.linalg.norm(Hv,axis=1,keepdims=True);sp=q*np.clip((N*Hv).sum(1),0,1)**(22 if not poil else 10);rim=.10*(1-np.clip((N*V).sum(1),0,1))**3
        A=np.c_[m['uv'],E,sp+rim]*Z[:,None]
        x=X[T];y=Y[T];z=Z[T];ar=(x[:,1]-x[:,0])*(y[:,2]-y[:,0])-(x[:,2]-x[:,0])*(y[:,1]-y[:,0])
        x0=np.clip(np.floor(x.min(1)),0,w).astype(int);x1=np.clip(np.ceil(x.max(1))+1,0,w).astype(int);y0=np.clip(np.floor(y.min(1)),0,h).astype(int);y1=np.clip(np.ceil(y.max(1))+1,0,h).astype(int)
        for i in np.nonzero((x1>x0)&(y1>y0)&(np.abs(ar)>1e-6)&(z.min(1)>0))[0]:
            a,b,cc,d=x0[i],x1[i],y0[i],y1[i];px=np.arange(a,b)+.5;py=(np.arange(cc,d)+.5)[:,None];q0,p0=x[i],y[i]
            w1=((px-q0[0])*(p0[2]-p0[0])-(q0[2]-q0[0])*(py-p0[0]))/ar[i];w2=((q0[1]-q0[0])*(py-p0[0])-(px-q0[0])*(p0[1]-p0[0]))/ar[i];w0=1-w1-w2
            zz=w0*z[i,0]+w1*z[i,1]+w2*z[i,2];ok=(w0>=-1e-4)&(w1>=-1e-4)&(w2>=-1e-4)&(zz>zb[cc:d,a:b])
            if not ok.any(): continue
            k=T[i];B=(w0[ok][:,None]*A[k[0]]+w1[ok][:,None]*A[k[1]]+w2[ok][:,None]*A[k[2]])/zz[ok][:,None]
            if t is not None:
                S=t.shape[0];tx=t[((1-B[:,1])%1*S).astype(int)%S,(B[:,0]%1*S).astype(int)%S]
            else: tx=np.ones((len(B),4))
            if m.get('coupe'):
                k2=tx[:,3]>m['coupe']
                if not k2.any(): continue
                I=np.nonzero(ok);ok2=np.zeros_like(ok);ok2[I[0][k2],I[1][k2]]=True;ok=ok2;tx=tx[k2];B=B[k2]
            col=tx[:,:3]*c if not m.get('mono') else tx[:,:3].mean(1,keepdims=True)*c
            zb[cc:d,a:b][ok]=zz[ok];im[cc:d,a:b][ok]=np.clip(col*B[:,2:3]+B[:,3:4],0,1)
    if alpha: return Image.fromarray((np.dstack([im,zb>0])*255).astype('uint8'),'RGBA').resize((W,H),Image.LANCZOS),nt
    return Image.fromarray((im*255).astype('uint8')).resize((W,H),Image.LANCZOS),nt
