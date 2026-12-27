# Builds docs/brand/board.html from the guide's colour tables, art/ and art/fonts, then prints board.pdf with headless Chrome
# (found on PATH, at the macOS app path, or in $CHROME).
# Run from anywhere: python3 docs/brand/build-board.py
import os, re, shutil, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
R = os.path.dirname(os.path.dirname(HERE))
GUIDE = open(os.path.join(HERE, "guide.md")).read()
MAC_CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
CHROME = os.environ.get("CHROME") or next((c for c in ("google-chrome", "chromium", "chromium-browser", "chrome") if shutil.which(c)),
                                          MAC_CHROME if os.path.exists(MAC_CHROME) else None)


def rows(section):
    """The table rows under a guide heading, as lists of cells, without the header row."""
    part = GUIDE.split("### " + section + "\n", 1)[1].split("\n#", 1)[0]
    lines = [l for l in part.splitlines() if l.startswith("|") and "---" not in l]
    return [[c.strip() for c in l.strip("|").split("|")] for l in lines[1:]]


def hexes(cell):
    return [h.lower() for h in re.findall(r"`(#[0-9a-fA-F]{6})`", cell)]


COL = {r[0]: (hexes(r[1])[0], r[-1]) for r in rows("Neutrals") + rows("Action and power colours")}
INK, PAPER, PAGE, MUTED = COL["Ink"][0], COL["Paper"][0], COL["Page"][0], COL["Muted"][0]
GAME = [(r[0], hexes(r[1])[0], hexes(r[2])[0], r[4].split(",")[0].lower()) for r in rows("Game colours") if hexes(r[1])]
SEATS = [(r[0], hexes(r[1])[0]) for r in rows("Seat colours")]
SPLAT = re.search(r' d="([^"]+)"', open(f"{R}/art/splat.svg").read()).group(1)
MARKS = {k: re.search(r"<svg[^>]*>(.*)</svg>", open(f"{R}/art/mark-{k}.svg").read(), re.S).group(1)
         for k in ("heart", "triangle", "square", "star", "sparkle")}


def splat(fill, mark, deep, size, turn=0):
    """A game-colour splat, turned, with its mark upright on the body centre (71.5, 73.5) of the 148 x 141 splat.
    fill None draws the wild: the splat and its sparkle cut into the four colours' quarters, each in its own shade."""
    if fill:
        body = f'<g transform="rotate({turn} 71.5 73.5)"><path d="{SPLAT}" fill-rule="evenodd" fill="{fill}"/></g>'
    else:
        quarters = [(GAME[0][1], 0, 0, 74, 70.5), (GAME[1][1], 74, 0, 80, 70.5), (GAME[2][1], 0, 70.5, 74, 80), (GAME[3][1], 74, 70.5, 80, 80)]
        body = "".join(f'<clipPath id="q{size}{i}"><rect x="{x}" y="{y}" width="{w}" height="{h}"/></clipPath>'
                       f'<path d="{SPLAT}" fill-rule="evenodd" fill="{c}" clip-path="url(#q{size}{i})"/>' for i, (c, x, y, w, h) in enumerate(quarters))
    def drawn(shade, clip=""):
        inner = MARKS[mark].replace('stroke="#fff"', f'stroke="{shade}"').replace('fill="#fff"', f'fill="{shade}"')
        return f'<g{clip}><g transform="translate({71.5 - 32} {73.5 - 32})">{inner}</g></g>'
    body += drawn(deep) if fill else "".join(drawn(GAME[i][2], f' clip-path="url(#q{size}{i})"') for i in range(4))
    return f'<svg viewBox="-4 -4 156 149" width="{size}" height="{size * 149 / 156:.0f}">{body}</svg>'


def critter(colour, size):
    """A seat's blob, built as the guide's Mascots table says: eyes at (55.4, 60) and (92.6, 60), radius 21.85,
    a white ball 0.74 of it, and a pupil half the ball, offset (4.6, 5.75)."""
    eyes = "".join(f'<circle cx="{x}" cy="60" r="21.85" fill="{INK}"/><circle cx="{x}" cy="60" r="16.17" fill="{PAPER}"/>'
                   f'<circle cx="{x + 4.6}" cy="65.75" r="8.08" fill="{INK}"/>' for x in (55.4, 92.6))
    return f'<svg viewBox="-4 -4 156 149" width="{size}" height="{size * 149 / 156:.0f}"><path d="{SPLAT}" fill-rule="evenodd" fill="{colour}"/>{eyes}</svg>'


def swatch(name):
    hexv, job = COL[name]
    dark = name in ("Ink", "Muted", "Highlight ring")
    return (f'<div class="sw"><div class="chip" style="background:{hexv};color:{PAPER if dark else INK}">{hexv}</div>'
            f'<b>{name}</b><span>{job}</span></div>')


def badge(name, power):
    return f'<div class="badge" style="background:{COL[name][0]}"><img src="../../art/power-{power}.svg" alt="{power.capitalize()} power"></div>'


wild = splat(None, "sparkle", None, 96)
tile = "".join(splat(c, m, d, 62, t) for (_, c, d, m), t in zip(GAME, (20, -50, 80, 160)))
card = "".join(splat(GAME[1][1], GAME[1][3], GAME[1][2], 46, t) for t in (10, 70, 140, 220))
ring = f'outline:16px solid {COL["Highlight ring"][0]};outline-offset:4px'

html = f'''<!doctype html><html><head><meta charset="utf-8"><title>Blobbity brand board</title><style>
@font-face{{font-family:B;src:url(../../art/fonts/Baloo2%5Bwght%5D.ttf)}}
@font-face{{font-family:A;src:url(../../art/fonts/AtkinsonHyperlegibleNext%5Bwght%5D.ttf)}}
@page{{size:1780px 2180px;margin:0}}
*{{box-sizing:border-box}} body{{margin:0;width:1780px;background:{PAGE};color:{INK};font-family:A;padding:40px;-webkit-print-color-adjust:exact;print-color-adjust:exact}}
h1{{font:800 96px/0.9 B;margin:0}} h2{{font:800 30px B;margin:0 0 14px}} .tag{{font:600 15px A;color:{MUTED};letter-spacing:.12em;text-transform:uppercase}}
.toy{{background:{PAPER};border:5px solid {INK};border-radius:26px;box-shadow:8px 8px 0 {INK};padding:22px}}
.grid{{display:grid;gap:30px}} .row{{display:flex;gap:16px;flex-wrap:wrap}}
.sw{{display:flex;flex-direction:column;gap:3px;font-size:14px;width:150px}}
.sw .chip{{height:64px;border-radius:14px;border:3px solid {INK};display:flex;align-items:end;padding:6px 9px;font:700 13px A}}
.sw span{{color:{MUTED};font-size:13px;line-height:1.25}}
.note{{background:{PAPER};border:3px dashed {INK};border-radius:14px;padding:8px 12px;font-size:14px}}
.tile{{display:grid;grid-template-columns:1fr 1fr;place-items:center;width:150px;height:150px;background:{PAPER};border:5px solid {INK};border-radius:22px;box-shadow:6px 6px 0 {INK};padding:6px}}
.bcard{{width:118px;height:165px;background:{PAPER};border:5px solid {INK};border-radius:16px;box-shadow:6px 6px 0 {INK};display:flex;flex-direction:column;align-items:center;justify-content:space-evenly;transform:rotate(-4deg)}}
.btn{{font:800 30px B;border:4px solid {INK};border-radius:999px;box-shadow:4px 4px 0 {INK};padding:10px 30px;display:inline-block}}
.spot{{width:110px;height:110px;border:4px dashed {INK};border-radius:20px;display:grid;place-items:center;font:300 54px A;color:{COL["Gray"][0]}}}
.badge{{width:54px;height:54px;border-radius:50%;border:4px solid {INK};overflow:hidden}} .badge img{{width:100%;height:100%;display:block}}
.phone{{width:330px;border:10px solid {INK};border-radius:46px;overflow:hidden;box-shadow:10px 10px 0 {INK};background:{PAPER}}}
.phone img{{width:100%;display:block}} ul{{margin:6px 0 0 18px;padding:0;font-size:16px;line-height:1.45}}
</style></head><body>
<div style="display:flex;justify-content:space-between;align-items:end;margin-bottom:30px">
 <div><div class="tag">Brand board · built from guide.md</div><h1><img src="../../art/wordmark.svg" alt="Blobbity" style="height:110px;display:block"></h1>
 <div style="font:600 24px A;margin-top:10px">A tile game for 2–4 players on one phone: splat the board, claim your secret blobbities.</div></div>
 <div style="display:flex;gap:18px;align-items:center"><div class="note" style="max-width:360px">The wordmark replaces the first "o" with the blob. Keep half its height clear on every side; never set it under 120 px wide.</div>
 <div style="text-align:center;font-size:13px"><img src="../../art/app-icon.svg" alt="App icon: the teal Blobbity blob on Sunny" style="width:110px;border-radius:25px;border:4px solid {INK};box-shadow:6px 6px 0 {INK}"><br>App icon</div></div>
</div>
<div class="grid" style="grid-template-columns:1fr 360px">
<div class="grid">
 <div class="grid" style="grid-template-columns:1.25fr 1fr">
  <div class="toy"><h2>Game colours and their marks</h2>
   <div class="row" style="align-items:center">{"".join(f'<div style="text-align:center;font-size:14px">{splat(c, m, d, 96)}<br><b>{n}</b> · {m}<br><span style="color:{MUTED}">{c} / mark {d}</span></div>' for n, c, d, m in GAME)}
   <div style="text-align:center;font-size:14px">{wild}<br><b>Wild</b> · sparkle</div></div>
   <div style="font-size:14px;color:{MUTED};margin-top:10px">One splat for every colour. The mark is an outline in a deeper shade of the same colour and stays upright while the splat turns.</div></div>
  <div class="toy"><h2>The critters</h2>
   <div class="row">{"".join(f'<div style="text-align:center;font-size:14px">{critter(c, 92)}<br><b>{n}</b><br><span style="color:{MUTED}">{c}</span></div>' for n, c in SEATS)}</div>
   <div style="font-size:14px;color:{MUTED};margin-top:8px">Players are splats with googly eyes, coloured by seat and never by a game colour. They never carry a mark.</div></div>
 </div>
 <div class="toy"><h2>One colour, one job</h2>
  <div class="row">{"".join(swatch(n) for n in COL)}</div>
  <div class="note" style="margin-top:14px">Exceptions, chosen 2026-12-25: Sunny also fills the hand-off Confirm button and the recap banner.</div></div>
 <div class="grid" style="grid-template-columns:1fr 1.1fr">
  <div class="toy"><h2>Type</h2>
   <div style="font:800 54px/1 B">Seat 2’s turn!</div><div class="tag" style="margin:2px 0 14px">Baloo 2 ExtraBold · headings, winner, buttons</div>
   <div style="font:600 30px/1 B">Seat 1 · Seat 2 · Seats</div><div class="tag" style="margin:2px 0 14px">Baloo 2 SemiBold · names, setup labels</div>
   <div style="font:400 22px/1.3 A">Place your tile, or tap a ringed tile to use a power.</div><div style="font:400 16px/1.3 A;color:{MUTED}">Seat 1 placed a tile and claimed a row.</div>
   <div class="tag" style="margin-top:4px">Atkinson Hyperlegible Next · instructions, notices, small text</div></div>
  <div class="toy"><h2>Toy pieces</h2>
   <div class="row" style="align-items:center;gap:30px">
    <div style="text-align:center;font-size:13px"><div class="tile">{tile}</div><br>Tile card</div>
    <div style="text-align:center;font-size:13px"><div class="tile" style="{ring}">{tile}</div><br>Highlight ring</div>
    <div style="text-align:center;font-size:13px"><div class="bcard">{card}</div><br>Blobbity card</div>
    <div style="text-align:center;font-size:13px"><div class="spot">+</div><br>Legal spot</div></div>
   <div class="row" style="align-items:center;gap:18px;margin-top:22px">
    <div class="btn" style="background:{PAPER}">Spin</div><div class="btn" style="background:{COL["Go"][0]}">Place</div>
    {badge("Sunny", "rotate")}{badge("Stack badge", "stack")}{badge("Bounce badge", "bounce")}</div>
   <div style="font-size:14px;color:{MUTED};margin-top:12px">White face, thick ink edge, hard offset shadow, chunky corners.</div></div>
 </div>
 <div class="grid" style="grid-template-columns:1fr 1fr">
  <div class="toy"><h2 style="color:{GAME[2][2]}">Do</h2><ul><li>Draw every outline and shadow in ink.</li><li>Keep a mark on every game-colour splat.</li><li>Give each colour one job.</li><li>Use one plain sentence per instruction.</li></ul></div>
  <div class="toy"><h2 style="color:{GAME[0][2]}">Don't</h2><ul><li>Use soft blurred shadows or gradients.</li><li>Colour a critter with a game colour, or give it a mark.</li><li>Tint a tile to highlight it; ring it.</li><li>Use anything from the physical game: name, art, characters.</li></ul></div>
 </div>
</div>
<div class="grid" style="align-content:start;justify-items:center">
 <div class="phone"><img src="../../unity/Blobbity/Assets/Captures/highlights.png"></div>
 <div style="font-size:14px;color:{MUTED}">In play: a 4-seat table, legal spots and a ring on a tile to stack on.</div>
 <div class="phone"><img src="../../unity/Blobbity/Assets/Captures/bounce-select.png"></div>
 <div style="font-size:14px;color:{MUTED}">A power in use: ringed tiles and the Bounce button.</div>
</div>
</div></body></html>'''

out = os.path.join(HERE, "board.html")
open(out, "w").write(html)
if CHROME is None:
    sys.exit("Wrote board.html, but found no Chrome to print board.pdf. Set CHROME to its path and run again.")
subprocess.run([CHROME, "--headless=new", "--disable-gpu", "--no-pdf-header-footer", "--allow-file-access-from-files",
               "--print-to-pdf=" + os.path.join(HERE, "board.pdf"), "file://" + out], check=True, capture_output=True)
