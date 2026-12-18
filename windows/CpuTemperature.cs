using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Diagnostics;
using LibreHardwareMonitor.Hardware;

// A separate, CPU-only reader. No network access, no hardware controls.
class CpuTemperature {
    static string dir = AppDomain.CurrentDomain.BaseDirectory;
    static string file = Path.Combine(dir, "package.txt");
    static readonly int pid = Process.GetCurrentProcess().Id;
    static void publish(string value) {
        string temp = file + ".tmp";
        File.WriteAllText(temp, DateTime.UtcNow.Ticks.ToString() + " " + value + " " +
            pid.ToString());
        if(File.Exists(file)) File.Replace(temp, file, null);
        else File.Move(temp, file);
    }
    static int Main(string[] args) {
        bool probe = args.Length==1 && args[0]=="--probe";
        var pc = new Computer { IsCpuEnabled = true };
        try {
            pc.Open();
            int misses=0;
            var clock=Stopwatch.StartNew();
            long next=0;
            for(;;) {
                float? reading=null;
                foreach(var hw in pc.Hardware) {
                    if(hw.HardwareType != HardwareType.Cpu) continue;
                    hw.Update();
                    foreach(var sensor in hw.Sensors) {
                        if(sensor.SensorType != SensorType.Temperature) continue;
                        if(probe) Console.WriteLine("{0} {1}",sensor.Name,sensor.Value);
                        if(sensor.Name=="CPU Package" && sensor.Value.HasValue &&
                           sensor.Value>0 && sensor.Value<=125) reading=sensor.Value;
                    }
                }
                if(probe)return reading.HasValue?0:2;
                publish(reading.HasValue? reading.Value.ToString("F1",CultureInfo.InvariantCulture):"NA");
                misses=reading.HasValue?0:misses+1;
                if(misses>=30)return 2;
                next+=1000;
                long now=clock.ElapsedMilliseconds;
                if(next<=now)next=now+1000;
                Thread.Sleep((int)(next-now));
            }
        } catch(Exception e) {
            if(probe)Console.Error.WriteLine(e.ToString());
            else File.WriteAllText(Path.Combine(dir,"error.txt"),DateTime.UtcNow.ToString("s")+" "+e.ToString());
            return 1;
        } finally {pc.Close();}
    }
}
