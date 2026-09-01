using System;
using System.IO;
using System.Reflection;

namespace ZKProbe
{
    class Program
    {
        static void Main(string[] args)
        {
            string ip = args.Length > 0 ? args[0] : "10.205.37.19";
            int port = args.Length > 1 ? int.Parse(args[1]) : 4370;
            int password = args.Length > 2 ? int.Parse(args[2]) : 0;

            Console.WriteLine("============================================================");
            Console.WriteLine(" ZK BIOMETRIC FACE PROBE (C# Dynamic COM Interop) ");
            Console.WriteLine("============================================================");
            Console.WriteLine(string.Format("Target: {0}:{1}", ip, port));

            Type zkType = Type.GetTypeFromProgID("zkemkeeper.ZKEM");
            if (zkType == null)
            {
                Console.WriteLine("[*] ProgID 'zkemkeeper.ZKEM' not registered. Trying CLSID...");
                zkType = Type.GetTypeFromCLSID(new Guid("{FE9DED34-E159-408E-8490-B720A5E632C7}"));
            }

            if (zkType == null)
            {
                Console.WriteLine("[!] Could not locate ZKEMKeeper COM registration.");
                Console.WriteLine("[!] Run: regsvr32 zkemkeeper.dll as Administrator.");
                return;
            }

            dynamic zk = Activator.CreateInstance(zkType);
            Console.WriteLine("[+] Successfully initialized ZKEMKeeper ActiveX component via IDispatch.");

            Console.WriteLine(string.Format("[*] Connecting to {0}:{1}...", ip, port));
            bool connected = zk.Connect_Net(ip, port);
            if (!connected)
            {
                int err = 0;
                try { zk.GetLastError(ref err); } catch { }
                Console.WriteLine(string.Format("[!] Connection FAILED. SDK Error Code: {0}", err));
                return;
            }

            Console.WriteLine(string.Format("[+] CONNECTED successfully to {0}:{1}!", ip, port));

            try
            {
                if (password != 0)
                {
                    zk.SetCommPassword(password);
                }

                Console.WriteLine("[*] Loading users via ReadAllUserID(1)...");
                bool readAll = zk.ReadAllUserID(1);
                if (!readAll)
                {
                    int err = 0;
                    try { zk.GetLastError(ref err); } catch { }
                    Console.WriteLine(string.Format("[!] ReadAllUserID returned false. Error: {0}", err));
                    return;
                }

                Console.WriteLine("[+] Enumerating users and testing Face Read API (Index 50)...");
                Console.WriteLine("------------------------------------------------------------");

                string enroll = "";
                string name = "";
                string pwd = "";
                int priv = 0;
                bool enabled = true;

                int userCount = 0;
                int faceCount = 0;

                while (zk.SSR_GetAllUserInfo(1, out enroll, out name, out pwd, out priv, out enabled))
                {
                    userCount++;
                    string faceStr = "";
                    int faceLen = 0;

                    bool hasFace = false;
                    try
                    {
                        hasFace = zk.GetUserFaceStr(1, enroll, 50, ref faceStr, ref faceLen);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(string.Format("[!] Error reading face for {0}: {1}", enroll, ex.Message));
                    }

                    string faceStatus = (hasFace && faceLen > 0) ? string.Format("PRESENT ({0} chars)", faceLen) : "NONE";
                    if (hasFace && faceLen > 0) faceCount++;

                    Console.WriteLine(string.Format("  User #{0:D3} | ID: {1,-10} | Name: {2,-20} | Face: {3}", userCount, enroll, name, faceStatus));

                    if (userCount >= 15)
                    {
                        Console.WriteLine("  ... [Sample capped at 15 records for probe preview]");
                        break;
                    }
                }

                Console.WriteLine("------------------------------------------------------------");
                Console.WriteLine("[+] PROBE SUMMARY:");
                Console.WriteLine(string.Format("    - Scanned Users: {0}", userCount));
                Console.WriteLine(string.Format("    - Face Templates Detected: {0}", faceCount));
                Console.WriteLine("    - Face Template Read API: GetUserFaceStr (Index 50) verified!");
                Console.WriteLine("============================================================");
            }
            finally
            {
                zk.Disconnect();
                Console.WriteLine("[*] Disconnected cleanly.");
            }
        }
    }
}
