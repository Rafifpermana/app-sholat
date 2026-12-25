using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PengingatSholat
{
    public static class JendelaHalus
    {
        // Berlapis + tidak merebut fokus + tidak muncul di Alt+Tab
        public const int Gaya = 0x00080000 | 0x08000000 | 0x00000080;

        public static float Skala(Form jendela)
        {
            return GetDpiForWindow(jendela.Handle) / 96f;
        }

        // Mengikuti pilihan "Efek animasi" di Pengaturan Windows
        public static bool AnimasiMenyala()
        {
            bool menyala = true;
            SystemParametersInfo(0x1042, 0, ref menyala, 0);
            return menyala;
        }

        public static void Tampilkan(Form jendela, Bitmap gambar, Point tempat)
        {
            IntPtr layar = GetDC(IntPtr.Zero);
            IntPtr kanvas = CreateCompatibleDC(layar);
            IntPtr salinan = gambar.GetHbitmap(Color.FromArgb(0));
            IntPtr semula = SelectObject(kanvas, salinan);

            try
            {
                Titik posisi = new Titik { X = tempat.X, Y = tempat.Y };
                Titik awal = new Titik { X = 0, Y = 0 };
                Ukuran ukuran = new Ukuran { Lebar = gambar.Width, Tinggi = gambar.Height };
                Campuran campuran = new Campuran { Kepekatan = 255, Format = 1 };

                UpdateLayeredWindow(
                    jendela.Handle,
                    layar,
                    ref posisi,
                    ref ukuran,
                    kanvas,
                    ref awal,
                    0,
                    ref campuran,
                    2
                );
            }
            finally
            {
                SelectObject(kanvas, semula);
                DeleteObject(salinan);
                DeleteDC(kanvas);
                ReleaseDC(IntPtr.Zero, layar);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Titik
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Ukuran
        {
            public int Lebar;
            public int Tinggi;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Campuran
        {
            public byte Operasi;
            public byte Tanda;
            public byte Kepekatan;
            public byte Format;
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr jendela);

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(
            int perintah,
            int nilai,
            ref bool hasil,
            int cara
        );

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr jendela);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr jendela, IntPtr dc);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr jendela,
            IntPtr dcLayar,
            ref Titik posisi,
            ref Ukuran ukuran,
            IntPtr dcGambar,
            ref Titik awal,
            int warna,
            ref Campuran campuran,
            int cara
        );

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr benda);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr benda);
    }
}
