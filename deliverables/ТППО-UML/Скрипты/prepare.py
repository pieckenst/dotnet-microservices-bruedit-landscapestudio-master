"""Build the A4 views from the original EA inventory and the matching C# declarations."""
from pathlib import Path
import os
import collections
import json
import re
from PIL import ImageFont

BASE = Path(__file__).resolve().parents[1]
ROOT = BASE.parents[1]
SCRIPTS = BASE / "Скрипты"
MODEL = json.loads((SCRIPTS / "model.json").read_text(encoding="utf-8-sig"))
ORIGINAL = 20
objects = {o["Object_ID"]: o for o in MODEL["t_object"]}
ids = {r["Object_ID"] for r in MODEL["t_diagramobjects"] if r["Diagram_ID"] == ORIGINAL}
connectors = {c["Connector_ID"]: c for c in MODEL["t_connector"]
              if {c["Start_Object_ID"], c["End_Object_ID"]} <= ids}
# Positive ids show every feature. Negative ids reference the same classifier with collapsed compartments.
specs = [
 ("Клиенты студии и их проекты", [219,221,-223], [178,164]),
 ("Земельный участок и этапы проекта", [222,223,-224], [165,166]),
 ("Этап проекта и его задачи", [224,225], [167]),
 ("Смета проекта и её позиции", [-223,226,227], [168,169]),
 ("Аутентификация и управление пользователями", [209,235,210], [184,234]),
 ("Профиль пользователя и учётная запись сотрудника", [206,236,-235,-228], [185,177,239]),
 ("Сотрудники и должности", [212,228,213], [179,235]),
 ("Бригада и её состав", [211,229,-228], [180,240]),
 ("Назначение исполнителя на задачу", [214,230,-225], [181,170]),
 ("Поставщики и заказы", [216,231,-232], [238,173]),
 ("Оформление заказа и пополнение запаса", [215,232,-233], [182,175]),
 ("Складские позиции и движения запасов", [218,233,234], [183,176]),
 ("Материалы и единицы измерения в складском учёте", [207,-233,208], [232,233]),
 ("Приёмка поставки и регистрация движения", [-232,217,-234], [236,237]),
 ("Связи проекта с исполнителями и снабжением", [(-228,-229),-230,-223,(-232,-234)], [171,172,241,174,242]),
]
W = 452
fontroot = (Path(os.environ["WINDIR"]) / "Fonts")
fonts = {k:ImageFont.truetype(str(fontroot / f), int(size*8))
         for k,f,size in [('body','arial.ttf',9.5),('head','arialbd.ttf',11),('label','arial.ttf',9.5)]}
def width(t,style):
    return fonts[style].getlength(t)/8

def wrap(t,w):
    words = t.split()
    lines = []
    for word in words:
        if not lines or width(lines[-1]+' '+word,'body')>w:
            lines.append(word if not lines else '    '+word)
        else:
            lines[-1]+=' '+word
    if any(width(s,'body')>w for s in lines): raise ValueError((w,lines))
    return lines

def clean(t):
    return ' '.join(t.split())

def parse_params(raw):
    raw = re.sub(r'\[[^\]]+\]\s*','',raw)
    result=[]
    for part in raw.split(',') if raw.strip() else []:
        m=re.fullmatch(r'([\w.<>?\[\]]+)\s+(@?\w+)(?:\s*=\s*(.+))?',clean(part))
        if not m: raise ValueError(part)
        result.append(dict(name=m[2],type=m[1],default=m[3] or ''))
    return result

features={}
changes=[]
source_rows=[]
deviations=[]
vis={"Public":"+","Private":"−","Protected":"#","Package":"~"}
for i in sorted(ids):
    obj=objects[i]
    service,layer,name=obj['Name'].split('.')
    files=list((ROOT/'src'/'Services'/service/(service+'.'+layer)).rglob(name+'.cs'))
    assert len(files)==1,(name,files)
    cs=files[0].read_text(encoding='utf-8-sig')
    assert re.search(r'\bclass\s+'+name+r'\b',cs)
    source_rows.append((i,obj['ea_guid'],obj['Name'],files[0].relative_to(ROOT).as_posix()))
    at=[]; op=[]
    for a in MODEL['t_attribute']:
        if a['Object_ID']!=i:continue
        if layer!='API':
            assert re.search(r'\b'+a['Name']+r'\b',cs) or a['Name']=='Id', (name,a['Name'])
            at.append(vis[a['Scope']]+' '+a['Name']+' : '+a['Type'])
            continue
        fname=a['Name'].split('(')[0].strip()
        match=re.search(r'\bpublic\s+(?:async\s+)?([A-Za-z0-9_<>?,.]+)\s+'+re.escape(fname)+r'\s*\(([^)]*)\)',cs,re.S)
        assert match,(name,fname)
        args=parse_params(match[2])
        changes.append(dict(id=i,old=a['ea_guid'],name=fname,type=match[1],params=args))
        if match[1]!=a['Type']: deviations.append(f"{name}.{fname} — {a['Type']} → {match[1]}")
        op.append(('+',fname,args,match[1],False))
    for f in MODEL['t_operation']:
        if f['Object_ID']!=i:continue
        fname=f['Name']
        params=[dict(name=p['Name'],type=p['Type'],default=p.get('Default','')) for p in MODEL['t_operationparams'] if p['OperationID']==f['OperationID']]
        # The source diagram has unordered parameter positions. Verify the declaration and restore source order for printing.
        pattern=r'\b(public|private|internal|protected)\s+(?:(static)\s+)?(?:(?:[\w.<>?\[\]]+)\s+)?'+re.escape(fname)+r'\s*\(([^)]*)\)'
        matches=[(m,parse_params(m[3])) for m in re.finditer(pattern,cs,re.S)]
        exact=[(m,pars) for m,pars in matches if {p['name'] for p in pars}=={p['name'] for p in params}]
        if exact:
            m,source_params=exact[0]
            if any(p['type']!=next(q['type'] for q in params if q['name']==p['name']) for p in source_params):
                deviations.append(f"{name}.{fname} — типы параметров в коде отличаются от исходной модели")
            op.append((vis[f['Scope']],fname,source_params,f.get('Type',''),bool(m[2])))
        else:
            deviations.append(f"{name}.{fname} — набор параметров сверить с версией исходной модели")
            op.append((vis[f['Scope']],fname,params,f.get('Type',''),f.get('IsStatic')=='1'))
    features[i]=(at,op)
def format_op(f):
    v,n,ps,rt,static=f
    args=', '.join(p['name']+' : '+p['type']+(' = '+p['default'] if p['default'] and p['default']!='<none>' else '') for p in ps)
    return v+' '+n+'('+args+')'+(' : '+rt if rt else '')

def scene(title,rows,edges,no):
    nodes={}; y=3
    for row in rows:
        entries=row if isinstance(row,tuple) else (row,)
        hh=[]
        for j,signed in enumerate(entries):
            i=abs(signed); w=(W-30)/2 if len(entries)==2 else W-8
            if signed<0 and len(entries)==1:
                w=max(312 if len(rows)>1 and isinstance(rows[0],tuple) else 174, width(objects[i]['Name'],'head')+24)
            x=4+j*(w+22) if len(entries)==2 else (W-w)/2
            at,op=features[i]
            groups=[]
            if signed>0:
                if at: groups.append([(s,False) for s in at])
                if op: groups.append([(format_op(f),f[4]) for f in op])
            name=objects[i]['Name']
            if width(name,'head')>w-12:
                names=[name.rsplit('.',1)[0],name.rsplit('.',1)[1]]
            else:names=[name]
            hh0=10+len(names)*13
            blocks=[]
            for g in groups:
                lines=[(s,under) for raw,under in g for s in wrap(raw,w-17)]
                blocks.append(lines)
            h=hh0+sum(len(b)*11.8+8 for b in blocks)
            nodes[i]=dict(id=i,full=signed>0,x=x,y=y,w=w,h=h,names=names,header=hh0,blocks=blocks)
            hh.append(h)
        y+=max(hh)+40
    height=y-37
    lines=[]; labels=[]
    for k in edges:
        c=connectors[k]; a=nodes[c['Start_Object_ID']];b=nodes[c['End_Object_ID']]
        u,v=sorted([a,b],key=lambda n:n['y'])
        # Branches leave the wide central classifier at distinct horizontal ports.
        center=lambda n:n['x']+n['w']/2
        xx=center(u) if abs(center(u)-W/2)>5 else center(v)
        yy=u['y']+u['h']; end=v['y']
        assert end>yy
        tip=c['End_Object_ID'] if c['Direction']=='Source -> Destination' else c['Start_Object_ID'] if c['Direction']=='Destination -> Source' else 0
        lines.append(dict(cid=k,x=xx,y=yy,end=end,dash=c['Connector_Type']=='Dependency',arrow=(1 if tip==v['id'] else -1 if tip==u['id'] else 0)))
        lab=('«'+c['Stereotype']+'» ' if c.get('Stereotype') else '')+c['Name']
        labelx=xx+8
        if labelx+width(lab,'label')>W-2: labelx=xx-8-width(lab,'label')
        labels.append([labelx,(yy+end)/2-5.8,lab])
        for node,py in [(u,yy+1),(v,end-12)]:
            card=c.get('SourceCard' if node is a else 'DestCard')
            if card:labels.append([xx-5-width(card,'label'),py,card])
    return dict(number=no,title=title,width=W,height=height,nodes=list(nodes.values()),links=lines,labels=labels,edges=edges)
views=[scene(*s,k+5) for k,s in enumerate(specs)]
assert {n['id'] for v in views for n in v['nodes'] if n['full']}==ids
assert {k for v in views for k in v['edges']}==set(connectors)
out=dict(views=views,changes=changes,sources=source_rows,deviations=deviations)
(SCRIPTS/'views.json').write_text(json.dumps(out,ensure_ascii=False,indent=1),encoding='utf-8')
for v in views:print(v['number'],round(v['height']),v['title'])
print('API actions',len(changes),'source differences',deviations)

