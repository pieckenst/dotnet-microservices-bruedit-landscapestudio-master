from pathlib import Path
from zipfile import ZipFile
from lxml import etree as E
from hashlib import sha256
import re
here=Path(__file__).resolve().parent
for f in [*Path('.').glob('*.docx'),*Path('deliverables/ТППО-UML').glob('*.docx'),*Path('D:/').glob('*TPPO.docx'),Path('D:/4 Пояснительная записка.docx')]:
 with ZipFile(f) as z:
  d=E.fromstring(z.read('word/document.xml')); ns=d.nsmap
  alltext=lambda e: ''.join(e.xpath('.//w:t/text()',namespaces=ns))
  ps=d.find('w:body',ns).findall('w:p',ns)
  print(f,len(ps),len(z.namelist()),' '.join(alltext(d).split())[:440])
  if 'исправленные' not in f.name:continue
  pp=[f'{i} '+alltext(p) for i,p in enumerate(ps)]
  (here/'paragraphs.txt').write_text('\n'.join(pp),encoding='utf8')
  for n in z.namelist():
   if re.match(r'word/(header|footer)\d+\.xml',n):
    print(n,alltext(E.fromstring(z.read(n)))[:1200])
  print('Sections',[[E.tostring(k,encoding='unicode').split(' xmlns')[0]+' '+str(k.attrib).replace('{'+ns['w']+'}','') for k in s if E.QName(k).localname in ('pgSz','pgMar','pgNumType')] for s in d.xpath('//w:sectPr',namespaces=ns)])
  print('Contents',d.xpath('//w:sdt//w:t/text()',namespaces=ns)[:90])
  print('\n'.join(x for x in pp[:395] if re.search('Александров|Денисевич|OMG|\[\d+\]|Рисунок |Таблица |Приложение',x))[:3200])

