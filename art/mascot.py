"""Builds the mascot sheet: the Blobbity blob's nine expressions and its three views, in Seat 3 teal.

Usage: python3 art/mascot.py, then run art/export.sh for docs/brand/mascot-sheet.png.

Every blob is art/splat.svg unchanged, with the eyes from the blob construction in docs/brand/guide.md. An expression changes
only the eyes (lids, pupils, closed eyes) and adds a mouth; the splat's edge is never redrawn.
"""
import re
from pathlib import Path

here = Path(__file__).resolve().parent
INK, PAPER, TEAL, BLUSH = "#1d1d1b", "#ffffff", "#2ec4b6", "#ff8fa3"
SPLAT = re.search(r' d="([^"]+)"', (here / "splat.svg").read_text()).group(1)

# The blob construction, in art/splat.svg's 148 x 141 units.
EYES, EYE_Y, EYE_R, BALL, PUPIL, LOOK = (55.4, 92.6), 60, 21.85, 0.74, 0.37, (4.6, 5.75)
MOUTH_Y = 92


def eye(x, uid, look=LOOK, scale=1.0, pupil=1.0, lid=None, closed=None):
    """One eye at x. lid is (left, right): how far the lid's edge sits below the eye's centre at its left and right sides,
    negative above; the lid is the body colour, clipped to the white ball. closed draws a line instead: 'happy' (^) or 'wink'."""
    r, ball = EYE_R * scale, EYE_R * BALL * scale
    if closed == "happy":
        return f'<path d="M{x - ball:.1f} {EYE_Y + 3}Q{x} {EYE_Y - ball * 1.1:.1f} {x + ball:.1f} {EYE_Y + 3}" fill="none" stroke="{INK}" stroke-width="7" stroke-linecap="round"/>'
    if closed == "wink":
        return f'<path d="M{x - ball:.1f} {EYE_Y}Q{x} {EYE_Y + ball * 0.7:.1f} {x + ball:.1f} {EYE_Y}" fill="none" stroke="{INK}" stroke-width="7" stroke-linecap="round"/>'
    out = (f'<circle cx="{x}" cy="{EYE_Y}" r="{r:.2f}" fill="{INK}"/><circle cx="{x}" cy="{EYE_Y}" r="{ball:.2f}" fill="{PAPER}"/>'
           f'<circle cx="{x + look[0]}" cy="{EYE_Y + look[1]}" r="{EYE_R * PUPIL * scale * pupil:.2f}" fill="{INK}"/>')
    if lid:
        left, right = lid
        out += (f'<clipPath id="{uid}"><circle cx="{x}" cy="{EYE_Y}" r="{ball:.2f}"/></clipPath><g clip-path="url(#{uid})">'
                f'<path d="M{x - ball - 2:.1f} {EYE_Y - ball - 2:.1f}H{x + ball + 2:.1f}V{EYE_Y + right}L{x - ball - 2:.1f} {EYE_Y + left}Z" fill="{TEAL}"/>'
                f'<path d="M{x - ball - 2:.1f} {EYE_Y + left}L{x + ball + 2:.1f} {EYE_Y + right}" stroke="{INK}" stroke-width="5"/></g>')
    return out


MOUTHS = {
    "smile": f'<path d="M60 {MOUTH_Y}Q74 {MOUTH_Y + 12} 88 {MOUTH_Y}" fill="none" stroke="{INK}" stroke-width="6" stroke-linecap="round"/>',
    "grin": f'<path d="M58 {MOUTH_Y - 2}Q74 {MOUTH_Y + 20} 90 {MOUTH_Y - 2}Z" fill="{INK}"/><path d="M64 {MOUTH_Y + 6}Q74 {MOUTH_Y + 13} 84 {MOUTH_Y + 6}" fill="{BLUSH}"/>',
    "o": f'<ellipse cx="74" cy="{MOUTH_Y + 4}" rx="6" ry="8" fill="{INK}"/>',
    "frown": f'<path d="M62 {MOUTH_Y + 8}Q74 {MOUTH_Y - 3} 86 {MOUTH_Y + 8}" fill="none" stroke="{INK}" stroke-width="6" stroke-linecap="round"/>',
    "flat": f'<path d="M64 {MOUTH_Y + 3}H84" stroke="{INK}" stroke-width="6" stroke-linecap="round"/>',
    "smirk": f'<path d="M62 {MOUTH_Y + 2}Q78 {MOUTH_Y + 8} 88 {MOUTH_Y - 4}" fill="none" stroke="{INK}" stroke-width="6" stroke-linecap="round"/>',
    "small": f'<ellipse cx="74" cy="{MOUTH_Y + 4}" rx="5" ry="4" fill="{INK}"/>',
}

# Each expression: (name, left eye, right eye, mouth). A slanted lid is mirrored for the right eye.
EXPRESSIONS = [
    ("happy", {}, {}, "smile"),
    ("excited", dict(look=(0, -4), scale=1.08), dict(look=(0, -4), scale=1.08), "grin"),
    ("surprised", dict(look=(0, 0), scale=1.12, pupil=0.6), dict(look=(0, 0), scale=1.12, pupil=0.6), "o"),
    ("joyful", dict(closed="happy"), dict(closed="happy"), "grin"),
    ("sleepy", dict(lid=(2, 2), look=(0, 5)), dict(lid=(2, 2), look=(0, 5)), "small"),
    ("sad", dict(lid=(-2, -14), look=(0, 7)), dict(lid=(-14, -2), look=(0, 7)), "frown"),
    ("determined", dict(lid=(-14, -2), look=(2, 2)), dict(lid=(-2, -14), look=(2, 2)), "flat"),
    ("cheeky", dict(look=(7, 0)), dict(look=(7, 0)), "smirk"),
    ("wink", {}, dict(closed="wink"), "smile"),
]


def blob(name, left, right, mouth):
    return (f'<path d="{SPLAT}" fill-rule="evenodd" fill="{TEAL}"/>' + eye(EYES[0], f"{name}-l", **left) + eye(EYES[1], f"{name}-r", **right)
            + MOUTHS[mouth])


def turned(name, side):
    """A 3/4 view: the body 0.86 as wide, both eyes and the mouth slid 10 units toward the near side, the far eye 0.86 the size."""
    k = 1 if side == "right" else -1
    near, far = (EYES[1], EYES[0]) if k > 0 else (EYES[0], EYES[1])
    look = (4.6 * k, 5.75)
    eyes = eye(far + 10 * k, f"{name}-f", scale=0.86, look=look) + eye(near + 10 * k, f"{name}-n", look=look)
    return (f'<g transform="translate(71.5 73.5) scale(0.86 1) translate(-71.5 -73.5)"><path d="{SPLAT}" fill-rule="evenodd" fill="{TEAL}"/></g>'
            + eyes + f'<g transform="translate({10 * k} 0)">{MOUTHS["smile"]}</g>')


CELL, GAP, LABEL, COLS = 170, 20, 26, 6
cells = [(e[0], blob(*e)) for e in EXPRESSIONS] + [("front", blob("front", {}, {}, "smile")), ("3/4 left", turned("left", "left")),
                                                   ("3/4 right", turned("right", "right"))]
rows = -(-len(cells) // COLS)
w, h = COLS * CELL + (COLS + 1) * GAP, rows * (CELL + LABEL) + (rows + 1) * GAP
body = "".join(
    f'<g transform="translate({GAP + (i % COLS) * (CELL + GAP)} {GAP + (i // COLS) * (CELL + LABEL + GAP)})">'
    f'<g transform="scale({CELL / 156:.4f}) translate(4 4)">{c}</g>'
    f'<text x="{CELL / 2}" y="{CELL + LABEL - 6}" text-anchor="middle" font-family="Helvetica, Arial, sans-serif" font-size="18" fill="#4a5b6b">{name}</text></g>'
    for i, (name, c) in enumerate(cells))
(here / "mascot-sheet.svg").write_text(
    f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">\n'
    f'  <!-- The Blobbity blob: {", ".join(e[0] for e in EXPRESSIONS)}; then front, 3/4 left and 3/4 right. Built by art/mascot.py; edit that, not this. -->\n'
    f'  <rect width="{w}" height="{h}" fill="#f2f7ff"/>\n  {body}\n</svg>\n')
print("wrote mascot-sheet.svg")
