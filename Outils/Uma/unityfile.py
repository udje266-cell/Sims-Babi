"""Lit un fichier .asset binaire de Unity (avec son arbre de types) sans Unity."""
import struct,numpy as np
COM=("AABB|AnimationClip|AnimationCurve|AnimationState|Array|Base|BitField|bitset|bool|char|ColorRGBA|Component|data|deque|double|dynamic_array|FastPropertyName|first|float|Font|GameObject|Generic Mono|GradientNEW|GUID|GUIStyle|int|list|long long|map|Matrix4x4f|MdFour|MonoBehaviour|MonoScript|m_ByteSize|m_Curve|m_EditorClassIdentifier|m_EditorHideFlags|m_Enabled|m_ExtensionPtr|m_GameObject|m_Index|m_IsArray|m_IsStatic|m_MetaFlag|m_Name|m_ObjectHideFlags|m_PrefabInternal|m_PrefabParentObject|m_Script|m_StaticEditorFlags|m_Type|m_Version|Object|pair|PPtr<Component>|PPtr<GameObject>|PPtr<Material>|PPtr<MonoBehaviour>|PPtr<MonoScript>|PPtr<Object>|PPtr<Prefab>|PPtr<Sprite>|PPtr<TextAsset>|PPtr<Texture>|PPtr<Texture2D>|PPtr<Transform>|Prefab|Quaternionf|Rectf|RectInt|RectOffset|second|set|short|size|SInt16|SInt32|SInt64|SInt8|staticvector|string|TextAsset|TextMesh|Texture|Texture2D|Transform|TypelessData|UInt16|UInt32|UInt64|UInt8|unsigned int|unsigned long long|unsigned short|vector|Vector2f|Vector3f|Vector4f|m_ScriptingClassIdentifier|Gradient|Type*|int2_storage|int3_storage|BoundsInt|m_CorrespondingSourceObject|m_PrefabInstance|m_PrefabAsset|FileSize|Hash128").split('|')
CS={};o=0
for s in COM: CS[o]=s;o+=len(s)+1
P={'float':'<f4','double':'<f8','int':'<i4','SInt32':'<i4','unsigned int':'<u4','UInt32':'<u4','short':'<i2','SInt16':'<i2','unsigned short':'<u2','UInt16':'<u2','SInt8':'i1','UInt8':'u1','char':'u1','bool':'u1','long long':'<i8','SInt64':'<i8','UInt64':'<u8','unsigned long long':'<u8','FileSize':'<u8','Type*':'<i4'}
class N: __slots__=('t','n','k','a','f')
class File:
    def __init__(s,path):
        d=s.d=open(path,'rb').read();v=struct.unpack('>I',d[8:12])[0];assert v>=22,v
        s.do=struct.unpack('>q',d[32:40])[0];s.end=d[16];p=48;e=d.index(b'\0',p);s.ver=d[p:e].decode();p=e+1+4
        tt=d[p];p+=1;n,=struct.unpack_from('<i',d,p);p+=4;s.types=[]
        for _ in range(n):
            cid,st,si=struct.unpack_from('<ibh',d,p);p+=7
            if cid==114 or si>=0: p+=16
            p+=16;root=None
            if tt:
                nc,sb=struct.unpack_from('<ii',d,p);p+=8;S=d[p+nc*32:p+nc*32+sb];stack=[]
                g=lambda o:CS.get(o&0x7fffffff,'?%d'%(o&0x7fffffff)) if o>>31 else S[o:S.index(b'\0',o)].decode()
                for i in range(nc):
                    ve,lv,fl,to,no,bs,ix,mf,rh=struct.unpack_from('<HBBIIiiIQ',d,p+i*32);q=N();q.t=g(to);q.n=g(no);q.k=[];q.a=bool(mf&0x4000);q.f=fl
                    stack=stack[:lv];stack[-1].k.append(q) if stack else None;root=root or q;stack.append(q)
                p+=nc*32+sb;c,=struct.unpack_from('<i',d,p);p+=4+4*c
            s.types.append((cid,root))
        n,=struct.unpack_from('<i',d,p);p+=4;s.objs=[]
        for _ in range(n):
            p=(p+3)&~3;pid,bs,sz,ti=struct.unpack_from('<qqIi',d,p);p+=24;s.objs.append((pid,bs+s.do,sz,ti))
        n,=struct.unpack_from('<i',d,p);p+=4
        for _ in range(n): p=((p+4+3)&~3)+8
        n,=struct.unpack_from('<i',d,p);p+=4;s.ext=[]
        for _ in range(n):
            p=d.index(b'\0',p)+1;g=d[p:p+16];p+=20;e=d.index(b'\0',p);s.ext.append((''.join('%x%x'%(c&15,c>>4) for c in g),d[p:e].decode()));p=e+1
    def read(s,i=0):
        pid,s.b,sz,ti=s.objs[i];s.p=s.b;r=s._r(s.types[ti][1]);s.left=s.b+sz-s.p;return r
    def al(s): s.p=s.b+((s.p-s.b+3)&~3)
    def flat(s,t):
        """type numpy d'une structure de valeurs simples sans remplissage, ou None"""
        if t.t in P and not t.k: return P[t.t],1
        if not t.k or t.t=='string' or any(c.a for c in t.k): return None
        L=[s.flat(c) for c in t.k]
        if any(x is None for x in L) or len({x[0] for x in L})!=1: return None
        return L[0][0],sum(x[1] for x in L)
    def _r(s,t):
        if t.t in P and not t.k:
            z=np.dtype(P[t.t]);v=np.frombuffer(s.d,z,1,s.p)[0].item();s.p+=z.itemsize
        elif t.t=='string' or t.t=='TypelessData':
            n,=struct.unpack_from('<i',s.d,s.p);s.p+=4;v=s.d[s.p:s.p+n];s.p+=n;v=v.decode('utf8','replace') if t.t=='string' else v
            s.al()
        elif t.t=='Array' or (t.k and len(t.k)==1 and t.k[0].t=='Array'):
            a=t if t.t=='Array' else t.k[0];n,=struct.unpack_from('<i',s.d,s.p);s.p+=4;e=a.k[1];f=None if e.a and e.t not in('int',) else s.flat(e)
            if f:
                z=np.dtype(f[0]);v=np.frombuffer(s.d,z,n*f[1],s.p);s.p+=n*f[1]*z.itemsize;v=v.reshape(n,f[1]) if f[1]>1 else v
            else: v=[s._r(e) for _ in range(n)]
            if a.a: s.al()
        elif t.t in('ManagedReferencesRegistry',): return None
        else: v={c.n:s._r(c) for c in t.k}
        if t.a: s.al()
        return v
def desc(v,pre='',d=0):
    if isinstance(v,dict):
        for k,x in v.items():
            if isinstance(x,dict) and d<3: print('  '*d+k+':');desc(x,'',d+1)
            else: print('  '*d+k,'=',(type(x).__name__,getattr(x,'shape',len(x))) if hasattr(x,'__len__') and not isinstance(x,str) else x)
if __name__=='__main__':
    import sys
    f=File(sys.argv[1]);print(f.ver,len(f.objs));r=f.read();print('reste',f.left);desc(r)
