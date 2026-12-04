from geom import *
from emf import records
db=json.loads((w/'model-before.json').read_text(encoding='utf-8-sig'))
def extent(a,b):
 x,y=(a[0]+a[2])/2,(a[1]+a[3])/2
 X,Y=(b[0]+b[2])/2,(b[1]+b[3])/2
 dx,dy=X-x,Y-y
 k=min((a[2]-a[0])/2/abs(dx) if dx else 1e9,(a[3]-a[1])/2/abs(dy) if dy else 1e9)
 return x+k*dx,y+k*dy
def coll(a,b,tol=0):return min(a[2],b[2])-max(a[0],b[0])>tol and min(a[3],b[3])-max(a[1],b[1])>tol
def inspect(i,view):
 f=w.parent/f'UML/class-{i}.emf';boxes,_=analyze(f,view)
 edges=[];hits=[];labs=[];labelhits=[];clashes=[]
 for c in db['t_connector']:
  a,b=c['Start_Object_ID'],c['End_Object_ID'];cid=c['Connector_ID']
  if a not in boxes or b not in boxes or i==3 and cid==240:continue
  p=extent(boxes[a],boxes[b]);q=extent(boxes[b],boxes[a]);edges.append((cid,p,q))
  for j,(l,t,r,bt) in boxes.items():
   if j in (a,b):continue
   corners=[(l,t),(r,t),(r,bt),(l,bt),(l,t)]
   if any(intersects(p,q,c,d) for c,d in zip(corners,corners[1:])):hits.append((cid,j))
 crossings=[(a,b) for (a,p,q),(b,u,v) in combinations(edges,2) if intersects(p,q,u,v)]
 names={c.get('Name') for c in db['t_connector']}
 for k,r in records(f):
  if k!=84:continue
  x,y,n,off=struct.unpack_from('<iiII',r,36);s=r[off:off+2*n].decode('utf-16-le',errors='replace')
  if not s or s not in names|{'CatalogItemId','PositionId','UnitSymbol','0..1','1','0..*','*'}:continue
  l,t,rr,bb=struct.unpack_from('<4i',r,8);y=-y;rect=(x,y,x+rr-l,y+bb-t)
  if (s,rect) in labs:continue
  labs.append((s,rect))
  for j,box in boxes.items():
   if coll(rect,box,1):labelhits.append((s,j,rect))
 for (a,p),(b,q) in combinations(labs,2):
  if coll(p,q,1):clashes.append((a,b,p,q))
 print('model',len(edges),'through',hits,'cross',crossings,'label-hits',labelhits,'label-pairs',clashes)
 return dict(rectangles=boxes,edges=len(edges),through=hits,crossings=crossings,label_hits=labelhits,label_pairs=clashes)
results=[inspect(i,v) for i,v in enumerate(views,1)]
(w/'geometry.json').write_text(json.dumps(results,indent=1),encoding='utf8')

