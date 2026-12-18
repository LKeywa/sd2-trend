using System;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;

sealed class Link : IDisposable {
    public readonly IPAddress ip;
    readonly IPAddress mask;
    readonly TcpListener listener;
    volatile bool stopped;
    public volatile string Packet;
    public volatile string LastDevice="";
    public long LastSeen;
    public static bool Local(IPAddress addr){
        if(addr==null || addr.AddressFamily!=AddressFamily.InterNetwork)return false;
        byte[] a=addr.GetAddressBytes();
        return a[0]==10 || (a[0]==192 && a[1]==168) || (a[0]==172 && a[1]>=16 && a[1]<32);
    }
    public static IEnumerable<UnicastIPAddressInformation> Interfaces(){
        foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces()){
            if(adapter.OperationalStatus!=OperationalStatus.Up)continue;
            foreach(var entry in adapter.GetIPProperties().UnicastAddresses)
                if(Local(entry.Address) && entry.IPv4Mask!=null)yield return entry;
        }
    }
    public Link(IPAddress host,IPAddress netmask,int port,string packet){
        ip=host;mask=netmask;Packet=packet;
        listener=new TcpListener(host,port);
        listener.ExclusiveAddressUse=true;
        listener.Start(8);
        new Thread(Serve){IsBackground=true}.Start();
    }
    public int Port {get{return ((IPEndPoint)listener.LocalEndpoint).Port;}}
    bool Allowed(IPAddress remote){
        if(remote.Equals(ip))return true;
        if(!Local(remote))return false;
        byte[] r=remote.GetAddressBytes(), own=ip.GetAddressBytes(), m=mask.GetAddressBytes();
        for(int j=0;j<4;j++)if((r[j]&m[j])!=(own[j]&m[j]))return false;
        return true;
    }
    void Serve(){
        while(!stopped){
            try {
                using(TcpClient c=listener.AcceptTcpClient()){
                    IPAddress peer=((IPEndPoint)c.Client.RemoteEndPoint).Address;
                    if(!Allowed(peer))continue;
                    c.ReceiveTimeout=1000;c.SendTimeout=1000;
                    using(var s=c.GetStream()){
                        byte[] data=new byte[2048];int n=0;
                        var watch=Stopwatch.StartNew();
                        string req="";
                        while(n<data.Length && watch.ElapsedMilliseconds<1200){
                            int got=s.Read(data,n,data.Length-n);
                            if(got<=0)break;
                            n+=got;
                            req=Encoding.ASCII.GetString(data,0,n);
                            if(req.Contains("\r\n\r\n"))break;
                        }
                        bool trend=req.StartsWith("GET /trend HTTP/",StringComparison.Ordinal);
                        bool ok=trend || req.StartsWith("GET /test HTTP/",StringComparison.Ordinal);
                        string body=trend?Packet:ok?"ok":"Not Found";
                        byte[] reply=Encoding.ASCII.GetBytes("HTTP/1.0 "+(ok?"200 OK":"404 Not Found")+
                           "\r\nContent-Type: text/plain\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+
                           body.Length+"\r\n\r\n"+body);
                        s.Write(reply,0,reply.Length);
                        if(trend && !peer.Equals(ip)){
                            LastDevice=peer.ToString();Interlocked.Exchange(ref LastSeen,DateTime.UtcNow.Ticks);
                        }
                    }
                }
            } catch(IOException){} catch(SocketException){} catch(ObjectDisposedException){return;}
              catch(InvalidOperationException){if(stopped)return;throw;}
        }
    }
    public void Dispose(){stopped=true;listener.Stop();}
    static string Hex(byte[] bytes){return BitConverter.ToString(bytes).Replace("-","");}
    public static string Command(string host,string ssid,string pass,bool hostOnly){
        IPAddress addr;
        if(!IPAddress.TryParse(host,out addr)||!Local(addr)||host!=addr.ToString())
            throw new ArgumentException("请选用电脑的局域网 IPv4 地址。");
        if(hostOnly)return "SD2:HOST:"+host;
        byte[] a=Encoding.UTF8.GetBytes(ssid),b=Encoding.UTF8.GetBytes(pass);
        if(a.Length<1||a.Length>32||ssid.Contains("\0"))throw new ArgumentException("Wi-Fi 名称须为 1 至 32 个 UTF-8 字节。");
        if((b.Length>0 && b.Length<8)||b.Length>63||pass.Contains("\0"))
            throw new ArgumentException("Wi-Fi 密码为 8 至 63 个字节，开放网络留空。");
        return "SD2:SET:"+Hex(a)+":"+Hex(b)+":"+host;
    }
    public static void Configure(string port,string command){
        using(var s=new SerialPort(port,115200)){
            s.DtrEnable=false;s.RtsEnable=false;s.ReadTimeout=500;s.WriteTimeout=2000;
            s.Open();s.DiscardInBuffer();
            var w=Stopwatch.StartNew();bool sent=false;
            while(w.ElapsedMilliseconds<14000){
                string line;
                try{line=s.ReadLine().Trim();}catch(TimeoutException){continue;}
                if(!sent && line.StartsWith("SD2:TREND:4.2:",StringComparison.Ordinal)){
                    s.WriteLine(command);sent=true;continue;
                }
                if(sent && line=="SD2:SAVED")return;
                if(sent && line=="SD2:ERROR")throw new IOException("设备拒绝配置，请检查参数。首次使用须填写 Wi-Fi。");
            }
            throw new TimeoutException(sent?"未收到保存回执，请查看小电视。":"未识别到 SD2 Trend 4.2，请核对固件、数据线和串口。");
        }
    }
}
