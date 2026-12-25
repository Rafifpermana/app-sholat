using System;

namespace PengingatSholat
{
    public static class Animation
    {
        private const float Bounce = 0.9f;

        public static float EaseOut(float progress)
        {
            float remaining = progress - 1;

            return 1
                + (Bounce + 1) * remaining * remaining * remaining
                + Bounce * remaining * remaining;
        }

        public static float Wave(int bar, float seconds)
        {
            double swing = Math.Sin(2 * Math.PI * (seconds / 1.1 + bar * 0.17));

            return (float)(0.675 + 0.325 * swing);
        }

        public static float Interpolate(float start, float end, float progress)
        {
            return start + (end - start) * progress;
        }
    }
}
