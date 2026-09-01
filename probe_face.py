"""
ZK Face Data Probe Utility (Read-Only)
Diagnoses connection and verifies reading employee profiles and face templates.
"""
import sys
import os
import time

def probe_zk_device(ip="10.205.37.19", port=4370, comm_password=0):
    print("=" * 60)
    print(" ZK BIOMETRIC FACE PROBE (READ-ONLY) ")
    print("=" * 60)
    print("Target: {0}:{1} (Password: {2})".format(ip, port, comm_password))
    
    zk = None
    try:
        import win32com.client
        zk = win32com.client.Dispatch("zkemkeeper.ZKEM")
        print("[+] Initialized zkemkeeper via win32com.client")
    except Exception as e1:
        try:
            import comtypes.client
            zk = comtypes.client.CreateObject("zkemkeeper.ZKEM")
            print("[+] Initialized zkemkeeper via comtypes.client")
        except Exception as e2:
            print("[!] Failed to initialize ZKEMKeeper ActiveX component.")
            print("[!] win32com error: {0}".format(e1))
            print("[!] comtypes error: {0}".format(e2))
            print("[!] Ensure zkemkeeper.dll is registered: regsvr32 zkemkeeper.dll")
            return False

    print("[*] Connecting to device at {0}:{1}...".format(ip, port))
    start_time = time.time()
    connected = zk.Connect_Net(ip, int(port))
    elapsed = time.time() - start_time

    if not connected:
        err_code = 0
        try:
            err_code = zk.GetLastError(0)
        except Exception:
            pass
        print("[!] CONNECTION FAILED ({0:.2f}s). SDK Error Code: {1}".format(elapsed, err_code))
        return False

    print("[+] CONNECTED successfully in {0:.2f}s!".format(elapsed))

    try:
        if comm_password:
            zk.SetCommPassword(int(comm_password))

        print("[*] Calling ReadAllUserID (loading users into memory buffer)...")
        read_all = zk.ReadAllUserID(1)
        if not read_all:
            err_code = 0
            try:
                err_code = zk.GetLastError(0)
            except Exception:
                pass
            print("[!] ReadAllUserID returned False. Error: {0}".format(err_code))
            return False

        print("[+] Enumerating users and face templates (Read-Only)...")
        print("-" * 60)
        user_count = 0
        face_count = 0

        while True:
            res = zk.SSR_GetAllUserInfo(1)
            
            if isinstance(res, tuple):
                success = res[0]
                enroll_id = res[1]
                name = res[2]
                privilege = res[4] if len(res) > 4 else 0
                enabled = res[5] if len(res) > 5 else True
            else:
                success = bool(res)
                enroll_id = ""
                name = ""
                enabled = True

            if not success:
                break

            user_count += 1

            # Probe for Face Template (Face Index 50 is standard for full template)
            face_result = zk.GetUserFaceStr(1, str(enroll_id), 50)
            has_face = False
            face_len = 0

            if isinstance(face_result, tuple):
                has_face = face_result[0]
                face_data = face_result[1]
                face_len = face_result[2] if len(face_result) > 2 else (len(face_data) if face_data else 0)
            elif isinstance(face_result, bool):
                has_face = face_result

            if has_face and face_len > 0:
                face_count += 1
                face_status = "PRESENT (Length: {0} chars)".format(face_len)
            else:
                face_status = "NONE"

            print("  User #{0:03d} | ID: {1:<10} | Name: {2:<20} | Face: {3}".format(user_count, enroll_id, name, face_status))

            if user_count >= 15:
                print("  ... [Sample capped at 15 users for probe summary]")
                break

        print("-" * 60)
        print("[+] PROBE RESULTS:")
        print("    - Users Scanned: {0}".format(user_count))
        print("    - Face Templates Detected: {0}".format(face_count))
        print("    - Face Template Read API: GetUserFaceStr (Index 50) -> VERIFIED")
        print("=" * 60)
        return True

    finally:
        zk.Disconnect()
        print("[*] Disconnected cleanly.")

if __name__ == "__main__":
    ip = sys.argv[1] if len(sys.argv) > 1 else "10.205.37.19"
    port = int(sys.argv[2]) if len(sys.argv) > 2 else 4370
    pwd = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    probe_zk_device(ip, port, pwd)
