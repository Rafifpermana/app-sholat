using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PengingatSholat
{
    public class MulaiOtomatis
    {
        private const string Nama = "PengingatSholat";

        private readonly string kunci;
        private readonly string perintah;

        public MulaiOtomatis()
            : this(@"Software\Microsoft\Windows\CurrentVersion\Run", Application.ExecutablePath) { }

        public MulaiOtomatis(string kunci, string program)
        {
            this.kunci = kunci;
            perintah = "\"" + program + "\"";
        }

        public bool Aktif
        {
            get
            {
                using (RegistryKey isi = Registry.CurrentUser.OpenSubKey(kunci))
                {
                    return isi?.GetValue(Nama) as string == perintah;
                }
            }
        }

        public void Atur(bool aktif)
        {
            try
            {
                using (RegistryKey isi = Registry.CurrentUser.CreateSubKey(kunci))
                {
                    if (aktif)
                    {
                        isi.SetValue(Nama, perintah);
                    }
                    else
                    {
                        isi.DeleteValue(Nama, false);
                    }
                }
            }
            catch (Exception e)
            {
                Catatan.Tulis("Gagal mengatur jalan otomatis: " + e.Message);
            }
        }
    }
}
