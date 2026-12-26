# Fails when SplatPalette.cs or the built board.html does not match the colours in guide.md:
# each documented code name must be assigned its documented hex, the seat colours must be in seat order,
# and every guide colour must appear on the board.
# Run from anywhere: python3 docs/brand/check.py
import os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.dirname(os.path.dirname(HERE))
guide = open(os.path.join(HERE, "guide.md")).read()
palette = open(os.path.join(R, "unity/Blobbity/Assets/Scripts/SplatPalette.cs")).read().lower()
board = open(os.path.join(HERE, "board.html")).read().lower()


def rows(section):
    part = guide.split("### " + section + "\n", 1)[1].split("\n#", 1)[0]
    lines = [l for l in part.splitlines() if l.startswith("|") and "---" not in l]
    return [[c.strip() for c in l.strip("|").split("|")] for l in lines[1:]]


def hexes(*cells):
    return [h.lower() for c in cells for h in re.findall(r"`#([0-9a-fA-F]{6})`", c)]


def names(cell):
    return re.findall(r"`([A-Za-z]+)`", cell)


# Each row's colours pair with the code names in order; a later name with no colour of its own is an alias.
pairs = [(n, h) for r in rows("Neutrals") + rows("Action and power colours") for n, h in zip(names(r[2]), hexes(r[1]))]
pairs += [(n, h) for r in rows("Game colours") for n, h in zip(names(r[3]), hexes(r[1], r[2]))]
seats = [hexes(r[1])[0] for r in rows("Seat colours")]

problems = [f"SplatPalette.{n} is not Hex(\"{h}\")" for n, h in pairs
            if not re.search(rf"\b{n.lower()}\s*=\s*hex\(\"{h}\"\)", palette)]
critters = re.search(r"critters\s*=\s*\{([^}]*)\}", palette)
if not critters or re.findall(r'hex\("([0-9a-f]{6})"\)', critters.group(1)) != seats:
    problems.append("SplatPalette's Critters are not the guide's seat colours in seat order: " + " ".join(seats))
guide_colours = sorted(set(hexes(guide.split("## Colour", 1)[1].split("\n## ", 1)[0])))
problems += [f"#{c} is missing from board.html" for c in guide_colours if f"#{c}" not in board]

print("\n".join(problems) or f"{len(pairs)} code names and {len(seats)} seat colours match SplatPalette.cs; {len(guide_colours)} guide colours are on the board.")
sys.exit(1 if problems else 0)
