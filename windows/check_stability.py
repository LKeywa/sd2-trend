"""Observe real SD2 requests, without generating any synthetic traffic."""

import csv
import json
import os
import sys
import time
from pathlib import Path

import psutil
from settings import tv

root = Path(__file__).resolve().parent
package = Path(os.environ["ProgramFiles"]) / "SD2Sensors" / "package.txt"
duration = int(sys.argv[1]) if len(sys.argv) > 1 else 360
start = time.monotonic()
stamp = time.strftime("%Y%m%d-%H%M%S")
target = root / ("stability-" + stamp + ".csv")
last = None
count = errors = 0
with target.open("x", newline="", encoding="utf8") as f:
    writer = csv.writer(f)
    writer.writerow(
        [
            "time",
            "cpu_C",
            "gpu_C",
            "cpu_pct",
            "gpu_pct",
            "sensor_pid",
            "server_pid",
            "sensor_age",
            "sensor_MiB",
            "handles",
            "sensor_CPU_s",
            "server_MiB",
            "valid",
        ]
    )
    print(target, flush=True)
    while time.monotonic() - start < duration:
        try:
            rec = json.loads((root / "last.json").read_text())
            if rec.get("received_ns", rec["time"]) != last:
                d = rec["sample"]
                ticks, val, pid = package.read_text().split()
                age = time.time() - (int(ticks) - 621355968000000000) / 1e7
                sensor = psutil.Process(int(pid))
                srv = psutil.Process(int((root / "pid").read_text()))
                body = rec["response"].split(",")
                valid = (
                    rec["source"] == tv
                    and rec["mode"] == "trend"
                    and 0 <= age < 8
                    and all(
                        isinstance(d.get(k), int) and 0 < d[k] <= 125
                        for k in ("cpu_temp", "gpu_temp")
                    )
                    and [int(body[i]) for i in (2, 4)] == [d["cpu_temp"], d["gpu_temp"]]
                )
                writer.writerow(
                    [
                        rec["time"],
                        d.get("cpu_temp"),
                        d.get("gpu_temp"),
                        d["cpu"],
                        d["gpu"],
                        pid,
                        srv.pid,
                        round(age, 2),
                        round(sensor.memory_info().rss / 2**20, 2),
                        sensor.num_handles(),
                        round(sum(sensor.cpu_times()[:2]), 3),
                        round(srv.memory_info().rss / 2**20, 2),
                        int(valid),
                    ]
                )
                last = rec.get("received_ns", rec["time"])
                count += 1
                f.flush()
        except (ValueError, OSError, KeyError, IndexError, psutil.Error):
            errors += 1
        time.sleep(0.2)
print(
    "duration",
    round(time.monotonic() - start),
    "samples",
    count,
    "read errors",
    errors,
    flush=True,
)
