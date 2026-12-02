"""Read the public C# declarations used by the two print views."""
from pathlib import Path
import json
import re
import sys
root = Path(__file__).resolve().parents[3]
output = {}
for path in sorted((root / "src/Services").glob("*/*.Domain/Entities/*.cs")):
    source = path.read_text(encoding="utf-8-sig")
    name = path.stem
    service = path.parents[2].name
    attributes = re.findall(r"public\s+([\w?.<>]+)\s+(\w+)\s*(?:\{\s*get\s*;|=>)", source)
    operations = []
    for result, method, parameters in re.findall(r"public\s+([\w?.<>]+)\s+(\w+)\s*\(([^()]*)\)", source):
        args = []
        for parameter in parameters.split(","):
            if parameter.strip():
                typ, ident = parameter.strip().split("=")[0].split()
                args.append({"name": ident, "type": typ})
        operations.append({"name": method, "type": result, "params": args})
    output[name] = {"service": service, "attributes": [{"name": n, "type": t} for t,n in attributes],
                    "operations": operations, "source": path.relative_to(root).as_posix()}
Path(sys.argv[1]).write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding="utf-8")

