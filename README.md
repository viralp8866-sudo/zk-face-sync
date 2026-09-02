# ZK Face Data Sync Bridge (v0.3 Operator Edition)

[![Platform](https://img.shields.io/badge/Platform-Windows%207%20%2F%208%20%2F%2010%20%2F%2011%20%2F%20Server-blue.svg)](https://microsoft.com/windows)
[![Architecture](https://img.shields.io/badge/Architecture-x86%20%7C%20x64-orange.svg)]()
[![SDK](https://img.shields.io/badge/SDK-ZKEMKeeper%20(ActiveX%2FCOM)-green.svg)]()
[![License](https://img.shields.io/badge/License-MIT-purple.svg)](LICENSE)

An operator-focused Windows synchronization utility designed to bridge employee biodata and **biometric FACE templates** directly between two standalone ZKTeco terminals (e.g., **Easy Time Pro Master** $\leftrightarrow$ **Easy Cafeteria Slaves**).

---

## 📌 Problem & Purpose

Organizations running independent biometric software ecosystems (such as an HR attendance system like *Easy Time Pro* and a food service system like *Easy Cafeteria*) maintain disjoint databases.

Rather than trying to sync vendor databases with complex schemas, **the biometric device itself serves as the authoritative source of truth**.

```
SOURCE ZKTeco Terminal (Easy Time Pro Master)
   │
   ▼ [Connect & Fast Bulk Read Biometric Faces]
ZK Face Data Sync Bridge v0.3
   │
   ▼ [Cross-Device Comparison & Operator Selective Upload]
TARGET ZKTeco Terminal (Easy Cafeteria Slave)
   │
   ▼ [Live Read-Back Verification]
✔ 100% VERIFIED ON TARGET TERMINAL
```

---

## ✨ Features in v0.3 (Operator Suite)

1. **🔍 Post-Upload Live Verification (Double-Check Confirmation)**:
   - Immediately after uploading selected users to the target cafeteria machine, the tool performs a read-back verification confirming that both the user and the biometric face template are active on the terminal.
   - Highlights verified employees with a soft green badge: **`✔ 100% VERIFIED`**.

2. **📊 1-Click Excel / CSV Audit Export**:
   - Added **`[📥 Export to Excel/CSV]`** button on the toolbar.
   - Exports the comparison or sync audit report directly into an Excel-ready `.csv` spreadsheet with one click.

3. **🎯 Preset Target Machine Dropdown**:
   - Save multiple cafeteria terminals in `config.json` (e.g., *Cafeteria Counter 1*, *Cafeteria Counter 2*, *Canteen Kiosk*).
   - Easily switch between target machines directly from the GUI dropdown without typing IP addresses.

4. **📈 Target Flash Storage & Memory Telemetry**:
   - Automatically queries `GetDeviceStatus` and displays the target machine's memory usage:
     `Target Memory: 746 / 1500 Faces (50% Used)`.
   - Protects operators against flash memory overflow errors.

5. **⚡ Hardware-Safe Fast Bulk Ingestion & Socket Pacing**:
   - Single-packet bulk ingestion (`SSR_GetDeviceData`) reads hundreds of templates in $< 1.5$ seconds.
   - 1ms CPU socket pacing guarantees zero risk of device lockouts or dropped attendance punches.

---

## 📂 Project Structure

```text
├── ZKFaceSync.exe         # Standalone GUI & CLI Executable (x86 - Recommended)
├── ZKFaceSync_x64.exe     # Standalone Executable (x64)
├── ZKFaceProbe.exe        # Read-Only Diagnostic Test Utility (x86)
├── ZKFaceProbe_x64.exe    # Read-Only Diagnostic Test Utility (x64)
├── ZKFaceProbe.cs         # Diagnostic Probe Source Code
├── probe_face.py          # Python Diagnostic Probe (Python 3.7+)
├── zk_face_sync.py        # Python Sync Bridge (Python 3.7+)
├── config.json            # Device & Sync Configuration File
├── build.bat              # 1-Click Compiler Script (.NET Framework csc.exe)
├── LICENSE                # MIT License
├── .gitignore             # Git ignore rules
├── logs/                  # Audit logs & dry run reports (ignored in git)
└── src/                   # C# Application Source Code
    ├── Models.cs          # Data models (UserRecord, SyncPlanItem, DeviceCapacityInfo)
    ├── ConfigManager.cs   # Preset Target JSON Configuration parser & writer
    ├── Logger.cs          # File & real-time UI logging engine
    ├── StateStore.cs      # Persistent local state tracker (sync_state.json)
    ├── ZKDevice.cs        # ZKEMKeeper COM wrapper with safe IDispatch late-binding
    ├── SyncEngine.cs      # Comparison logic, delta calculation, verification, & CSV export
    ├── GuiForm.cs         # Windows Forms GUI with presets, verification, & export
    └── Program.cs         # Application entry point supporting GUI & CLI
```

---

## ⚙️ Prerequisites & DLL Setup

The tool communicates using the native **ZK Standalone Protocol** on TCP port 4370 via the `zkemkeeper.dll` COM ActiveX Control.

### Registering ZKEMKeeper on Windows:
Open Command Prompt as **Administrator**:
```cmd
# For 32-bit (Standard):
regsvr32 C:\Windows\SysWOW64\zkemkeeper.dll

# Or from application directory:
regsvr32 zkemkeeper.dll
```

---

## 🚀 How to Run

### 1. GUI Mode (Interactive Operator Workflow)
Launch:
```cmd
ZKFaceSync.exe
```

1. Select **Source IP** and choose the **Target Terminal** from the preset dropdown.
2. Click **[Test Source]** and **[Test Target]** to check connectivity and live storage capacity.
3. Click **[▶ 1. Compare & Preview Devices]** to inspect both machines.
4. Watch employee names, IDs, and face statuses stream into the table in real-time.
5. Use the selection buttons (`Select Only New Users`, `Select Face Updates`, or individual checkboxes) to choose items.
6. Click **[⚡ 2. Upload Selected to Target]** to transfer the biometric faces.
7. Observe the post-upload verification step confirming **`✔ 100% VERIFIED`**.
8. Click **[📥 Export to Excel/CSV]** anytime to save a spreadsheet report.

### 2. CLI Mode (Headless / Scheduled Task)
```cmd
# Dry-run comparison & audit report generation
ZKFaceSync.exe --preview

# Single sync execution with live verification
ZKFaceSync.exe --sync

# Export dry-run comparison to CSV
ZKFaceSync.exe --preview --export-csv "C:\reports\sync_preview.csv"
```

---

## 🔧 Target Presets Configuration (`config.json`)

```json
{
  "source": {
    "name": "Master Time Pro",
    "ip": "10.205.37.19",
    "port": 4370,
    "password": 0
  },
  "target": {
    "name": "Cafeteria Counter 1",
    "ip": "10.205.37.20",
    "port": 4370,
    "password": 0
  },
  "targets": [
    {
      "id": "target_1",
      "name": "Cafeteria Counter 1",
      "ip": "10.205.37.20",
      "port": 4370,
      "password": 0,
      "enabled": true
    },
    {
      "id": "target_2",
      "name": "Cafeteria Counter 2",
      "ip": "10.205.37.21",
      "port": 4370,
      "password": 0,
      "enabled": false
    }
  ],
  "sync": {
    "face_only": true,
    "fingerprints": false,
    "attendance": false,
    "delete_target_users": false
  }
}
```

---

## 🔨 Build Instructions

No Visual Studio installation is required! The included `build.bat` script compiles all standalone binaries directly using Windows' built-in .NET Framework compiler:

```cmd
build.bat
```

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
