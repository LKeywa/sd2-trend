# 构建依赖与第三方声明

- ESP8266 Arduino Core 3.1.2，由 PlatformIO espressif8266 4.2.1 提供。参见[对应源码](https://github.com/esp8266/Arduino/tree/3.1.2)、[LGPL 2.1](https://github.com/esp8266/Arduino/blob/3.1.2/LICENSE) 和[组件声明](https://github.com/esp8266/Arduino/blob/3.1.2/README.md#license-and-credits)。使用者可按 [构建说明](build.md) 修改、重编和重新链接相应库。该固件只面向 Espressif ESP8266 设备。
- [Lato Bold](https://github.com/google/fonts/tree/main/ofl/lato)，Copyright (c) 2010-2014 by tyPoland Lukasz Dziedzic (team@latofonts.com) with Reserved Font Name "Lato"。按 [SIL Open Font License 1.1](../firmware/assets/OFL.txt) 使用。构建时生成有限字符的点阵数据。
- Windows 上位机使用系统 .NET Framework 和已安装的 NVIDIA NVML。发布包不包含显卡驱动、PawnIO 驱动或 LibreHardwareMonitor 二进制。可选 CPU 组件使用 [LibreHardwareMonitor 0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6) 和 [PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0)，各项目保留自己的许可。
