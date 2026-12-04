# extract_references.py
#
# WHAT: rebuilds reference-lines.json, the real coastlines and borders the
# terrain styles are compared with (step 5, style lab).
# WHY: so anyone can check where the reference shapes come from. Needs the
# three Natural Earth 1:10m GeoJSON files (coastline, admin 0 boundary lines
# land, admin 1 lines) in /tmp/ne/. Not part of the build.
# Extracts real reference lines from Natural Earth 10m (public domain) into km coordinates.
import json, math, heapq, sys
NE='/tmp/ne/'
def load(f): return json.load(open(NE+f+'.geojson'))['features']
def lines(feat):
    g=feat['geometry']
    return [g['coordinates']] if g['type']=='LineString' else g['coordinates']
def graph(linelist):
    adj={}
    for ln in linelist:
        for a,b in zip(ln,ln[1:]):
            a=(round(a[0],6),round(a[1],6)); b=(round(b[0],6),round(b[1],6))
            if a==b: continue
            d=math.hypot((a[0]-b[0])*math.cos(math.radians(a[1])),a[1]-b[1])
            adj.setdefault(a,[]).append((b,d)); adj.setdefault(b,[]).append((a,d))
    return adj
def path(adj,s,e):
    near=lambda p:min(adj,key=lambda q:(q[0]-p[0])**2+(q[1]-p[1])**2)
    s=near(s); e=near(e); dist={s:0}; prev={}; h=[(0,s)]
    while h:
        d,u=heapq.heappop(h)
        if u==e: break
        if d>dist[u]: continue
        for v,w in adj[u]:
            if d+w<dist.get(v,1e18): dist[v]=d+w; prev[v]=u; heapq.heappush(h,(d+w,v))
    p=[e]
    while p[-1]!=s: p.append(prev[p[-1]])
    return p[::-1]
def longest(adj):
    # border made of one named pair: take the path between the two farthest ends
    seen=set(); comps=[]
    for k in adj:
        if k in seen: continue
        c=[k]; seen.add(k); i=0
        while i<len(c):
            for v,_ in adj[c[i]]:
                if v not in seen: seen.add(v); c.append(v)
            i+=1
        comps.append(c)
    comp=max(comps,key=len)
    ends=[k for k in comp if len(adj[k])==1] or comp
    best=None
    for a in ends:
        for b in ends:
            if a<b:
                d=(a[0]-b[0])**2+(a[1]-b[1])**2
                if best is None or d>best[0]: best=(d,a,b)
    return path(adj,best[1],best[2])
def km(pts):
    lat0=sum(p[1] for p in pts)/len(pts); lon0=sum(p[0] for p in pts)/len(pts)
    c=math.cos(math.radians(lat0))
    return [[round((p[0]-lon0)*111.32*c,3),round((p[1]-lat0)*110.57,3)] for p in pts]
coast=[l for f in load('ne_10m_coastline') for l in lines(f)]
def coastpath(s,e,box):
    ls=[l for l in coast if any(box[0]<=p[0]<=box[2] and box[1]<=p[1]<=box[3] for p in l)]
    l=max(ls,key=lambda l:sum(box[0]<=p[0]<=box[2] and box[1]<=p[1]<=box[3] for p in l))
    n=lambda q:min(range(len(l)),key=lambda i:(l[i][0]-q[0])**2+(l[i][1]-q[1])**2)
    i,j=n(s),n(e)
    return l[i:j+1] if i<=j else l[j:i+1][::-1]
adm0=load('ne_10m_admin_0_boundary_lines_land')
def border0(a,b,s=None,e=None):
    ls=[l for f in adm0 if {f['properties']['ADM0_LEFT'],f['properties']['ADM0_RIGHT']}=={a,b} for l in lines(f)]
    g=graph(ls); return path(g,s,e) if s else longest(g)
adm1=load('ne_10m_admin_1_states_provinces_lines')
def border1(name):
    ls=[l for f in adm1 if f['properties']['NAME']==name for l in lines(f)]
    return longest(graph(ls))
refs=[]
def add(style,name,pts): refs.append({'style':style,'name':name,'points':km(pts)}); print(style,name,len(pts),file=sys.stderr)
add('fjord-coast','Norway, west coast (Stavanger to Bergen)',coastpath((5.55,58.95),(5.0,60.6),(4.5,58.5,7.5,61.0)))
add('fjord-coast','Norway, Nordfjord to Molde',coastpath((5.0,61.6),(7.2,62.8),(4.6,61.4,8.0,63.0)))
add('fjord-coast','Scotland, west coast',coastpath((-5.1,58.3),(-5.6,56.9),(-6.5,56.5,-4.5,58.7)))
add('smooth-coast','Namibia (Lüderitz to Walvis Bay)',coastpath((15.15,-26.65),(14.5,-22.95),(13.5,-27.5,16,-22)))
add('smooth-coast','Angola (Luanda to Benguela)',coastpath((13.2,-8.8),(13.4,-12.6),(11.5,-13.5,14.5,-8)))
add('smooth-coast','Mauritania (Nouakchott to Saint-Louis)',coastpath((-16.05,19.4),(-16.5,16.1),(-17.5,15.5,-15.5,20)))
add('mountain','France and Spain (Pyrenees)',border0('France','Spain'))
add('mountain','Chile and Argentina (33 to 38 S)',border0('Chile','Argentina',(-70.0,-33.0),(-71.1,-38.0)))
add('mountain','Italy and Switzerland',border0('Italy','Switzerland'))
add('fragmented-political','Niedersachsen and Sachsen-Anhalt',border1('Niedersachsen - Sachsen-Anhalt'))
add('fragmented-political','Thüringen and Hessen',border1('Thüringen - Hessen'))
add('fragmented-political','Belgium and Netherlands',border0('Belgium','Netherlands'))
add('river','Romania and Moldova (Prut)',border0('Romania','Moldova'))
add('river','United States and Mexico (Rio Grande, Big Bend)',border0('United States of America','Mexico',(-104.9,30.6),(-101.4,29.77)))
add('river','Romania and Bulgaria (Danube)',border0('Romania','Bulgaria',(22.9,43.85),(27.2,44.1)))
json.dump(refs,open('/tmp/lab/references.json','w'))
