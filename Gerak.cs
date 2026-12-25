using System;

namespace PengingatSholat
{
    public static class Gerak
    {
        private const float Pantulan = 0.9f;

        public static float Lembut(float bagian)
        {
            float sisa = bagian - 1;

            return 1 + (Pantulan + 1) * sisa * sisa * sisa + Pantulan * sisa * sisa;
        }

        public static float Gelombang(int batang, float detik)
        {
            double ayunan = Math.Sin(2 * Math.PI * (detik / 1.1 + batang * 0.17));

            return (float)(0.675 + 0.325 * ayunan);
        }

        public static float Antara(float awal, float akhir, float bagian)
        {
            return awal + (akhir - awal) * bagian;
        }
    }
}
