from pathlib import Path
import pypdfium2 as pdf
from PIL import Image,ImageDraw
import json,re,sys
w=Path(__file__).parent;src=next(w.parent.glob('*.pdf'));doc=pdf.PdfDocument(src);directory=w/'Страницы';directory.mkdir(exist_ok=True)
records=[];contact=None
for i,page in enumerate(doc):
 tx=page.get_textpage();t=tx.get_text_range();words=' '.join(t.split())
 rec={'page':i+1,'size':page.get_size(),'chars':len(words),'first':words[:180],'last':words[-100:],'captions':re.findall(r'Рисунок\s+\d+\s*[–−-][^\r\n]+',t),'errors':re.findall(r'Ошибка!|Error! Reference|Закладка не определена',t)}
 (directory/f'{i+1:03}.txt').write_text(t,encoding='utf8')
 im=page.render(scale=1.1).to_pil().convert('RGB');im.save(directory/f'{i+1:03}.png')
 if i%12==0:contact=Image.new('RGB',(4*270,3*410),'#e1e4e6');draw=ImageDraw.Draw(contact)
 im.thumbnail((260,380));x=(i%4)*270+5;y=(i%12//4)*410+5;contact.paste(im,(x,y));draw.text((x+120,y+381),str(i+1),fill='black')
 if i%12==11 or i+1==len(doc):contact.save(directory/f'лист-{i//12+1:02}.jpg',quality=86)
 records.append(rec);tx.close();page.close()
(w/'pages.json').write_text(json.dumps(records,ensure_ascii=False,indent=1),encoding='utf8')
print('pages',len(doc),'captions',[(r['page'],r['captions']) for r in records if r['captions']],'lowtext',[(r['page'],r['chars']) for r in records if r['chars']<130],'errors',[(r['page'],r['errors']) for r in records if r['errors']])

