"""Assemble un personnage UMA hors de Unity : morceaux, corps d'homme ou de femme, réglages, couleurs."""
import glob,json,os,re,functools
import numpy as np
from PIL import Image
from unityfile import File
from chemins import UMA3 as U, TRAVAIL
OV=json.load(open(TRAVAIL + 'overlays.json'))
SL={os.path.basename(p)[:-11]:p for p in glob.glob(U+'**/*_slot.asset',recursive=True)}
xyz=lambda d,k='xyz':np.array([d[c] for c in k],float)
def Q(q):
    x,y,z,w=q/np.linalg.norm(q);return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def qm(a,b):
    ax,ay,az,aw=a;bx,by,bz,bw=b;return np.array([aw*bx+ax*bw+ay*bz-az*by,aw*by-ax*bz+ay*bw+az*bx,aw*bz+ax*by-ay*bx+az*bw,aw*bw-ax*bx-ay*by-az*bz])
class Slot:
    def __init__(s,name):
        r=File(SL[name]).read();m=r['meshData'];s.name=name;s.v=m['vertices'].astype(float);s.n=m['normals'].astype(float);s.uv=m['uv'].astype(float)
        t=m['submeshes'][0];s.lods=t['lodRanges'];s.tri=t['triangles'].reshape(-1,3)
        if len(s.lods)==0: s.lods=np.array([[0,len(s.tri)*3]])
        s.bind=m['bindPoses'].reshape(-1,4,4).astype(float);s.hash=[int(h) for h in m['boneNameHashes']];s.bones=m['umaBones']
        n=m['ManagedBonesPerVertex'];W=np.array([(w['m_BoneIndex'],w['m_Weight']) for w in m['ManagedBoneWeights']]);o=np.r_[0,np.cumsum(n)]
        s.bi=np.zeros((len(s.v),4),int);s.bw=np.zeros((len(s.v),4))
        for i in range(len(s.v)):
            q=W[o[i]:o[i+1]];q=q[np.argsort(-q[:,1])][:4];s.bi[i,:len(q)]=q[:,0];s.bw[i,:len(q)]=q[:,1]
        s.bw/=s.bw.sum(1,keepdims=True);s.bs={b['shapeName']:(b['frames'][-1]['deltaVertices'],b['frames'][-1]['deltaNormals'],b['frames'][-1]['frameWeight']) for b in m['blendShapes']}
    def lod(s,k): a,c=s.lods[min(k,len(s.lods)-1)];return s.tri[a//3:(a+c)//3]
    def tex(s):
        d=os.path.relpath(os.path.dirname(SL[s.name]),U);c=[k for k in OV if os.path.dirname(k)==d and s.name.split('_slot')[0] in k] or [k for k in OV if os.path.dirname(k)==d]
        return U+OV[c[0]][0] if c else None
slot=functools.lru_cache(None)(Slot)
class Squelette:
    """Os d'UMA, avec les réglages (DNA) appliqués comme le fait UMA : échelle, déplacement, rotation, poses."""
    def __init__(s,slots):
        s.b={}
        for sl in slots:
            for b in sl.bones:
                h=b['hash']
                if h not in s.b: s.b[h]=dict(name=b['name'],parent=b['parent'],p=xyz(b['position']),r=xyz(b['rotation'],'xyzw'),s=xyz(b['scale']))
        s.i={b['name']:h for h,b in s.b.items()}
    def monde(s):
        W={}
        def go(h):
            if h in W: return W[h]
            b=s.b[h];m=np.eye(4);m[:3,:3]=Q(b['r'])*b['s'];m[:3,3]=b['p'];W[h]=(go(b['parent'])@m) if b['parent'] in s.b else m;return W[h]
        for h in s.b: go(h)
        return W
    def pose(s,nom,w):
        for q in poses(nom):
            if q[0] not in s.i: continue
            b=s.b[s.i[q[0]]];b['p']=b['p']+q[1]*w;r=q[2];r=r if r[3]>=0 else -r;a=np.array([0,0,0,1.])*(1-w)+r*w;b['r']=qm(b['r'],a/np.linalg.norm(a));b['s']=b['s']*(1+(q[3]-1)*w)
    def regle(s,nom,val):
        for e in dna(nom):
            x=val if not e['curve'] else hermite(e['curve'],val);x=e['lo']+x*(e['hi']-e['lo'])
            if e['k']=='BonePose': s.pose(e['pose'],x);continue
            if e.get('bone') not in s.i: continue
            b=s.b[s.i[e['bone']]]
            if e['k']=='BoneScale': b['s']=b['s']*(1+e['v']*x)
            elif e['k']=='BoneTranslate': b['p']=b['p']+e['v']*x
            elif e['k']=='BoneRotate':
                a=np.radians(e['angle']*x)/2;ax=e['v']/np.linalg.norm(e['v']);b['r']=qm(b['r'],np.r_[ax*np.sin(a),np.cos(a)])
def hermite(K,x):
    if x<=K[0][0]: return K[0][1]
    if x>=K[-1][0]: return K[-1][1]
    for a,b in zip(K,K[1:]):
        if x<=b[0]:
            d=b[0]-a[0];t=(x-a[0])/d;return (2*t**3-3*t*t+1)*a[1]+(t**3-2*t*t+t)*a[3]*d+(-2*t**3+3*t*t)*b[1]+(t**3-t*t)*b[2]*d
num=r'(-?[\d.eE+-]+)'
V3=lambda t,k:np.array([float(x) for x in re.search(k+r': \{x: %s, y: %s, z: %s\}'%(num,num,num),t).groups()])
POSES={}
for p in glob.glob(U+'**/*.asset',recursive=True):
    if 'Pose' in p and os.path.exists(p+'.meta'):
        m=re.search(r'guid: (\w+)',open(p+'.meta').read())
        if m: POSES[m[1]]=p
@functools.lru_cache(None)
def poses(p):
    t=open(p).read();o=[]
    for c in t.split('  - bone: ')[1:]:
        if 'enabled: 0' in c: continue
        q=[float(x) for x in re.search(r'rotation: \{x: %s, y: %s, z: %s, w: %s\}'%((num,)*4),c).groups()];o.append((c.split('\n')[0].strip(),V3(c,'position'),np.array(q),V3(c,'scale')))
    return o
DNAF={os.path.basename(p)[:-6]:p for p in glob.glob(U+'DNA/**/*.asset',recursive=True)}
@functools.lru_cache(None)
def dna(nom):
    t=open(DNAF[nom]).read();o=[]
    for c in t.split('type: {class: DNAEffect_')[1:]:
        k=c.split(',')[0]
        if '        enabled: 0' in c: continue
        f=lambda n:float(re.search(n+': '+num,c)[1]);K=[(float(a),float(b),float(d),float(e)) for a,b,d,e in re.findall(r'time: %s\s+value: %s\s+inSlope: %s\s+outSlope: %s'%((num,)*4),c)]
        e=dict(k=k,curve=K,lo=f('minMapping'),hi=f('maxMapping'));m=re.search(r'BoneName: (\S+)',c);e['bone']=m and m[1]
        if k=='BoneScale': e['v']=V3(c,'ScaleFactor')
        elif k=='BoneTranslate':
            n=re.search(r'(\w*(?:Trans|Offset|Move|Position)\w*): \{x',c);e['v']=V3(c,n[1])
        elif k=='BoneRotate': e['v']=V3(c,'RotationAxis');e['angle']=f('RotationAngle')
        elif k=='BonePose':
            g=re.search(r'bonePose: \{fileID: \d+, guid: (\w+)',c);e['pose']=POSES.get(g and g[1])
            if not e['pose']: continue
        else: continue
        o.append(e)
    return o
def assemble(noms,homme=False,formes={},reglages={},lod=0,lods={},tex={},teinte={},bras=None):
    """Renvoie [(sommets, normales, uv, triangles, chemin de texture, teinte)] dans un repère y en haut, face vers +z."""
    S=[slot(n) for n in noms];K=Squelette(S);f=dict(formes)
    if homme: f['MaleBody20']=1.
    for k,v in reglages.items(): K.regle(k,v)
    if bras: bras(K)
    W=K.monde();out=[]
    for s in S:
        v=s.v.copy();n=s.n.copy()
        for k,w in f.items():
            if k in s.bs: v+=s.bs[k][0]*w;n+=s.bs[k][1]*w if len(s.bs[k][1]) else 0
        M=np.array([W[h]@b if h in W else np.eye(4) for h,b in zip(s.hash,s.bind)]);B=np.einsum('ij,ijkl->ikl',s.bw,M[s.bi])
        p=np.einsum('ikl,il->ik',B,np.c_[v,np.ones(len(v))])[:,:3];q=np.einsum('ikl,il->ik',B[:,:3,:3],n);q/=np.linalg.norm(q,axis=1,keepdims=True)+1e-9
        out.append(dict(nom=s.name,v=p,n=q,uv=s.uv,t=s.lod(lods.get(s.name,lod)),t0=s.lod(0),tex=tex.get(s.name) or s.tex(),c=teinte.get(s.name,(1,1,1))))
    return out,K,W
