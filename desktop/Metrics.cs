using System;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;

sealed class Metrics : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Memory {
        public uint size, load;
        public ulong total, free, page, freePage, virt, freeVirt, ext;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Rate {public uint gpu, memory;}
    [StructLayout(LayoutKind.Sequential)]
    struct Vram {public ulong total, free, used;}
    [StructLayout(LayoutKind.Explicit)]
    struct Value {
        [FieldOffset(0)] public uint status;
        [FieldOffset(8)] public double value;
    }
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref Memory m);
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("pdh.dll")] static extern uint PdhOpenQueryW(IntPtr path,IntPtr data,out IntPtr query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint PdhAddEnglishCounterW(IntPtr q,string path,IntPtr data,out IntPtr counter);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
    [DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr c,uint flags,IntPtr type,out Value val);
    [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr q);
    [DllImport("nvml.dll")] static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] static extern int nvmlShutdown();
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr device);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetTemperature(IntPtr device,uint kind,out uint degrees);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetUtilizationRates(IntPtr device,out Rate rates);
    [DllImport("nvml.dll")] static extern int nvmlDeviceGetMemoryInfo(IntPtr device,out Vram mem);
    IntPtr query, counter, device;
    long idle,total;
    bool nv;
    const double GiB=1073741824.0;
    public Metrics(){
        long k,u;
        GetSystemTimes(out idle,out k,out u); total=k+u;
        if(PdhOpenQueryW(IntPtr.Zero,IntPtr.Zero,out query)==0 &&
           PdhAddEnglishCounterW(query,@"\Processor Information(_Total)\% Processor Utility",IntPtr.Zero,out counter)==0)
            PdhCollectQueryData(query);
        try {
            nv=nvmlInit_v2()==0;
            if(nv && nvmlDeviceGetHandleByIndex_v2(0,out device)!=0)device=IntPtr.Zero;
        } catch(DllNotFoundException){} catch(EntryPointNotFoundException){}
    }
    static int Percent(double v){return Math.Max(0,Math.Min(100,(int)Math.Round(v)));}
    static int Package(){
        try {
            string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"SD2Sensors","package.txt");
            string[] parts=File.ReadAllText(path).Split(' ');
            long ticks; double temp;
            if(parts.Length==3 && long.TryParse(parts[0],out ticks) &&
               double.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out temp) &&
               temp>0 && temp<=125 && ticks>0 && Math.Abs(DateTime.UtcNow.Ticks-ticks)<=80000000)
                return (int)Math.Round(temp);
        } catch(IOException){} catch(UnauthorizedAccessException){}
        return -1;
    }
    public int[] Read(){
        int[] d={-1,Package(),-1,-1,-1,-1,-1,-1,-1,-1};
        long i,k,u; Value val;
        if(GetSystemTimes(out i,out k,out u)){
            long delta=k+u-total;
            if(delta>0)d[0]=Percent(100.0*(delta-i+idle)/delta);
            total=k+u; idle=i;
        }
        if(counter!=IntPtr.Zero && PdhCollectQueryData(query)==0 &&
           PdhGetFormattedCounterValue(counter,0x200,IntPtr.Zero,out val)==0 && val.status<=1)
            d[0]=Percent(val.value);
        Memory m=new Memory();m.size=(uint)Marshal.SizeOf(m);
        if(GlobalMemoryStatusEx(ref m)){
            d[4]=(int)m.load; d[6]=(int)Math.Round((m.total-m.free)*10/GiB);
            d[8]=(int)Math.Round(m.total/GiB);
        }
        if(device!=IntPtr.Zero){
            Rate r; uint t; Vram v;
            try {
                if(nvmlDeviceGetUtilizationRates(device,out r)==0)d[2]=(int)r.gpu;
                if(nvmlDeviceGetTemperature(device,0,out t)==0)d[3]=(int)t;
                if(nvmlDeviceGetMemoryInfo(device,out v)==0 && v.total>0){
                    d[5]=Percent(100.0*v.used/v.total);
                    d[7]=(int)Math.Round(v.used*10/GiB);
                    d[9]=(int)Math.Round(v.total/GiB);
                }
            } catch(EntryPointNotFoundException){device=IntPtr.Zero;}
        }
        return d;
    }
    public void Dispose(){
        if(query!=IntPtr.Zero)PdhCloseQuery(query);
        if(nv)nvmlShutdown();
    }
}
