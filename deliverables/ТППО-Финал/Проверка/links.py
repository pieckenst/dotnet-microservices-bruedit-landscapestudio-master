exec((__import__('pathlib').Path(__file__).parent/'model-info.py').read_text(encoding='utf-8-sig').split('for d in')[0])
ids=set([207,208,209,210,212,213,216,218,219,*range(223,236),221])
obj={o['Object_ID']:o['Name'] for o in db['t_object'] if 'Name' in o}
for c in db['t_connector']:
 a,b=c['Start_Object_ID'],c['End_Object_ID']
 if {a,b}<=ids:print(c['Connector_ID'],obj[a],obj[b],c['Connector_Type'],c.get('Name'),c.get('Direction'),c.get('Stereotype'),c.get('SourceCard'),c.get('DestCard'))
for t,id in [('t_diagram',42),('t_diagramobjects',42),('t_diagramlinks',42),('t_diagram',40)]:
 print(next((o for o in db[t] if o['Diagram_ID']==id),{}))

