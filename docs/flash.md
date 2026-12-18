# SD2 刷写与恢复

仅适用于已确认接线的 4 MB ESP8266EX + ST7789 240 × 240 设备。需要能传数据的 USB 线和 CH340 串口。刷写前关闭占用该串口的程序。

| 屏幕信号 | ESP8266 GPIO |
| --- | --- |
| SCK | 14 |
| MOSI | 13 |
| DC | 0 |
| RST | 2 |
| BL | 5，低电平点亮 |
| CS | 常有效，无独立控制 |

固件先以 SPI MODE3 建立时钟，再硬复位屏幕。传输速率 10 MHz，RGB565 高字节在前。若引脚、分辨率或 Flash 容量不符，请先适配。

## 下载版快速刷写

从 [Releases](https://github.com/LKeywa/sd2-trend/releases/latest) 下载 BIN 和 Windows ZIP。请先用 esptool 或具备读取功能的工具备份整片 Flash。**写入固件并保存首次配置后，原厂程序和配置区均可能被覆盖。**

使用 [Espressif 官方 Flash Download Tools](https://www.espressif.com/en/support/download/other-tools) 时，选择 ESP8266、对应的 COM 口和下载模式。勾选一个 BIN 文件，地址填 `0x00000`，选择 DIO、40 MHz、4 MB（32 Mbit）。建议从 460800 波特率开始，连接不稳时降到 115200。不要整片擦除。写入完成后关闭工具，重新上电，再按 [README](../README.md) 使用 SD2Trend.exe 配网。

## 备份

在仓库根目录准备 Python 虚拟环境并安装 `esptool>=5,<6`。将示例端口改为设备管理器显示的实际端口。以下操作会让设备短暂重启。

```powershell
$py = '.\.venv\Scripts\python.exe'
$port = 'COM5'
& $py -m esptool --chip esp8266 --port $port flash-id
```

确认型号、MAC 及 4 MB 容量后再继续。把备份保存在仓库外，妥善保管，切勿公开。

```powershell
$backup = Join-Path $HOME ("sd2-" + (Get-Date -Format yyyyMMdd-HHmmss) + ".bin")
& $py -m esptool --chip esp8266 --port $port --baud 460800 read-flash 0 0x400000 $backup
if ($LASTEXITCODE -ne 0 -or (Get-Item $backup).Length -ne 4194304) { throw "Backup failed" }
(Get-FileHash $backup).Hash | Set-Content "$backup.sha256" -Encoding ascii
```

## 刷写

如果使用下载版，将 BIN 放在当前目录。在同一终端执行以下命令。自行编译时改用 firmware/.pio/build/sd2/firmware.bin。

```powershell
& $py -m esptool --chip esp8266 --port $port --baud 460800 write-flash --flash-mode dio --flash-size 4MB --flash-freq 40m 0x0 SD2-Trend-4.2.0-ESP8266-4MB.bin
```

等待写入校验成功再断电。首次使用会提示 USB SETUP。关闭占用串口的刷机工具，启动 Windows 上位机完成配网。设备每秒访问一次电脑，网络中断时会重试。修改 Wi-Fi 和电脑地址只需重连 USB，不用重刷。

## 恢复

恢复将覆盖整个 Flash。仅使用本机刷写前的完整备份，先核对设备身份、文件长度及 SHA-256。如果重新打开了终端，重新设置 `$py`、`$port` 和 `$backup`。

```powershell
if ((Get-Item $backup).Length -ne 4194304 -or (Get-FileHash $backup).Hash -ne (Get-Content "$backup.sha256" -First 1)) { throw "Backup mismatch" }
& $py -m esptool --chip esp8266 --port $port --baud 460800 write-flash 0x0 $backup
```

等待校验完成和重启。原型机已验证备份及 C4.1 写入，未演练完整原厂恢复。
