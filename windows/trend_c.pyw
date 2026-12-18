"""SD2 C preview. Read the monitor's last sample without polling the device."""

import json
import sys
import time
import tkinter as tk
from collections import deque
from pathlib import Path

from settings import ram_gb, vram_gb

source = Path(__file__).with_name("last.json")
win = tk.Tk()
win.resizable(False, False)
bg = "#07151c"
white = "#f5f9ff"
mint = "#36e4c5"
orange = "#ffa660"
view = tk.Canvas(win, highlightthickness=0, bg=bg)
view.pack()
scale = 1
history = deque(maxlen=24)
stamp = None


def text(x, y, s, sz, color=white, right=False):
    view.create_text(
        x * scale,
        y * scale,
        text=s,
        fill=color,
        anchor="e" if right else "w",
        font=("Arial", -sz * scale, "bold"),
    )


def line(x, y, x2, y2, col, w=1):
    view.create_line(
        x * scale,
        y * scale,
        x2 * scale,
        y2 * scale,
        fill=col,
        width=w * scale,
        capstyle="round",
    )


def unit(v, u):
    return ("—" if v is None else str(v)) + u


def draw():
    global stamp
    try:
        record = json.loads(source.read_text(encoding="utf8"))
        if time.time() - source.stat().st_mtime > 10:
            raise ValueError()
        data = record["sample"]
        if stamp != record.get("received_ns", record["time"]):
            history.append(data)
            stamp = record.get("received_ns", record["time"])
    except (OSError, KeyError, ValueError):
        data = {}
        history.clear()
        stamp = None
    win.title("SD2 · C   " + (record["time"][-8:] if stamp else "等待数据"))
    view.configure(width=240 * scale, height=240 * scale)
    view.delete("all")
    for y, key, color in [(0, "cpu", mint), (83, "gpu", orange)]:
        text(12, y + 21, key.upper(), 17, color)
        text(120, y + 20, unit(data.get(key), "%"), 26, white, True)
        text(227, y + 21, unit(data.get(key + "_temp"), "°C"), 21, color, True)
        for j in range(3):
            line(13, y + 40 + j * 17, 227, y + 40 + j * 17, "#21333c")
        points = []
        for i, item in enumerate(history):
            if item.get(key) is None:
                points = []
                continue
            points.append(
                (227 - (len(history) - 1 - i) * 214 / 23, y + 75 - item[key] * 0.43)
            )
        if len(points) > 1:
            coords = [v * scale for point in points for v in point]
            view.create_polygon(
                *coords,
                227 * scale,
                (y + 76) * scale,
                coords[0],
                (y + 76) * scale,
                fill="#103f3e" if key == "cpu" else "#433327",
            )
            view.create_line(*coords, fill=color, width=2 * scale, joinstyle="round")
        if points:
            x, h = points[-1]
            view.create_oval(
                (x - 3) * scale,
                (h - 3) * scale,
                (x + 3) * scale,
                (h + 3) * scale,
                fill=color,
                outline="",
            )
    for x, key, col, total in [
        (12, "ram", mint, ram_gb),
        (128, "vram", orange, vram_gb),
    ]:
        pct = data.get(key)
        text(x, 180, key.upper(), 14, col)
        text(x + 100, 180, unit(pct, "%"), 18, white, True)
        line(x + 3, 199, x + 96, 199, "#273448", 6)
        if pct:
            line(x + 3, 199, x + 3 + 93 * pct / 100, 199, col, 6)
        used = "—"
        if pct is not None:
            value = (
                data["vram_mib"] / 1024
                if key == "vram" and "vram_mib" in data
                else pct * total / 100
            )
            used = f"{value:.1f}"
        text(x, 219, f"{used} / {total} GB", 15)


def toggle(event):
    global scale
    scale = 3 - scale
    draw()


def tick():
    draw()
    win.after(700, tick)


win.bind("<Double-Button-1>", toggle)
win.bind("<Escape>", lambda e: win.destroy())
if "--check" in sys.argv:
    win.withdraw()
    draw()
    assert view.cget("width") == "240" or int(view.cget("width")) == 240
    toggle(None)
    print(stamp, len(history), view.cget("width"))
    win.destroy()
else:
    tick()
    win.mainloop()
