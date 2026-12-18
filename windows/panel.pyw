"""Local comparison panel. No listener, no device configuration changes."""

import json
import sys
import time
import tkinter as tk
from datetime import datetime

from server import psutil, root, sample, tv

window = tk.Tk()
window.title("SD2 · 电脑采集")
window.resizable(False, False)
bg = "#0e1724"
window.configure(bg=bg)
canvas = tk.Canvas(window, width=392, height=430, bg=bg, highlightthickness=0)
canvas.pack()


def label(x, y, value, color="#eef6ff", size=11, anchor="w"):
    return canvas.create_text(
        x,
        y,
        text=value,
        anchor=anchor,
        fill=color,
        font=("Microsoft YaHei UI", size, "bold"),
    )


label(22, 29, "本机性能", size=15)
clock = label(369, 29, "", "#9bb1c7", 10, "e")
items = {}
for i, (key, title, color) in enumerate(
    [
        ("cpu", "CPU", "#5de2ef"),
        ("ram", "内存", "#ffd562"),
        ("gpu", "GPU", "#6de5aa"),
        ("vram", "显存", "#bca1ff"),
    ]
):
    y = 77 + i * 64
    label(22, y, title, color, 12)
    detail = label(232, y, "", "#b9cbdb", 10, "e")
    value = label(369, y, "", size=14, anchor="e")
    canvas.create_rectangle(22, y + 21, 370, y + 27, fill="#273545", outline="")
    bar = canvas.create_rectangle(22, y + 21, 22, y + 27, fill=color, outline="")
    items[key] = (value, detail, bar, y)
status = label(22, 331, "", "#bbcbdc", 9)
label(22, 352, "CPU 封装 · LibreHardwareMonitor    GPU · NVML", "#8ca5bc", 9)
flag = root / "rotate.on"
rotate = tk.BooleanVar(value=flag.exists())


def toggle():
    if rotate.get():
        flag.touch()
    else:
        flag.unlink(missing_ok=True)


checkbox = tk.Checkbutton(
    window,
    text="轮播温度",
    variable=rotate,
    command=toggle,
    bg=bg,
    fg="#eef6ff",
    activebackground=bg,
    activeforeground="#eef6ff",
    selectcolor="#273545",
    font=("Microsoft YaHei UI", 10),
)
canvas.create_window(18, 380, window=checkbox, anchor="w")
hint = label(128, 380, "", "#ffd562", 9)
label(22, 409, "RAM 为 0 时，CPU 和 VOL 分别读作处理器和显卡温度。", "#9bb1c7", 9)


def refresh():
    d = sample()
    rotate.set(flag.exists())
    ready = all(1 <= (d.get(k) or 0) <= 100 for k in ("cpu_temp", "gpu_temp"))
    msg = "约 12 秒占用率 / 6 秒温度" if ready else "温度不全，保持占用率"
    canvas.itemconfigure(hint, text=msg if rotate.get() else "当前仅显示占用率")
    canvas.itemconfigure(clock, text=datetime.now().strftime("%H:%M:%S"))
    for key, (value, detail, bar, y) in items.items():
        v = d.get(key)
        text = "—" if v is None else f"{v}%"
        if key == "ram":
            m = psutil.virtual_memory()
            note = f"{(m.total - m.available) / 2**30:.1f} / {m.total / 2**30:.1f} GiB"
        elif key == "vram":
            note = f"{d['vram_mib'] / 1024:.2f} GiB" if "vram_mib" in d else ""
        else:
            temp = d.get(key + "_temp")
            note = f"{temp} °C" if temp is not None else "温度不可用"
        canvas.itemconfigure(value, text=text)
        canvas.itemconfigure(detail, text=note)
        canvas.coords(bar, 22, y + 21, 22 + 3.48 * (v or 0), y + 27)
    note = "SD2  ·  暂无近期请求"
    try:
        p = root / "last.json"
        record = json.loads(p.read_text())
        if time.time() - p.stat().st_mtime < 10 and record["source"] == tv:
            mode = {"temperature": "温度 °C", "trend": "C 款同屏"}.get(
                record.get("mode"), "占用率 %"
            )
            if record.get("mode") == "trend":
                canvas.itemconfigure(hint, text="C 款同屏显示，无需轮播")
                checkbox.configure(state="disabled")
            else:
                checkbox.configure(state="normal")
            note = "SD2  ·  " + mode + "  ·  最近请求  " + record["time"][-8:]
    except (OSError, ValueError, KeyError):
        pass
    canvas.itemconfigure(status, text=note)
    window.after(1000, refresh)


if "--check" in sys.argv:
    window.withdraw()
    refresh()
    window.destroy()
else:
    psutil.cpu_percent()
    window.after(350, refresh)
    window.mainloop()
