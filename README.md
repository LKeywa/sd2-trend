# SD2 Trend

用 ESP8266 小电视看 Windows 电脑负载。240 × 240 屏幕每秒刷新 CPU、GPU 占用率和温度，底部同时显示内存与显存容量。两条曲线各保留最近 24 个样本。

**[下载最新固件和 Windows 上位机](https://github.com/LKeywa/sd2-trend/releases/latest)**　·　[刷机与恢复](docs/flash.md)　·　[可选 CPU 温度](docs/sensors.md)

![SD2 Trend 实机显示，旁边的手表作大小参照](docs/sd2-live.png)

*实拍为 C4 系列原型机。4.2 沿用同屏布局，使用 Lato 字形，增加 USB 配网。*

## 免编译使用

1. **核对硬件并备份。** 适配 ESP8266EX、4 MB Flash、ST7789 240×240、CH340。不同厂商的 SD2 引脚可能不同。请阅读[引脚和备份说明](docs/flash.md)，刷机会替换原厂天气、相册与配置网页。
2. **刷入固件。** 从 Releases 下载 `SD2-Trend-4.2.0-ESP8266-4MB.bin` 和 `SD2-Trend-4.2.0-Windows-x64.zip`。将 BIN 写到 `0x00000`，选择 DIO、40 MHz、4 MB。关闭刷机工具释放串口，等待屏幕显示 `USB SETUP`。
3. **启动 Windows 上位机。** 完整解压 ZIP，双击 `SD2Trend.exe`。选择电脑在家庭局域网内的 IPv4 地址，点击“启动服务”。Windows 10/11 x64 需有 .NET Framework 4.8。无需 Python，不要与旧版 server.py 同时占用 8899。
4. **通过 USB 配网。** 用数据线连接设备，选择 CH340 对应的 COM 口，填写 2.4 GHz Wi-Fi 名称和密码，点击“保存并重启小电视”。只有收到 4.2 设备标识才会发送设置。保存成功不代表 Wi-Fi 已连接，请等待“设备在线”。
5. **日常使用。** 上位机保持运行，可最小化。小电视可改用独立 USB 供电。重开上位机后选择相同地址并启动服务。如果只换电脑 IP，先停止服务、刷新并选择新地址，再启动服务，连接 USB 并勾选“只改电脑 IP”。更换 Wi-Fi 时重新填写两项即可。

电脑通过以太网连接路由器也可以，只需与小电视在同一个可互访的 IPv4 子网中。支持 10.x、172.16–31.x 及 192.168.x 私网地址。建议在路由器中固定电脑地址。上位机仅绑定选择的地址，在 TCP 8899 提供明文只读指标，允许同子网客户端读取，请限于可信网络，不做公网映射。首次防火墙提示请仅考虑可信专用网络。

## 数据来源

| 项目 | 读取方式 |
| --- | --- |
| CPU 占用率 | Windows PDH Processor Utility，缺失时回退到系统忙碌时间 |
| CPU 温度 | 可选 LibreHardwareMonitor + PawnIO，读取 CPU Package |
| GPU 温度、占用率和显存 | 第一块 NVIDIA GPU 的 NVML |
| 内存 | Windows 系统内存统计 |

没有 CPU 温度组件时显示 `--`。其他指标照常刷新。上位机保存上一次选择的电脑地址，不在电脑配置文件中保存 Wi-Fi 密码。设备 Flash 内含网络配置，切勿公开配网后的备份。USB 配网没有加密，请使用自己的设备和可信电脑。

## 故障排查

| 现象 | 检查 |
| --- | --- |
| 没有 COM 口 | 换可传文件的线，检查设备管理器中的 CH340 及驱动，点击刷新 |
| 未识别到设备 | 关闭串口监视器和刷机工具，确认固件为 4.2。旧版 C4.1 不支持 USB 配网 |
| WIFI | 核对 SSID、密码和 2.4 GHz 网络。名称最多 32 个 UTF-8 字节，密码为 8–63 字节或开放网络留空 |
| PC OFFLINE | 确认电脑 IP、TCP 8899、防火墙和访客网络隔离。浏览器访问 `http://电脑IP:8899/test` 应返回 ok |
| CPU 温度为空 | 见[温度组件说明](docs/sensors.md)。GPU 指标为空时检查 NVIDIA 驱动及 nvidia-smi |

## 开发与验证

- [从源码编译、协议和测试](docs/build.md)
- [硬件引脚、备份与刷机](docs/flash.md)
- [固件依赖和许可信息](docs/third-party.md)

原型使用 Intel Core i5-10400F、RTX 3060 和 Windows 11。原型版已完成实机显示和一秒刷新验证。4.2 已通过编译、固件配置解析测试及上位机本地自检，尚未在实体设备上完整验证 USB 配网和断电重连。

硬件参考：[SD2 立创项目](https://oshwhub.com/q21182889/sd2)、[SmallDesktopDisplay](https://github.com/chuxin520922/SmallDesktopDisplay)、[TinyTV](https://github.com/y-not-u/TinyTV)。
