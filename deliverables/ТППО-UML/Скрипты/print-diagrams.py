"""Write Word 2013-compatible EMF (GDI vector text and strokes) and 350-DPI PNG from the same layout."""
from pathlib import Path
import os
import ctypes as C
from ctypes import wintypes as T
import json
from PIL import Image,ImageFont,ImageDraw

ROOT=Path(__file__).resolve().parents[1]
views=json.loads((ROOT/'Скрипты/views.json').read_text(encoding='utf-8-sig'))['views']
OUT=ROOT/'Диаграммы'
OUT.mkdir(exist_ok=True)
g=C.WinDLL('gdi32',use_last_error=True)
u=C.WinDLL('user32',use_last_error=True)
def bind(lib,name,result,*args):
    f=getattr(lib,name);f.argtypes=args;f.restype=result;return f
H=C.c_void_p
I=C.c_int
L=T.LPCWSTR
getdc=bind(u,'GetDC',H,H)
release=bind(u,'ReleaseDC',I,H,H)
create=bind(g,'CreateEnhMetaFileW',H,H,L,C.POINTER(T.RECT),L)
close=bind(g,'CloseEnhMetaFile',H,H)
drop=bind(g,'DeleteEnhMetaFile',I,H)
select=bind(g,'SelectObject',H,H,H)
delete=bind(g,'DeleteObject',I,H)
pen=bind(g,'CreatePen',H,I,I,T.COLORREF)
brush=bind(g,'CreateSolidBrush',H,T.COLORREF)
font=bind(g,'CreateFontW',H,I,I,I,I,I,T.DWORD,T.DWORD,T.DWORD,T.DWORD,T.DWORD,T.DWORD,T.DWORD,T.DWORD,L)
caps=bind(g,'GetDeviceCaps',I,H,I)
mapmode=bind(g,'SetMapMode',I,H,I)
winext=bind(g,'SetWindowExtEx',I,H,I,I,H)
viewext=bind(g,'SetViewportExtEx',I,H,I,I,H)
rect=bind(g,'Rectangle',I,H,I,I,I,I)
move=bind(g,'MoveToEx',I,H,I,I,H)
line=bind(g,'LineTo',I,H,I,I)
textout=bind(g,'ExtTextOutW',I,H,I,I,T.UINT,H,L,T.UINT,C.POINTER(I))
textcol=bind(g,'SetTextColor',T.COLORREF,H,T.COLORREF)
bkmode=bind(g,'SetBkMode',I,H,I)
rgb=lambda c:c[0]+(c[1]<<8)+(c[2]<<16)
ink=(28,38,44); edge=(55,72,81); tint=(232,238,240); white=(255,255,255)
DPI=350
S=DPI/72
rnd=lambda x:round(x*S)
units=lambda x:round(x*100)
regular=(Path(os.environ['WINDIR']) / 'Fonts' / 'arial.ttf')
bold=regular.with_name('arialbd.ttf')
styles={'body':(9.5,False),'head':(11,True),'label':(9.5,False)}
pfonts={k:ImageFont.truetype(str(bold if b else regular),rnd(sz)) for k,(sz,b) in styles.items()}
metrics={k:ImageFont.truetype(str(bold if b else regular),round(sz*8)) for k,(sz,b) in styles.items()}
ref=getdc(None)
try:
    for v in views:
        w,h=v['width'],v['height']
        stem=OUT/('Рисунок-%02d'%v['number'])
        frame=T.RECT(0,0,round(w*2540/72),round(h*2540/72))
        dc=create(ref,str(stem.with_suffix('.emf')),C.byref(frame),None)
        if not dc:raise C.WinError(C.get_last_error())
        # Logical coordinates are hundredths of a point. Use physical reference-device size for EMF playback.
        mapmode(dc,8)
        winext(dc,round(caps(ref,4)*7200/25.4),round(caps(ref,6)*7200/25.4),None)
        viewext(dc,caps(ref,8),caps(ref,10),None)
        bkmode(dc,1);textcol(dc,rgb(ink))
        im=Image.new('RGB',(rnd(w),rnd(h)),white);d=ImageDraw.Draw(im)
        objects=[]
        def pick(obj):
            if not obj:raise C.WinError(C.get_last_error())
            objects.append(obj);select(dc,obj)
        def segment(x,y,x2,y2,stroke=.75):
            pick(pen(0,units(stroke),rgb(edge)))
            move(dc,units(x),units(y),None);line(dc,units(x2),units(y2))
            d.line((rnd(x),rnd(y),rnd(x2),rnd(y2)),fill=edge,width=max(1,rnd(stroke)))
        def box(x,y,ww,hh,fill):
            pick(pen(0,units(.72),rgb(edge)));pick(brush(rgb(fill)))
            rect(dc,units(x),units(y),units(x+ww),units(y+hh))
            d.rectangle((rnd(x),rnd(y),rnd(x+ww),rnd(y+hh)),fill=fill,outline=edge,width=rnd(.72))
        def put(x,y,s,sty,under=False,center=False):
            pf=pfonts[sty];sz,b=styles[sty]
            measure=metrics[sty]
            if center:x-=measure.getlength(s)/16
            pick(font(-units(sz),0,0,0,700 if b else 400,0,under,0,1,0,0,4,0,'Arial'))
            positions=[round(measure.getlength(s[:j])*12.5) for j in range(len(s)+1)]
            advances=(I*len(s))(*(b-a for a,b in zip(positions,positions[1:])))
            if not textout(dc,units(x),units(y),0,None,s,len(s),advances):raise C.WinError(C.get_last_error())
            d.text((rnd(x),rnd(y)),s,font=pf,fill=ink,anchor='lt',stroke_width=0)
            if under:d.line((rnd(x),rnd(y+sz),rnd(x)+pf.getlength(s),rnd(y+sz)),fill=ink,width=1)
        for link in v['links']:
            x,y,e=link['x'],link['y'],link['end']
            if link['dash']:
                a=y
                while a<e:
                    segment(x,a,x,min(a+4,e));a+=7
            else:segment(x,y,x,e)
            if link['arrow']:
                sign=link['arrow'];tip=e if sign>0 else y
                for direction in [-1,1]:segment(x,tip,x+direction*3.4,tip-sign*6)
        for x,y,s in v['labels']:put(x,y,s,'label')
        for n in v['nodes']:
            x,y,ww,hh=n['x'],n['y'],n['w'],n['h']
            box(x,y,ww,hh,white);box(x,y,ww,n['header'],tint)
            for k,s in enumerate(n['names']):put(x+ww/2,y+4.4+k*13,s,'head',center=True)
            top=y+n['header']
            for j,block in enumerate(n['blocks']):
                if j:segment(x,top,x+ww,top)
                for k,(s,under) in enumerate(block):put(x+7.5,top+3.1+k*11.8,s,'body',under)
                top+=len(block)*11.8+8
        meta=close(dc)
        if not meta:raise C.WinError(C.get_last_error())
        drop(meta)
        for obj in objects:delete(obj)
        im.save(stem.with_suffix('.png'),dpi=(DPI,DPI),optimize=True)
        print(stem.name,im.size,stem.with_suffix('.emf').stat().st_size)
finally:release(None,ref)

