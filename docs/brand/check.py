# Fails when a colour in guide.md is missing from SplatPalette.cs or from the built board.html.
# Run from anywhere: python3 docs/brand/check.py
import os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.dirname(os.path.dirname(HERE))
guide = open(os.path.join(HERE, "guide.md")).read()
palette = open(os.path.join(R, "unity/Blobbity/Assets/Scripts/SplatPalette.cs")).read().lower()
board = open(os.path.join(HERE, "board.html")).read().lower()

colours = sorted(set(c.lower() for c in re.findall(r"`#([0-9a-fA-F]{6})`", guide.split("## Colour", 1)[1].split("\n## ", 1)[0])))
missing = [f"#{c} is missing from {where}" for c in colours
           for where, text, needle in (("SplatPalette.cs", palette, f'hex("{c}")'), ("board.html", board, f"#{c}"))
           if needle not in text]
print("\n".join(missing) or f"{len(colours)} guide colours found in SplatPalette.cs and board.html.")
sys.exit(1 if missing else 0)
