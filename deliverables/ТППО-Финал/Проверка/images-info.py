from PIL import Image
from zipfile import ZipFile
from lxml import etree as E
from pathlib import Path
import struct
w=Path(__file__).parent
for f in (w.parent/'UML').glob('*.png'):
 im=Image.open(f);print(f.name,im.size,struct.unpack_from('<8i',f.with_suffix('.emf').read_bytes(),8));im.thumbnail((970,1090));im.save(w/('review-'+f.name))
with ZipFile(next(w.parent.glob('*.docx'))) as z:
 root=E.fromstring(z.read('word/document.xml')); ns=dict(root.nsmap,a='http://schemas.openxmlformats.org/drawingml/2006/main')
 for p in root.xpath('//wp:inline',namespaces=ns)[:7]:
  print(p.xpath('./wp:docPr/@name|.//a:srcRect/@*|.//a:fillRect/@*|.//a:xfrm//a:off/@*|./wp:extent/@*',namespaces=ns))

