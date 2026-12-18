"""One-second Windows processor counter samples independent of SD2 polling."""

import ctypes as ct
import threading
import time

import psutil


class Value(ct.Structure):
    _fields_ = [("status", ct.c_ulong), ("value", ct.c_double)]


class Meter:
    def __init__(self):
        self.latest = None
        self.ready = threading.Event()
        threading.Thread(target=self.run, daemon=True).start()

    def run(self):
        pdh = ct.WinDLL("pdh.dll")
        query = ct.c_void_p()
        counter = ct.c_void_p()
        active = (
            pdh.PdhOpenQueryW(None, 0, ct.byref(query)) == 0
            and pdh.PdhAddEnglishCounterW(
                query,
                r"\Processor Information(_Total)\% Processor Utility",
                0,
                ct.byref(counter),
            )
            == 0
        )
        if active:
            pdh.PdhCollectQueryData(query)
        psutil.cpu_percent()
        while True:
            time.sleep(1)
            busy = round(psutil.cpu_percent())
            utility = None
            if active and pdh.PdhCollectQueryData(query) == 0:
                v = Value()
                if pdh.PdhGetFormattedCounterValue(
                    counter, 0x200, None, ct.byref(v)
                ) == 0 and v.status in (0, 1):
                    utility = max(0, min(100, round(v.value)))
            self.latest = (busy, utility)
            self.ready.set()

    def read(self):
        self.ready.wait(1.5)
        return self.latest or (round(psutil.cpu_percent()), None)
