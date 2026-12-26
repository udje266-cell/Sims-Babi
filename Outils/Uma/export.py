"""Écrit un .glb : nœuds, images, gestes."""
import io,json,struct
import numpy as np
from PIL import Image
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
        for k in [k for k,v in s.j.items() if isinstance(v,list) and not v]: del s.j[k]
        s.j.pop('samplers',None) if 'textures' not in s.j else None
        s.j['buffers']=[dict(byteLength=len(s.d))];t=json.dumps(s.j,separators=(',',':')).encode();t+=b' '*(-len(t)%4);s.d+=b'\0'*(-len(s.d)%4);open(p,'wb').write(struct.pack('<4sII',b'glTF',2,28+len(t)+len(s.d))+struct.pack('<I4s',len(t),b'JSON')+t+struct.pack('<I4s',len(s.d),b'BIN\0')+s.d)
