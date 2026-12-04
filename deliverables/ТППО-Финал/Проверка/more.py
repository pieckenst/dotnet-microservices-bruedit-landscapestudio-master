from pathlib import Path
import json
from zipfile import ZipFile
from lxml import etree as E
w=Path(__file__).parent;m=json.loads((w/'model-before.json').read_text(encoding='utf-8-sig'))
print([(o['Name'],o.get('Alias')) for o in m['t_object'] if 207<=o['Object_ID']<=235])
for f in [next(Path('.').glob('Титульник*.docx')),next(Path('deliverables/ТППО-UML').glob('*.docx'))]:
 with ZipFile(f) as z:
  d=E.fromstring(z.read('word/document.xml')); ns=d.nsmap; ps=d.find('w:body',ns).findall('w:p',ns)
  for i,p in enumerate(ps[:41] if 'Титульник' in f.name else ps[392:402]):
   print(i,''.join(p.xpath('.//w:t/text()',namespaces=ns))[:160],p.xpath('.//w:br/@w:type|.//w:sz/@w:val',namespaces=ns)[:4])
  if 'Титульник' not in f.name:
   for n in ('word/header1.xml','word/header2.xml','word/footer1.xml'):
    h=E.fromstring(z.read(n));print(n,[[t.text for t in p.xpath('./w:r/w:t',namespaces=ns)] for p in h.xpath('//w:txbxContent//w:p|//w:ftr/w:p',namespaces=ns) if p.xpath('./w:r/w:t',namespaces=ns)][:45],h.xpath('//w:instrText/text()',namespaces=ns))

