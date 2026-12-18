# Windows 传感器

GPU 由 NVIDIA 驱动随附的 NVML 读取，默认使用设备 0。CPU 使用率优先读取 Windows 的 Processor Utility 计数器，缺失时回退到 psutil 的忙碌时间占比。

## 可选 CPU 封装温度

1. 安装官方签名的 [PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0)。这是内核驱动，只应在信任其来源且需要温度时安装。
2. 从 [LibreHardwareMonitor v0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/releases/tag/v0.9.6) 下载 `LibreHardwareMonitor.zip`（.NET Framework 版本），放到 `windows` 目录。无需解压。
3. 在当前用户的管理员 PowerShell 中进入仓库根目录，审核并运行 `.\windows\install-sensor.ps1`。该脚本依赖 Windows 的 .NET Framework 4.x 编译器、计划任务和 64 位 Windows。脚本检查 ZIP 和 C# 源文件的 SHA-256；不要在运行前改写源码换行符。
4. 在普通终端执行 `.\.venv\Scripts\python.exe windows\server.py --check`，检查 `cpu_temp`。仅识别名称为 CPU Package 的温度传感器，其他处理器可能需要适配。

安装脚本将 CPU 读取器放到 `C:\Program Files\SD2Sensors`，创建名为 `SD2 CPU Temperature` 的当前用户登录任务，以最高权限运行。它每秒更新本地文件 `package.txt`，不监听网络。温度缺失或超过 8 秒未更新时，显示屏温度栏显示两个短横线。连续 30 次无读数时采集器退出，计划任务配置了三次失败重试。

网络服务另用普通用户启动。需要自动运行时，可以在 `shell:startup` 中创建指向虚拟环境 `pythonw.exe` 的快捷方式，参数设为带引号的 `server.py` 绝对路径，起始位置设为 `windows` 目录。请勿将网络服务设为管理员运行。

## 排查和移除

- 检查任务计划程序的运行状态、`package.txt` 的更新时间和 `error.txt`（如有）。读取显卡失败时用 `nvidia-smi` 确认 NVIDIA 驱动状态。
- 安装脚本不会覆盖已有任务或非空安装目录。重装前先确认该任务和安装目录确实属于本项目。
- 不再使用时，停止并移除上述计划任务，删除专用 SD2Sensors 目录及自行创建的启动快捷方式。若其他软件依赖 PawnIO，请保留驱动。
