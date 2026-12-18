import os
from pathlib import Path

from PIL import ImageFont

out = [
    "#pragma once",
    "#include <Arduino.h>",
    "struct Glyph{uint16_t offset;uint8_t w,h,adv;int8_t top;};",
]
chars = " 0123456789.-/%ABCFGILMNOPRSTUVWY"
out.append('static const char symbols[]="' + chars + '";')
for size in (14, 16, 17, 19, 23, 28):
    f = ImageFont.truetype(
        os.environ.get("SD2_FONT", "C:/Windows/Fonts/arialbd.ttf"), size
    )
    rows = []
    pixels = []
    for ch in chars:
        mask = f.getmask(ch, mode="L")
        x, y, r, b = f.getbbox(ch, anchor="ls")
        w, h = mask.size
        rows.append(
            "{%s}"
            % (",".join(map(str, [len(pixels), w, h, round(f.getlength(ch)), y])))
        )
        pixels += list(mask)
    out.append("static const Glyph g%d[] PROGMEM={%s};" % (size, ",".join(rows)))
    out.append(
        "static const uint8_t p%d[] PROGMEM={%s};" % (size, ",".join(map(str, pixels)))
    )
Path("src/fonts.h").write_text("\n".join(out))
