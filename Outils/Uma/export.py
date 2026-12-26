"""Écrit un personnage UMA assemblé dans un .glb : un squelette, des morceaux séparés, les gestes du jeu."""
import io,json,struct,sys
from garde import *; from anim import *
SF,SM=Source('femme_jean'),Source('homme_tshirt')
F3=np.diag([-1.,1,1,1])
class G:
    def __init__(s): s.j=dict(asset=dict(version='2.0',generator='BabiSims'),scene=0,scenes=[dict(nodes=[])],nodes=[],meshes=[],materials=[],accessors=[],bufferViews=[],images=[],textures=[],samplers=[{}],skins=[],animations=[]);s.d=bytearray();s.im={}
    def bv(s,b,**k): s.d+=b'\0'*(-len(s.d)%4);s.j['bufferViews'].append(dict(buffer=0,byteOffset=len(s.d),byteLength=len(b),**k));s.d+=b;return len(s.j['bufferViews'])-1
    def ac(s,a,t,c,mm=False,norm=False):
        a=np.asarray(a).astype({5126:'<f4',5121:'u1',5123:'<u2',5122:'<i2'}[c]);r=dict(bufferView=s.bv(a.tobytes()),componentType=c,count=len(a),type=t)
        if norm: r['normalized']=True
        if mm: q=a.reshape(len(a),-1);r['min']=[float(x) for x in q.min(0)];r['max']=[float(x) for x in q.max(0)]
        s.j['accessors'].append(r);return len(s.j['accessors'])-1
    def tex(s,p,n,alpha):
        if (p,n) in s.im: return s.im[p,n]
        i=Image.open(p).convert('RGBA' if alpha else 'RGB').resize((n,n),Image.LANCZOS);b=io.BytesIO()
        if alpha: i.quantize(128,method=2).save(b,'PNG',optimize=True)
        else: i.save(b,'JPEG',quality=85)
        s.j['images'].append(dict(bufferView=s.bv(b.getvalue()),mimeType='image/png' if alpha else 'image/jpeg'));s.j['textures'].append(dict(source=len(s.j['images'])-1,sampler=0));s.im[p,n]=len(s.j['textures'])-1;s.oct=getattr(s,'oct',0)+len(b.getvalue());return s.im[p,n]
    def ecrit(s,p):
        for k in ('images','textures','animations'):
            if not s.j[k]: del s.j[k]
        s.j['buffers']=[dict(byteLength=len(s.d))];t=json.dumps(s.j,separators=(',',':')).encode();t+=b' '*(-len(t)%4);s.d+=b'\0'*(-len(s.d)%4);open(p,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(t)+len(s.d))+struct.pack('<I4s',len(t),b'JSON')+t+struct.pack('<I4s',len(s.d),b'BIN\0')+s.d)
# femme, coiffure et teint, vêtements, réglages
F=[(False,(.80,.74,.72),'Hair_Poofy',(.16,.12,.10),['tanktop_yellow','skirt_turquoise','shoe_low_white'],dict(lipsSize=.75,noseWidth=.9)),
 (True,(.62,.55,.54),'Hair_VeryShort',(.12,.10,.09),['male_tshirt_white','male_shorts_black_cotton','male_shoes_tall_turquoise'],dict(lipsSize=.7,noseWidth=1,upperMuscle=.7)),
 (False,(1,.95,.9),'Hair_UpwardBun',(.20,.13,.10),['tshirt_turquoise','tights_gray','shoe_low_white'],dict(lowerWeight=.75,upperWeight=.65,gluteusSize=.7,noseWidth=.8)),
 (True,(.80,.72,.70),'Hair_VeryShort',(.12,.10,.09),['male_hoodie_blue','male_sweatpants_black','male_shoes_tall_turquoise'],dict(belly=.8,upperWeight=.75,noseWidth=1,lipsSize=.65))]
FORMES=('ChubbyFace','GauntFace','BigNose','SmallNose','FullLips','ThinLips')
def exporte(k,sortie,lod=2):
    h,to,ch,cc,v,r=F[k];P=perso(h,to,ch,cc,v,{},lod=lod)
    S_=[slot(m['nom']) for m in P];K=Squelette(S_);W=K.monde();g=G();j=g.j
    # os utiles : ceux qui portent un sommet, ceux que règlent les curseurs, et leurs parents
    use=set()
    for m,s in zip(P,S_):
        T=m['t'][~m['cache'][m['t']].all(1)] if m.get('cache') is not None else m['t'];vi=np.unique(T);m['T']=T;m['vi']=vi;use|={s.hash[i] for i,w in zip(s.bi[vi].ravel(),s.bw[vi].ravel()) if w>.01}
    for b in list(K.b):
        n=K.b[b]['name']
        if n in MAP or (n.endswith('Adjust')) or n=='Position': use.add(b)
    for b in list(use):
        while K.b.get(b,{}).get('parent') in K.b: b=K.b[b]['parent'];use.add(b)
    L=[b for b in K.b if b in use];ix={b:i for i,b in enumerate(L)}
    for b in L:
        q=K.b[b];x,y,z,w=q['r'];j['nodes'].append(dict(name=q['name'],translation=[-q['p'][0],q['p'][1],q['p'][2]],rotation=[x,-y,-z,w],scale=list(q['s'])))
    for b in L:
        p=K.b[b]['parent']
        if p in ix: j['nodes'][ix[p]].setdefault('children',[]).append(ix[b])
        else: j['scenes'][0]['nodes'].append(ix[b])
    # la liaison d'UMA mène du maillage (z en haut) à l'os ; on enregistre des sommets déjà debout, au repos
    IB=np.array([np.linalg.inv(F3@W[b]@F3).T for b in L]);sk=dict(joints=list(range(len(L))),inverseBindMatrices=g.ac(IB.reshape(-1,16),'MAT4',5126));j['skins'].append(sk);tri=0
    for m,s in zip(P,S_):
        vi=m['vi'];re=np.zeros(len(m['v']),int);re[vi]=np.arange(len(vi));T=re[m['T']][:,::-1];tri+=len(T);f=np.array([-1,1,1.])
        J=np.array([[ix.get(s.hash[i],0) for i in q] for q in s.bi[vi]]);w=s.bw[vi]*(s.bw[vi]>.01);w/=w.sum(1,keepdims=True);w8=np.round(w*255).astype(int);w8[np.arange(len(w8)),w8.argmax(1)]+=255-w8.sum(1);J[w8==0]=0
        at=dict(POSITION=g.ac(m['v'][vi]*f,'VEC3',5126,True),NORMAL=g.ac(m['n'][vi]*f,'VEC3',5126),TEXCOORD_0=g.ac(np.c_[m['uv'][vi,0],1-m['uv'][vi,1]],'VEC2',5126),JOINTS_0=g.ac(J,'VEC4',5121),WEIGHTS_0=g.ac(w8,'VEC4',5121,norm=True))
        poil=bool(m.get('coupe'));n={'UMA30_Body_UDIM1001':1024}.get(m['nom'],256 if m['nom'] in('UMA30_Body_UDIM1003','UMA30_Eyes') or 'Eyebrow' in m['nom'] else 512)
        c=[float(x)**2.2 for x in m['c']];mt=dict(name='Skin' if m['nom'] in CORPS else 'Hair' if poil else m['nom'],pbrMetallicRoughness=dict(baseColorFactor=c+[1],metallicFactor=0,roughnessFactor=.8))
        if m['tex']: mt['pbrMetallicRoughness']['baseColorTexture']=dict(index=g.tex(m['tex'],n,poil))
        if poil: mt.update(alphaMode='MASK',alphaCutoff=.35,doubleSided=True)
        j['materials'].append(mt);pr=dict(attributes=at,indices=g.ac(T.ravel(),'SCALAR',5123),material=len(j['materials'])-1);me=dict(name=m['nom'],primitives=[pr])
        if m['nom'].endswith('1001'):
            A=np.array([W[q]@b if q in W else np.eye(4) for q,b in zip(s.hash,s.bind)]);B=np.einsum('ij,ijkl->ikl',s.bw,A[s.bi]);pr['targets']=[dict(POSITION=g.ac(np.einsum('ikl,il->ik',B[:,:3,:3],s.bs[x][0])[vi]*f,'VEC3',5126,True)) for x in FORMES];me['extras']=dict(targetNames=list(FORMES))
        j['meshes'].append(me);j['nodes'].append(dict(name=m['nom'],mesh=len(j['meshes'])-1,skin=0));j['scenes'][0]['nodes'].append(len(j['nodes'])-1)
    src=SM if h else SF;o0=len(g.d)
    for c in('Idle','Walk','Sit','Clap','Jump'):
        d=src.duree(c);N=max(2,int(d*(12 if c=='Walk' else 8))+1);T=np.linspace(0,d,N);R={}
        for t in T:
            Kt=Squelette(S_)
            for b,q in poser(Kt,src,c,t).items(): R.setdefault(b,[]).append(q)
        ti=g.ac(T[:,None],'SCALAR',5126,True);A=dict(name=c,channels=[],samplers=[])
        for b,q in R.items():
            q=np.array(q)
            if b=='Hips_p': nd,p,a=ix[K.i['Hips']],'translation',g.ac(q*[-1,1,1],'VEC3',5126)
            else:
                for i in range(1,len(q)): q[i]*=np.sign(q[i]@q[i-1]) or 1
                nd,p,a=ix[K.i[b]],'rotation',g.ac(q*[1,-1,-1,1],'VEC4',5126)
            A['samplers'].append(dict(input=ti,output=a));A['channels'].append(dict(sampler=len(A['samplers'])-1,target=dict(node=nd,path=p)))
        j['animations'].append(A)
    an=len(g.d)-o0;g.ecrit(sortie);print(os.path.basename(sortie),'triangles',tri,'os',len(L),'Ko total',os.path.getsize(sortie)//1024,'images',g.oct//1024,'gestes',an//1024,'textures en mémoire (compressées ASTC 6x6)',sum((1024 if n==1024 else n)**2 for (_,n) in g.im)*.445*1.33//1024,'Ko')
if __name__=='__main__': exporte(int(sys.argv[1]),sys.argv[2],int(sys.argv[3]))
