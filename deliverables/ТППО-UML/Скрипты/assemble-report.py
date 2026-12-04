"""Preserve original document parts and raster screenshots; Word updates fields and paginates."""
import argparse
from copy import deepcopy
from io import BytesIO
from pathlib import Path
import re
from zipfile import ZipFile, ZIP_DEFLATED
from lxml import etree as E
from PIL import Image

args = argparse.ArgumentParser()
args.add_argument("audit", type=Path)
args.add_argument("output", type=Path)
args.add_argument("--uml-dir", type=Path)
args.add_argument("--screens", type=Path)
args.add_argument("--print-copy", action="store_true")
opts = args.parse_args()
base = Path(__file__).resolve().parents[1]
src = base / "тппоотчеттекст_исправленные_диаграммы.docx"
uml = opts.uml_dir or base / "Диаграммы/Для печати"
with ZipFile(src) as z:
    parts = {n:z.read(n) for n in z.namelist()}
doc = E.fromstring(parts["word/document.xml"])
ns = dict(doc.nsmap, a="http://schemas.openxmlformats.org/drawingml/2006/main")
def xp(el, path):
    return el.xpath(path,namespaces=ns)
def w(name):
    return "{"+ns["w"]+"}"+name
def xml(el):
    return E.tostring(el,encoding="UTF-8",xml_declaration=True,standalone=True)
def string(p):
    return "".join(xp(p,".//w:t/text()"))
def settext(p,text):
    runs=xp(p,".//w:t")
    assert runs
    runs[0].text=text
    for run in runs[1:]:
        run.text=""
def prop(p,name,**attrs):
    pr=p.find(w("pPr"))
    if pr is None:
        pr=E.Element(w("pPr"));p.insert(0,pr)
    node=pr.find(w(name))
    if node is None:
        node=E.Element(w(name))
        order="pStyle keepNext keepLines pageBreakBefore widowControl numPr pBdr tabs spacing ind contextualSpacing jc rPr sectPr".split()
        rank=order.index(name)
        idx=next((i for i,c in enumerate(pr) if E.QName(c).localname in order[rank+1:]),len(pr))
        pr.insert(idx,node)
    for k,v in attrs.items(): node.set(w(k),str(v))
def discard(node):
    if node.getparent() is not None:node.getparent().remove(node)
body=doc.find(w("body"))
ps=body.findall(w("p"))
rel=E.fromstring(parts["word/_rels/document.xml.rels"])
rels={r.get("Id"):r for r in rel}
def media(p):
    return rels[xp(p,".//a:blip/@r:embed")[0]]
def size(p,width,height):
    for e in xp(p,".//wp:extent | .//a:xfrm/a:ext"):
        e.set("cx",str(round(width*360000)));e.set("cy",str(round(height*360000)))
    prop(p,"ind",left=0,right=0,firstLine=0)
    prop(p,"jc",val="center");prop(p,"keepNext",val=1)
    prop(p,"spacing",before=45,after=0,line=240,lineRule="auto")
def picture(p,no,cap,maxheight):
    f=uml/f"UML-{no:02}.emf"
    assert f.read_bytes()[40:44]==b" EMF"
    r=media(p);r.set("Target",f"media/course-{no}.emf")
    parts["word/"+r.get("Target")]=f.read_bytes()
    px,py=Image.open(f.with_suffix(".png")).size
    height=min(maxheight,16.3*py/px);size(p,height*px/py,height)
    pr=xp(p,".//wp:docPr")[0];pr.set("name","Рисунок "+str(no));pr.set("descr",cap)
def caption(p,no,title):
    for br in xp(p,'.//w:br'):discard(br)
    settext(p,f"Рисунок {no} – {title}")
    prop(p,"jc",val="center");prop(p,"ind",left=0,right=0,firstLine=0)
    prop(p,"spacing",before=35,after=65,line=240,lineRule="auto")
    prop(p,"keepNext",val=0);prop(p,"keepLines",val=1)
def start(p):
    prop(p,"pageBreakBefore",val=1)
def reuse(p,text):
    result=deepcopy(p);settext(result,text)
    for b in xp(result,".//w:bookmarkStart|.//w:bookmarkEnd"):discard(b)
    return result
def before(anchor,*nodes):
    for node in nodes:anchor.addprevious(node)

# Incorporate each diagram with its explanation in the appropriate section.
settext(ps[139],"На рисунке 1 показаны основные действия сотрудников студии. Руководитель, дизайнер и специалист по снабжению обозначают участников рабочих процессов. Доступ к операциям задают разрешения учётной записи. Например, для изменения проекта требуется projects.write, для просмотра журнала — analytics.read. Права назначаются через роль.")
start(ps[139]); prop(ps[139],"keepNext",val=1)
names=["Основные варианты использования Landscape Studio","Проекты, сметы и материальное обеспечение","Доступ пользователей и назначение исполнителей","Последовательность создания проекта","Последовательность утверждения сметы","Последовательность приёмки материалов"]
for n,pi,ci,h in [(1,141,143,18.3),(2,204,205,20.7),(3,206,207,20.6),(4,107,109,18.7),(5,112,114,19.5),(6,116,118,19.3)]:
    picture(ps[pi],n,names[n-1],h);caption(ps[ci],n,names[n-1])
settext(ps[161],"На диаграмме классов (рисунок 2) проект связывает клиента и участок с этапами, задачами и сметами. Сметная позиция фиксирует количество и цену. Для снабжения проекта оформляют заказ поставщику. Принятое количество учитывается по строке заказа, а поступление на склад отражается движением запаса.")
start(ps[161]);prop(ps[161],"keepNext",val=1)
second=reuse(ps[161],"На рисунке 3 показано, как система различает учётную запись и сотрудника. Роль определяет разрешения пользователя, профиль хранит его контактные данные и настройки. Сотрудник занимает должность и может входить в бригаду. Назначение связывает проект и, при необходимости, задачу с выбранным исполнителем.")
before(ps[162],ps[204],ps[205],second,ps[206],ps[207])
for p in ps[208:234]:discard(p)
flows=[
"При создании проекта (рисунок 4) менеджер выбирает существующего клиента и земельный участок. Веб-клиент передаёт реквизиты сервису проектов. После проверки и сохранения записи менеджеру доступна карточка нового проекта.",
"При утверждении сметы (рисунок 5) руководитель знакомится с её составом и суммой. После команды утверждения сервис проверяет допустимость перехода из текущего состояния, сохраняет результат и возвращает обновлённый статус.",
"При приёмке (рисунок 6) специалист указывает фактическое количество по строке заказа. Сервис сверяет его с заказанным остатком. Для связанной складской позиции он регистрирует приход и увеличивает остаток на принятое количество."
]
for note,pi,ci,txt in zip((102,103,104),(107,112,116),(109,114,118),flows):
    settext(ps[note],txt);start(ps[note]);prop(ps[note],"keepNext",val=1)
    before(ps[234],ps[note],ps[pi],ps[ci])
discard(ps[105])
settext(ps[305],"Журнал аудита. На рисунке 17 показаны накопленные события. Для каждой операции указаны время UTC, сервис-источник и действие. Список можно ограничить периодом, сервисом или действием. Экспорт CSV использует те же условия отбора.")
settext(ps[354],"Просмотр событий аудита. Откройте «Журнал аудита» (рисунок 17). При открытии отображаются последние события всех доступных источников. Введите границы периода в UTC, название сервиса или действия и нажмите «Применить фильтры». Кнопка «Сбросить» возвращает полный список. Для выгрузки записей с выбранными условиями нажмите «Экспорт CSV».")
settext(ps[375],string(ps[375]).split("Пользовательские операции")[0]+"Диаграмма вариантов использования определяет роли сотрудников. Две диаграммы классов показывают структуру предметных данных и связи между сервисами. Три диаграммы последовательности описывают создание проекта, утверждение сметы и приёмку материалов.")
settext(ps[376],string(ps[376]).strip()+" Для журнала аудита проверены отображение накопленных событий, фильтрация, постраничный просмотр и экспорт CSV. Сохранение настроек профиля зарегистрировано как новое событие.")
oldrefs=[]
for p in ps[234:333]:
    t=string(p)
    match=re.match(r"Рисунок\s+(\d+)\s*[–-]\s*(.*)",t)
    if match:
        n=int(match[1])-13;caption(p,n,match[2].strip())
        prev=p.getprevious()
        while prev is not None and not xp(prev,".//a:blip"):prev=prev.getprevious()
        assert prev is not None
        r=media(prev);key="word/"+r.get("Target")
        if n==17:parts[key]=opts.audit.read_bytes()
        elif opts.screens and (opts.screens/f"Экран-{n:02}.png").exists():
            parts[key]=(opts.screens/f"Экран-{n:02}.png").read_bytes()
        px,py=Image.open(BytesIO(parts[key])).size
        size(prev,16.3,16.3*py/px)
        oldrefs.append(n)
assert oldrefs==list(range(7,20))
# Cross-references placed in the paragraph that introduces each screenshot.
refpars=[238,244,255,262,266,272,280,286,292,298,None,320,325]
for no,idx in enumerate(refpars,7):
    if idx is not None:
        p=ps[idx]
        if string(p).strip():
            t=string(p).strip()
            settext(p,t.rstrip(".")+" (рисунок "+str(no)+").")
# Retain the heading runs and the body runs when joining in-text headings.
for i in [87,90,92,95,97,173,187,189,191,193,195,197,336,338,340,342,344,346,359]:
    a=ps[i];b=ps[i+1]
    if not string(b).strip():continue
    ends=xp(a,'.//w:t');ends[-1].text=(ends[-1].text or '').rstrip()+'. '
    ends[-1].set('{http://www.w3.org/XML/1998/namespace}space','preserve')
    for el in list(b):
        if el.tag!=w('pPr'):a.append(el)
    discard(b)
# Remove blank body paragraphs before the source appendix; retain section breaks, images and bookmarks.
for p in ps[:392]:
    if p.getparent() is not body:continue
    if not string(p).strip() and not xp(p,".//w:drawing|.//w:pict|.//w:sectPr|.//w:bookmarkStart|.//w:bookmarkEnd|.//w:fldChar|.//w:object"):
        discard(p)
for i in [20,40,41,69,82,83,121,146,234,333,372,380]:
    prop(ps[i],"keepNext",val=1);prop(ps[i],"spacing",before=80,after=75)
for i in [40,82,372]:start(ps[i])
# Section 3 already follows a next-page section break.
prop(ps[69],"pageBreakBefore",val=0)
for i in [55,62,133,136]:
    prop(ps[i],"keepNext",val=1);prop(ps[i],"spacing",before=65,after=0)
for i in [19,332,379,391]:
    prop(ps[i],"spacing",before=0,after=0,line=20,lineRule="exact")
toc=xp(doc,'//w:sdtContent/w:p')
settextnode=xp(toc[12],'./w:r/w:t')[0];settextnode.text='Приложение. Код программы'
# Break the two original content entries into real paragraphs without changing their fields.
p=toc[8];later=deepcopy(p)
for el in list(later):
    if el.tag!=w('pPr'):later.remove(el)
cut=next(el for el in p if el.tag==w('r') and "".join(xp(el,'.//w:t/text()'))=='2.' and el is not xp(p,'./w:r')[0] and p.index(el)>5)
for el in list(p)[p.index(cut):]:later.append(el)
p.addnext(later)
# Leave the mandatory main and continuation inscriptions, including Word's alternative representations.
for n in ("word/header1.xml","word/header2.xml"):
    h=E.fromstring(parts[n])
    for t in xp(h,'//w:t'):
        if t.text=='КР.':t.text='301.'
        if t.text=='Курсовая работа ':t.text=''
    for p in xp(h,'//w:p'):
        ts=xp(p,'./w:r/w:t')
        if ''.join(t.text or '' for t in ts)=='Денисевич Д.А':ts[-1].text='А.'
    parts[n]=xml(h)
if opts.print_copy:
    discard(toc[12])
    stop=ps[391];tail=deepcopy(xp(stop,'./w:pPr/w:sectPr')[0])
    for el in list(body)[body.index(stop):]:body.remove(el)
    body.append(tail)
settings=E.fromstring(parts['word/settings.xml'])
if settings.find(w("doNotAutoCompressPictures")) is None:E.SubElement(settings,w("doNotAutoCompressPictures"))
parts['word/settings.xml']=xml(settings)
used=set(xp(doc,'//@r:embed | //@r:id | //@r:link'))
for r in list(rel):
    if r.get('Type','').endswith('/image') and r.get('Id') not in used:rel.remove(r)
parts['word/_rels/document.xml.rels']=xml(rel);parts['word/document.xml']=xml(doc)
# Only remove images with no consumer in any part.
from posixpath import normpath,join,dirname
usedparts=set()
for k,data in parts.items():
    if k.endswith('.rels'):
        for r in E.fromstring(data):
            if r.get('Type','').endswith('/image'):
                usedparts.add(normpath(join(dirname(dirname(k)),r.get('Target'))))
with ZipFile(opts.output,'w',ZIP_DEFLATED) as out:
    for k,v in parts.items():
        if not k.startswith('word/media/') or k in usedparts:out.writestr(k,v)

