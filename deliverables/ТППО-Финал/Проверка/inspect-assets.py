from pathlib import Path
from PIL import Image,ImageDraw
from zipfile import ZipFile
from lxml import etree as E
from io import BytesIO
import json,re
w=Path(__file__).parent;src=next(Path('deliverables/ТППО-UML').glob('*.docx'))
db=json.loads((w/'model-before.json').read_text(encoding='utf-8-sig'))
print('link',db['t_diagramlinks'][-1]);print('manual',next(o for o in db['t_diagram'] if o['Diagram_ID']==40));print('manual elements',[(r['Object_ID'],r['RectLeft'],r['RectTop']) for r in db['t_diagramobjects'] if r['Diagram_ID']==40])
for f in Path('C:/Users/rsncra/AppData/Local/Temp').glob('codex-clipboard-*.png'):
 if any(x in f.name for x in ('1ad1ea2b','7592093f','e7b2e24f','97d6a1b3')):print(f, Image.open(f).size)
print('UML')
for f in Path('deliverables/ТППО-UML/Диаграммы/Для печати').glob('*.png'):
 im=Image.open(f);print(f.name,im.size);im.thumbnail((750,720));im.save(w/(f.stem+'.png'))
with ZipFile(src) as z:
 root=E.fromstring(z.read('word/document.xml'));ns=dict(root.nsmap,a='http://schemas.openxmlformats.org/drawingml/2006/main');ps=root.find('w:body',ns).findall('w:p',ns)
 rel={r.get('Id'):r.get('Target') for r in E.fromstring(z.read('word/_rels/document.xml.rels'))}
 sheet=Image.new('RGB',(960,((13+2)//3)*210),'white');draw=ImageDraw.Draw(sheet)
 for n,p in enumerate(ps[234:333],234):
  for b in p.xpath('.//a:blip/@r:embed',namespaces=ns):
   part='word/'+rel[b];im=Image.open(BytesIO(z.read(part)));print(n,part,im.size)
   k=len(list(w.glob('src-shot-*.png'))) if False else {240:0}.get(n)
   if 'screens' not in locals():screens=0
   im.thumbnail((308,178));x=screens%3*320;y=screens//3*210;sheet.paste(im,(x,y));draw.text((x+4,y+179),f'{screens+7} p{n}',fill='black');screens+=1
 sheet.save(w/'screens.png')
for f in (Path('D:/Записка.docx'),Path('D:/kp_TPPO.docx')):
 with ZipFile(f) as z:
  d=E.fromstring(z.read('word/document.xml'));ts=[''.join(p.xpath('.//w:t/text()',namespaces=d.nsmap)) for p in d.xpath('//w:body/w:p',namespaces=d.nsmap)]
  print(f, ' '.join(ts)[:220]);print('\n'.join(x[:300] for x in ts if re.search('301\\.|шифр|обозначени|титульн|задание на|основн.{1,4} надпись',x,re.I))[:2000])

