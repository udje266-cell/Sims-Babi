"""Lit les modèles .glb du jeu."""
import json,struct
import numpy as np
from chemins import MODELES as M
CT={5120:'b',5121:'B',5122:'h',5123:'H',5125:'I',5126:'f'};CN={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4,'MAT4':16}
def quat(q):
    x,y,z,w=q;return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
class Glb:
    def __init__(s,n):
        d=open(M+n+'.glb','rb').read();l=struct.unpack('<I',d[12:16])[0];s.j=json.loads(d[20:20+l]);s.b=d[28+l:]
    def acc(s,i):
        a=s.j['accessors'][i];v=s.j['bufferViews'][a['bufferView']];n=CN[a['type']];t=np.dtype('<'+CT[a['componentType']]);o=v.get('byteOffset',0)+a.get('byteOffset',0);st=v.get('byteStride',0) or t.itemsize*n
        r=np.lib.stride_tricks.as_strided(np.frombuffer(s.b,t,offset=o,count=((a['count']-1)*st)//t.itemsize+n),(a['count'],n),(st,t.itemsize)).astype(float)
        if a.get('normalized'): r/=np.iinfo(t).max
        return r
