# Pengingat Sholat

Aplikasi Windows kecil yang menampilkan waktu sholat berikutnya di atas layar, seperti Dynamic Island, dan memutar adzan saat waktunya tiba. Jadwalnya dari Kemenag RI.

![Empat tampilan: sholat berikutnya, sebentar lagi, adzan, dan jadwal sehari](assets/island.png)

## Fitur

- Menampilkan sholat berikutnya dan sisa waktunya
- Mengingatkan 10 menit sebelumnya, lalu memutar adzan
- Mencari kota dari lokasi laptop, atau dipilih sendiri dari 517 daerah di Indonesia
- Tetap jalan tanpa internet, dengan jadwal tersimpan atau hitungan sendiri
- Tiap sholat bisa diatur: adzan, tanpa suara, atau mati, dengan koreksi sampai 10 menit
- Bisa disenyapkan 1 jam, 2 jam, atau sampai besok
- Tampilan kecilnya bersembunyi saat ada aplikasi layar penuh

## Yang dibutuhkan

- Windows 11, atau Windows 10 versi 1903 ke atas
- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Inno Setup 7](https://jrsoftware.org/isdl.php), hanya untuk membuat installer

## Suara adzan

Ada dua MP3, dan boleh diganti dengan rekamanmu sendiri asal namanya sama:

| Nama berkas                     | Dipakai untuk                    |
| ------------------------------- | -------------------------------- |
| `assets/sounds/adhan-subuh.mp3` | Subuh                            |
| `assets/sounds/adhan.mp3`       | Dzuhur, Ashar, Maghrib, dan Isya |

Tanpa kedua berkas ini aplikasi tetap jalan, tetapi hanya berbunyi pendek. Uji suara akan gagal dan installer tidak bisa dibuat.

## Jalankan

```bash
dotnet run
```

Ikonnya muncul di dekat jam. Klik kiri untuk melihat jadwal, klik kanan untuk menu dan Pengaturan.

Untuk menjalankan semua uji (panjang tiap MP3 harus 1 sampai 4,5 menit):

```bash
dotnet test tests
```

## Buat installer

```bash
dotnet build -c Release PengingatSholat.csproj
```

Buka `installer/PengingatSholat.iss` dengan Inno Setup, lalu tekan **Ctrl+F9**. Hasilnya `installer/Output/PengingatSholat-Setup.exe`, dan bisa dipasang tanpa hak administrator.

## Susunan folder

| Folder         | Isinya                                                    |
| -------------- | --------------------------------------------------------- |
| `src/App`      | Awal aplikasi, ikon di dekat jam, dan catatan             |
| `src/Schedule` | Jadwal sholat dan aturan kapan adzan muncul               |
| `src/Location` | Daftar kota dan pencarian lokasi                          |
| `src/Settings` | Pengaturan, jendelanya, dan jalan saat Windows menyala    |
| `src/Island`   | Tampilan pulau di atas layar                              |
| `src/Sound`    | Pemutar adzan                                             |
| `assets`       | Ikon, daftar kota, gambar, dan suara                      |
| `tests`        | Semua uji                                                 |
| `installer`    | Pembuat installer                                         |

## Data dan privasi

| Layanan                                      | Yang dikirim                        | Gunanya                  |
| -------------------------------------------- | ----------------------------------- | ------------------------ |
| [myQuran](https://api.myquran.com)           | Nomor kota dan bulan                | Mengambil jadwal Kemenag |
| [BigDataCloud](https://www.bigdatacloud.com) | Posisi yang dibulatkan sekitar 1 km | Mencari nama kota        |

Posisi tidak dikirim kalau "Ikuti lokasi laptop" dimatikan di Pengaturan. Pengaturan, jadwal, dan catatan disimpan di `%LOCALAPPDATA%\PengingatSholat`, dan tetap ada setelah aplikasi dihapus.

## Batasan

- Laptop harus menyala. Kalau baru bangun lebih dari 5 menit setelah waktunya, yang muncul pemberitahuan dengan bunyi pendek, bukan adzan.
- Jadwal hasil hitungan sendiri bisa meleset beberapa menit dari Kemenag.
- Installernya belum bertanda tangan digital, jadi Windows mungkin memberi peringatan.
