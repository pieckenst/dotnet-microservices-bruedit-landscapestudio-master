from pathlib import Path
w=Path(__file__).parent
import shutil
for name,stub in [('teams','e7b2e24f'),('stock','7592093f')]:
 src=next(Path('C:/Users/rsncra/AppData/Local/Temp').glob('codex-clipboard-'+stub+'*.png'))
 shutil.copyfile(src,w/(name+'.png'))
p=(w/'document.py').read_text(encoding='utf-8-sig')
p=p.replace("exec(compile(program,",'''program=program.replace('assert f.read_bytes()[40:44]==b" EMF"', 'if no in (2,3): f=wdir/({2:"teams.png",3:"stock.png"}[no])')
program=program.replace('f"media/course-{no}.emf"','f"media/course-{no}{f.suffix}"')
exec(compile(program,''')
exec(compile(p,'document.py','exec'),globals())

