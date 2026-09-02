"""
ZK Face Data Sync Bridge (Python 3.7+ Edition)
Bridges Employee Biodata and Biometric Face Templates between ZKTeco devices.
"""
import sys
import os
import json
import time
import hashlib
import argparse

def get_zk_client():
    try:
        import win32com.client
        return win32com.client.Dispatch("zkemkeeper.ZKEM")
    except Exception:
        try:
            import comtypes.client
            return comtypes.client.CreateObject("zkemkeeper.ZKEM")
        except Exception as e:
            print("[!] Could not initialize zkemkeeper ActiveX component.")
            print("[!] Please run: regsvr32 zkemkeeper.dll as Administrator.")
            raise e

def compute_sha256(text):
    if not text:
        return ""
    return hashlib.sha256(text.encode('utf-8')).hexdigest()

class Logger:
    @staticmethod
    def log(src_ip, tgt_ip, op, user_id, result, err_code, details, log_path="logs/sync.log"):
        os.makedirs(os.path.dirname(log_path) if os.path.dirname(log_path) else ".", exist_ok=True)
        ts = time.strftime("%Y-%m-%d %H:%M:%S")
        line = "{0} | {1:<15} | {2:<15} | {3:<15} | {4:<10} | {5:<7} | CODE:{6:<3} | {7}".format(
            ts, src_ip or "-", tgt_ip or "-", op, user_id or "-", result, err_code, details
        )
        with open(log_path, "a", encoding="utf-8") as f:
            f.write(line + "\n")
        print(line)

def save_dry_run_report(src_ip, tgt_ip, plan, summary, log_dir="logs"):
    os.makedirs(log_dir, exist_ok=True)
    ts = time.strftime("%Y%m%d_%H%M%S")
    file_ts = os.path.join(log_dir, "dry_run_{0}.log".format(ts))
    file_latest = os.path.join(log_dir, "dry_run_latest.log")

    lines = []
    lines.append("=" * 95)
    lines.append(" ZK FACE DATA SYNC BRIDGE v0.2 - DRY RUN AUDIT REPORT")
    lines.append("=" * 95)
    lines.append("Generated At:       {0}".format(time.strftime("%Y-%m-%d %H:%M:%S")))
    lines.append("Source Device:      {0}".format(src_ip))
    lines.append("Target Device:      {0}".format(tgt_ip))
    lines.append("-" * 95)
    lines.append("SUMMARY STATS:")
    lines.append("  * Source Users Scanned:       {0}".format(summary["src_users"]))
    lines.append("  * Source Face Templates:      {0}".format(summary["src_faces"]))
    lines.append("  * Target Machine Users:       {0}".format(summary["tgt_users"]))
    lines.append("  * NEW USERS (Not in Target):  {0}".format(summary["new_users"]))
    lines.append("  * FACE UPDATES Required:      {0}".format(summary["face_updates"]))
    lines.append("  * PROFILE UPDATES:            {0}".format(summary["profile_updates"]))
    lines.append("  * ALREADY MATCHED (Skipped):  {0}".format(summary["skipped"]))
    lines.append("  * TOTAL SELECTED FOR UPLOAD:  {0}".format(summary["selected"]))
    lines.append("-" * 95)
    lines.append("{0:<6} | {1:<10} | {2:<20} | {3:<12} | {4:<18} | {5}".format(
        "UPLOAD", "USER ID", "NAME", "SRC FACE", "TARGET STATUS", "RECOMMENDED ACTION"))
    lines.append("-" * 95)
    for p in plan:
        u = p["user"]
        src_face = "YES ({0}b)".format(u["face_len"]) if u["has_face"] else "NO"
        tgt_status = "NOT IN TARGET" if not p["target_exists"] else "PRESENT"
        upload_flag = "[YES]" if p["selected"] else "[ - ]"
        lines.append("{0:<6} | {1:<10} | {2:<20} | {3:<12} | {4:<18} | {5}".format(
            upload_flag, p["id"], u["name"], src_face, tgt_status, p["desc"]))
    lines.append("=" * 95)

    content = "\n".join(lines)
    with open(file_ts, "w", encoding="utf-8") as f:
        f.write(content)
    with open(file_latest, "w", encoding="utf-8") as f:
        f.write(content)
    print("[+] Dry run audit report saved to: {0} and {1}".format(file_ts, file_latest))

class ZKDevice:
    def __init__(self, machine_number=1):
        self.machine_number = machine_number
        self.zk = None
        self.ip = ""
        self.port = 4370
        self.password = 0
        self.is_connected = False

    def connect(self, ip, port=4370, password=0):
        self.ip = ip
        self.port = port
        self.password = password
        self.zk = get_zk_client()

        connected = self.zk.Connect_Net(ip, int(port))
        if not connected:
            err = 0
            try:
                err = self.zk.GetLastError(0)
            except Exception:
                pass
            self.is_connected = False
            return False, "Connect_Net failed. SDK Error: {0}".format(err)

        self.is_connected = True
        if password:
            self.zk.SetCommPassword(int(password))

        return True, "Connected"

    def disconnect(self):
        if self.zk and self.is_connected:
            try:
                self.zk.Disconnect()
            except Exception:
                pass
            self.is_connected = False

    def read_all_users(self):
        if not self.is_connected:
            return False, {}, "Device not connected"

        if not self.zk.ReadAllUserID(self.machine_number):
            err = 0
            try:
                err = self.zk.GetLastError(0)
            except Exception:
                pass
            return False, {}, "ReadAllUserID failed with code: {0}".format(err)

        users = {}
        while True:
            res = self.zk.SSR_GetAllUserInfo(self.machine_number)
            if isinstance(res, tuple):
                success = res[0]
                enroll = str(res[1]).strip()
                name = str(res[2]).strip() if res[2] else ""
                pwd = str(res[3]) if res[3] else ""
                priv = int(res[4]) if len(res) > 4 else 0
                enabled = bool(res[5]) if len(res) > 5 else True
            else:
                success = bool(res)
                enroll = ""
                name = ""
                pwd = ""
                priv = 0
                enabled = True

            if not success:
                break

            if enroll:
                users[enroll] = {
                    "enroll": enroll,
                    "name": name,
                    "password": pwd,
                    "privilege": priv,
                    "enabled": enabled,
                    "has_face": False,
                    "face_template": "",
                    "face_len": 0,
                    "face_hash": ""
                }

        return True, users, "Success"

    def read_face_template(self, enroll, face_index=50):
        if not self.is_connected:
            return False, "", 0

        res = self.zk.GetUserFaceStr(self.machine_number, str(enroll), int(face_index))
        has_face = False
        face_str = ""
        face_len = 0

        if isinstance(res, tuple):
            has_face = bool(res[0])
            face_str = str(res[1]) if len(res) > 1 and res[1] else ""
            face_len = int(res[2]) if len(res) > 2 else len(face_str)
        elif isinstance(res, bool):
            has_face = res

        if has_face and face_len > 0:
            return True, face_str, face_len

        return False, "", 0

    def read_face_templates_bulk(self):
        if not self.is_connected:
            return False, {}

        try:
            ok, buffer = self.zk.SSR_GetDeviceData(self.machine_number, 524288, "userface", "*", "", "")
            if ok and buffer:
                bulk_faces = {}
                lines = buffer.split("\n")
                for line in lines:
                    line = line.strip()
                    if not line:
                        continue
                    fields = line.split("\t")
                    pin = ""
                    tmp = ""
                    for f in fields:
                        if f.lower().startswith("pin="):
                            pin = f[4:].strip()
                        elif f.lower().startswith("tmp="):
                            tmp = f[4:].strip()
                    if pin and tmp:
                        bulk_faces[pin] = tmp
                if bulk_faces:
                    return True, bulk_faces
        except Exception:
            pass

        return False, {}

    def write_user(self, enroll, name, password="", privilege=0, enabled=True):
        if not self.is_connected:
            return False, "Device not connected"
        ok = self.zk.SSR_SetUserInfo(self.machine_number, str(enroll), str(name), str(password), int(privilege), bool(enabled))
        if not ok:
            err = 0
            try:
                err = self.zk.GetLastError(0)
            except Exception:
                pass
            return False, "SSR_SetUserInfo failed: {0}".format(err)
        return True, "OK"

    def write_face_template(self, enroll, face_str, face_len, face_index=50):
        if not self.is_connected:
            return False, "Device not connected"
        ok = self.zk.SetUserFaceStr(self.machine_number, str(enroll), int(face_index), str(face_str), int(face_len))
        if not ok:
            err = 0
            try:
                err = self.zk.GetLastError(0)
            except Exception:
                pass
            return False, "SetUserFaceStr failed: {0}".format(err)
        return True, "OK"

    def enable_device(self, enable=True):
        if self.zk and self.is_connected:
            try:
                self.zk.EnableDevice(self.machine_number, bool(enable))
            except Exception:
                pass

    def refresh_data(self):
        if self.zk and self.is_connected:
            try:
                self.zk.RefreshData(self.machine_number)
            except Exception:
                pass

class StateStore:
    def __init__(self, path="sync_state.json"):
        self.path = path
        self.data = {"users": {}}
        self.load()

    def load(self):
        if os.path.exists(self.path):
            try:
                with open(self.path, "r", encoding="utf-8") as f:
                    self.data = json.load(f)
            except Exception:
                self.data = {"users": {}}

    def save(self):
        try:
            os.makedirs(os.path.dirname(self.path) if os.path.dirname(self.path) else ".", exist_ok=True)
            with open(self.path, "w", encoding="utf-8") as f:
                json.dump(self.data, f, indent=2)
        except Exception as e:
            print("[!] Failed to save state store: {0}".format(e))

    def update_user(self, user_id, source_ip, status, face_hash, error=""):
        self.data["users"][str(user_id)] = {
            "user_id": str(user_id),
            "source_device": source_ip,
            "last_sync": time.strftime("%Y-%m-%d %H:%M:%S"),
            "sync_status": status,
            "face_hash": face_hash,
            "last_error": error
        }

def run_sync_bridge(config_file="config.json", execute=False, only_new=False, only_faces=False, override_src=None, override_tgt=None):
    if not os.path.exists(config_file):
        default_cfg = {
            "source": {"ip": "10.205.37.19", "port": 4370, "password": 0},
            "target": {"ip": "10.205.37.20", "port": 4370, "password": 0},
            "sync": {"face_only": True, "fingerprints": False, "attendance": False, "delete_target_users": False}
        }
        with open(config_file, "w", encoding="utf-8") as f:
            json.dump(default_cfg, f, indent=2)

    with open(config_file, "r", encoding="utf-8") as f:
        cfg = json.load(f)

    src_ip = override_src or cfg["source"]["ip"]
    src_port = cfg["source"]["port"]
    src_pwd = cfg["source"].get("password", 0)

    tgt_ip = override_tgt or cfg["target"]["ip"]
    tgt_port = cfg["target"]["port"]
    tgt_pwd = cfg["target"].get("password", 0)

    state_store = StateStore()

    print("=" * 75)
    print(" ZK FACE DATA SYNC BRIDGE (Device Comparison & Selective Upload) ")
    print("=" * 75)
    print("Source Device: {0}:{1}".format(src_ip, src_port))
    print("Target Device: {0}:{1}".format(tgt_ip, tgt_port))
    print("Mode:          {0}".format("EXECUTE UPLOAD" if execute else "DRY RUN PREVIEW"))
    print("-" * 75)

    src_dev = ZKDevice()
    tgt_dev = ZKDevice()

    try:
        print("[*] Connecting to Source Device...")
        ok, msg = src_dev.connect(src_ip, src_port, src_pwd)
        if not ok:
            Logger.log(src_ip, tgt_ip, "CONNECT_SRC", "", "FAILED", 0, msg)
            return

        print("[*] Connecting to Target Device...")
        ok, msg = tgt_dev.connect(tgt_ip, tgt_port, tgt_pwd)
        if not ok:
            Logger.log(src_ip, tgt_ip, "CONNECT_TGT", "", "FAILED", 0, msg)
            return

        print("[+] Both devices connected successfully.")
        print("[*] Fetching users from Source...")
        _, src_users, _ = src_dev.read_all_users()
        print("[*] Fetching users from Target...")
        _, tgt_users, _ = tgt_dev.read_all_users()

        print("[+] Source: {0} users | Target: {1} users".format(len(src_users), len(tgt_users)))
        print("\n[*] Comparing both machines & reading biometric face templates in real-time:")
        print("-" * 75)

        # Fast Bulk Check
        src_has_bulk, src_bulk_faces = src_dev.read_face_templates_bulk()
        if src_has_bulk:
            print("[+] Fast Bulk Ingestion: loaded {0} face templates from Source in 1 read.".format(len(src_bulk_faces)))

        tgt_has_bulk, tgt_bulk_faces = tgt_dev.read_face_templates_bulk()
        if tgt_has_bulk:
            print("[+] Fast Bulk Ingestion: loaded {0} face templates from Target in 1 read.".format(len(tgt_bulk_faces)))

        plan = []
        new_count = 0
        face_update_count = 0
        profile_update_count = 0
        skip_count = 0
        src_face_count = 0

        current = 0
        total = len(src_users)

        for uid, src_u in src_users.items():
            current += 1
            face_tmp = ""
            face_len = 0
            has_face = False

            if src_has_bulk and uid in src_bulk_faces:
                face_tmp = src_bulk_faces[uid]
                has_face = bool(face_tmp)
                face_len = len(face_tmp)
            else:
                has_face, face_tmp, face_len = src_dev.read_face_template(uid, 50)
                time.sleep(0.001) # Gentle socket pacing to protect embedded CPU

            if has_face and face_len > 0:
                src_u["has_face"] = True
                src_u["face_template"] = face_tmp
                src_u["face_len"] = face_len
                src_u["face_hash"] = compute_sha256(face_tmp)
                src_face_count += 1

            tgt_u = tgt_users.get(uid)
            face_status_str = "YES ({0}b)".format(face_len) if src_u["has_face"] else "NO"

            if tgt_u is None:
                action_desc = "NEW USER -> CREATE + WRITE FACE" if src_u["has_face"] else "NEW USER -> CREATE ONLY"
                selected = True
                if only_faces and not src_u["has_face"]:
                    selected = False
                plan.append({
                    "id": uid, "user": src_u, "action": "CREATE_AND_FACE",
                    "target_exists": False, "selected": selected, "desc": action_desc
                })
                new_count += 1
                print("  [{0:03d}/{1:03d}] ID: {2:<8} | Name: {3:<18} | Face: {4:<10} | Target: NOT PRESENT (NEW)".format(
                    current, total, uid, src_u["name"], face_status_str
                ))
            else:
                tgt_face_tmp = ""
                tgt_face_len = 0
                tgt_has_face = False

                if tgt_has_bulk and uid in tgt_bulk_faces:
                    tgt_face_tmp = tgt_bulk_faces[uid]
                    tgt_has_face = bool(tgt_face_tmp)
                    tgt_face_len = len(tgt_face_tmp)
                else:
                    tgt_has_face, tgt_face_tmp, tgt_face_len = tgt_dev.read_face_template(uid, 50)
                    time.sleep(0.001)

                tgt_face_hash = compute_sha256(tgt_face_tmp) if tgt_has_face else ""

                if src_u["has_face"]:
                    if not tgt_has_face or tgt_face_hash != src_u["face_hash"]:
                        action_desc = "UPDATE FACE (Delta)" if tgt_has_face else "WRITE FACE (Target missing face)"
                        selected = not only_new
                        plan.append({
                            "id": uid, "user": src_u, "action": "UPDATE_FACE",
                            "target_exists": True, "selected": selected, "desc": action_desc
                        })
                        face_update_count += 1
                        print("  [{0:03d}/{1:03d}] ID: {2:<8} | Name: {3:<18} | Face: {4:<10} | Target: EXISTS (FACE DELTA)".format(
                            current, total, uid, src_u["name"], face_status_str
                        ))
                    elif tgt_u["name"] != src_u["name"] or tgt_u["enabled"] != src_u["enabled"]:
                        action_desc = "UPDATE PROFILE (Name delta)"
                        selected = not only_new and not only_faces
                        plan.append({
                            "id": uid, "user": src_u, "action": "UPDATE_PROFILE",
                            "target_exists": True, "selected": selected, "desc": action_desc
                        })
                        profile_update_count += 1
                        print("  [{0:03d}/{1:03d}] ID: {2:<8} | Name: {3:<18} | Face: {4:<10} | Target: EXISTS (NAME DELTA)".format(
                            current, total, uid, src_u["name"], face_status_str
                        ))
                    else:
                        plan.append({"id": uid, "user": src_u, "action": "SKIP", "target_exists": True, "selected": False, "desc": "ALREADY MATCHED"})
                        skip_count += 1
                else:
                    if tgt_u["name"] != src_u["name"] or tgt_u["enabled"] != src_u["enabled"]:
                        action_desc = "UPDATE PROFILE ONLY"
                        selected = not only_new and not only_faces
                        plan.append({
                            "id": uid, "user": src_u, "action": "UPDATE_PROFILE",
                            "target_exists": True, "selected": selected, "desc": action_desc
                        })
                        profile_update_count += 1
                    else:
                        plan.append({"id": uid, "user": src_u, "action": "SKIP", "target_exists": True, "selected": False, "desc": "ALREADY MATCHED"})
                        skip_count += 1

        selected_count = sum(1 for p in plan if p["selected"])

        print("-" * 75)
        print("DEVICE COMPARISON SUMMARY:")
        print("  Source Users Scanned:         {0} (Faces: {1})".format(len(src_users), src_face_count))
        print("  Target Users in Machine:      {0}".format(len(tgt_users)))
        print("  New Users (NOT in Target):    {0}".format(new_count))
        print("  Face Updates Required:        {0}".format(face_update_count))
        print("  Profile Updates:              {0}".format(profile_update_count))
        print("  Already Matched / Up-to-Date: {0}".format(skip_count))
        print("  Selected for Upload:          {0}".format(selected_count))
        print("-" * 75)

        # Save dry run report file
        summary_dict = {
            "src_users": len(src_users),
            "src_faces": src_face_count,
            "tgt_users": len(tgt_users),
            "new_users": new_count,
            "face_updates": face_update_count,
            "profile_updates": profile_update_count,
            "skipped": skip_count,
            "selected": selected_count
        }
        save_dry_run_report(src_ip, tgt_ip, plan, summary_dict)

        if execute:
            print("\n[*] Locking Target Device and Uploading {0} Selected Users...".format(selected_count))
            tgt_dev.enable_device(False)
            transferred = 0
            errors = 0

            try:
                for p in plan:
                    if not p["selected"] or p["action"] == "SKIP":
                        continue

                    u = p["user"]
                    success = True
                    err_detail = ""

                    # Step 1: Create / Ensure Profile on Target Machine
                    if p["action"] in ("CREATE_AND_FACE", "UPDATE_FACE", "UPDATE_PROFILE"):
                        ok, msg = tgt_dev.write_user(u["enroll"], u["name"], u["password"], u["privilege"], u["enabled"])
                        if not ok:
                            success = False
                            err_detail = msg
                            Logger.log(src_ip, tgt_ip, "WRITE_USER", u["enroll"], "FAILED", 0, msg)
                        else:
                            Logger.log(src_ip, tgt_ip, "WRITE_USER", u["enroll"], "OK", 0, "Profile: {0}".format(u["name"]))

                    # Step 2: Write Face Template
                    if success and p["action"] in ("CREATE_AND_FACE", "UPDATE_FACE") and u["has_face"]:
                        ok, msg = tgt_dev.write_face_template(u["enroll"], u["face_template"], u["face_len"], 50)
                        if not ok:
                            success = False
                            err_detail = (err_detail + " " + msg).strip()
                            Logger.log(src_ip, tgt_ip, "WRITE_FACE", u["enroll"], "FAILED", 0, msg)
                        else:
                            Logger.log(src_ip, tgt_ip, "WRITE_FACE", u["enroll"], "OK", 0, "Wrote Face ({0}b)".format(u["face_len"]))

                    if success:
                        transferred += 1
                        state_store.update_user(u["enroll"], src_ip, "Success", u["face_hash"], "")
                    else:
                        errors += 1
                        state_store.update_user(u["enroll"], src_ip, "Failed", u["face_hash"], err_detail)

                tgt_dev.refresh_data()
                state_store.save()
                print("[+] Target RefreshData() executed successfully.")
                print("[+] State store saved.")
            finally:
                tgt_dev.enable_device(True)
                print("[+] Target Device UI unlocked.")

            print("-" * 75)
            print("UPLOAD COMPLETED: {0} Transferred, {1} Errors, {2} Skipped.".format(transferred, errors, len(plan) - transferred))
            print("=" * 75)
        else:
            print("\n[i] Dry-run completed. Run with --sync to upload selected items.")

    finally:
        src_dev.disconnect()
        tgt_dev.disconnect()
        print("[*] Disconnected from devices.")

def export_to_csv(plan, csv_path):
    import csv
    os.makedirs(os.path.dirname(csv_path) if os.path.dirname(csv_path) else ".", exist_ok=True)
    ts = time.strftime("%Y-%m-%d %H:%M:%S")
    with open(csv_path, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow(["Selected", "Employee ID", "Employee Name", "Source Face", "Target Status", "Action", "Verified", "Timestamp"])
        for p in plan:
            u = p["user"]
            src_face = "YES ({0}b)".format(u["face_len"]) if u["has_face"] else "NO"
            tgt_status = "NOT IN TARGET (NEW)" if not p["target_exists"] else "PRESENT"
            writer.writerow([
                "YES" if p["selected"] else "NO",
                p["id"],
                u["name"],
                src_face,
                tgt_status,
                p["desc"],
                "YES (VERIFIED)" if p.get("verified") else "NO",
                ts
            ])
    print("[+] Exported CSV report to: {0}".format(csv_path))

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="ZK Face Data Sync Bridge v0.3")
    parser.add_argument("--sync", action="store_true", help="Execute synchronization (upload to target)")
    parser.add_argument("--preview", action="store_true", help="Generate preview only")
    parser.add_argument("--export-csv", type=str, help="Path to export CSV spreadsheet")
    parser.add_argument("--only-new", action="store_true", help="Select only new users not present in target machine")
    parser.add_argument("--only-faces", action="store_true", help="Select only face updates")
    parser.add_argument("--source", type=str, help="Override source IP")
    parser.add_argument("--target", type=str, help="Override target IP")
    parser.add_argument("--config", type=str, default="config.json", help="Path to config.json")
    args = parser.parse_args()

    run_sync_bridge(
        config_file=args.config,
        execute=args.sync,
        only_new=args.only_new,
        only_faces=args.only_faces,
        override_src=args.source,
        override_tgt=args.target
    )
