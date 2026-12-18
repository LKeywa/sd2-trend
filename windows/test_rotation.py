import json
import unittest

from rotation import Rotation


class TestRotation(unittest.TestCase):
    def setUp(self):
        self.r = Rotation()
        self.d = dict(cpu=7, ram=68, gpu=2, cpu_temp=36, gpu_temp=41)

    def frame(self, i, enabled=True):
        mode, raw = self.r.next_frame(self.d, enabled, i * 3)
        obj = json.loads(raw)
        return (
            mode,
            obj["cpu"]["load"]["value"],
            obj["ram"]["used"],
            obj["vol"][0]["vol"],
        )

    def test_cycle(self):
        self.assertEqual(
            [self.frame(i) for i in range(12)],
            ([("usage", 7, 68, 2)] * 4 + [("temperature", 36, 0, 41)] * 2) * 2,
        )

    def test_fallback(self):
        for k, v in [("cpu_temp", None), ("gpu_temp", 0), ("cpu_temp", 101)]:
            self.d[k] = v
            for i in range(9):
                self.assertEqual(self.frame(i), ("usage", 7, 68, 2))
            self.d[k] = 45

    def test_restart(self):
        for i in range(5):
            self.frame(i)
        self.assertEqual(self.frame(10)[0], "usage")
        for i in range(11, 15):
            self.frame(i)
        self.assertEqual(self.frame(15, False)[0], "usage")
        self.assertEqual(self.frame(16)[0], "usage")
