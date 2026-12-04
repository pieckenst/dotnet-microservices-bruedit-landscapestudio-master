from pathlib import Path
w=Path(__file__).parent
def edit(name,edits):
 p=w/name;s=p.read_text(encoding='utf-8-sig')
 for a,b in edits:
  assert a in s,a
  s=s.replace(a,b)
 p.write_text(s,encoding='utf-8-sig')
edit('layout.py',[('(219,661,415,222)','(219,745,415,222)'),('(221,699,611,212)','(221,792,611,212)'),('(234,47,576,190)','(234,24,562,190)'),('(233,324,637,190)','(233,344,637,190)')])
edit('make-model.ps1',[('   Execute "INSERT INTO t_diagramlinks',"""   if(($index -eq 1 -and $c.Connector_ID -in 164,171,239,240) -or ($index -eq 2 -and $c.Connector_ID -eq 168)){$geo=$geo.Replace('LMT=;','LMT=HDN=1;')}
   Execute "INSERT INTO t_diagramlinks"""),('187:-301;360:-301;','187:-304;')])
edit('document.py',[("program=program.replace('16.3*py/px'", """program=program.replace('assert f.read_bytes()[40:44]==b" EMF"', 'f=f.with_suffix(".png")')
program=program.replace('f"media/course-{no}.emf"','f"media/course-{no}.png"')
program=program.replace('16.3*py/px'"""),
 ("# Group class figures with their captions.", """# Word 2013 clips the native EA EMF at the top edge; use the native PNG for printing.
 # Maintain clearance above the continuation stamp across all main body sections.
 for s in xp(body,'.//w:sectPr')[:-1]:s.find(w('pgMar')).set(w('bottom'),'1420')
 for p in xp(doc,'//w:sdtContent/w:p'):
  for br in xp(p,'.//w:br'):discard(br)
 # Allow a few more lines of section 1 to fit without disturbing the new-page start of section 2.
 for p in ps[20:82]:
  if p.getparent() is body and string(p).strip() and p not in [ps[j] for j in (20,40,41,69,55,62)]:
   prop(p,'spacing',before=0,after=0)
 # Group class figures with their captions."""),
 ("for n in xp(p,'.//w:br|.//w:lastRenderedPageBreak", """for tag in ('pStyle','numPr','outlineLvl'):
   for node in xp(p,'./w:pPr/w:'+tag):discard(node)
  for n in xp(p,'.//w:br|.//w:lastRenderedPageBreak"""),
 ("3:260,7:600,9:200,12:140,22:480,26:160,29:180,31:80,33:80,38:400","3:400,7:1180,9:320,12:190,22:1100,26:260,29:310,31:160,33:160,38:1180"),
 ("if '6-05-0612-03' in string(p):settext(p,'301.6-05-0612-03.24040286.23 ПЗ')","""if '6-05-0612-03' in string(p):settext(p,'301.6-05-0612-03.24040286.23 ПЗ')
   if part=='word/header1.xml' and string(p)=='86':settext(p,(wdir/'total.txt').read_text(encoding='utf-8-sig').strip() if (wdir/'total.txt').exists() else '111')""")])

