using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PengingatSholat
{
    public enum ModeSholat
    {
        Adzan,
        TanpaSuara,
        Mati,
    }

    public class Pengaturan
    {
        public int Volume { get; set; } = 80;
        public bool SelaluTampil { get; set; } = true;
        public bool Ingatkan { get; set; } = true;
        public bool JadwalSaatMulai { get; set; }
        public DateTimeOffset? SenyapSampai { get; set; }
        public string IdKota { get; set; }
        public bool LokasiOtomatis { get; set; } = true;

        public bool KotaSudahDiketahui
        {
            get { return !string.IsNullOrEmpty(IdKota); }
        }

        public Kota Kota
        {
            get { return DaftarKota.Dari(IdKota); }
        }

        public Dictionary<Sholat, ModeSholat> Mode { get; } = new Dictionary<Sholat, ModeSholat>();
        public Dictionary<Sholat, int> Koreksi { get; } = new Dictionary<Sholat, int>();

        public Pengaturan()
        {
            foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
            {
                Mode[sholat] = ModeSholat.Adzan;
                Koreksi[sholat] = 0;
            }
        }

        public static Pengaturan Muat(string berkas)
        {
            Pengaturan hasil = new Pengaturan();

            try
            {
                foreach (string baris in File.ReadAllLines(berkas))
                {
                    string[] bagian = baris.Split(new[] { '=' }, 2);

                    if (bagian.Length == 2)
                    {
                        hasil.Pasang(bagian[0].Trim(), bagian[1].Trim());
                    }
                }
            }
            catch (Exception)
            {
                // Berkas belum ada atau tidak bisa dibaca: pakai nilai bawaan
            }

            return hasil;
        }

        public void Simpan(string berkas)
        {
            List<string> baris = new List<string>
            {
                "Kota=" + IdKota,
                "LokasiOtomatis=" + LokasiOtomatis,
                "Volume=" + Volume,
                "SelaluTampil=" + SelaluTampil,
                "Ingatkan=" + Ingatkan,
                "JadwalSaatMulai=" + JadwalSaatMulai,
            };

            if (SenyapSampai != null)
            {
                baris.Add(
                    "SenyapSampai=" + SenyapSampai.Value.ToString("o", CultureInfo.InvariantCulture)
                );
            }

            foreach (Sholat sholat in Mode.Keys)
            {
                baris.Add("Mode" + sholat + "=" + Mode[sholat]);
                baris.Add("Koreksi" + sholat + "=" + Koreksi[sholat]);
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(berkas));
                File.WriteAllLines(berkas, baris);
            }
            catch (Exception e)
            {
                Catatan.Tulis("Gagal menyimpan pengaturan: " + e.Message);
            }
        }

        public bool SedangSenyap(DateTimeOffset sekarang)
        {
            return SenyapSampai > sekarang && SenyapSampai <= sekarang.AddDays(1);
        }

        public List<JadwalHari> Terapkan(IReadOnlyList<JadwalHari> jadwal)
        {
            List<JadwalHari> hasil = new List<JadwalHari>();

            foreach (JadwalHari hari in jadwal)
            {
                hasil.Add(
                    new JadwalHari
                    {
                        Tanggal = hari.Tanggal,
                        Zona = hari.Zona,
                        Perkiraan = hari.Perkiraan,
                        Terbit = hari.Terbit,
                        Subuh = hari.Subuh + Geser(Sholat.Subuh),
                        Dzuhur = hari.Dzuhur + Geser(Sholat.Dzuhur),
                        Ashar = hari.Ashar + Geser(Sholat.Ashar),
                        Maghrib = hari.Maghrib + Geser(Sholat.Maghrib),
                        Isya = hari.Isya + Geser(Sholat.Isya),
                    }
                );
            }

            return hasil;
        }

        public void UbahKoreksi(Sholat sholat, int selisih)
        {
            Koreksi[sholat] = Math.Max(-10, Math.Min(10, Koreksi[sholat] + selisih));
        }

        private TimeSpan Geser(Sholat sholat)
        {
            return TimeSpan.FromMinutes(Koreksi[sholat]);
        }

        private void Pasang(string nama, string nilai)
        {
            switch (nama)
            {
                case "LokasiOtomatis":
                    LokasiOtomatis = Pilihan(nilai, LokasiOtomatis);
                    break;
                case "Kota":
                    IdKota = nilai;
                    break;
                case "Volume":
                    Volume = Angka(nilai, 0, 100, Volume);
                    break;
                case "SelaluTampil":
                    SelaluTampil = Pilihan(nilai, SelaluTampil);
                    break;
                case "Ingatkan":
                    Ingatkan = Pilihan(nilai, Ingatkan);
                    break;
                case "JadwalSaatMulai":
                    JadwalSaatMulai = Pilihan(nilai, JadwalSaatMulai);
                    break;
                case "SenyapSampai":
                    SenyapSampai = Waktu(nilai);
                    break;
            }

            foreach (Sholat sholat in Enum.GetValues(typeof(Sholat)))
            {
                if (nama == "Koreksi" + sholat)
                {
                    Koreksi[sholat] = Angka(nilai, -10, 10, 0);
                }

                if (nama == "Mode" + sholat && Enum.IsDefined(typeof(ModeSholat), nilai))
                {
                    Mode[sholat] = (ModeSholat)Enum.Parse(typeof(ModeSholat), nilai);
                }
            }
        }

        private static int Angka(string nilai, int palingKecil, int palingBesar, int bawaan)
        {
            int angka;

            return int.TryParse(nilai, out angka)
                ? Math.Max(palingKecil, Math.Min(palingBesar, angka))
                : bawaan;
        }

        private static bool Pilihan(string nilai, bool bawaan)
        {
            bool pilihan;

            return bool.TryParse(nilai, out pilihan) ? pilihan : bawaan;
        }

        private static DateTimeOffset? Waktu(string nilai)
        {
            DateTimeOffset waktu;
            bool terbaca = DateTimeOffset.TryParseExact(
                nilai,
                "o",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out waktu
            );

            return terbaca ? waktu : (DateTimeOffset?)null;
        }
    }
}
