#pragma once
#include <Arduino.h>
#include <EEPROM.h>
#include <ESP8266WiFi.h>

// SD2 Trend 4.2. Credentials are stored on this device, never returned by the UART.
#include "settings.h"
static void loadSettings() {
  EEPROM.begin(sizeof(Settings));
  EEPROM.get(0,cfg);
  provisioned=validSettings(cfg);
  if(!provisioned) memset(&cfg,0,sizeof(cfg));
}
static bool storeSettings(char *line) {
  Settings candidate{};
  if(!parseSettings(line,candidate))return false;
  EEPROM.put(0,candidate);
  return EEPROM.commit();
}
static uint32_t lastBanner=0;
static void handleUsb() {
  static char line[240];
  static size_t pos=0;
  static bool overflow=false;
  static uint32_t lastByte=0;
  if(millis()-lastBanner>=1000){
    lastBanner=millis();
    Serial.printf("SD2:TREND:4.2:%s\n",WiFi.status()==WL_CONNECTED ?
      WiFi.localIP().toString().c_str() : (provisioned?"WIFI":"NEW"));
  }
  while(Serial.available()){
    if(millis()-lastByte>5000){pos=0;overflow=false;}
    lastByte=millis();
    char ch=Serial.read();
    if(ch=='\r')continue;
    if(ch!='\n'){
      if(ch && pos<sizeof(line)-1) line[pos++]=ch;
      else overflow=true;
      continue;
    }
    line[pos]=0;
    bool ok=!overflow && storeSettings(line);
    memset(line,0,sizeof(line));pos=0;overflow=false;
    if(ok){
      Serial.println("SD2:SAVED");Serial.flush();delay(150);ESP.restart();
    } else Serial.println("SD2:ERROR");
  }
}
