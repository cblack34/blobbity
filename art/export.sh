#!/bin/sh
# Rasterize the SVG sources in art/ into the PNG sprites the Unity player loads (white ones it tints, and legal-spot, tray-wave and the power icons with their colours baked in) and the app icons.
# Needs rsvg-convert (brew install librsvg). Re-run after editing an SVG and commit both.
set -eu
here=$(cd "$(dirname "$0")" && pwd)
out="$here/../unity/Blobbity/Assets/Art/Resources"
mkdir -p "$out"
# The sed below turns the black fill white. Without it the splat would export black and would not tint.
grep -q 'fill="#000"' "$here/splat.svg" || { echo 'art/splat.svg has no fill="#000"; the export would not be tintable.' >&2; exit 1; }
# The splat source is black; export it white so a tint gives the exact colour.
sed 's/fill="#000"/fill="#fff"/' "$here/splat.svg" | rsvg-convert -w 256 -h 244 -o "$out/Splat.png"
rsvg-convert -w 256 -h 256 -o "$out/TileCard.png" "$here/tile-card.svg"
rsvg-convert -w 400 -h 560 -o "$out/BlobbityCard.png" "$here/blobbity-card.svg"
rsvg-convert -w 256 -h 256 -o "$out/LegalSpot.png" "$here/legal-spot.svg"
rsvg-convert -w 104 -h 104 -o "$out/TileRing.png" "$here/tile-ring.svg"
rsvg-convert -w 120 -h 120 -o "$out/LessonRing.png" "$here/lesson-ring.svg"
rsvg-convert -w 1560 -h 144 -o "$out/TrayWave.png" "$here/tray-wave.svg"
# The power icons drawn on a badge's coloured face, ink and paper baked in.
rsvg-convert -w 256 -h 256 -o "$out/PowerRotate.png" "$here/power-rotate.svg"
rsvg-convert -w 256 -h 256 -o "$out/PowerStack.png" "$here/power-stack.svg"
rsvg-convert -w 256 -h 256 -o "$out/PowerBounce.png" "$here/power-bounce.svg"
# The colour marks drawn upright on a splat: white, so the player tints them; 128 px covers their 64-unit box.
rsvg-convert -w 128 -h 128 -o "$out/MarkHeart.png" "$here/mark-heart.svg"
rsvg-convert -w 128 -h 128 -o "$out/MarkTriangle.png" "$here/mark-triangle.svg"
rsvg-convert -w 128 -h 128 -o "$out/MarkSquare.png" "$here/mark-square.svg"
rsvg-convert -w 128 -h 128 -o "$out/MarkStar.png" "$here/mark-star.svg"
rsvg-convert -w 128 -h 128 -o "$out/MarkSparkle.png" "$here/mark-sparkle.svg"
# The app icons, which Unity's player settings take from Assets/Art/Icons (not Resources); unity/Blobbity/Assets/Editor/AppIcons.cs applies them.
# The store listing's 512 px icon is for Google Play's console, so it goes in docs/brand.
# The icon art embeds splat.svg's path, so a changed splat must be pasted into it too.
splat=$(sed -n 's/.* d="\([^"]*\)".*/\1/p' "$here/splat.svg")
for f in app-icon.svg app-icon-foreground.svg; do
  grep -qF "$splat" "$here/$f" || { echo "art/$f does not hold art/splat.svg's path; paste the new path into it." >&2; exit 1; }
done
icons="$here/../unity/Blobbity/Assets/Art/Icons"
mkdir -p "$icons"
rsvg-convert -w 1024 -h 1024 -o "$icons/AppIcon.png" "$here/app-icon.svg"
rsvg-convert -w 432 -h 432 -o "$icons/AppIconBackground.png" "$here/app-icon-background.svg"
rsvg-convert -w 432 -h 432 -o "$icons/AppIconForeground.png" "$here/app-icon-foreground.svg"
rsvg-convert -w 512 -h 512 -o "$here/../docs/brand/play-store-icon.png" "$here/app-icon.svg"
# The wordmark: a sprite for the setup screen's title, and the logo package's transparent PNGs. art/wordmark.py builds the SVGs.
rsvg-convert -h 256 -o "$out/Wordmark.png" "$here/wordmark.svg"
logo="$here/../docs/brand/logo"
mkdir -p "$logo"
for v in wordmark wordmark-mono wordmark-reversed; do
  rsvg-convert -w 1600 -o "$logo/blobbity-$v.png" "$here/$v.svg"
  cp "$here/$v.svg" "$logo/blobbity-$v.svg"
done
# The mascot sheet, which art/mascot.py builds.
rsvg-convert -w 2240 -o "$here/../docs/brand/mascot-sheet.png" "$here/mascot-sheet.svg"
