"""À lancer en premier : relie chaque morceau d'UMA à ses textures (overlays.json)."""
import sys,glob,re,os,json
from unityfile import File
from chemins import UMA3 as U, TRAVAIL
G={}
for m in glob.glob(U+'**/*.meta',recursive=True):
    g=re.search(r'guid: (\w+)',open(m,errors='replace').read())
    if g: G[g[1]]=m[:-5].replace(U,'')
R={}
for p in glob.glob(U+'**/*.asset',recursive=True):
    if 'verlay' not in p and '/Overlays/' not in p and 'HairAndB' not in p and 'eyebrows' not in p: continue
    if open(p,'rb').read(5)==b'%YAML':
        t=open(p).read()
        if '_textureList' in t or 'textureList' in t: R[p.replace(U,'')]=[G.get(g,g) for g in re.findall(r'guid: (\w+)',t.split('extureList')[1].split('extureNames')[0])]
        continue
    try:
        f=File(p);r=f.read()
        if '_textureList' in r: R[p.replace(U,'')]=[G.get(f.ext[t['m_FileID']-1][0],f.ext[t['m_FileID']-1][0]) if t['m_FileID'] else None for t in r['_textureList']]
    except Exception as e: print(p,e)
json.dump(R,open(TRAVAIL + 'overlays.json','w'),indent=0)
print(len(R), 'morceaux reliés')
