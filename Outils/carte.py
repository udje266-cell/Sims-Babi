# Prépare la carte d'Abidjan (Resources/abidjan_carte.txt) depuis des extraits Overpass d'OpenStreetMap.
# Usage : python3 carte.py <dossier des extraits>/
import json,math,sys,numpy as np
from shapely.geometry import *
from shapely.ops import linemerge,polygonize,unary_union,transform
import mapbox_earcut as ec
D=sys.argv[1]
LON0,LAT0=-4.01,5.335
kx=111.320*math.cos(math.radians(LAT0)); ky=110.574
P=lambda g:[((q['lon']-LON0)*kx,(q['lat']-LAT0)*ky) for q in g]
def poly(e):
    if e['type']=='way':
        c=P(e['geometry']); return Polygon(c).buffer(0) if len(c)>3 and c[0]==c[-1] else None
    o=[LineString(P(m['geometry'])) for m in e['members'] if m['type']=='way' and m.get('geometry') and m['role']!='inner']
    i=[LineString(P(m['geometry'])) for m in e['members'] if m['type']=='way' and m.get('geometry') and m['role']=='inner']
    f=lambda L:unary_union(list(polygonize(unary_union(L)))) if L else Polygon()
    return f(o).difference(f(i))
C={e['id']:(e['tags']['name'],poly(e)) for e in json.load(open(D+'communes.json'))['elements']}
E=json.load(open(D+'eau.json'))['elements']
W=[poly(e) for e in E if e['tags'].get('natural')=='water']
water=unary_union([w for w in W if w is not None and not w.is_empty and w.area>0.05]).buffer(0)
IDS={3308305:'treichville',3308306:'plateau',3308780:'marcory',3363950:'cocody',3377741:'koumassi',3377820:'attecoube',3377835:'adjame',3377873:'port-bouet',3377881:'yopougon',3377895:'abobo',3377922:'bingerville',3377941:'anyama',3377972:'songon'}
box_=box(-19.5,-12.8,17.5,16.8)
out=['# Carte simplifiée d\'Abidjan. Données © les contributeurs d\'OpenStreetMap, licence ODbL.','# Coordonnées en kilomètres, origine lon -4.01, lat 5.335. Générée par Outils/carte.py.']
tot=0; res={}
for i,(n,g) in C.items():
    print(IDS[i],round(g.area,1),'km2 brut',end=' ')
    g=g.difference(water).intersection(box_).simplify(0.05).buffer(0)
    parts=[p for p in (g.geoms if g.geom_type=='MultiPolygon' else [g]) if p.area>0.05]
    res[IDS[i]]=parts; big=max(parts,key=lambda p:p.area); c=big.representative_point() if not big.contains(big.centroid) else big.centroid
    print('terre',round(sum(p.area for p in parts),1),len(parts),'centre',round(c.x,2),round(c.y,2))
    out.append(f'commune {IDS[i]} {c.x:.2f} {c.y:.2f}')
    for p in parts:
        rings=[list(p.exterior.coords)[:-1]]+[list(r.coords)[:-1] for r in p.interiors if Polygon(r).area>0.03]
        v=np.array([q for r in rings for q in r]); e=np.cumsum([len(r) for r in rings]).astype(np.uint32)
        t=ec.triangulate_float64(v,e); tot+=len(v)
        A=lambda a,b,c:abs((b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1]))/2
        s=sum(A(*(v[k] for k in t[j:j+3])) for j in range(0,len(t),3)); assert abs(s-p.area)<0.08,(s,p.area)
        out.append('contour '+str(len(rings[0]))+' '+' '.join(f'{x:.2f},{y:.2f}' for x,y in v)); out.append('triangles '+' '.join(map(str,t)))
R=[LineString(P(w['geometry'])) for w in json.load(open(D+'routes.json'))['elements'] if w['tags']['highway'] in('motorway','trunk','primary')]
M=linemerge(unary_union(R)); L=[l.simplify(0.06) for l in M.geoms if l.length>0.7]
L=[l.intersection(box_) for l in L]; L=[l for l in L if l.geom_type=='LineString' and not l.is_empty]
# les doubles voies : ne garder que ce qui n'est pas déjà couvert
keep=[];cov=Polygon()
for l in sorted(L,key=lambda l:-l.length):
    r=l.difference(cov); 
    for q in (r.geoms if hasattr(r,'geoms') else [r]):
        if q.geom_type=='LineString' and q.length>0.5: keep.append(q)
    cov=cov.union(l.buffer(0.09))
for l in keep: out.append('route '+' '.join(f'{x:.2f},{y:.2f}' for x,y in l.coords)); tot+=len(l.coords)
print('sommets',tot,'routes',len(keep)); s='\n'.join(out)+'\n'; print(len(s)//1024,'Ko')
open('/tmp/claude-0/s/877181292104/scratchpad/osm/abidjan_carte.txt','w').write(s)
