import json
import os
import sys
import time
from http.server import BaseHTTPRequestHandler, HTTPServer
from pathlib import Path

import gpu
import psutil
from cpu_meter import Meter
from rotation import Rotation
from settings import ip, tv

root = Path(__file__).resolve().parent
meter = Meter()
sensor_path = Path(os.environ["ProgramFiles"]) / "SD2Sensors" / "package.txt"


def cpu_sensor():
    try:
        ticks, reading, pid = sensor_path.read_text(encoding="ascii").split()
        ts = (int(ticks) - 621355968000000000) / 10000000
        value = float(reading)
        if -1 <= time.time() - ts <= 8 and 0 < value <= 125:
            return round(value)
    except (OSError, ValueError, OverflowError):
        pass
    return None


def sample():
    busy, utility = meter.read()
    d = dict(
        cpu=utility if utility is not None else busy,
        cpu_busy=busy,
        cpu_utility=utility,
        ram=round(psutil.virtual_memory().percent),
        cpu_temp=cpu_sensor(),
    )
    try:
        d.update(gpu.metrics())
    except (OSError, AttributeError):
        pass
    return d


rotation = Rotation()


def trend(d):
    mem = psutil.virtual_memory()
    fields = (
        d["cpu"],
        d.get("cpu_temp"),
        d.get("gpu"),
        d.get("gpu_temp"),
        d["ram"],
        d.get("vram"),
        round((mem.total - mem.available) / 2**30 * 10),
        round(d["vram_mib"] / 1024 * 10) if "vram_mib" in d else None,
        round(mem.total / 2**30),
        d.get("vram_total_gb"),
    )
    return "C1," + ",".join(str(x if x is not None else -1) for x in fields)


class Monitor(HTTPServer):
    def verify_request(self, request, addr):
        request.settimeout(3)
        return addr[0] in (tv, ip)


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_GET(self):
        path = self.path.split("?")[0]
        if path == "/test":
            body = "ok"
        elif path in ("/all", "/trend"):
            d = sample()
            device = self.client_address[0] == tv
            enabled = (root / "rotate.on").exists()
            if path == "/trend":
                mode, body, enabled = "trend", trend(d), False
            else:
                mode, body = (rotation if device else Rotation()).next_frame(d, enabled)
        else:
            return self.send_error(404)
        self.send_response(200)
        self.send_header(
            "Content-Type", "application/json" if body.startswith("{") else "text/plain"
        )
        self.send_header("Access-Control-Allow-Origin", "http://" + tv)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body.encode("ascii"))
        if path in ("/all", "/trend") and device:
            tmp = root / "last.tmp"
            try:
                tmp.write_text(
                    json.dumps(
                        dict(
                            time=time.strftime("%F %T"),
                            received_ns=time.time_ns(),
                            source=tv,
                            sample=d,
                            mode=mode,
                            rotation=enabled,
                            response=body,
                        )
                    )
                )
                tmp.replace(root / "last.json")
            except OSError:
                pass


if __name__ == "__main__":
    psutil.cpu_percent()
    if "--check" in sys.argv:
        time.sleep(0.5)
        print(sample())
    else:
        for retry in range(60):
            try:
                server = Monitor((ip, 8899), Handler)
                break
            except OSError:
                time.sleep(2)
        else:
            sys.exit(1)
        with server:
            server.timeout = 1
            (root / "pid").write_text(str(os.getpid()))
            while not (root / "stop").exists():
                server.handle_request()
