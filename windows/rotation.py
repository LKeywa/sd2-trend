"""Select one SD2 frame per device poll. Never send missing temperatures."""

import json
import time


class Rotation:
    def __init__(self):
        self.reset()

    def reset(self):
        self.index = 0
        self.last = None

    def next_frame(self, sample, enabled, now=None):
        now = time.monotonic() if now is None else now
        temps = sample.get("cpu_temp"), sample.get("gpu_temp")
        valid = all(type(t) is int and 1 <= t <= 100 for t in temps)
        if not enabled or not valid or self.last is None or now - self.last > 8:
            self.reset()
        show_temp = self.index >= 4
        if enabled and valid:
            self.index = (self.index + 1) % 6
            self.last = now
        if show_temp:
            cpu, gpu = temps
            ram = 0
        else:
            cpu, ram, gpu = sample["cpu"], sample["ram"], sample.get("gpu", 0)
        payload = {
            "cpu": {"load": {"value": cpu}},
            "ram": {"used": ram, "free": 100 - ram},
            "vol": [{"vol": gpu}],
        }
        return ("temperature" if show_temp else "usage"), json.dumps(
            payload, separators=(",", ":")
        )
