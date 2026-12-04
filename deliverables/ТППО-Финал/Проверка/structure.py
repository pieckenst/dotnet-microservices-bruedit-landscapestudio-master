from pathlib import Path
from lxml import etree as E
from zipfile import ZipFile
w=Path(__file__).parent
for f in [next(Path('.').glob('Титульник*.docx')),next(Path('deliverables/ТППО-UML').glob('*.docx'))]:
 with ZipFile(f) as z:
  d=E.fromstring(z.read('word/document.xml')); ns=d.nsmap
  for s in d.xpath('//w:sectPr',namespaces=ns): print('section',[(E.QName(e).localname,tuple(e.attrib.values())) for e in s])
  if 'Титульник' in f.name:continue
  b=d.find('w:body',ns)
  for el in list(b)[:25]:print(E.QName(el).localname,''.join(el.xpath('.//w:t/text()',namespaces=ns))[:60],el.xpath('.//w:br/@w:type|.//w:bookmarkStart/@w:name|.//w:pStyle/@w:val',namespaces=ns)[:3])
  print('num', [p.xpath('.//w:numId/@w:val',namespaces=ns) for p in b.findall('w:p',ns)[382:389]])
  print('toc',[(i,''.join(p.xpath('.//w:t/text()',namespaces=ns))) for i,p in enumerate(d.xpath('//w:sdtContent/w:p',namespaces=ns))])

