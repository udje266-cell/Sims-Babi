"""Textures des vêtements : plis d'origine gardés, inscriptions et couleurs d'origine effacées, motifs à nous."""
import os
import numpy as np
from PIL import Image,ImageFilter
from perso import slot,U
N=512
def raster(s,n=N,etage=0):
    """Pour chaque point de la texture : la place du tissu sur le corps au repos (x, y en haut, z devant) et sa normale."""
    P=np.zeros((n,n,6),np.float32);m=np.zeros((n,n),bool);V=np.c_[s.v[:,0],s.v[:,2],-s.v[:,1],s.n[:,0],s.n[:,2],-s.n[:,1]];uv=s.uv%1.0001*[1,-1]*n+[0,n]
    for t in s.lod(etage):
        a,b,c=uv[t];d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        x0,y0=np.maximum(np.floor(np.minimum(np.minimum(a,b),c)).astype(int)-1,0);x1,y1=np.minimum(np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)+2,n)
        if x1<=x0 or y1<=y0 or x1-x0>n*.7: continue
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);v=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d;w=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d;u=1-v-w;e=-.12;ok=(u>=e)&(v>=e)&(w>=e)
        P[y0:y1,x0:x1][ok]=(u[...,None]*V[t[0]]+v[...,None]*V[t[1]]+w[...,None]*V[t[2]])[ok];m[y0:y1,x0:x1]|=ok
    return P,m
def flou(a,r):
    """Flou presque gaussien : trois moyennes glissantes dans chaque sens."""
    a=a.astype(np.float64);k=max(1,round(r*.9))
    for x in(0,1):
        for _ in range(3):
            c=np.cumsum(np.concatenate([np.repeat(a.take([0],x),k+1,x),a,np.repeat(a.take([-1],x),k,x)],x),x);n=a.shape[x];a=(c.take(range(2*k+1,2*k+1+n),x)-c.take(range(n),x))/(2*k+1)
    return a
def deborde(a,m):
    """Étale les couleurs au-delà des bords du patron, pour qu'aucune couture ne se voie."""
    a=a.astype(np.float32).copy();plein=m.copy()
    for r in(1,2,4,8,16,40,120):
        p=flou(plein.astype(np.float32),r);q=flou(a*(plein[...,None] if a.ndim==3 else plein),r);k=(~plein)&(p>.004)
        a[k]=q[k]/(p[k][:,None] if a.ndim==3 else p[k]);plein|=k
    return a
def plis(texture,m,force=1.,lisse=()):
    i=Image.open(texture).convert('L').resize((N*2,N*2),Image.LANCZOS).filter(ImageFilter.MedianFilter(11)).resize((N,N),Image.LANCZOS).filter(ImageFilter.MedianFilter(7));a=deborde(np.asarray(i,float)+4,m);f=a/(flou(a,22)+1e-3)
    for x0,y0,x1,y1 in lisse:
        k=N/400;r=np.zeros((N,N),np.float32);r[int(y0*k):int(y1*k),int(x0*k):int(x1*k)]=1;r=np.clip(flou(r,4)*1.6,0,1);f=f*(1-r)+r
    return np.clip(1+(flou(f,.8)-1)*force,.62,1.22)
C=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def cyl(P):
    a=np.arctan2(P[...,0],P[...,2]);return a*.17,P[...,1]
def rayures(P,a=C('f4f1ea'),b=C('26406e'),pas=.055,part=.5): k=(P[...,1]/pas%1)<part;return np.where(k[...,None],b,a)
def wax(P,fond,un,deux,trois,pas=.15,bras=.21):
    """Pagne : médaillons concentriques à pétales sur un semis en quinconce. Dessin original."""
    x,y=cyl(P);d=np.abs(P[...,0])>bras;x=np.where(d,P[...,2],x);y=np.where(d,P[...,1]+np.abs(P[...,0])*.35,y)
    u=x/pas;v=y/pas;j=np.floor(v);u=u+.5*(j%2);fu=u%1-.5;fv=v%1-.5;r=np.hypot(fu,fv);t=np.arctan2(fv,fu);o=np.tile(fond,(*r.shape,1))
    pe=r<.36+.075*np.cos(8*t);o[pe]=un;o[r<.27+.02*np.cos(16*t)]=deux;o[r<.215]=fond;k=(r<.19)&(np.cos(12*t)>-.2);o[k]=trois;o[r<.085]=un;o[r<.045]=deux
    gu=(u+.5)%1-.5;gv=(v+.5)%1-.5;s=np.hypot(gu,gv);o[s<.095]=trois;o[s<.055]=fond;o[(np.abs(s-.125)<.012)]=un
    return o
def maillot(P,un,deux):
    o=np.tile(un,(*P.shape[:2],1));y=P[...,1];x=np.abs(P[...,0]);o[(np.abs(y-(1.28+.35*x))<.045)]=deux;o[x>.30]=deux;return o
def jean(P,m,f):
    b=np.random.default_rng(3);g=b.random((N,N));g=.5*(np.roll(g,1,0)+np.roll(np.roll(g,2,0),1,1));use=np.exp(-((P[...,1]-.72)/.17)**2)*np.clip(P[...,5],0,1)
    o=C('2f4a72')*(1-use[...,None]*.6)+C('7d9bc2')*use[...,None]*.6;return o*(.9+.2*g)[...,None]
def bande(P,un,deux):
    """La bande suit la pièce de tissu latérale du patron d'origine."""
    a=np.asarray(Image.open(slot('male_sportpants_blueWhite').tex()).convert('RGB').resize((N,N),Image.LANCZOS).filter(ImageFilter.MedianFilter(9)),float)/255
    k=(a.min(2)>.55)&((np.abs(P[...,3])>.35)|(P[...,1]<1.0));o=np.tile(un,(*P.shape[:2],1));o[k]=deux;return o
def ecrit(nom,rgb,m,dossier,n=N):
    a=deborde(np.clip(rgb,0,1),m)
    if a.ndim==2: a=np.dstack([a]*3)
    Image.fromarray((np.clip(a,0,1)*255+.5).astype('uint8')).resize((n,n),Image.LANCZOS).save(dossier+nom+'.png',optimize=True)
