from emf import records,w
import struct
for k,r in records(w.parent/'UML/class-1.emf'):
 if k==84:
  x,y,n,off=struct.unpack_from('<iiII',r,36);s=r[off:off+2*n].decode('utf-16-le',errors='replace')
  if len(s)>3 and ('manage' in s or 'owns' in s or 'receiv' in s or 'projects' in s): print(x,-y,s,struct.unpack_from('<4i',r,8))

