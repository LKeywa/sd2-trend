#pragma once
#define SD2_URL "http://192.168.1.20:8899/trend"
constexpr int RAM_GB = 64;
constexpr int VRAM_GB = 12;
// Default: use your own local settings. Do not commit config.h or a compiled image.
#define SD2_SSID "YOUR_WIFI_NAME"
#define SD2_PASSWORD "YOUR_WIFI_PASSWORD"
// Only on validated 4 MB SD2 V2.0.7 layouts, use the existing station fields instead.
// #define SD2_REUSE_WIFI
