"""Patch only the required OOXML parts of the saved 71-page coursework. Run from any directory."""
from copy import deepcopy as clone
from pathlib import Path
import json,re,sys
from zipfile import ZipFile, ZIP_DEFLATED
from lxml import etree as E
base=Path(__file__).resolve().parents[1]
src=base/'Исходники/тппоотчеттекст.docx'
out=base/'тппоотчеттекст_архивная_сборка.docx'
views=json.loads((base/'Скрипты/views.json').read_text(encoding='utf-8-sig'))['views']
# The cached page references are verified against Word's final PDF. The fields remain live.
page_numbers=[4,6,6,10,12,12,16,19,38,47,51,52,53]
pages=84
if len(sys.argv)>1:
    actual=json.loads(Path(sys.argv[1]).read_text(encoding='utf8'))
    page_numbers=actual['toc'];pages=actual['pages']
with ZipFile(src) as z:
    doc=E.fromstring(z.read('word/document.xml')); ns=dict(doc.nsmap,a='http://schemas.openxmlformats.org/drawingml/2006/main',pic='http://schemas.openxmlformats.org/drawingml/2006/picture')
    body=doc.find('w:body',ns); ps=body.findall('w:p',ns)
    def tag(k):return '{%s}%s'%(ns['w'],k)
    def xp(n,path):return n.xpath(path,namespaces=ns)
    def text(n):return ''.join(xp(n,'.//w:t/text()'))
    def rewrite(n,new):
        ts=xp(n,'.//w:t')
        if not ts:raise ValueError(n)
        ts[0].text=new
        for t in ts[1:]:t.text=''
    def addprop(p,k,**attrs):
        pp=p.find(tag('pPr'))
        if pp is None:pp=E.Element(tag('pPr'));p.insert(0,pp)
        old=pp.find(tag(k))
        if old is not None:pp.remove(old)
        node=E.Element(tag(k),{tag(a):str(v) for a,v in attrs.items()})
        before={'keepNext':('spacing','ind','jc','rPr'),'spacing':('ind','jc','rPr'),'ind':('jc','rPr')}
        pos=next((pp.index(c) for c in pp if E.QName(c).localname in before.get(k,('rPr',))),len(pp))
        pp.insert(pos,node)
    rewrite(ps[33],text(ps[33]).replace('на отдельной диаграмме','на диаграммах классов'))
    rewrite(ps[162],'На рисунках 5–19 показаны классы программного комплекса. В каждом представлении собраны классы, участвующие в одной операции или работающие с одними данными. Связанный класс может повторяться на нескольких рисунках. Его свойства и методы раскрыты там, где рассматривается его основная задача. Такое разделение позволяет читать сигнатуры методов и прослеживать связи между сервисами.')
    rewrite(ps[349],text(ps[349]).split('Пользовательские операции представлены')[0]+'Пользовательские операции представлены диаграммой вариантов использования и тремя диаграммами последовательности. Диаграммы классов показывают устройство сервисов и связи между ними. UML-модель подготовлена в Sparx Systems Enterprise Architect.')
    for p in ps[208:]:
        s=text(p)
        if re.match(r'^Рисунок\s+\d+\s*[–-]',s):
            rewrite(p,re.sub(r'^Рисунок\s+(\d+)\s*[–-]\s*',lambda m:'Рисунок '+str(int(m[1])+14)+' – ',s))
    # Preserve the static TOC layout, including the two entries sharing one paragraph.
    heads=[20,41,42,70,83,84,122,147,208,307,346,354,366]
    num_runs=xp(body,'./w:sdt//w:r[w:tab]/w:t')
    assert len(num_runs)==len(heads)
    used={int(x) for x in xp(doc,'//w:bookmarkStart/@w:id')}
    for k,(tn,ix,num) in enumerate(zip(num_runs,heads,page_numbers)):
        mark='TPPOHeading'+str(k+1); ident=str(max(used|{1000})+k+1)
        p=ps[ix]; bp=1 if p.find(tag('pPr')) is not None else 0
        p.insert(bp,E.Element(tag('bookmarkStart'),{tag('id'):ident,tag('name'):mark}))
        p.append(E.Element(tag('bookmarkEnd'),{tag('id'):ident}))
        run=tn.getparent(); top=run.getparent()
        field=E.Element(tag('fldSimple'),{tag('instr'):' PAGEREF '+mark+' '})
        cache=E.SubElement(field,tag('r'))
        if run.find(tag('rPr')) is not None:cache.append(clone(run.find(tag('rPr'))))
        E.SubElement(cache,tag('t')).text=str(num);run.remove(tn);top.insert(top.index(run)+1,field)
    # Continue the original numbered main body into the existing, separately styled appendix.
    sects=xp(body,'.//w:sectPr')
    st=sects[-1].find(tag('pgNumType'))
    assert st.get(tag('start'))=='28'
    st.attrib.pop(tag('start'))
    header=E.fromstring(z.read('word/header1.xml'))
    totals=xp(header,'//w:t[text()="75"]')
    assert len(totals)==2
    for t in totals:t.text=str(pages+2)
    rel=E.fromstring(z.read('word/_rels/document.xml.rels'))
    ct=E.fromstring(z.read('[Content_Types].xml'))
    E.SubElement(ct,'{'+ct.nsmap[None]+'}Default',Extension='emf',ContentType='image/x-emf')
    oldrel=next(a for a in rel if a.get('Id')=='rId13')
    oldmedia='word/'+oldrel.get('Target')
    assert len(xp(doc,'//*[@r:embed="rId13"]'))==1
    rel.remove(oldrel)
    idx=body.index(ps[205]); new=[]
    for v in views:
        no=v['number']; rid='rIdTPPO'+str(no)
        path='media/uml-%02d.emf'%no
        E.SubElement(rel,oldrel.tag,Id=rid,Type=oldrel.get('Type'),Target=path)
        pic,cap=clone(ps[205]),clone(ps[207])
        for p in (pic,cap):
            for a in list(p.attrib):
                if E.QName(a).localname in ('paraId','textId'):del p.attrib[a]
        for el in xp(pic,'.//wp:inline'):
            for a in list(el.attrib):
                if E.QName(a).localname in ('anchorId','editId'):del el.attrib[a]
        pr=xp(pic,'.//wp:docPr')[0];pr.set('id',str(1000+no));pr.set('name','Рисунок '+str(no));pr.set('descr',v['title'])
        xp(pic,'.//a:blip')[0].set('{'+ns['r']+'}embed',rid)
        for e in xp(pic,'.//wp:extent | .//a:xfrm/a:ext'):
            e.set('cx',str(round(v['width']*12700)));e.set('cy',str(round(v['height']*12700)))
        addprop(pic,'keepNext');addprop(pic,'spacing',before=0,after=70,line=240,lineRule='auto');addprop(pic,'ind',left=0,right=0,firstLine=0)
        rewrite(cap,'Рисунок '+str(no)+' – '+v['title'])
        addprop(cap,'ind',left=0,right=0,firstLine=0)
        addprop(cap,'spacing',before=0,after=110,line=240,lineRule='auto')
        if no==18:
            for br in xp(cap,'.//w:br'):br.getparent().remove(br)
        new.extend((pic,cap))
    for p in ps[205:208]:body.remove(p)
    for k,p in enumerate(new):body.insert(idx+k,p)
    app=E.fromstring(z.read('docProps/app.xml'))
    app.find('{*}Pages').text=str(pages)
    def xml(n):return E.tostring(n,encoding='UTF-8',xml_declaration=True,standalone=True)
    parts={k:xml(v) for k,v in [('word/document.xml',doc),('word/_rels/document.xml.rels',rel),('[Content_Types].xml',ct),('word/header1.xml',header),('docProps/app.xml',app)]}
    temp=out.with_suffix('.partial.docx')
    with ZipFile(temp,'w',ZIP_DEFLATED) as newzip:
        for entry in z.infolist():
            if entry.filename!=oldmedia:newzip.writestr(entry,parts.get(entry.filename,z.read(entry)))
        for v in views:
            no=v['number'];newzip.write(base/'Диаграммы'/('Рисунок-%02d.emf'%no),'word/media/uml-%02d.emf'%no)
    temp.replace(out)
print(out)

