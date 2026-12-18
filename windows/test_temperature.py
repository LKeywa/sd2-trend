import time
import unittest
from unittest.mock import patch

import server


class TemperatureTests(unittest.TestCase):
    def test_freshness(self):
        for age, value, expected in [
            (0, "28.0", 28),
            (7, "36.7", 37),
            (9, "31.0", None),
            (-10, "35", None),
            (1, "NA", None),
            (1, "NaN", None),
            (1, "-1", None),
            (1, "150", None),
        ]:
            ticks = 621355968000000000 + int((time.time() - age) * 1e7)
            with (
                self.subTest(age=age, value=value),
                patch.object(server, "sensor_path") as fake,
            ):
                fake.read_text.return_value = f"{ticks} {value} 9912"
                self.assertEqual(server.cpu_sensor(), expected)

    def test_missing_or_incomplete(self):
        with patch.object(server, "sensor_path") as fake:
            fake.read_text.return_value = "partial"
            self.assertIsNone(server.cpu_sensor())
            fake.read_text.side_effect = FileNotFoundError()
            self.assertIsNone(server.cpu_sensor())

    def test_independent_sensors(self):
        d = dict(
            cpu=27, cpu_temp=None, ram=56, gpu=41, gpu_temp=45, vram=29, vram_mib=3570
        )
        self.assertEqual(
            server.trend(d).split(",")[:7], ["C1", "27", "-1", "41", "45", "56", "29"]
        )
        d.update(cpu_temp=32, gpu_temp=None)
        self.assertEqual(
            server.trend(d).split(",")[:7], ["C1", "27", "32", "41", "-1", "56", "29"]
        )
