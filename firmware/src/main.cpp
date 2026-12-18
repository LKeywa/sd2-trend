#include <Arduino.h>
#include <ESP8266WiFi.h>
#include <ESP8266HTTPClient.h>
#include <ESP8266WebServer.h>
#include <SPI.h>
#include "fonts.h"
#include "provision.h"
static int totals[2]={-1,-1};

constexpr int DC=0,RST=2,BL=5,H=10;
constexpr uint32_t BG=0x000000,FG=0xffffff,MINT=0x30ffd0,ORANGE=0xffa030;
static uint16_t tile[240*H];
int topY;
int values[8]={-1,-1,-1,-1,-1,-1,-1,-1};
int8_t history[2][24];
uint32_t frames=0,good=0,lastOK=0;
ESP8266WebServer statusServer(80);
const char *state="WIFI";

void cmd(uint8_t op, const uint8_t* d=nullptr,int n=0){
 digitalWrite(DC,LOW);SPI.transfer(op);digitalWrite(DC,HIGH);
 for(int j=0;j<n;j++)SPI.transfer(d[j]);
}
void initLCD(){
 for(int p:{DC,RST,BL})pinMode(p,OUTPUT);
 analogWriteRange(255);analogWrite(BL,115);
 // This panel has no controllable CS. Establish the idle clock before the reset pulse.
 SPI.begin();SPI.beginTransaction(SPISettings(10000000,MSBFIRST,SPI_MODE3));
 digitalWrite(DC,HIGH);digitalWrite(RST,HIGH);delay(5);
 digitalWrite(RST,LOW);delay(20);digitalWrite(RST,HIGH);delay(150);
 auto reg=[](uint8_t op,std::initializer_list<uint8_t> args){cmd(op,args.begin(),args.size());};
 cmd(0x11);delay(120);cmd(0x13);reg(0x36,{8});
 reg(0xb6,{10,0x82});reg(0xb0,{0,0xc0});reg(0x3a,{0x55});delay(10);
 reg(0xb2,{12,12,0,0x33,0x33});reg(0xb7,{0x35});reg(0xbb,{0x28});
 reg(0xc0,{12});reg(0xc2,{1,255});reg(0xc3,{16});reg(0xc4,{32});
 reg(0xc6,{15});reg(0xd0,{0xa4,0xa1});
 reg(0xe0,{0xd0,0,2,7,10,0x28,0x32,0x44,0x42,6,14,18,20,23});
 reg(0xe1,{0xd0,0,2,7,10,0x28,0x31,0x54,0x47,14,28,23,27,30});
 cmd(0x21);reg(0x2a,{0,0,0,239});reg(0x2b,{0,0,1,63});
 delay(120);cmd(0x29);delay(120);cmd(0x21);reg(0x36,{0});
}
inline uint16_t rgb(uint32_t col){
 uint16_t v=((col>>8)&0xf800)|((col>>5)&0x7e0)|((col>>3)&31);
 return __builtin_bswap16(v); // High byte first, RAMCTRL 00 C0
}
inline uint32_t blend(uint32_t a,uint32_t b,int n){
 return ((((a&0xff00ff)*(256-n)+(b&0xff00ff)*n)>>8)&0xff00ff) |
        ((((a&0xff00)*(256-n)+(b&0xff00)*n)>>8)&0xff00);
}
inline void pixel(int x,int y,uint32_t col){
 if((unsigned)x<240 && (unsigned)(y-topY)<H)tile[(y-topY)*240+x]=rgb(col);
}
void box(int x,int y,int w,int h,uint32_t col){
 if(y+h<=topY||y>=topY+H)return;
 for(int r=max(y,topY);r<min(y+h,topY+H);r++)
   for(int u=x;u<x+w;u++)pixel(u,r,col);
}
void dot(int x,int y,int r,uint32_t col){
 for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)if(i*i+j*j<=r*r)pixel(x+i,y+j,col);
}
void label(const char* s,int x,int cy,int size,uint32_t col,bool right=false){
 if(cy+size<topY||cy-size>=topY+H)return;
 const Glyph* gs=g14;const uint8_t* ps=p14;
 #define FONT(n) case n: gs=g##n;ps=p##n;break;
 switch(size){FONT(16) FONT(17) FONT(19) FONT(23) FONT(28)}
 for(int pass=right?0:1;pass<2;pass++){
  for(const char* ch=s;*ch;ch++){
   const char *ptr=strchr(symbols,*ch);if(!ptr)continue;
   Glyph gl;memcpy_P(&gl,gs+(ptr-symbols),sizeof(gl));
   if(!pass){x-=gl.adv;continue;}
   int y=cy+(size*36+50)/100+gl.top;
   for(int j=max(0,topY-y);j<min((int)gl.h,topY+H-y);j++)
    for(int i=0;i<gl.w;i++){
     int v=pgm_read_byte(ps+gl.offset+j*gl.w+i);
     if(v>=48)pixel(x+i,y+j,v>=160?col:blend(BG,col,128));
    }
   x+=gl.adv;
  }
 }
}
void chart(int y,int id,uint32_t col){
 if(topY>y+78||topY+H<=y+29)return;
 for(int k=0;k<3;k++)box(13,y+40+17*k,215,1,0x21333c);
 if(!good){if(id==0)label(state,84,y+56,14,FG);return;}
 auto a=history[id];
 for(int j=1;j<24;j++){
  if(a[j-1]<0||a[j]<0)continue;
  int x0=13+(j-1)*214/23,x1=13+j*214/23;
  for(int x=x0;x<=x1;x++){
   int p=(a[j-1]*(x1-x)+a[j]*(x-x0))/(x1-x0);
   int h=y+75-p*43/100;
   for(int t=max(topY,h);t<min(topY+H,y+76);t++)pixel(x,t,blend(BG,col,10+2*(y+76-t)));
   box(x,h-1,1,3,col);
  }
 }
 if(a[23]>=0)dot(227,y+75-a[23]*43/100,3,col);
}
void pct(char* b,int value){
 if(value<0)strcpy(b,"--%");else sprintf(b,"%d%%",value);
}
void draw(){
 char buf[24];
 for(topY=0;topY<240;topY+=H){
  std::fill_n(tile,240*H,rgb(BG));
  if(!provisioned){
    label("SD2 TREND",42,45,28,MINT);
    label("USB SETUP",47,105,23,FG);
    label("WINDOWS APP",44,150,19,ORANGE);
    label("V4.2",96,207,19,FG);
  }else{
  for(int i=0;i<2;i++){
   int y=83*i,x=9+119*i;
   uint32_t col=i?ORANGE:MINT;
   label(i?"GPU":"CPU",9,y+22,19,col);
   pct(buf,values[i*2]);label(buf,129,y+22,28,FG,true);
   int temp=values[i*2+1];
   if(temp<0)strcpy(buf,"--");else sprintf(buf,"%d",temp);
   label(buf,200,y+22,23,FG,true);dot(206,y+15,4,FG);dot(206,y+15,2,BG);label("C",213,y+22,23,FG);
   chart(y,i,col);
   int p=values[i+4],used=values[i+6];
   label(i?"VRAM":"RAM",x,180,16,col);pct(buf,p);label(buf,x+104,180,19,FG,true);
   box(x,196,104,6,0x273448);if(p>0)box(x,196,(104*p+50)/100,6,col);
   if(used<0)strcpy(buf,"--");
   else if(totals[i]<1)snprintf(buf,sizeof(buf),"%d.%d GB",used/10,used%10);
   else if(totals[i]>99)snprintf(buf,sizeof(buf),"%d/%d GB",used/10,totals[i]);
   else snprintf(buf,sizeof(buf),"%d.%d / %d GB",used/10,used%10,totals[i]);
   label(buf,x,219,17,FG);
  }
  }
  uint8_t xs[]={0,0,0,239},ys[]={0,uint8_t(topY),0,uint8_t(topY+H-1)};
  cmd(0x2a,xs,4);cmd(0x2b,ys,4);cmd(0x2c);
  SPI.writeBytes((uint8_t*)tile,sizeof(tile));
  yield();
 }
 frames++;
}
bool fetch(){
 WiFiClient sock;HTTPClient h;
 h.setTimeout(1600);h.setReuse(false);
 if(!h.begin(sock,String("http://")+cfg.host+":8899/trend"))return false;
 int result=h.GET();String line;
 if(result==200&&h.getSize()>0&&h.getSize()<100)line=h.getString();
 h.end();
 int v[10]={};
 int count=sscanf(line.c_str(),"C1,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d",v,v+1,v+2,v+3,v+4,v+5,v+6,v+7,v+8,v+9);
 if(count!=8 && count!=10)return false;
 for(int i=0;i<count;i++)if(v[i]<-1||v[i]>(i>=6?99990:i==1||i==3?150:100))return false;
 totals[0]=v[8];totals[1]=v[9];
 memcpy(values,v,sizeof(values));
 for(int i=0;i<2;i++){memmove(history[i],history[i]+1,23);history[i][23]=v[i*2];}
 good++;lastOK=millis();state="LIVE";return true;
}
void setup(){
 Serial.setRxBufferSize(512);Serial.begin(115200);Serial.println("\nSD2 TREND C4.2");
 memset(history,-1,sizeof(history));
 loadSettings();initLCD();draw();
 WiFi.persistent(false);WiFi.mode(WIFI_STA);WiFi.setAutoReconnect(true);
 if(!provisioned){WiFi.mode(WIFI_OFF);return;}
 WiFi.begin(cfg.ssid,cfg.pass);
 statusServer.on("/",HTTP_GET,[](){
  char out[190];
  snprintf(out,sizeof(out),"SD2 Trend C4.2 %s frames=%u samples=%u age_ms=%lu heap=%u uptime=%lu interval_ms=1000",state,frames,good,millis()-lastOK,ESP.getFreeHeap(),millis()/1000);
  statusServer.send(200,"text/plain",out);
 });
 statusServer.begin();
}
void loop(){
 handleUsb();
 if(!provisioned){delay(5);return;}
 static uint32_t next=0,retry=15000;
 statusServer.handleClient();
 uint32_t now=millis();
 if((int32_t)(now-next)>=0){
  // Keep the cadence independent of the HTTP and display work. Skip missed slots.
  next+=1000;
  bool online=WiFi.status()==WL_CONNECTED;
  if(online&&fetch())draw();
  else if(!good||now-lastOK>9500){
    state=online?"PC OFFLINE":"WIFI";
    good=0;memset(history,-1,sizeof(history));std::fill_n(values,8,-1);draw();
  }
  if(!online&&(int32_t)(now-retry)>=0){WiFi.reconnect();retry=now+15000;}

  uint32_t done=millis();
  if(!online||!good)next=done+3000;
  else if((int32_t)(done-next)>=0)next=done+1000;
 }
 delay(5);
}
