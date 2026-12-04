from pathlib import Path
import json
base=Path(__file__).parent
db=json.loads((base/'model-before.json').read_text(encoding='utf-8-sig'))
for d in db['t_diagram']: print(d['Diagram_ID'], d['Name'],d.get('ea_guid'))
for o in db['t_object']:
 if o.get('Object_Type')=='Class' and o['Name'].split('.')[-1] in 'EmployeesController PositionsController Employee Brigade WorkAssignment AuthController UsersController UserCredential ClientsController Client LandscapeProject ProjectStage ProjectTask Estimate EstimateLineItem SuppliersController StockItemsController Supplier PurchaseOrder StockItem StockMovement MaterialsController MeasurementUnitsController'.split():
  i=o['Object_ID'];print(i,o['Name'],o['Package_ID'], 'ATTR:',','.join(a['Name'] for a in db['t_attribute'] if a['Object_ID']==i),'OPS:',','.join(a['Name'] for a in db['t_operation'] if a['Object_ID']==i))
