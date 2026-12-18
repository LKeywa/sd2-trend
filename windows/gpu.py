"""Read RTX metrics using the installed NVIDIA driver, without spawning a process per sample."""

import atexit
import ctypes as c
import os


class Rates(c.Structure):
    _fields_ = [("gpu", c.c_uint), ("memory", c.c_uint)]


class Memory(c.Structure):
    _fields_ = [(key, c.c_ulonglong) for key in ("total", "free", "used")]


lib = None


def metrics():
    global lib
    if lib is None:
        driver = c.WinDLL(
            os.path.join(os.environ["SystemRoot"], "System32", "nvml.dll")
        )
        if driver.nvmlInit_v2():
            raise OSError("NVML unavailable")
        lib = driver
        atexit.register(lib.nvmlShutdown)
    device = c.c_void_p()
    if lib.nvmlDeviceGetHandleByIndex_v2(0, c.byref(device)):
        raise OSError("GPU unavailable")
    temp, rates, mem = c.c_uint(), Rates(), Memory()
    d = {}
    if not lib.nvmlDeviceGetUtilizationRates(device, c.byref(rates)):
        d["gpu"] = rates.gpu
    if not lib.nvmlDeviceGetTemperature(device, 0, c.byref(temp)):
        d["gpu_temp"] = temp.value
    if not lib.nvmlDeviceGetMemoryInfo(device, c.byref(mem)) and mem.total:
        d["vram"] = round(mem.used * 100 / mem.total)
        d["vram_mib"] = mem.used // 1048576
        d["vram_total_gb"] = round(mem.total / 2**30)
    return d
