from pathlib import Path
import sys, argparse
from copy import deepcopy
from io import BytesIO
from PIL import Image
wdir=Path(__file__).resolve().parent
result=wdir.parent
source=Path('deliverables/ТППО-UML').resolve()
# Reuse the earlier document's validated paragraph and media bindings.
program=(source/'Скрипты/assemble-report.py').read_text(encoding='utf-8-sig')
program=program[program.index('from copy import'):].replace('base = Path(__file__).resolve().parents[1]','base = source')
program=program.replace('uml = base / "Диаграммы/Для печати"','uml = result / "UML"')
program=program.replace('f=uml/f"UML-{no:02}.emf"','f=uml/({2:"class-1.emf",3:"class-2.emf"}.get(no,f"UML-{no:02}.emf"))')
program=program.replace('assert f.read_bytes()[40:44]==b" EMF"', 'f=f.with_suffix(".png")')
program=program.replace('f"media/course-{no}.emf"','f"media/course-{no}.png"')
program=program.replace('16.3*py/px','16.45*py/px')
program=program.replace('"Проекты, сметы и материальное обеспечение","Доступ пользователей и назначение исполнителей"','"Проекты, клиенты и исполнители","Сметы, закупки и складской учёт"')
program=program.replace('20.7),(3,206,207,20.6','23.0),(3,206,207,23.0')
a=program.index('settext(ps[161]');b=program.index('before(ps[162]',a)
program=program[:a]+'''settext(ps[161],"Проект объединяет этапы и задачи клиента (рисунок 2). Назначение связывает проект и задачу с сотрудником или бригадой. Если сотруднику предоставлен доступ, поле IdentityUserId указывает на его учётную запись. Связь со справочником должностей задаётся полем PositionId.")
second=reuse(ps[161],"Смета содержит строки с количеством и ценой (рисунок 3). После утверждения сметы для проекта можно оформить заказ поставщику. При приёмке система регистрирует движение и изменяет остаток складской позиции. CatalogItemId и UnitSymbol связывают складские данные со справочными сведениями.")
''' +program[b:]
program=program.replace('start(ps[139]); prop(ps[139],"keepNext",val=1)','prop(ps[139],"keepNext",val=0)')
program=program.replace('settext(ps[305],','settext(ps[305],').replace('На рисунке 17 показаны накопленные события. Для каждой операции указаны время UTC, сервис-источник и действие. Список можно ограничить периодом, сервисом или действием. Экспорт CSV использует те же условия отбора.','На рисунке 17 показана форма отбора событий по периоду, сервису и действию. Пустая область результатов соответствует выбранным условиям отбора.')
program=program.replace('settext(ps[376],string(ps[376]).strip()+" Для журнала аудита проверены отображение накопленных событий, фильтрация, постраничный просмотр и экспорт CSV. Сохранение настроек профиля зарегистрировано как новое событие.")','')
program=program.replace('if n==17:parts[key]=opts.audit.read_bytes()','parts[key]=crop_screen(parts[key],n)')
program=program.replace('refpars=[238,244,255,262,266,272,280,286,292,298,None,320,325]','refpars=[238,244,255,262,266,272,280,286,292,298,None,314,315]')
program=program.replace('settextnode.text=\'Приложение. Код программы\'','settextnode.text=\'Приложение. Код программы\'')
program=program.replace("parts['word/settings.xml']=xml(settings)", "finalize();parts['word/settings.xml']=xml(settings)")
def crop_screen(blob,n):
 crop={7:(400,110,1550,880),8:(0,0,1320,840),9:(245,60,1590,885),10:(245,70,1620,805),11:(215,75,1500,665),12:(245,75,1630,805),13:(276,65,1610,825),14:(247,70,1690,820),15:(250,70,1620,690),16:(245,80,1640,820),17:(235,70,1905,710),18:(389,191,1103,743),19:(228,47,1430,865)}
 im=Image.open(BytesIO(blob));im=im.crop(crop[n]);out=BytesIO();im.save(out,format='PNG');return out.getvalue()
def finalize():
 # Word 2013 clips the native EA EMF at the top edge; use the native PNG for printing.
 # Maintain clearance above the continuation stamp across all main body sections.
 for s in xp(body,'.//w:sectPr')[:-1]:s.find(w('pgMar')).set(w('bottom'),'1420')
 for p in xp(doc,'//w:sdtContent/w:p'):
  for br in xp(p,'.//w:br'):discard(br)
 # Allow a few more lines of section 1 to fit without disturbing the new-page start of section 2.
 for p in ps[20:82]:
  if p.getparent() is body and string(p).strip() and p not in [ps[j] for j in (20,40,41,69,55,62)]:
   prop(p,'spacing',before=0,after=0)
 # Group class figures with their captions. Allow explanations to flow on the preceding page.
 for i in [139,161,102,103,104]:
  prop(ps[i],'keepNext',val=0);prop(ps[i],'pageBreakBefore',val=0)
 prop(second,'keepNext',val=0);prop(second,'pageBreakBefore',val=0)
 for i in (141,204,206,107,112,116):
  prop(ps[i],'pageBreakBefore',val=0)
 # Correct the original document's appendix typography while retaining the complete listing.
 for idx,p in enumerate(ps[392:],392):
  if idx<395 or string(p).strip():
   for sz in xp(p,'.//w:sz|.//w:szCs'):sz.set(w('val'),'26' if idx<395 else '16')
  if idx>=395:prop(p,'spacing',line=185,lineRule='exact',before=0,after=0)
 # Official UML bibliography already present. Link the explanation to entries 6 and 7.
 for i in (95,):
  if '[6, 7]' not in string(ps[i]): 
   tt=xp(ps[i],'.//w:t');tt[-1].text=(tt[-1].text or '').rstrip().rstrip('.')+' [6, 7].'
 for i in (40,41,69,82,83,121,146,234,333,372,380):
  prop(ps[i],'spacing',line=240,lineRule='auto',before=90,after=65)
 for i in (55,62,133,136):
  prop(ps[i],'spacing',line=240,lineRule='auto',before=60,after=0)
 for i in (69,):prop(ps[i],'pageBreakBefore',val=0)
 for i in (82,333):prop(ps[i],'pageBreakBefore',val=1)
 for p in (ps[161],second):prop(p,'spacing',before=0,after=60)
 # Keep tables together row by row and repeat their header where a long table flows.
 for table in xp(body,'./w:tbl'):
  for i,row in enumerate(xp(table,'./w:tr')):
   pr=row.find(w('trPr'))
   if pr is None:pr=E.Element(w('trPr'));row.insert(0,pr)
   if pr.find(w('cantSplit')) is None:E.SubElement(pr,w('cantSplit'))
   if i==0 and pr.find(w('tblHeader')) is None:E.SubElement(pr,w('tblHeader'))
 # Consolidate the cover already supplied with the project, fitting it to one A4.
 title=next(Path('.').glob('Титульник*.docx'))
 with ZipFile(title) as z: front=E.fromstring(z.read('word/document.xml')).find(w('body'))
 first=body[0]; titleps=front.findall(w('p'))
 ordering=[0,1,3,7,9,10,12,22,23,26,27,29,31,33,38]
 for i in ordering:
  p=deepcopy(titleps[i]);before(first,p)
  for tag in ('pStyle','numPr','outlineLvl'):
   for node in xp(p,'./w:pPr/w:'+tag):discard(node)
  for n in xp(p,'.//w:br|.//w:lastRenderedPageBreak|.//w:bookmarkStart|.//w:bookmarkEnd'):discard(n)
  if i==12:settext(p,'301.6-05-0612-03.24040286.23 ПЗ')
  if i in (22,23,26,27,29,31,33):
   for r in list(p):
    if r.tag!=w('pPr'):p.remove(r)
   t=E.SubElement(E.SubElement(p,w('r')),w('t'))
   t.text={22:'Исполнитель   ______________   Савич А. О., АСОИСЗ-241',23:'(подпись)',26:'Руководитель   _____________   Денисевич Дмитрий Александрович',27:'(подпись)',29:'Дата допуска к защите   __________________',31:'Дата защиты                    __________________',33:'Оценка                              __________________'}[i]
  for e in xp(p,'./w:pPr/w:tabs|./w:pPr/w:ind|./w:pPr/w:framePr'):discard(e)
  prop(p,'pageBreakBefore',val=0);prop(p,'keepNext',val=0)
  prop(p,'jc',val='center' if i not in (22,23,26,27,29,31,33) else 'left')
  prop(p,'ind',left=0,right=0,firstLine=0)
  prop(p,'spacing',before={3:400,7:1180,9:320,12:190,22:1100,26:260,29:310,31:160,33:160,38:1180}.get(i,0),after=0,lineRule='auto',line=240)
  for r in xp(p,'./w:r'):
   pr=r.find(w('rPr'))
   if pr is None:pr=E.Element(w('rPr'));r.insert(0,pr)
   for typ in ('sz','szCs'):
    size=pr.find(w(typ))
    if size is None:size=E.SubElement(pr,w(typ))
    size.set(w('val'),str(20 if i in (23,27) else 25 if i in (22,26,29,31,33) else 28))
   f=pr.find(w('rFonts'))
   if f is None:f=E.SubElement(pr,w('rFonts'))
   for attr in ('ascii','hAnsi','cs'):f.set(w(attr),'Times New Roman')
   if i in (23,27):prop(p,'ind',left=1750,right=0,firstLine=0)
 p=E.Element(w('p'));pr=E.SubElement(p,w('pPr'));pr.append(deepcopy(front.find(w('sectPr'))));before(first,p);prop(p,'spacing',before=0,after=0,line=20,lineRule='exact')
 # Sample title block retains a single designation per printed sheet.
 for part in ('word/header1.xml','word/header2.xml'):
  h=E.fromstring(parts[part])
  for p in xp(h,'//w:txbxContent//w:p'):
   if '6-05-0612-03' in string(p):settext(p,'301.6-05-0612-03.24040286.23 ПЗ')
   if part=='word/header1.xml' and string(p)=='86':settext(p,(wdir/'total.txt').read_text(encoding='utf-8-sig').strip() if (wdir/'total.txt').exists() else '111')
  parts[part]=xml(h)
sys.argv=['assemble','unused.png',str(result/'Пояснительная записка.docx')]
exec(compile(program,'assemble-report.py','exec'),globals())


