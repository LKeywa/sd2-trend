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

按 [README](../README.md) 编译，确认本地配置无误。在同一终端执行。不要整片擦除。

```powershell
& $py -m esptool --chip esp8266 --port $port --baud 460800 write-flash --flash-mode dio --flash-size 4MB --flash-freq 40m 0x0 firmware\.pio\build\sd2\firmware.bin
```

等待写入校验成功再断电。启动约两分钟内顶部会出现校准色条。设备每秒访问一次电脑；网络中断时会重试，数据过期后显示离线。设备没有配网页面，修改 Wi-Fi 需要重新编译和刷写。

`SD2_REUSE_WIFI` 默认关闭。仅当确认是原型机相同的 V2.0.7 布局时，才能选择从原有 Flash 配置区读取站点信息。这条路径限于两个各 32 字节的字段，固件各保留 31 字节。其他机型请使用本地配置。

## 恢复

恢复将覆盖整个 Flash。仅使用本机刷写前的完整备份，先核对设备身份、文件长度及 SHA-256。如果重新打开了终端，重新设置 `$py`、`$port` 和 `$backup`。

```powershell
if ((Get-Item $backup).Length -ne 4194304 -or (Get-FileHash $backup).Hash -ne (Get-Content "$backup.sha256" -First 1)) { throw "Backup mismatch" }
& $py -m esptool --chip esp8266 --port $port --baud 460800 write-flash 0x0 $backup
```

等待校验完成和重启。原型机已验证备份及 C4.1 写入，未演练完整原厂恢复。
