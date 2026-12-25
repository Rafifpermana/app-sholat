using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PengingatSholat
{
    public class AutoStart
    {
        private const string ValueName = "PengingatSholat";

        private readonly string keyPath;
        private readonly string command;

        public AutoStart()
            : this(@"Software\Microsoft\Windows\CurrentVersion\Run", Application.ExecutablePath) { }

        public AutoStart(string keyPath, string program)
        {
            this.keyPath = keyPath;
            command = "\"" + program + "\"";
        }

        public bool IsEnabled
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(keyPath))
                {
                    return key?.GetValue(ValueName) as string == command;
                }
            }
        }

        public void SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
                {
                    if (enabled)
                    {
                        key.SetValue(ValueName, command);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
            }
            catch (Exception e)
            {
                Log.Write("Gagal mengatur jalan otomatis: " + e.Message);
            }
        }
    }
}
