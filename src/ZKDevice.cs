using System;
using System.Collections.Generic;

namespace ZKFaceSync
{
    public class ZKDevice : IDisposable
    {
        private dynamic _zk;
        private bool _isConnected;
        private readonly int _machineNumber;

        public string Ip { get; private set; }
        public int Port { get; private set; }
        public int Password { get; private set; }
        public bool IsConnected { get { return _isConnected; } }

        public ZKDevice(int machineNumber = 1)
        {
            _machineNumber = machineNumber;
            _isConnected = false;
        }

        private void EnsureObject()
        {
            if (_zk != null) return;

            Type zkType = Type.GetTypeFromProgID("zkemkeeper.ZKEM");
            if (zkType == null)
            {
                zkType = Type.GetTypeFromCLSID(new Guid("{FE9DED34-E159-408E-8490-B720A5E632C7}"));
            }

            if (zkType == null)
            {
                throw new InvalidOperationException("ZKEMKeeper ActiveX component (zkemkeeper.dll) is not registered on this system. Please run 'regsvr32 zkemkeeper.dll' as Administrator.");
            }

            _zk = Activator.CreateInstance(zkType);
        }

        public bool Connect(string ip, int port, int password, out int errorCode, out string errorMsg)
        {
            Ip = ip;
            Port = port;
            Password = password;
            errorCode = 0;
            errorMsg = "";

            try
            {
                EnsureObject();

                if (_isConnected)
                {
                    Disconnect();
                }

                bool connected = _zk.Connect_Net(ip, port);
                if (!connected)
                {
                    try { _zk.GetLastError(ref errorCode); } catch { }
                    errorMsg = string.Format("Connect_Net returned false. SDK Error Code: {0}", errorCode);
                    _isConnected = false;
                    return false;
                }

                _isConnected = true;

                if (password != 0)
                {
                    _zk.SetCommPassword(password);
                }

                return true;
            }
            catch (Exception ex)
            {
                _isConnected = false;
                errorMsg = "Exception during connect: " + ex.Message;
                return false;
            }
        }

        public void Disconnect()
        {
            if (_zk != null && _isConnected)
            {
                try
                {
                    _zk.Disconnect();
                }
                catch { }
                finally
                {
                    _isConnected = false;
                }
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
                    errorMsg = string.Format("SSR_SetUserInfo failed. SDK Error: {0}", errorCode);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = "Exception writing user: " + ex.Message;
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
                    errorMsg = string.Format("SetUserFaceStr failed. SDK Error: {0}", errorCode);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMsg = "Exception writing face template: " + ex.Message;
                return false;
            }
        }

        public void EnableDevice(bool enable)
        {
            if (_zk != null && _isConnected)
            {
                try
                {
                    _zk.EnableDevice(_machineNumber, enable);
                }
                catch { }
            }
        }

        public void RefreshData()
        {
            if (_zk != null && _isConnected)
            {
                try
                {
                    _zk.RefreshData(_machineNumber);
                }
                catch { }
            }
        }

        public void Dispose()
        {
            Disconnect();
        }
    }
}
