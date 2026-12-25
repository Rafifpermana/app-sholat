using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PengingatSholat
{
    public static class LayeredWindow
    {
        // Berlapis + tidak merebut fokus + tidak muncul di Alt+Tab
        public const int ExtendedStyle = 0x00080000 | 0x08000000 | 0x00000080;

        public static float ScaleOf(Form window)
        {
            return GetDpiForWindow(window.Handle) / 96f;
        }

        // Mengikuti pilihan "Efek animasi" di Pengaturan Windows
        public static bool AnimationsEnabled()
        {
            bool enabled = true;
            SystemParametersInfo(0x1042, 0, ref enabled, 0);
            return enabled;
        }

        public static void Display(Form window, Bitmap image, Point location)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr canvas = CreateCompatibleDC(screenDc);
            IntPtr copy = image.GetHbitmap(Color.FromArgb(0));
            IntPtr original = SelectObject(canvas, copy);

            try
            {
                NativePoint position = new NativePoint { X = location.X, Y = location.Y };
                NativePoint origin = new NativePoint { X = 0, Y = 0 };
                NativeSize size = new NativeSize { Width = image.Width, Height = image.Height };
                Blend blend = new Blend { Alpha = 255, Format = 1 };

                UpdateLayeredWindow(
                    window.Handle,
                    screenDc,
                    ref position,
                    ref size,
                    canvas,
                    ref origin,
                    0,
                    ref blend,
                    2
                );
            }
            finally
            {
                SelectObject(canvas, original);
                DeleteObject(copy);
                DeleteDC(canvas);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeSize
        {
            public int Width;
            public int Height;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Blend
        {
            public byte Operation;
            public byte Flags;
            public byte Alpha;
            public byte Format;
        }

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool SystemParametersInfo(
            int action,
            int value,
            ref bool result,
            int flags
        );

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr window);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr window, IntPtr dc);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr window,
            IntPtr screenDc,
            ref NativePoint position,
            ref NativeSize size,
            IntPtr imageDc,
            ref NativePoint origin,
            int color,
            ref Blend blend,
            int flags
        );

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr dc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr dc, IntPtr handle);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr handle);
    }
}
