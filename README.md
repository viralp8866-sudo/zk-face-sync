# ZK Face Data Sync Bridge (v0.2.1)

[![Platform](https://img.shields.io/badge/Platform-Windows%207%20%2F%208%20%2F%2010%20%2F%2011%20%2F%20Server-blue.svg)](https://microsoft.com/windows)
[![Architecture](https://img.shields.io/badge/Architecture-x86%20%7C%20x64-orange.svg)]()
[![SDK](https://img.shields.io/badge/SDK-ZKEMKeeper%20(ActiveX%2FCOM)-green.svg)]()
[![License](https://img.shields.io/badge/License-MIT-purple.svg)](LICENSE)

A reliable, lightweight Windows utility built to synchronize employee profiles and **biometric FACE templates** directly between two standalone ZKTeco terminals (e.g., **Easy Time Pro** $\leftrightarrow$ **Easy Cafeteria**).

---

## 📌 Problem & Purpose

Organizations running independent biometric software ecosystems (such as an HR attendance system like *Easy Time Pro* and a food service system like *Easy Cafeteria*) maintain disjoint databases.

Rather than trying to sync vendor databases with complex schemas, **the biometric device itself serves as the authoritative source of truth**.

```
SOURCE ZKTeco Terminal (Easy Time Pro Master)
   │
   ▼ [Connect & Read Employees + Biometric Face Templates]
ZK Face Data Sync Bridge
   │
   ▼ [Cross-Device Comparison & Selective Upload]
TARGET ZKTeco Terminal (Easy Cafeteria Slave)
```

---

## 🚀 Latest Updates (v0.2.1 - Safe Bulk Streaming & Protection)

- **⚡ Fast Bulk Ingestion (`SSR_GetDeviceData`)**:
  - Leverages native bulk table queries to load hundreds of face templates in **1 single read operation** rather than hundreds of sequential requests.
  - Reduces 787-employee scan time from ~45 seconds down to **$< 2$ seconds** on supported firmware.
- **🛡️ Embedded Hardware Protection & Socket Pacing**:
  - Paced 1ms thread yields during legacy reads to protect the device's ARM/MIPS embedded CPU and prevent TCP socket saturation (port 4370).
  - Guarantees the terminal will **never lock out the calling client** or drop punch transactions.
- **🔄 Non-Intrusive Terminal State**:
  - Terminals remain fully active and unlocked during scanning so employees can continue punching in/out normally.
- **✔ Selectable Upload (Checkboxes)**:
  - Check/uncheck individual employees or use 1-click batch tools:
    `[➕ Select Only New Users]`, `[🔄 Select Face Updates]`, `[✔ Select All Changes]`.
- **📄 Automatic Dry-Run Audit Reports**:
  - Every comparison automatically logs full itemized reports to `logs/dry_run_latest.log` and timestamped archives `logs/dry_run_YYYYMMDD_HHMMSS.log`.
- **📂 1-Click Logs Folder**:
  - Dedicated GUI button to open the `logs\` directory in Windows Explorer instantly.

---

## ✨ Features & Safety Guarantees

- **Biometric Face Templates Only**: Reads and writes actual biometric Face templates (NIR Face Index 50).
- **Strict Safety Rules**:
  - ❌ **DO NOT** transfer or modify fingerprints.
  - ❌ **DO NOT** transfer attendance transaction logs.
  - ❌ **DO NOT** modify or delete source users.
  - ❌ **DO NOT** automatically delete target users.
- **Deep Device Comparison**: Real-time cross-machine comparison categorized into:
  - `❌ NOT IN TARGET (NEW)`: User exists on Source, completely missing on Target.
  - `⚠ MISSING FACE`: User exists on Target, but has no face data enrolled.
  - `🔄 FACE CHANGED`: User exists on Target, but face template SHA-256 hash has changed.
  - `✔ MATCHED`: User profile and face template are already 100% identical.
- **Dual Interface**: Full Windows Forms GUI and headless CLI mode for Windows Task Scheduler automation.

---

## 📂 Project Structure

```text
├── ZKFaceSync.exe         # Standalone GUI & CLI Executable (x86 - Recommended)
├── ZKFaceSync_x64.exe     # Standalone Executable (x64)
├── ZKFaceProbe.exe        # Read-Only Diagnostic Test Utility (x86)
├── ZKFaceProbe_x64.exe    # Read-Only Diagnostic Test Utility (x64)
├── ZKFaceProbe.cs         # Diagnostic Probe Source Code
├── probe_face.py          # Python Diagnostic Probe (Python 3.7+)
├── zk_face_sync.py        # Complete Python Sync Bridge (Python 3.7+)
├── config.json            # Device & Sync Configuration File
├── build.bat              # 1-Click Compiler Script (.NET Framework csc.exe)
├── LICENSE                # MIT License
├── .gitignore             # Git ignore rules
├── logs/                  # Audit logs & dry run reports (ignored in git)
└── src/                   # C# Application Source Code
    ├── Models.cs          # Data models (UserRecord, SyncPlanItem, SyncSummary)
    ├── ConfigManager.cs   # JSON Configuration parser & writer
    ├── Logger.cs          # File & real-time UI logging engine
    ├── StateStore.cs      # Persistent local state tracker (sync_state.json)
    ├── ZKDevice.cs        # ZKEMKeeper COM wrapper with safe IDispatch late-binding
    ├── SyncEngine.cs      # Comparison logic, delta calculation, & batch execution
    ├── GuiForm.cs         # Windows Forms GUI with real-time grid & selection tools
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

### 1. GUI Mode (Interactive)
Launch:
```cmd
ZKFaceSync.exe
```

1. Enter **Source IP** (e.g. `10.205.37.19`) and **Target IP** (e.g. `10.205.37.20`).
2. Click **[Test Source]** and **[Test Target]** to confirm online status.
3. Click **[▶ 1. Compare & Preview Devices]** to inspect both machines.
4. Watch employee names, IDs, and face statuses stream into the table in real-time.
5. Use the selection buttons (`Select Only New Users`, `Select Face Updates`, or individual checkboxes) to choose items.
6. Click **[⚡ 2. Upload Selected to Target]** to transfer the biometric faces.
7. Click **[📂 Open Logs Folder]** to view the generated `dry_run_latest.log` audit report.

### 2. CLI Mode (Headless / Scheduled Task)
```cmd
# Dry-run comparison & audit report generation
ZKFaceSync.exe --preview

# Execute full upload of all changes
ZKFaceSync.exe --sync

# Override source/target IPs on the command line
ZKFaceSync.exe --source 10.205.37.19 --target 10.205.37.20 --sync
```

---

## 🔧 Configuration (`config.json`)

```json
{
  "source": {
    "ip": "10.205.37.19",
    "port": 4370,
    "password": 0
  },
  "target": {
    "ip": "10.205.37.20",
    "port": 4370,
    "password": 0
  },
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

## 📜 Technical API Reference

| Operation | SDK Method | Parameters / Description |
|:---|:---|:---|
| **Connect** | `Connect_Net` | `(string IP, int Port)` $\rightarrow$ TCP connection |
| **Bulk Read** | `SSR_GetDeviceData` | `(1, ref buf, 524288, "userface", "*", "", "")` $\rightarrow$ Fast single-read ingestion |
| **User Buffer** | `ReadAllUserID` | `(int dwMachineNumber)` $\rightarrow$ Populates internal buffer |
| **Read User** | `SSR_GetAllUserInfo` | `(1, out enroll, out name, out pwd, out priv, out enabled)` |
| **Read Face** | `GetUserFaceStr` | `(1, enroll, 50, ref faceStr, ref faceLen)` $\rightarrow$ NIR Face Template |
| **Write User** | `SSR_SetUserInfo` | `(1, enroll, name, password, privilege, enabled)` |
| **Write Face** | `SetUserFaceStr` | `(1, enroll, 50, faceStr, faceLen)` |
| **Commit** | `RefreshData` | `(1)` $\rightarrow$ Flushes updates to device flash memory |
| **UI Lock** | `EnableDevice` | `(1, false)` during batch write, `(1, true)` when finished |

---

## 📄 License

This project is licensed under the [MIT License](LICENSE).
