# 4.2 构建和协议

以下命令从仓库根目录在 Windows PowerShell 中运行。

## Windows 程序

```powershell
.\desktop\build.ps1
```

使用 .NET Framework 自带的 64 位 C# 编译器，输出 `desktop\build\SD2Trend.exe`。构建脚本会运行 `--self-test`，核对中文串口编码、IP 校验、传感器读取、回环 HTTP 和窗口构造。自检不操作物理串口。

## 固件

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install platformio Pillow
Push-Location firmware
..\.venv\Scripts\python.exe fonts.py
..\.venv\Scripts\pio.exe run -e sd2
Pop-Location
```

输出 `firmware/.pio/build/sd2/firmware.bin`。默认字形来自仓库中的 Lato Bold。4.2 首次配网由桌面程序完成，不需要 config.h。Linux 或 WSL 有 g++ 时，可从仓库根目录单独验证固件的配置解析逻辑。

```sh
g++ -std=c++11 -Wall -Wextra firmware/verify.cpp -o /tmp/sd2-verify
/tmp/sd2-verify
```

## USB 配置

串口使用 115200 8N1，ASCII 行，LF 结尾。设备每秒输出 `SD2:TREND:4.2:` 加 NEW、WIFI 或设备 IPv4。上位机先等标识，随后发送以下命令之一。

- `SD2:SET:<SSID 的 UTF-8 十六进制>:<密码的 UTF-8 十六进制>:<电脑 IPv4>`
- `SD2:HOST:<电脑 IPv4>` 仅限首次配网成功后使用。

收到 `SD2:SAVED` 后板子重启，错误返回 `SD2:ERROR`。串口不打印密码。十六进制仅用于编码。配置写入 EEPROM，包含格式标记和校验值。

## HTTP 与兼容性

`GET /trend` 返回一行，示例为 `C1,36,48,72,61,60,35,384,42,64,12`。

依次为协议标识、CPU 百分比、CPU 温度、GPU 百分比、GPU 温度、RAM 百分比、VRAM 百分比、已用内存和显存（0.1 GiB）、总内存和总显存（GiB）。温度单位为摄氏度。-1 表示不可用。没有最后两项时只显示用量。访问小电视根路径可查看 LIVE、采样计数和运行时间。

## 旧版 Python 服务

旧版脚本仍可单独使用。不要同时启动两个 8899 服务。首次配网仍需使用 Windows 程序或上述串口协议。

```powershell
.\.venv\Scripts\python.exe -m pip install -r windows\requirements.txt
Copy-Item windows\settings.example.ini windows\settings.ini
# 修改 settings.ini 内的 computer、display 和容量
.\.venv\Scripts\python.exe windows\server.py --check
.\.venv\Scripts\python.exe windows\server.py
```

Python 服务只接受配置的电脑和设备地址。`windows/panel.pyw` 是本机预览，`windows/trend_c.pyw` 显示真实设备请求。`/all` 和轮播仅用于部分原厂固件。在 windows 目录使用虚拟环境执行 `python -m unittest -v`。`python check_stability.py 60` 仅用于 Python 服务和在线设备。
