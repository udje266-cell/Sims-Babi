"""Textures des vêtements : plis d'origine gardés, inscriptions et couleurs d'origine effacées, motifs à nous."""
import os
import numpy as np
from PIL import Image,ImageFilter
from perso import slot,U
N=512
def raster(s,n=N,etage=0,e=-.12):
    """Pour chaque point de la texture : la place du tissu sur le corps au repos (x, y en haut, z devant) et sa normale."""
    P=np.zeros((n,n,6),np.float32);m=np.zeros((n,n),bool);V=np.c_[s.v[:,0],s.v[:,2],-s.v[:,1],s.n[:,0],s.n[:,2],-s.n[:,1]];uv=s.uv%1.0001*[1,-1]*n+[0,n]
    for t in s.lod(etage):
        a,b,c=uv[t];d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        x0,y0=np.maximum(np.floor(np.minimum(np.minimum(a,b),c)).astype(int)-1,0);x1,y1=np.minimum(np.ceil(np.maximum(np.maximum(a,b),c)).astype(int)+2,n)
        if x1<=x0 or y1<=y0 or x1-x0>n*.7: continue
        X,Y=np.meshgrid(np.arange(x0,x1)+.5,np.arange(y0,y1)+.5);v=((X-a[0])*(c[1]-a[1])-(c[0]-a[0])*(Y-a[1]))/d;w=((b[0]-a[0])*(Y-a[1])-(X-a[0])*(b[1]-a[1]))/d;u=1-v-w;ok=(u>=e)&(v>=e)&(w>=e)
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
def teinte(f):
    """Marque un dessin en gris clair : le jeu y met la couleur choisie."""
    f.teinte=True;return f
def trait(d,l): return np.clip(1-np.abs(d)/l,0,1)
def gris(v): return np.dstack([np.clip(v,0,1)]*3)
def devant(P): return P[...,5]>.1
def encolure(P):
    """Hauteur du tissu au milieu du devant, juste sous le cou."""
    return P[...,1][devant(P)&(np.abs(P[...,0])<.02)].max()
def bouton(P,y0,y1,pas=.085,r=.007,x=0):
    y=P[...,1];return devant(P)&(np.hypot(P[...,0]-x,(y-y0+pas/2)%pas-pas/2)<r)&(y>y0-.01)&(y<y1)
@teinte
def chemise(P,m,f):
    """Patte de boutonnage, col rabattu, poche et ourlets."""
    x,y=P[...,0],P[...,1];v=np.full(x.shape,.90);d=devant(P);v-=.20*d*np.maximum(trait(x-.018,.004),trait(x+.018,.004))
    n=encolure(P);e=y-(n-.045+np.abs(np.abs(x)-.045)*.75);v+=.08*(d&(e>0)&(np.abs(x)<.12));v-=.30*d*trait(e,.006)*(np.abs(x)<.12)
    p=(np.abs(x-.085)<.042)&(np.abs(y-1.235)<.048)&d;q=(np.abs(x-.085)<.038)&(np.abs(y-1.235)<.044)&d;v-=.22*(p&~q);v-=.45*bouton(P,.95,1.36);return gris(v)
@teinte
def polo(P,m,f):
    x,y=P[...,0],P[...,1];d=devant(P);v=np.full(x.shape,.86);v-=.25*d*np.maximum(trait(x-.017,.004),trait(x+.017,.004))*(y>encolure(P)-.16);v-=.4*bouton(P,encolure(P)-.14,encolure(P)-.03,.05)
    e=y-(encolure(P)-.035+np.abs(np.abs(x)-.045)*.75);v=np.where(d&(e>0)&(np.abs(x)<.12),.55,v);v=np.where((np.abs(x)>.345)&(np.abs(x)<.362),.5,v);return gris(v)
def costume(c,cravate):
    """Veste à revers, chemise blanche et cravate. cravate=None : col ouvert."""
    def g(P,m,f):
        x,y=np.abs(P[...,0]),P[...,1];d=devant(P);o=np.tile(c,(*x.shape,1));o*=(.97+.05*((P[...,1]*400+P[...,0]*400)%2<1))[...,None]
        w=np.clip((y-1.08)/.34,0,1);v=.060*w**1.1;ch=d&(x<v)&(y>1.08);r=d&(x>=v)&(x<v+.052*np.clip(np.sin(np.pi*np.clip((y-1.08)/.42,0,1)),0,1)**.6)&(y>1.08);o[r]=np.clip(c*1.15+.07,0,1)
        k=trait(x-v-.052*np.clip(np.sin(np.pi*np.clip((y-1.08)/.42,0,1)),0,1)**.6,.005)*d*(y>1.08);o*=(1-.55*k)[...,None];o*=(1-.6*trait(P[...,0],.004)*d*(y<=1.08))[...,None];o[ch]=C('f3f1ec')
        if cravate is not None: o[ch&(x<.020+.010*np.clip((1.35-y)/.25,0,1))]=cravate
        o[bouton(P,.98,1.09,.09,.010,.014)]=C('15151a');p=d&(np.abs(x-.115)<.05)&(np.abs(y-1.0)<.006);o[p]=c*.5;z=d&(np.abs(P[...,0]-.12)<.028)&(np.abs(y-1.27)<.007);o[z]=C('f3f1ec');return o
    return g
def bazin(c,fil):
    """Tissu damassé brillant, broderie autour du col et sur le devant. Dessin original."""
    def g(P,m,f):
        a,b=cyl(P);u,v=a/.06,b/.06;j=np.floor(v);u=u+.5*(j%2);r=np.hypot(u%1-.5,v%1-.5);t=np.arctan2(v%1-.5,u%1-.5);o=np.tile(c,(*r.shape,1))*(1+.13*(r<.30+.10*np.cos(6*t)))[...,None]
        x,y=np.abs(P[...,0]),P[...,1];d=devant(P);z=np.sin(y*95)*.012;w=.020+.028*np.clip((y-1.05)/.3,0,1)
        k=d&(y>1.05)&((np.abs(x-w-z*.5)<.0055)|(np.abs(x-w*.35)<.004)|(np.hypot(x-w*.70,(y%.05)-.025)<.007));e=np.hypot(P[...,0],(y-1.44)*.8);k|=(y>1.2)&((np.abs(e-.135-.006*np.sin(np.arctan2(P[...,0],y-1.44)*22))<.005)|(np.abs(e-.155)<.003));o[k]=fil;h=np.abs(P[...,0])>.35;o[h&((P[...,0]*60%1)<.35)]=fil;return o
    return g
def soiree(c,fil):
    """Robe satinée, semée de paillettes qui se resserrent vers le bas."""
    def g(P,m,f):
        r=np.random.default_rng(8).random(P.shape[:2]);y=P[...,1];o=np.tile(c,(*y.shape,1))*(.9+.35*np.clip(P[...,5],0,1)**4)[...,None];k=r<np.clip((1.0-y)/.5,0,1)*.34+.015;o[k]=fil*(.75+.4*r[k]*3)[:,None];b=np.abs(y-1.12)<.010;o[b]=fil;return o
    return g
@teinte
def pinces(P,m,f):
    """Pantalon habillé : pli marqué devant, poches et braguette."""
    x,y=np.abs(P[...,0]),P[...,1];v=np.full(x.shape,.80);v+=.16*trait(x-.105,.006)*(P[...,5]>0)*(y<.88);v-=.16*trait(x-.113,.006)*(P[...,5]>0)*(y<.88);v-=.3*trait(y-(1.02-(x-.09)*1.3),.004)*devant(P)*(x>.09);return gris(v)
@teinte
def plisse(P,m,f):
    a,_=cyl(P);t=(a/.022)%1;return gris(.62+.34*t)
def dechire(P,m,f):
    """Jean usé, fendu aux genoux : on voit les fils blancs."""
    o=jean(P,m,f)*1.12;x,y=np.abs(P[...,0]),P[...,1];n=flou(np.random.default_rng(4).random((N,N)),2);n=(n-n.mean())/n.std()
    for yy,l in((.52,.020),(.60,.014),(.75,.010)):
        k=(P[...,5]>.3)&(np.abs(y-yy+n*.003)<l)&(np.abs(x-.105)<.045+n*.006);o[k]=np.where(((y*330)%1<.45)[...,None],C('e9edf2'),C('b4c0d0'))[k]
    return o
def ecrit(nom,rgb,m,dossier,n=N):
    a=deborde(np.clip(rgb,0,1),m)
    if a.ndim==2: a=np.dstack([a]*3)
    Image.fromarray((np.clip(a,0,1)*255+.5).astype('uint8')).resize((n,n),Image.LANCZOS).save(dossier+nom+'.png',optimize=True)
