from pathlib import Path
import json
w=Path(__file__).parent
db=json.loads((w/'model-before.json').read_text(encoding='utf-8-sig'))
# All positions in native EA logical units. Width and minimum height are per classifier.
teams=[
 (212,16,15,168),(213,239,14,156),(229,485,53,185),
 (209,8,168,143),(228,235,154,188),(235,17,326,185),
 (230,444,308,216),(210,24,532,152),(225,482,540,186),
 (223,230,601,171),(221,16,710,151),(224,475,780,180),(219,152,913,157)]
stock=[
 (227,12,30,181),(216,463,12,183),(223,225,129,175),
 (231,458,189,184),(226,17,268,168),(232,350,424,208),
 (234,24,562,190),(233,344,637,190),(218,6,846,185),
 (207,234,898,179),(208,444,878,214)]
allv=[
 (212,32,14,257),(229,348,18,256),(225,886,95,241),(216,1280,98,253),
 (228,90,225,247),(230,415,238,270),(213,19,442,254),(235,331,482,256),
 (209,22,638,216),(210,25,815,216),(219,745,415,222),(221,792,611,212),
 (224,994,532,237),(231,1398,361,240),(226,12,1010,282),(227,51,1455,250),
 (223,736,977,257),(232,1146,955,246),(234,715,1456,252),(233,1157,1232,248),
 (207,1500,1051,245),(218,1525,1290,260),(208,1139,1640,305)]
attrs={
221:'Id DisplayName Email Phone',223:'Id ProjectNumber Name ClientId Status',224:'ProjectId Name Sequence Status',225:'StageId Title DueDate Status AssignedEmployeeId AssignedBrigadeId',
226:'Id ProjectId Version Status EstimatedTotal',227:'EstimateId Description Quantity UnitPrice LineTotal',
228:'EmployeeNumber FullName PositionId IdentityUserId Status',229:'Code Name ForepersonEmployeeId IsActive',230:'ProjectId ProjectTaskId EmployeeId BrigadeId StartDate Status',
231:'Id Code Name IsActive',232:'OrderNumber SupplierId ProjectId Status OrderTotal',233:'Sku CatalogItemId QuantityOnHand UnitSymbol ReorderLevel',234:'StockItemId ProjectId MovementType Quantity',235:'Id UserName RoleId IsActive LockoutEndUtc'}
ops={221:'Update Archive',223:'UpdateDetails ChangeStatus',224:'Update ChangeStatus',225:'Update ChangeStatus',226:'AddLineItem Submit Approve Reject',227:'Update',228:'ChangeStatus',229:'AddMember',230:'ChangeStatus',231:'Update SetActive',232:'Approve ReceiveLine',233:'ApplyMovement Update',234:'',235:'AssignRole SetActive IsLockedOut'}
names=['Projects, Clients and Teams','Estimates, Procurement and Inventory','COMBINE CLASS DIAGRAM - Optimized']
v=[]
for i,rows in enumerate([teams,stock,allv]):
 items=[]
 for id,x,y,width in rows:
  o=next(o for o in db['t_object'] if o['Object_ID']==id)
  aa=[a for a in db['t_attribute'] if a['Object_ID']==id];mm=[m for m in db['t_operation'] if m['Object_ID']==id]
  ao=[a['Name'] for a in aa if i==2 or a['Name'] in attrs.get(id,'').split()]
  mo=[m['Name'] for m in mm if (i==2 and m['Name']!=o['Name'].split('.')[-1]) or id not in ops or m['Name'] in ops[id].split()]
  if i==2 and id in (228,229,230,232):
   ao=attrs[id].split();mo=ops[id].split()
  hide=[f['ea_guid'][1:7] for f in aa+mm if f['Name'] not in ao+mo]
  items.append(dict(id=id,x=x,y=y,w=width,h=28+17*(len(ao)+len(mo))+6*(bool(ao)+bool(mo)),hide=hide,full=o['Name'],guid=o['ea_guid'],attributes=ao,operations=mo))
 v.append(dict(name=names[i],items=items))
(w/'layout.json').write_text(json.dumps(v,indent=1,ensure_ascii=False),encoding='utf8')

