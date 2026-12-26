"""Reporte les animations actuelles du jeu (Idle, Walk, Sit, Clap, Jump) sur le squelette d'UMA."""
import sys
import numpy as np
from glb import Glb,quat
from perso import qm
S=np.diag([-1.,1,1])
MAP={'Hips':'Body','LowerBack':'Hips','Spine':'Abdomen','Spine1':'Torso','Neck':'Neck','Head':'Head'}
for a,b in(('Left','L'),('Right','R')): MAP.update({a+'Shoulder':'Shoulder.'+b,a+'Arm':'UpperArm.'+b,a+'ForeArm':'LowerArm.'+b,a+'Hand':'Palm.'+b,a+'UpLeg':'UpperLeg.'+b,a+'Leg':'LowerLeg.'+b,a+'Foot':'Foot.'+b})
DIR={}
for a,b in(('Left','L'),('Right','R')): DIR.update({a+'Arm':(a+'ForeArm','LowerArm.'+b),a+'ForeArm':(a+'Hand','Palm.'+b),a+'Hand':None,a+'UpLeg':(a+'Leg','LowerLeg.'+b),a+'Leg':(a+'Foot','Foot.'+b)})
rn=lambda m:m/np.linalg.norm(m,axis=0)
def mq(m):
    q=np.empty(4);t=np.trace(m)
    if t>0: s=np.sqrt(t+1)*2;q[:]=((m[2,1]-m[1,2])/s,(m[0,2]-m[2,0])/s,(m[1,0]-m[0,1])/s,s/4)
    else:
        i=int(np.argmax(np.diag(m)));j,k=(i+1)%3,(i+2)%3;s=np.sqrt(m[i,i]-m[j,j]-m[k,k]+1)*2;q[i]=s/4;q[3]=(m[k,j]-m[j,k])/s;q[j]=(m[j,i]+m[i,j])/s;q[k]=(m[k,i]+m[i,k])/s
    return q
def entre(a,b):
    a=a/np.linalg.norm(a);b=b/np.linalg.norm(b);v=np.cross(a,b);c=a@b;x=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]);return np.eye(3)+x+x@x/(1+c)
class Source:
    def __init__(s,modele):
        s.g=Glb(modele);j=s.g.j;s.N=j['nodes'];s.par={c:i for i,n in enumerate(s.N) for c in n.get('children',[])};s.i={n.get('name'):i for i,n in enumerate(s.N)}
        k=j['skins'][0];ib=s.g.acc(k['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1);s.lie={}
        a=s.i['Bone'];e=0
        for q,i in enumerate(k['joints']): m=np.linalg.inv(ib[q]);s.lie[s.N[i]['name']]=(S@rn(m[:3,:3])@S,S@m[:3,3])
        s.ch={x['name']:x for x in j['animations']}
        s.haut=s.lie['Head'][1][1]
    def duree(s,c): return max(s.g.acc(x['input']).max() for x in s.ch[c]['samplers'])
    def pose(s,c,t):
        o={}
        for h in s.ch[c]['channels']:
            sm=s.ch[c]['samplers'][h['sampler']];T=s.g.acc(sm['input'])[:,0];V=s.g.acc(sm['output']);k=np.clip(np.searchsorted(T,t)-1,0,max(0,len(T)-2));p=h['target']['path']
            if len(T)==1: v=V[0]
            else:
                f=np.clip((t-T[k])/(T[k+1]-T[k]),0,1);b=V[k+1]*(np.sign(V[k]@V[k+1]) or 1) if p=='rotation' else V[k+1];v=V[k]*(1-f)+b*f
            o[h['target']['node'],p]=v/np.linalg.norm(v) if p=='rotation' else v
        M={}
        def go(i):
            if i in M: return M[i]
            n=s.N[i];m=np.eye(4);m[:3,:3]=quat(o.get((i,'rotation'),n.get('rotation',[0,0,0,1])))*np.array(o.get((i,'scale'),n.get('scale',[1,1,1])));m[:3,3]=o.get((i,'translation'),n.get('translation',[0,0,0]))
            nm=n.get('name');M[i]=m if nm=='Bone' or i not in s.par else go(s.par[i])@m;return M[i]
        r={}
        for nm in s.lie: m=go(s.i[nm]);r[nm]=(S@rn(m[:3,:3])@S,S@m[:3,3])
        return r
def poser(K,src,clip,t):
    """Change les rotations locales du squelette K pour l'instant t de l'animation."""
    P=src.pose(clip,t);W0=K.monde();G0={n:rn(W0[h][:3,:3]) for n,h in K.i.items()};X={n:W0[h][:3,3] for n,h in K.i.items()};G={};out={}
    # la base du squelette source n'est pas orientée comme sa pose de liaison : on retire cette rotation commune
    def al(n):
        if n not in DIR: return np.eye(3)
        if DIR[n] is None: return al(n.replace('Hand','ForeArm'))
        e,f=DIR[n];return entre(X[e]-X[n],src.lie[f][1]-src.lie[MAP[n]][1])
    ordre=[];vu=set()
    def go(h):
        if h in vu: return
        b=K.b[h];
        if b['parent'] in K.b: go(b['parent'])
        vu.add(h);n=b['name'];pn=K.b[b['parent']]['name'] if b['parent'] in K.b else None;gp=G.get(pn,np.eye(3))
        if n in MAP:
            D=P[MAP[n]][0]@src.lie[MAP[n]][0].T;G[n]=D@al(n)@G0[n];q=mq(gp.T@G[n]);b['r']=q;out[n]=q
        else: G[n]=gp@Q_(b['r'])
    from perso import Q as Q_
    for h in list(K.b): go(h)
    e=(X['Head'][1])/src.haut;d=(P['Body'][1]-src.lie['Body'][1])*e;hb=K.b[K.i['Hips']];gp=W0[hb['parent']][:3,:3] if hb['parent'] in W0 else np.eye(3);hb['p']=hb['p']+np.linalg.inv(gp)@d;out['Hips_p']=hb['p']
    return out
def os_vers(K,n,enfant,d):
    """Tourne l'os n pour que son enfant parte dans la direction d (repère du corps : x à gauche de l'écran, z devant)."""
    W=K.monde();h=K.i[n];a=W[K.i[enfant]][:3,3]-W[h][:3,3];R=entre(a,np.array(d,float));p=K.b[h]['parent'];gp=rn(W[p][:3,:3]);K.b[h]['r']=mq(gp.T@R@rn(W[h][:3,:3]))
def tourne(K,n,axe,angle):
    """Ajoute une petite rotation autour d'un axe du monde."""
    W=K.monde();h=K.i[n];a=np.array(axe,float);a/=np.linalg.norm(a);c,s=np.cos(angle),np.sin(angle);x=np.array([[0,-a[2],a[1]],[a[2],0,-a[0]],[-a[1],a[0],0]]);R=np.eye(3)+s*x+(1-c)*x@x;gp=rn(W[K.b[h]['parent']][:3,:3]);K.b[h]['r']=mq(gp.T@R@rn(W[h][:3,:3]))
DUREE_REPOS=5.
def repos(K,t):
    """Debout, détendu : jambes droites, bras le long du corps, un souffle et un léger balancement."""
    a=2*np.pi*t/DUREE_REPOS;souffle=np.sin(a);bal=np.sin(a+.8)
    pied={c:rn(K.monde()[K.i[c+'Foot']][:3,:3]) for c in('Left','Right')}
    tourne(K,'Spine',(1,0,0),-.012*souffle);tourne(K,'Spine1',(1,0,0),-.012*souffle);tourne(K,'Head',(1,0,0),.018*souffle);tourne(K,'Head',(0,1,0),.05*bal)
    for c,s in(('Left',-1),('Right',1)):
        os_vers(K,c+'UpLeg',c+'Leg',(s*.045,-1,.012));os_vers(K,c+'Leg',c+'Foot',(s*.035,-1,-.035))
        # le pied reste à plat
        h=K.i[c+'Foot'];gp=rn(K.monde()[K.b[h]['parent']][:3,:3]);K.b[h]['r']=mq(gp.T@pied[c])
        os_vers(K,c+'Arm',c+'ForeArm',(s*(.20+.008*souffle),-1,.015));os_vers(K,c+'ForeArm',c+'Hand',(s*.075,-1,.20+.02*bal))
        W=K.monde();d=W[K.i[c+'HandFinger03_01']][:3,3]-W[K.i[c+'Hand']][:3,3];os_vers(K,c+'Hand',c+'HandFinger03_01',(s*.02,-1,.16))
    return {n:K.b[K.i[n]]['r'] for n in MAP if n in K.i}
DUREE_MARCHE=1.04
def marche(K,t):
    """Pas naturel : talon posé, pied qui se déroule, genou qui plie juste assez, bras opposés aux jambes."""
    W0=K.monde();pied={c:rn(W0[K.i[c+'Foot']][:3,:3]) for c in('Left','Right')};sol={c:[W0[K.i[c+n]][1,3] for n in('Foot','ToeBase')] for c in('Left','Right')};rad=np.radians;f=t/DUREE_MARCHE;cos=lambda p:np.cos(2*np.pi*p)
    bosse=lambda p,c,l:np.exp(-(((p-c+.5)%1-.5)/l)**2)
    tourne(K,'Hips',(0,1,0),rad(4)*cos(f));tourne(K,'Spine',(0,1,0),-rad(4)*cos(f));tourne(K,'Spine1',(0,1,0),-rad(5)*cos(f));tourne(K,'Spine',(1,0,0),rad(2.5));tourne(K,'Neck',(0,1,0),rad(4)*cos(f));tourne(K,'Hips',(0,0,1),rad(1.6)*np.sin(2*np.pi*f))
    for c,s,d in(('Left',-1,0),('Right',1,.5)):
        p=(f+d)%1;cuisse=rad(22*cos(p)+2);genou=rad(5+13*bosse(p,.13,.09)+54*bosse(p,.74,.125))
        os_vers(K,c+'UpLeg',c+'Leg',(s*.03,-np.cos(cuisse),np.sin(cuisse)));os_vers(K,c+'Leg',c+'Foot',(s*.02,-np.cos(cuisse-genou),np.sin(cuisse-genou)))
        # pointe du pied : levée au contact, à plat, puis poussée
        a=rad(-14*bosse(p,0,.07)+38*bosse(p,.61,.10)+8*bosse(p,.80,.10));x=np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]]);h=K.i[c+'Foot'];gp=rn(K.monde()[K.b[h]['parent']][:3,:3]);K.b[h]['r']=mq(gp.T@x@pied[c])
        o=rad(-19*cos(p)+1);b=rad(16+9*max(0,-cos(p)))
        os_vers(K,c+'Arm',c+'ForeArm',(s*.20,-np.cos(o),np.sin(o)));os_vers(K,c+'ForeArm',c+'Hand',(s*.05,-np.cos(o+b),np.sin(o+b)));os_vers(K,c+'Hand',c+'HandFinger03_01',(s*.01,-np.cos(o+b),np.sin(o+b)+.04))
    # le pied le plus bas touche toujours le sol
    W=K.monde();bas=min(W[K.i[c+n]][1,3]-sol[c][i] for c in('Left','Right') for i,n in enumerate(('Foot','ToeBase')))
    h=K.b[K.i['Hips']];gp=rn(W[h['parent']][:3,:3]);h['p']=h['p']+gp.T@np.array([0,-bas,0]);r={n:K.b[K.i[n]]['r'] for n in MAP if n in K.i};r['Hips_p']=h['p'];return r
