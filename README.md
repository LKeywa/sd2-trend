# SD2 Trend

把 ESP8266 桌面天气小电视改成 Windows 性能监视器。240 × 240 屏幕同时显示 CPU、GPU 使用率及温度、内存和显存占用。联网后每秒更新，曲线保留最近 24 个样本。

![SD2 Trend 界面设计示意](docs/preview.png)

*图为设计预览，数据为示例。C4.1 实机版使用黑底、白色大号温度数字，开机前两分钟顶部有校准色条。*

| 模块 | 实现 |
| --- | --- |
| Windows 服务 | Python、psutil、Windows PDH，普通用户运行 |
| CPU 温度 | LibreHardwareMonitor 0.9.6 + PawnIO 2.2.0，独立读取 CPU Package |
| NVIDIA 显卡 | 直接调用驱动的 NVML，使用第一块 GPU |
| 小电视 | Arduino / PlatformIO，ESP8266EX、4 MB Flash、ST7789 240 × 240 |
| 传输 | 小电视通过局域网请求电脑的 `GET /trend`，默认端口 8899 |

**刷机将替换原厂天气、相册和设置网页。请先阅读[接线核对、备份与恢复](docs/flash.md)。** 同名 SD2 可能使用不同引脚。仓库只提供源码和示例配置，不附带第三方安装包、可直接刷入的镜像或设备备份。

## 1. 准备电脑端

下列命令在 Windows 64 位 PowerShell 中运行，从仓库根目录开始。开发环境使用 Python 3.12，安装时包含 Tk。建议为电脑和设备设置 DHCP 地址保留。

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r windows\requirements.txt
Copy-Item windows\settings.example.ini windows\settings.ini
```

编辑 `windows/settings.ini`。`computer` 是电脑的局域网 IPv4，`display` 是小电视地址。按实际硬件填写内存和显存总量，单位为 GiB。下文的固件配置也要使用相同数值。

**CPU 温度可选。** 没安装传感器时温度显示 `--`，其他指标仍可用。需要读温度时，先看[传感器安装说明](docs/sensors.md)。

```powershell
.\.venv\Scripts\python.exe windows\server.py --check
.\.venv\Scripts\python.exe windows\server.py
```

前台服务按 Ctrl+C 停止。另开终端测试，替换为已配置的电脑地址。

```powershell
curl.exe --noproxy "*" http://192.168.1.20:8899/test
curl.exe --noproxy "*" http://192.168.1.20:8899/trend
```

第一条应返回 `ok`，第二条返回一行指标。可用 `.\.venv\Scripts\python.exe windows\panel.pyw` 单独查看本机读数。设备连接后运行 `windows/trend_c.pyw` 可预览最近的真实请求，双击切换显示大小。

该服务使用明文 HTTP，只接受配置中的电脑和小电视来源地址。请只在可信局域网使用，不要做公网端口转发。如需放行 Windows 防火墙，请将入站 TCP 8899 的来源限制为小电视地址。

## 2. 编译与刷写

完成[刷机前检查](docs/flash.md)后，在仓库根目录执行以下命令。

```powershell
.\.venv\Scripts\python.exe -m pip install platformio Pillow "esptool>=5,<6"
Copy-Item firmware\src\config.example.h firmware\src\config.h
```

编辑 `firmware/src/config.h`，填写电脑的 `SD2_URL`、内存和显存总量、2.4 GHz Wi-Fi 名称及密码。URL 应以 `/trend` 结尾。默认从本地配置编译，不会自动读取原厂凭据。**不要分享 config.h、编译后的 BIN 或完整 Flash 备份。**

```powershell
Push-Location firmware
..\.venv\Scripts\python.exe fonts.py
..\.venv\Scripts\pio.exe run -e sd2
Pop-Location
```

字形由本地 Arial Bold 生成。也可在运行 `fonts.py` 前用 `SD2_FONT` 环境变量指定本机有权使用的字体文件，注意检查字号和宽度。生成的字形表已排除在 Git 之外。

确认编译成功并核实备份后，按照[刷写步骤](docs/flash.md#刷写)上传。开机后访问小电视 IP 的根路径，`LIVE` 且 `samples` 递增表示已取到数据。`WIFI` 表示尚未联网，`PC OFFLINE` 表示未取得电脑数据。

## 3. 协议与验证

```text
C1,36,48,72,61,60,35,384,42
```

字段依次为协议标识、CPU 使用率、CPU 封装温度、GPU 使用率、GPU 温度、内存百分比、显存百分比、已用内存和已用显存。最后两项按 0.1 GiB 编码，示例为 38.4 和 4.2 GiB。缺失值用 -1 表示。`C1` 是协议标识，与固件版本号独立。

```powershell
Push-Location windows
..\.venv\Scripts\python.exe -m unittest -v
..\.venv\Scripts\python.exe check_stability.py 60
Pop-Location
```

稳定性脚本只观察真实的小电视请求，需先启动服务并让设备在线。查看输出 CSV 的 `valid`、时间间隔和进程号。原型机每秒版连续 63 个样本均取得两项温度，平均请求间隔约 1 秒。公开版已用示例配置编译并通过单元测试，配置模板未在其他硬件上验证。

## 兼容性与来源

- 验证平台为 Windows 11、Intel Core i5-10400F、GeForce RTX 3060 和 CH340 串口。AMD 显卡及其他屏幕控制器未验证。
- 保留的 `/all` 路由供部分原厂 V2.0.7 固件使用，VOL 栏映射 GPU 占用率。C4.1 使用 `/trend`，无需开启轮播。
- 硬件参考：[SD2 立创项目](https://oshwhub.com/q21182889/sd2)、[SmallDesktopDisplay](https://github.com/chuxin520922/SmallDesktopDisplay)、[TinyTV](https://github.com/y-not-u/TinyTV)。本项目针对实机调整了屏幕复位时序和 RGB565 传输顺序。
- 外部依赖保留各自许可证。项目未附带原厂固件、NVIDIA 驱动、LibreHardwareMonitor、PawnIO 或系统字体文件。
