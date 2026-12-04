from emf import records,w
from itertools import combinations
import json,struct,math
views=json.loads((w/'layout.json').read_text(encoding='utf8'))
def intersects(a,b,c,d):
 def orient(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
 return orient(a,b,c)*orient(a,b,d)<0 and orient(c,d,a)*orient(c,d,b)<0
def analyze(f,view,debug=False):
 rects=[];lines=[];labels=[];pos=(0,0)
 for k,r in records(f):
  if k==43:
   l,t,rr,bb=struct.unpack_from('<4i',r,8);v=(l,-bb,rr,-t)
   if v not in rects:rects.append(v)
  if k in (27,54):
   x,y=struct.unpack_from('<ii',r,8)
   if k==54:lines.append((pos,(x,-y)))
   pos=x,-y
  if k==84:
   x,y,n,off=struct.unpack_from('<iiII',r,36)
   if n: labels.append((x,-y,r[off:off+2*n].decode('utf-16-le',errors='replace')))
 boxes={}
 for s in view['items']:
  rect=min(rects,key=lambda r:abs(r[0]-s['x'])+abs(r[1]-s['y']))
  boxes[s['id']]=rect
 def touch(pt):
  x,y=pt
  return {i for i,(l,t,r,b) in boxes.items() if l-4<=x<=r+4 and t-4<=y<=b+4 and min(abs(x-l),abs(x-r),abs(y-t),abs(y-b))<5}
 edges=[];hit=[]
 for a,b in lines:
  p,q=touch(a),touch(b)
  if not p or not q or p&q:continue
  edges.append((a,b,min(p),min(q)))
  for i,(l,t,r,bt) in boxes.items():
   if i in p|q:continue
   corners=[(l,t),(r,t),(r,bt),(l,bt),(l,t)]
   if any(intersects(a,b,c,d) for c,d in zip(corners,corners[1:])):hit.append((min(p),min(q),i))
 cross=[(a[2:],b[2:]) for a,b in combinations(edges,2) if not set(a[2:])&set(b[2:]) and intersects(a[0],a[1],b[0],b[1])]
 overlap=[(i,j) for (i,(l,t,r,b)),(j,(L,T,R,B)) in combinations(boxes.items(),2) if max(l,L)<min(r,R) and max(t,T)<min(b,B)]
 print(f.name,'boxes',len(set(boxes.values())),'rect overlap',overlap,'edges',len(edges),'hits',hit,'crossings',cross)
 if debug: print('lines',lines[:45],'rects',rects)
 return boxes,edges
if __name__=='__main__':
 for i,v in enumerate(views,1):analyze(w.parent/f'UML/class-{i}.emf',v,i==1)

