### SD2 Trend 4.2.0 · USB 配网版

**[下载 ESP8266 固件](https://github.com/LKeywa/sd2-trend/releases/download/v4.2.0/SD2-Trend-4.2.0-ESP8266-4MB.bin)**　·　**[下载 Windows x64 上位机](https://github.com/LKeywa/sd2-trend/releases/download/v4.2.0/SD2-Trend-4.2.0-Windows-x64.zip)**　·　[备份和恢复](https://github.com/LKeywa/sd2-trend/blob/v4.2.0/docs/flash.md)

![SD2 Trend C4 系列实拍](https://raw.githubusercontent.com/LKeywa/sd2-trend/v4.2.0/docs/sd2-live.png)

*实拍为 C4 系列原型机，4.2 使用同屏布局和新字形。*

1. 确认设备为兼容引脚的 ESP8266EX、4 MB Flash、ST7789 240×240。先备份，刷机将替换原厂程序。
2. BIN 写入 **0x00000**，选择 DIO、40 MHz、4 MB。关闭刷机工具。
3. 解压 Windows ZIP，启动 **SD2Trend.exe**，选择电脑局域网 IPv4，点击“启动服务”。
4. 接 USB 数据线，选择 COM 口，写入 2.4 GHz Wi-Fi 和电脑 IP。下次更换网络无需重刷。

每秒更新 CPU、GPU、内存、显存与温度。上位机需要 .NET Framework 4.8，无需 Python。CPU 温度需另装[可选传感器组件](https://github.com/LKeywa/sd2-trend/blob/v4.2.0/docs/sensors.md)。显卡指标依赖 NVIDIA 驱动。只在可信局域网使用。

**验证范围**　固件构建、配置解析、Windows x64 程序自检与回环 HTTP 测试通过。新版未完成实机 USB 配网和断电重连测试。程序未签名，下载后可用 SHA256SUMS.txt 校验。
