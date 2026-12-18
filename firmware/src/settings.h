#pragma once
#include <stdint.h>
#include <stddef.h>
#include <string.h>
struct Settings {
  uint32_t magic;
  char ssid[33], pass[65], host[16];
  uint32_t check;
};
static Settings cfg{};
static bool provisioned = false;
static const uint32_t magicV1 = 0x31543253;

static uint32_t checksum(const Settings &s) {
  uint32_t v=2166136261u;
  const uint8_t *p=reinterpret_cast<const uint8_t*>(&s);
  for (size_t i=0;i<offsetof(Settings,check);i++) v=(v^p[i])*16777619u;
  return v;
}
static bool privateIP(const char *addr) {
  unsigned p[4]={};
  for (int i=0;i<4;i++) {
    if(*addr<'0'||*addr>'9') return false;
    const char* start=addr;
    while(*addr>='0' && *addr<='9') {
      p[i]=10*p[i]+(*addr++-'0');
      if(p[i]>255 || (addr-start>1 && *start=='0'))return false;
    }
    if(i==3){if(*addr)return false;}
    else if(*addr++!='.')return false;
  }
  return p[0]==10 || (p[0]==172 && p[1]>=16 && p[1]<=31) ||
         (p[0]==192 && p[1]==168);
}
static bool validSettings(const Settings &s) {
  return s.magic==magicV1 && s.check==checksum(s) && !s.ssid[32] && s.ssid[0] &&
    !s.pass[64] && !s.host[15] && privateIP(s.host) &&
    (!s.pass[0] || strlen(s.pass)>=8);
}
static int hexDigit(char ch) {
  if(ch>='0'&&ch<='9') return ch-'0';
  if(ch>='A'&&ch<='F') return ch-'A'+10;
  if(ch>='a'&&ch<='f') return ch-'a'+10;
  return -1;
}
static bool decodeHex(const char *in,char *out,size_t cap) {
  size_t n=strlen(in);
  if(n%2 || n/2>=cap) return false;
  for(size_t j=0;j<n;j+=2){
    int a=hexDigit(in[j]), b=hexDigit(in[j+1]);
    if(a<0 || b<0 || !(a||b)) return false;
    out[j/2]=char(a*16+b);
  }
  out[n/2]=0;
  return true;
}
static bool parseSettings(char *line,Settings &candidate) {
  candidate=Settings{};
  if(!strncmp(line,"SD2:HOST:",9) && provisioned){
    candidate=cfg;
    line+=9;
  } else if(!strncmp(line,"SD2:SET:",8)) {
    char *name=line+8, *pw=strchr(name,':');
    if(!pw) return false;
    *pw++=0;
    char *host=strchr(pw,':');
    if(!host) return false;
    *host++=0;
    if(!decodeHex(name,candidate.ssid,sizeof(candidate.ssid)) ||
       !decodeHex(pw,candidate.pass,sizeof(candidate.pass))) return false;
    line=host;
  } else return false;
  if(strlen(line)>=sizeof(candidate.host)) return false;
  memset(candidate.host,0,sizeof(candidate.host));
  strcpy(candidate.host,line);
  candidate.magic=magicV1;
  candidate.check=checksum(candidate);
  if(!validSettings(candidate)) return false;
  return true;
}
