// Run on a host with a C++11 compiler, outside firmware/src.
#include "src/settings.h"
#include <cassert>
#include <string>
#include <iostream>
Settings test;
bool parse(std::string s){return parseSettings(&s[0],test);}
int main(){
  assert(!validSettings(cfg));
  assert(!parse("SD2:HOST:192.168.1.2"));
  assert(parse("SD2:SET:E4B8ADE69687:3132333435363738:192.168.1.2"));
  assert(validSettings(test) && std::string(test.ssid)=="中文");
  assert(std::string(test.pass)=="12345678");
  cfg=test;provisioned=true;
  assert(parse("SD2:HOST:10.0.0.8") && validSettings(test));
  assert(std::string(test.host)=="10.0.0.8" && strcmp(test.pass,cfg.pass)==0);
  test.pass[0]^=1;assert(!validSettings(test));
  assert(parse("SD2:SET:41203A42:233A617C5C203132:172.31.9.10"));
  assert(std::string(test.ssid)=="A :B" && std::string(test.pass)=="#:a|\\ 12");
  assert(parse("SD2:SET:4142::192.168.0.2"));
  for(const char* ip:{"127.0.0.1","8.8.8.8","192.168.0.999","192.168.0.1:80","10.0.0.1/","172.32.1.1","10.1","10.0.01.1","0.0.0.0",""})
    assert(!parse(std::string("SD2:HOST:")+ip));
  assert(!parse("SD2:SET:0042::10.1.1.2"));
  assert(!parse("SD2:SET:414:41:10.1.1.2"));
  assert(!parse("SD2:SET:41:41:10.1.1.2"));
  assert(!parse("SD2:SET:"+std::string(66,'4')+"::10.0.0.2"));
  assert(parse("SD2:SET:"+std::string(64,'4')+":"+std::string(126,'3')+":192.168.100.100"));
  std::cout<<"USB provisioning checks passed\n";
}
