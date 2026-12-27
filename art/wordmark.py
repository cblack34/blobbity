"""Builds the Blobbity wordmark: "Blobbity" in Baloo 2 ExtraBold as outlines, with the first o replaced by the Blobbity blob.

Usage (needs HarfBuzz's hb-view: `brew install harfbuzz`), then run art/export.sh for the PNGs:
    python3 art/wordmark.py

Writes art/wordmark.svg (full colour: Ink letters, teal blob), art/wordmark-mono.svg (one colour: all Ink, the blob's eyes cut out)
and art/wordmark-reversed.svg (for dark grounds: white letters, teal blob).
"""
import re
import subprocess
from pathlib import Path

here = Path(__file__).resolve().parent
FONT = here.parent / "unity/Blobbity/Assets/Art/Resources/Fonts/Baloo2-ExtraBold.ttf"
INK, PAPER, TEAL = "#1d1d1b", "#ffffff", "#2ec4b6"
SPLAT = re.search(r' d="([^"]+)"', (here / "splat.svg").read_text()).group(1)

# The blob construction from docs/brand/guide.md, in art/splat.svg's 148 x 141 units.
EYES, EYE_Y, EYE_R, BALL, PUPIL, LOOK = (55.4, 92.6), 60, 21.85, 0.74, 0.37, (4.6, 5.75)

# The o's slot is widened from its 586-unit advance so the blob sits between the l and b, its splashes just touching them
# (in the one-colour version they merge); the blob is drawn this wide, centred on the slot and on the o's x-height, as in
# the concept the maintainer picked (W2).
SLOT, BLOB_WIDTH = 660, 980

svg = subprocess.run(["hb-view", "--output-format=svg", "--font-size=1000", "--margin=0", str(FONT), "Blobbity"],
                     check=True, capture_output=True, text=True).stdout
glyphs = dict(re.findall(r'<g id="(glyph-[\d-]+)">\s*<path d="([^"]+)"', svg))
uses = [(g, float(x), float(y)) for g, x, y in re.findall(r'<use xlink:href="#(glyph-[\d-]+)" x="([\d.]+)" y="([\d.]+)"/>', svg)]
assert len(uses) == 8, "hb-view no longer returns the eight letters of Blobbity one by one"
o_glyph, o_x, baseline = uses[2]
o_advance = uses[3][1] - o_x
nums = [float(n) for n in re.findall(r"-?\d+(?:\.\d+)?", glyphs[o_glyph])]
o_top, o_bottom = min(nums[1::2]), max(nums[1::2])
o_centre_y = baseline + (o_top + o_bottom) / 2

letters = []
xs, ys = [], []
for i, (g, x, y) in enumerate(uses):
    if i == 2:
        continue
    shift = SLOT - o_advance if i > 2 else 0
    letters.append(f'<path transform="translate({x + shift:.1f} {y:.1f})" d="{glyphs[g]}"/>')
    coords = [float(n) for n in re.findall(r"-?\d+(?:\.\d+)?", glyphs[g])]
    xs += [x + shift + c for c in coords[0::2]]
    ys += [y + c for c in coords[1::2]]
scale = BLOB_WIDTH / 148
place = f'translate({o_x + SLOT / 2:.1f} {o_centre_y:.1f}) scale({scale:.3f}) translate(-71.5 -73.5)'

# The drawing's box: the letters and the blob, with a small margin.
MARGIN = 20
left = min(min(xs), o_x + SLOT / 2 - 71.5 * scale) - MARGIN
right = max(max(xs), o_x + SLOT / 2 + (148 - 71.5) * scale) + MARGIN
top = min(min(ys), o_centre_y - 73.5 * scale) - MARGIN
bottom = max(max(ys), o_centre_y + (141 - 73.5) * scale) + MARGIN


def eyes(rim, ball, pupil):
    return "".join(f'<circle cx="{x}" cy="{EYE_Y}" r="{EYE_R}" fill="{rim}"/><circle cx="{x}" cy="{EYE_Y}" r="{EYE_R * BALL:.2f}" fill="{ball}"/>'
                   f'<circle cx="{x + LOOK[0]}" cy="{EYE_Y + LOOK[1]}" r="{EYE_R * PUPIL:.2f}" fill="{pupil}"/>' for x in EYES)


def write(name, note, letter_fill, blob):
    w, h = right - left, bottom - top
    (here / name).write_text(
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{left:.0f} {top:.0f} {w:.0f} {h:.0f}" width="{w:.0f}" height="{h:.0f}">\n'
        f'  <!-- The Blobbity wordmark, {note} Built by art/wordmark.py from Baloo 2 ExtraBold (SIL OFL 1.1); edit that, not this. -->\n'
        f'  <g fill="{letter_fill}">{"".join(letters)}</g>\n  {blob}\n</svg>\n')


full_blob = f'<g transform="{place}"><path d="{SPLAT}" fill-rule="evenodd" fill="{TEAL}"/>{eyes(INK, PAPER, INK)}</g>'
write("wordmark.svg", "full colour: Ink letters and the teal blob.", INK, full_blob)
write("wordmark-reversed.svg", "reversed, for dark grounds: white letters and the teal blob.", PAPER, full_blob)
mask = (f'<mask id="eyes"><rect x="-99999" y="-99999" width="199999" height="199999" fill="#fff"/><g transform="{place}">'
        + "".join(f'<circle cx="{x}" cy="{EYE_Y}" r="{EYE_R * BALL:.2f}" fill="#000"/><circle cx="{x + LOOK[0]}" cy="{EYE_Y + LOOK[1]}" r="{EYE_R * PUPIL:.2f}" fill="#fff"/>' for x in EYES)
        + "</g></mask>")
write("wordmark-mono.svg", "one colour: everything Ink, with the blob's eyes cut out.", INK,
      f'<defs>{mask}</defs><g mask="url(#eyes)"><path transform="{place}" d="{SPLAT}" fill-rule="evenodd" fill="{INK}"/></g>')
print("wrote wordmark.svg, wordmark-mono.svg, wordmark-reversed.svg")
