using System;
using System.Collections.Generic;

namespace ZKFaceSync
{
    public class ZKDevice : IDisposable
    {
        private dynamic _zk;
        private int _machineNumber = 1;
        private bool _isConnected = false;
        private string _ip = "";
        private int _port = 4370;
        private int _password = 0;

        public bool IsConnected { get { return _isConnected; } }
        public string Ip { get { return _ip; } }
        public int Port { get { return _port; } }

        public ZKDevice(int machineNumber = 1)
        {
            _machineNumber = machineNumber;
        }

        private bool CreateZkInstance(out string error)
        {
            error = "";
            if (_zk != null) return true;

            try
            {
                Type zkType = Type.GetTypeFromProgID("zkemkeeper.ZKEM");
                if (zkType == null)
                {
                    zkType = Type.GetTypeFromCLSID(new Guid("00853A19-BD4B-4E38-B597-88EB5CFD39E8"));
                }

                if (zkType == null)
                {
                    error = "zkemkeeper.ZKEM COM class is not registered on this system. Please run 'regsvr32 zkemkeeper.dll' as Administrator.";
                    return false;
                }

                _zk = Activator.CreateInstance(zkType);
                return true;
            }
            catch (Exception ex)
            {
                error = string.Format("Failed to instantiate ZKEM COM object: {0}", ex.Message);
                return false;
            }
        }

        public bool Connect(string ip, int port, int password, out int errorCode, out string errorMsg)
        {
            errorCode = 0;
            errorMsg = "";
            _ip = ip;
            _port = port;
            _password = password;

            string instError;
            if (!CreateZkInstance(out instError))
            {
                errorMsg = instError;
                return false;
            }

            try
            {
                bool connected = _zk.Connect_Net(ip, port);
                if (connected)
                {
                    _isConnected = true;
                    if (password != 0)
                    {
                        try { _zk.SetCommPassword(password); } catch { }
                    }
                    return true;
                }
                else
                {
                    _isConnected = false;
                    try { _zk.GetLastError(ref errorCode); } catch { }
                    errorMsg = string.Format("Connect_Net failed for {0}:{1}. SDK Error Code: {2}", ip, port, errorCode);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _isConnected = false;
                errorMsg = string.Format("Exception connecting to {0}:{1}: {2}", ip, port, ex.Message);
                return false;
            }
        }

        public void Disconnect()
        {
            if (_zk != null && _isConnected)
            {
                try { _zk.Disconnect(); } catch { }
                finally { _isConnected = false; }
            }
        }

        public bool GetDeviceCapacity(out DeviceCapacityInfo info, out string errorMsg)
        {
            info = new DeviceCapacityInfo();
            errorMsg = "";

            if (!_isConnected || _zk == null)
            {
                errorMsg = "Device not connected.";
                return false;
            }

            try
            {
                int userCount = 0, maxUsers = 0;
                int faceCount = 0, maxFaces = 0;
                int logCount = 0, maxLogs = 0;

                try { _zk.GetDeviceStatus(_machineNumber, 2, ref userCount); } catch { }
                try { _zk.GetDeviceStatus(_machineNumber, 1, ref maxUsers); } catch { }
                try { _zk.GetDeviceStatus(_machineNumber, 21, ref faceCount); } catch { }
                try { _zk.GetDeviceStatus(_machineNumber, 22, ref maxFaces); } catch { }
                try { _zk.GetDeviceStatus(_machineNumber, 6, ref logCount); } catch { }
                try { _zk.GetDeviceStatus(_machineNumber, 5, ref maxLogs); } catch { }

                info.UserCount = userCount;
                info.MaxUserCount = maxUsers > 0 ? maxUsers : 3000;
                info.FaceCount = faceCount;
                info.MaxFaceCount = maxFaces > 0 ? maxFaces : 1500;
                info.LogCount = logCount;
                info.MaxLogCount = maxLogs > 0 ? maxLogs : 100000;

                return true;
            }
            catch (Exception ex)
            {
                errorMsg = "Exception getting device capacity: " + ex.Message;
                return false;
            }
        }

        public bool ReadAllUsers(out Dictionary<string, UserRecord> users, out string errorMsg)
        {
            users = new Dictionary<string, UserRecord>();
            errorMsg = "";

            if (!_isConnected || _zk == null)
            {
                errorMsg = "Device is not connected.";
                return false;
            }

            try
            {
                bool loaded = _zk.ReadAllUserID(_machineNumber);
                if (!loaded)
                {
                    int err = 0;
                    try { _zk.GetLastError(ref err); } catch { }
                    errorMsg = string.Format("ReadAllUserID returned false. SDK Error Code: {0}", err);
                    return false;
                }

                string enroll = "";
                string name = "";
                string pwd = "";
                int priv = 0;
                bool enabled = true;

                while (_zk.SSR_GetAllUserInfo(_machineNumber, out enroll, out name, out pwd, out priv, out enabled))
                {
                    if (string.IsNullOrEmpty(enroll)) continue;

                    var user = new UserRecord
                    {
                        EnrollNumber = enroll.Trim(),
                        Name = name != null ? name.Trim() : "",
                        Password = pwd != null ? pwd : "",
                        Privilege = priv,
                        Enabled = enabled
                    };

                    users[user.EnrollNumber] = user;
                }

                return true;
            }
            catch (Exception ex)
            {
                errorMsg = "Exception reading users: " + ex.Message;
                return false;
            }
        }

        public bool ReadFaceTemplate(string enrollNumber, int faceIndex, out string template, out int length, out int errorCode)
        {
            template = "";
            length = 0;
            errorCode = 0;

            if (!_isConnected || _zk == null) return false;

            try
            {
                string faceStr = "";
                int faceLen = 0;
                bool success = _zk.GetUserFaceStr(_machineNumber, enrollNumber, faceIndex, ref faceStr, ref faceLen);

                if (success && faceLen > 0 && !string.IsNullOrEmpty(faceStr))
                {
                    template = faceStr;
                    length = faceLen;
                    return true;
                }

                if (!success)
                {
                    try { _zk.GetLastError(ref errorCode); } catch { }
                }

                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public bool ReadFaceTemplatesBulk(out Dictionary<string, string> bulkFaces, out string infoMsg)
        {
            bulkFaces = new Dictionary<string, string>();
            infoMsg = "";

            if (!_isConnected || _zk == null)
            {
                infoMsg = "Device not connected.";
                return false;
            }

            try
            {
                string buffer = "";
                bool ok = false;
                try
                {
                    ok = _zk.SSR_GetDeviceData(_machineNumber, ref buffer, 524288, "userface", "*", "", "");
                }
                catch { ok = false; }

                if (ok && !string.IsNullOrEmpty(buffer))
                {
                    string[] lines = buffer.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrEmpty(line)) continue;
                        string[] fields = line.Split('\t');
                        string pin = "";
                        string tmp = "";

                        foreach (string f in fields)
                        {
                            if (f.StartsWith("Pin=", StringComparison.OrdinalIgnoreCase))
                                pin = f.Substring(4).Trim();
                            else if (f.StartsWith("Tmp=", StringComparison.OrdinalIgnoreCase))
                                tmp = f.Substring(4).Trim();
                        }

                        if (!string.IsNullOrEmpty(pin) && !string.IsNullOrEmpty(tmp))
                        {
                            bulkFaces[pin] = tmp;
                        }
                    }

                    if (bulkFaces.Count > 0)
                    {
                        infoMsg = string.Format("Fast Bulk Ingestion: loaded {0} face templates in 1 operation.", bulkFaces.Count);
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                infoMsg = "Bulk query fallback: " + ex.Message;
            }

            return false;
        }

        public bool WriteUser(string enrollNumber, string name, string password, int privilege, bool enabled, out int errorCode, out string errorMsg)
        {
            errorCode = 0;
            errorMsg = "";

            if (!_isConnected || _zk == null)
            {
                errorMsg = "Device is not connected.";
                return false;
            }

            try
            {
                bool res = _zk.SSR_SetUserInfo(_machineNumber, enrollNumber, name, password, privilege, enabled);
                if (!res)
                {
                    try { _zk.GetLastError(ref errorCode); } catch { }
                    errorMsg = string.Format("SSR_SetUserInfo failed for ID {0}. Error Code: {1}", enrollNumber, errorCode);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = string.Format("Exception in SSR_SetUserInfo for ID {0}: {1}", enrollNumber, ex.Message);
                return false;
            }
        }

        public bool WriteFaceTemplate(string enrollNumber, int faceIndex, string template, int length, out int errorCode, out string errorMsg)
        {
            errorCode = 0;
            errorMsg = "";

            if (!_isConnected || _zk == null)
            {
                errorMsg = "Device is not connected.";
                return false;
            }

            try
            {
                bool res = _zk.SetUserFaceStr(_machineNumber, enrollNumber, faceIndex, template, length);
                if (!res)
                {
                    try { _zk.GetLastError(ref errorCode); } catch { }
                    errorMsg = string.Format("SetUserFaceStr failed for ID {0}, Index {1}. Error Code: {2}", enrollNumber, faceIndex, errorCode);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = string.Format("Exception in SetUserFaceStr for ID {0}: {1}", enrollNumber, ex.Message);
                return false;
            }
        }

        public bool VerifyUserAndFace(string enrollNumber, out bool userExists, out bool faceExists)
        {
            userExists = false;
            faceExists = false;

            if (!_isConnected || _zk == null) return false;

            try
            {
                string name = "", pwd = "";
                int priv = 0;
                bool enabled = true;
                userExists = _zk.SSR_GetUserInfo(_machineNumber, enrollNumber, out name, out pwd, out priv, out enabled);

                string faceStr = "";
                int faceLen = 0;
                bool hasFace = _zk.GetUserFaceStr(_machineNumber, enrollNumber, 50, ref faceStr, ref faceLen);
                faceExists = hasFace && faceLen > 0 && !string.IsNullOrEmpty(faceStr);

                return userExists;
            }
            catch
            {
                return false;
            }
        }

        public void EnableDevice(bool enable)
        {
            if (_zk != null && _isConnected)
            {
                try { _zk.EnableDevice(_machineNumber, enable); } catch { }
            }
        }

        public bool RefreshData()
        {
            if (_zk != null && _isConnected)
            {
                try { return _zk.RefreshData(_machineNumber); } catch { return false; }
            }
            return false;
        }

        public void Dispose()
        {
            Disconnect();
            _zk = null;
        }
    }
}
