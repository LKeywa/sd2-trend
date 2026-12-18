"""Local settings. The example addresses are reserved for an isolated home LAN."""

from configparser import ConfigParser
from ipaddress import IPv4Address
from pathlib import Path

root = Path(__file__).resolve().parent
cfg = ConfigParser()
path = root / "settings.ini"
cfg.read(path if path.exists() else root / "settings.example.ini", encoding="utf-8-sig")
ip = str(IPv4Address(cfg["network"]["computer"]))
tv = str(IPv4Address(cfg["network"]["display"]))
ram_gb = cfg.getint("capacity", "ram_gb")
vram_gb = cfg.getint("capacity", "vram_gb")
if ip == tv or ip == "0.0.0.0" or min(ram_gb, vram_gb) < 1:
    raise ValueError("Check addresses and capacities in settings.ini")
