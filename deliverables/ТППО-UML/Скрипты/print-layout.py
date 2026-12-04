"""Prepare display geometry for the six existing EA print diagrams from a read-model snapshot."""
import json
import re
import sys
from pathlib import Path
from PIL import ImageFont

model = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8-sig"))
out = Path(sys.argv[2])
normal = ImageFont.truetype("arial.ttf", 15)
bold = ImageFont.truetype("arialbd.ttf", 15)
elements = {e["Object_ID"]: e for e in model["t_object"]}
centres = {
    42: {
        "Client": (94, 70), "LandPlot": (287, 60), "ProjectTask": (515, 65),
        "Estimate": (98, 212), "LandscapeProject": (303, 206), "ProjectStage": (526, 210),
        "EstimateLineItem": (103, 351), "PurchaseOrder": (328, 355), "Supplier": (543, 336),
        "SupplierDelivery": (107, 485), "PurchaseOrderLine": (321, 505), "StockItem": (553, 472),
        "Plant": (85, 629), "Material": (323, 652), "StockMovement": (551, 603),
        "MeasurementUnit": (240, 791), "WorkType": (493, 756)
    },
    43: {
        "Permission": (84, 60), "RolePermission": (294, 74), "Role": (493, 60),
        "AccountAddress": (83, 219), "AccountProfile": (290, 217), "UserCredential": (509, 221),
        "AccountPreference": (99, 365), "Position": (307, 361), "Employee": (529, 378),
        "LandscapeProject": (110, 512), "WorkAssignment": (312, 523), "BrigadeMember": (530, 525),
        "ProjectStage": (90, 672), "ProjectTask": (315, 674), "Brigade": (531, 661)
    }
}
# The five actors surround the boundary. Shared project activities have their own horizontal lanes.
use = {
    282:(142,16,485,563), 283:(28,55,50,68), 241:(687,55,50,68),
    238:(28,245,50,68),239:(687,248,50,68),240:(354,610,50,60),
    242:(172,49,164,50),251:(409,48,192,60),247:(164,133,156,53),
    246:(180,210,157,53),243:(418,142,179,68),244:(287,287,194,61),
    245:(298,375,185,59),248:(163,424,184,68),
    249:(180,507,166,63),250:(421,506,174,61)
}
views = []
for diagram in model["t_diagram"][-6:]:
    n = diagram["Diagram_ID"]
    boxes = []
    for obj in model["t_diagramobjects"]:
        if obj["Diagram_ID"] != n:
            continue
        ident = obj["Object_ID"]
        el = elements[ident]
        if n == 41:
            x,y,width,height = use[ident]
        elif n in centres:
            name = el["Name"].split(".")[-1]
            key = el["ea_guid"][1:7]
            group = re.search("S_" + key + "=([^:;]+)", diagram["StyleEx"])
            hidden = set(group[1].split(",")) if group else set()
            lines = []
            sectors = 0
            for table, field in [("t_attribute","Type"),("t_operation",None)]:
                entries = [v for v in model[table] if v["Object_ID"] == ident and v["ea_guid"][1:7] not in hidden]
                sectors += bool(entries)
                for v in entries:
                    lines.append(v["Name"] + (": " + v[field] if field else "()"))
            width = round(max([bold.getlength(name)+21] + [normal.getlength(v)+34 for v in lines]))
            height = 28 + 17 * len(lines) + 5 * sectors
            cx,cy = centres[n][name]
            x,y = cx-width//2,cy-height//2
        else:
            # Keep the participants and messages. EA positions activation bars from participant centres.
            x = obj["RectLeft"]
            y = -obj["RectTop"]
            width = obj["RectRight"]-x
            messages = [c for c in model["t_connector"] if c.get("DiagramID")==n]
            height = 119 + 35 * len(messages)
        boxes.append(dict(id=ident,x=x,y=y,w=width,h=height))
    views.append(dict(id=n,boxes=boxes))
out.write_text(json.dumps(views,indent=2),encoding="utf-8")
