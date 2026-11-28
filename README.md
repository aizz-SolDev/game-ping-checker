# Ping Checker by Aizztea

Ultra-lightweight portable Windows tool (~20 KB) to monitor real-time game server latency, public IP, ISP provider, and live network bandwidth without installing any dependencies.

## Features
- **Real-Time Parallel Ping (~1s refresh):** Measures all targets concurrently without UI lag.
- **Public IP & ISP Auto-Detection:** Automatically identifies your Public IP and ISP (MyRepublic, Telkom Indihome, Biznet, First Media, XL Axiata, etc.), with instant auto-refresh on WiFi/LAN switch plus a manual **Refresh / Reset IP** button.
- **Live Bandwidth Monitor:** Displays real-time Download & Upload speed (`KB/s` / `MB/s`).
- **Calibrated Game & Web Targets:**
  - **Genshin Impact (Asia / Tokyo)** — Alibaba Cloud Tokyo cluster (`8.216.10.x`)
  - **eFootball (Steam)** — Hybrid diagnosis using Konami SG & JP relays + Tokyo routing threshold
  - **Valorant (Singapore AP)** — AWS Singapore (`ap-southeast-1`)
  - **Mobile Legends (Indonesia Server)** — Indonesian low-latency routing
  - **Roblox (SEA Edge & Game Servers)** — Roblox SEA edge
  - **Web Browsing Quality** — Cloudflare (`1.1.1.1`) & Google (`8.8.8.8`)

## Requirements
- Windows 10 / 11 (uses built-in .NET Framework 4.0 — zero external dependencies).

## Build from Source
```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /win32icon:appicon.ico /out:GamePingChecker.exe GamePingChecker.cs
```

## License
© 2026 aizztea. All rights reserved.
