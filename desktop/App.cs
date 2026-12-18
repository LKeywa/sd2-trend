using System;
using System.IO;
using System.IO.Ports;
using System.Net;
using System.Net.NetworkInformation;
using System.Drawing;
using System.Linq;
using System.Globalization;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Reflection;

[assembly: AssemblyTitle("SD2 Trend")]
[assembly: AssemblyVersion("4.2.0.0")]
[assembly: AssemblyFileVersion("4.2.0.0")]

class App : Form {
    [DllImport("kernel32.dll")] static extern bool SetDefaultDllDirectories(uint flags);
    readonly Color bg=Color.FromArgb(13,22,35),muted=Color.FromArgb(173,193,213),
        mint=Color.FromArgb(67,228,193),orange=Color.FromArgb(255,175,98);
    readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SD2Trend","address.txt");
    readonly Metrics meter=new Metrics();
    readonly Timer timer=new Timer{Interval=1000};
    readonly ComboBox hosts=new ComboBox(),ports=new ComboBox();
    readonly TextBox ssid=new TextBox(),password=new TextBox{UseSystemPasswordChar=true};
    readonly CheckBox hostOnly=new CheckBox{Text="只改电脑 IP，保留设备上的 Wi-Fi",AutoSize=true};
    Label cpu,gpu,ram,vram,health,notice;
    Button start,send,reload;
    Link link;
    bool working;
    int[] data;
    T Place<T>(T control,int x,int y,int w,int h) where T:Control {
        control.SetBounds(x,y,w,h);Controls.Add(control);return control;
    }
    Label Txt(string text,int x,int y,int width,int height,float size,Color color){
        return Place(new Label{Text=text,ForeColor=color,Font=new Font("Microsoft YaHei UI",size,
            size>=12?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft},x,y,width,height);
    }
    Button Btn(string title,int x,int y,int w,Color color){
        Button b=Place(new Button{Text=title,BackColor=color,ForeColor=bg,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},x,y,w,34);
        b.FlatAppearance.BorderSize=0;return b;
    }
    public App(){
        Text="SD2 Trend 4.2";BackColor=bg;ForeColor=Color.White;
        Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);
        ClientSize=new Size(562,564);FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        Txt("SD2  /  TREND",24,12,320,42,19,Color.White);
        Txt("4.2     •     1 Hz",424,15,122,38,10,mint);
        cpu=Txt("",24,62,255,34,15,mint);gpu=Txt("",289,62,253,34,15,orange);
        ram=Txt("",24,99,255,28,11,Color.White);vram=Txt("",289,99,255,28,11,Color.White);
        Txt("01    电脑端服务",24,150,230,30,12,Color.White);
        Txt("选择与小电视同网段的 IPv4 地址",24,180,485,24,10,muted);
        hosts.DropDownStyle=ports.DropDownStyle=ComboBoxStyle.DropDownList;
        Place(hosts,24,212,258,32);
        reload=Btn("刷新",294,209,84,muted);start=Btn("启动服务",390,209,146,mint);
        health=Txt("",24,250,515,28,10,mint);
        Txt("02    USB 配网",24,293,250,32,12,Color.White);
        Place(ports,24,337,126,30);Place(hostOnly,169,336,365,30);
        Txt("Wi-Fi 名称 · 2.4 GHz",24,375,246,27,10,muted);
        Txt("Wi-Fi 密码",291,375,246,27,10,muted);
        Place(ssid,24,406,249,32);Place(password,291,406,245,32);
        send=Btn("保存并重启小电视",24,451,512,mint);
        notice=Txt("首次使用请接 USB 数据线，确认固件已刷好。配网后保持本程序运行。",24,491,514,61,10,muted);
        start.Click+=(s,e)=>{if(link==null)Start();else Stop();};
        reload.Click+=(s,e)=>RefreshLists();
        ports.DropDown+=(s,e)=>ScanPorts();
        hostOnly.CheckedChanged+=(s,e)=>{ssid.Enabled=password.Enabled=!hostOnly.Checked;};
        send.Click+=async(s,e)=>await Save();
        FormClosing+=(s,e)=>{if(working){e.Cancel=true;return;}timer.Stop();Stop();meter.Dispose();};
        timer.Tick+=(s,e)=>UpdateValues();
        Shown+=(s,e)=>{RefreshLists();UpdateValues();timer.Start();};
    }
    void ScanPorts(){
        string old=ports.Text;ports.Items.Clear();ports.Items.AddRange(SerialPort.GetPortNames());
        if(ports.Items.Contains(old))ports.SelectedItem=old;
        else if(ports.Items.Count==1)ports.SelectedIndex=0;
    }
    void RefreshLists(){
        ScanPorts();
        if(link!=null)return;
        string old=hosts.Text;
        try{if(old=="" && File.Exists(prefs))old=File.ReadAllText(prefs).Trim();}catch(IOException){}catch(UnauthorizedAccessException){}
        hosts.Items.Clear();
        foreach(var it in Link.Interfaces())hosts.Items.Add(it.Address.ToString());
        if(hosts.Items.Contains(old))hosts.SelectedItem=old;
        else if(hosts.Items.Count>0)hosts.SelectedIndex=0;
    }
    static string ShowValue(int v,string unit){return v<0?"--":v.ToString()+unit;}
    static string Capacity(int pct,int used,int total){
        return ShowValue(pct,"%")+"    "+(used<0?"--":(used/10.0).ToString("F1")+" / "+total+" GB");
    }
    void UpdateValues(){
        data=meter.Read();
        cpu.Text="CPU   "+ShowValue(data[0],"%")+"    "+ShowValue(data[1],"°C");
        gpu.Text="GPU   "+ShowValue(data[2],"%")+"    "+ShowValue(data[3],"°C");
        ram.Text="RAM   "+Capacity(data[4],data[6],data[8]);vram.Text="VRAM   "+Capacity(data[5],data[7],data[9]);
        if(link!=null) link.Packet=Packet(data);
        UpdateStatus();
    }
    static string Packet(int[] d){return "C1,"+String.Join(",",d);}
    void UpdateStatus(){
        health.Text=link==null?"服务未启动":link.ip+":8899    ·    "+
            (DateTime.UtcNow.Ticks-System.Threading.Interlocked.Read(ref link.LastSeen)<50000000?
             "设备在线  "+link.LastDevice:"等待设备连接");
    }
    void Start(){
        try{
            var addr=Link.Interfaces().FirstOrDefault(it=>it.Address.ToString()==hosts.Text);
            if(addr==null)throw new InvalidOperationException("未找到该局域网地址，请刷新。");
            link=new Link(addr.Address,addr.IPv4Mask,8899,Packet(data));
            hosts.Enabled=false;start.Text="停止服务";UpdateStatus();
            try{Directory.CreateDirectory(Path.GetDirectoryName(prefs));File.WriteAllText(prefs,hosts.Text);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }catch(Exception ex){MessageBox.Show("无法启动服务，请检查端口 8899 是否被占用。\n"+ex.Message,Text);}
    }
    void Stop(){
        if(link!=null)link.Dispose();
        link=null;hosts.Enabled=true;start.Text="启动服务";UpdateStatus();
    }
    async Task Save(){
        if(link==null){notice.Text="请先选择电脑 IP 并启动服务。";return;}
        if(ports.SelectedIndex<0){notice.Text="请选择小电视的 CH340 串口。";return;}
        try{
            string port=ports.Text;
            string cmd=Link.Command(link.ip.ToString(),ssid.Text,password.Text,hostOnly.Checked);
            working=true;start.Enabled=reload.Enabled=send.Enabled=ports.Enabled=hostOnly.Enabled=false;
            password.Clear();notice.Text="正在识别设备并保存设置，请勿拔线…";
            await Task.Run(()=>Link.Configure(port,cmd));
            notice.Text="已收到保存回执。等待小电视连接 Wi-Fi，若未上线，请检查密码、电脑地址和防火墙。";
        }catch(Exception ex){notice.Text=ex.Message;}
        finally{working=false;start.Enabled=reload.Enabled=send.Enabled=ports.Enabled=hostOnly.Enabled=true;}
    }
    [STAThread] static int Main(string[] args){
        SetDefaultDllDirectories(0x800);
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==1 && args[0]=="--self-test")return SelfTest();
        Application.Run(new App());return 0;
    }
    static int SelfTest(){
        try{
            if(Link.Command("192.168.1.2","中文","12345678",false)!="SD2:SET:E4B8ADE69687:3132333435363738:192.168.1.2")return 1;
            if(Link.Command("192.168.1.2","","",true)!="SD2:HOST:192.168.1.2")return 2;
            try { Link.Command("8.8.8.8","","",true);return 3; } catch(ArgumentException){}
            using(var m=new Metrics()){
                System.Threading.Thread.Sleep(1100);
                var d=m.Read(); if(d[0]<0||d[4]<0||d[8]<=0)return 4;
                using(var l=new Link(IPAddress.Loopback,IPAddress.Parse("255.0.0.0"),0,Packet(d)))
                using(var wc=new WebClient()){
                    wc.Proxy=null;
                    string url="http://127.0.0.1:"+l.Port;
                    if(wc.DownloadString(url+"/trend")!=Packet(d)||wc.DownloadString(url+"/test")!="ok")return 5;
                }
            }
            using(var ui=new App()){ui.UpdateValues();ui.meter.Dispose();}
            return 0;
        } catch{return 9;}
    }
}
