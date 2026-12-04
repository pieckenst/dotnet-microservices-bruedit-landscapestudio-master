from pathlib import Path
from collections import Counter
import struct
w=Path(__file__).parent
def records(file):
 b=file.read_bytes();k=0
 while k<len(b):
  kind,size=struct.unpack_from('<II',b,k); assert size>=8
  yield kind,b[k:k+size];k+=size
if __name__=='__main__':
 rs=list(records(w.parent/'UML/class-1.emf'));print(Counter(k for k,r in rs))
 for k in (3,4,9,10,11,12,17,35,38,39,42,43,54,81,82,84,86,87,88):
  for typ,r in [p for p in rs if p[0]==k][:2]:
   print(k,len(r),struct.unpack_from('<'+'i'*min((len(r)-8)//4,12),r,8))

