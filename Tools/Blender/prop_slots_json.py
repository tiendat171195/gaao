#!/usr/bin/env python3
"""Sinh mẫu ô Blender (garden_templates/prop_slots.json) từ PropCatalog.cs, để lệnh fit dùng đúng cỡ / gốc của ô đồ vật trong game.

    python3 Tools/Blender/prop_slots_json.py            (ghi Tools/Blender/garden_templates/prop_slots.json)
Rồi:  blender -b --factory-startup -P Tools/Blender/garden_slots.py -- fit <glb> <Ô> Assets/PawAI/Resources/Garden/Props/<Ô>.fbx \\
          Tools/Blender/garden_templates/prop_slots.json --bake [--split ...]
"""
import json
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets/PawAI/Scripts/Core/Props/PropCatalog.cs")
OUT = os.path.join(ROOT, "Tools/Blender/garden_templates/prop_slots.json")

PAT = re.compile(r'new PropSlot\("(\w+)",\s*"([^"]*)",\s*PropGroup\.(\w+),\s*PropFit\.(\w+),\s*PropPivot\.(\w+),\s*'
                 r'V\(([-\d.]+)f,\s*([-\d.]+)f,\s*([-\d.]+)f\),\s*(\d+)', re.S)


def main():
    text = open(SRC, encoding="utf-8").read()
    slots = []
    for m in PAT.finditer(text):
        name, title, group, fit, pivot = m.group(1, 2, 3, 4, 5)
        x, y, z = (float(v) for v in m.group(6, 7, 8))
        budget = int(m.group(9))
        bottom = pivot == "Bottom"
        mn = [-x / 2, 0.0 if bottom else -y / 2, -z / 2]
        mx = [x / 2, y if bottom else y / 2, z / 2]
        slots.append({"name": name, "title": title, "kind": "Prop", "size": [x, y, z], "min": mn, "max": mx, "catalog": [x, y, z],
                      "tris": 0, "budget": budget, "count": 1, "inside": 1, "scaleMin": 1, "scaleMax": 1, "rule": "",
                      "anchors": {}, "perches": [], "block": None})
    with open(OUT, "w", encoding="utf-8") as f:
        json.dump({"slots": slots}, f, ensure_ascii=False, indent=1)
    print("%d ô → %s" % (len(slots), os.path.relpath(OUT, ROOT)))


if __name__ == "__main__":
    main()
