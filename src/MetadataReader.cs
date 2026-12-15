using System;
using System.Text;

namespace ReNombra
{
    /// <summary>Lee metadatos de archivos sin librerias externas: fecha EXIF de
    /// fotos JPEG y etiquetas ID3 de MP3 (artista y titulo).</summary>
    public static class MetadataReader
    {
        // ---- Fecha EXIF (JPEG) ----

        public static bool TryGetExifDate(string path, out DateTime date)
        {
            date = default;
            try
            {
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8) return false;
                int pos = 2;
                while (pos + 4 <= bytes.Length)
                {
                    if (bytes[pos] != 0xFF) return false;
                    byte marker = bytes[pos + 1];
                    if (marker == 0xD9 || marker == 0xDA) break; // fin o inicio de imagen
                    int len = (bytes[pos + 2] << 8) | bytes[pos + 3];
                    if (len < 2 || pos + 2 + len > bytes.Length) return false;
                    if (marker == 0xE1 && len >= 8
                        && bytes[pos + 4] == (byte)'E' && bytes[pos + 5] == (byte)'x'
                        && bytes[pos + 6] == (byte)'i' && bytes[pos + 7] == (byte)'f'
                        && bytes[pos + 8] == 0 && bytes[pos + 9] == 0)
                    {
                        return TryParseExif(bytes, pos + 10, len - 8, out date);
                    }
                    pos += 2 + len;
                }
            }
            catch { }
            return false;
        }

        private static bool TryParseExif(byte[] bytes, int tiffStart, int tiffLen, out DateTime date)
        {
            date = default;
            try
            {
                if (tiffLen < 8) return false;
                bool little = bytes[tiffStart] == (byte)'I' && bytes[tiffStart + 1] == (byte)'I';
                bool big = bytes[tiffStart] == (byte)'M' && bytes[tiffStart + 1] == (byte)'M';
                if (!little && !big) return false;
                ushort ReadU16(int off) => little
                    ? (ushort)(bytes[tiffStart + off] | (bytes[tiffStart + off + 1] << 8))
                    : (ushort)((bytes[tiffStart + off] << 8) | bytes[tiffStart + off + 1]);
                uint ReadU32(int off) => little
                    ? (uint)(bytes[tiffStart + off] | (bytes[tiffStart + off + 1] << 8) | (bytes[tiffStart + off + 2] << 16) | (bytes[tiffStart + off + 3] << 24))
                    : (uint)((bytes[tiffStart + off] << 24) | (bytes[tiffStart + off + 1] << 16) | (bytes[tiffStart + off + 2] << 8) | bytes[tiffStart + off + 3]);
                if (ReadU16(2) != 42) return false;
                int ifd0 = (int)ReadU32(4);
                string? ReadAscii(int ifdOff, int wantedTag)
                {
                    if (ifdOff < 0 || ifdOff + 2 > tiffLen) return null;
                    int count = ReadU16(ifdOff);
                    for (int i = 0; i < count; i++)
                    {
                        int e = ifdOff + 2 + i * 12;
                        if (e + 12 > tiffLen) return null;
                        int tag = ReadU16(e);
                        int type = ReadU16(e + 2);
                        uint cnt = ReadU32(e + 4);
                        if (tag != wantedTag || type != 2 || cnt == 0 || cnt > 64) continue;
                        int valOff = cnt <= 4 ? e + 8 : (int)ReadU32(e + 8);
                        if (valOff < 0 || valOff + (int)cnt > tiffLen) return null;
                        return Encoding.ASCII.GetString(bytes, tiffStart + valOff, (int)cnt).Trim('\0', ' ', '\r', '\n');
                    }
                    return null;
                }
                int? FindOffset(int ifdOff, int wantedTag)
                {
                    if (ifdOff < 0 || ifdOff + 2 > tiffLen) return null;
                    int count = ReadU16(ifdOff);
                    for (int i = 0; i < count; i++)
                    {
                        int e = ifdOff + 2 + i * 12;
                        if (e + 12 > tiffLen) return null;
                        if (ReadU16(e) == wantedTag) return (int)ReadU32(e + 8);
                    }
                    return null;
                }
                // Fecha original (0x9003): algunos programas la guardan en el
                // IFD Exif (via el puntero 0x8769) y otros, como Pillow, directo
                // en IFD0. Si no esta, fecha del archivo (0x0132) en IFD0.
                int? exifOff = FindOffset(ifd0, 0x8769);
                string? raw = ReadAscii(ifd0, 0x9003);
                raw ??= exifOff.HasValue ? ReadAscii(exifOff.Value, 0x9003) : null;
                raw ??= ReadAscii(ifd0, 0x0132);
                if (raw == null) return false;
                return DateTime.TryParseExact(raw, "yyyy:MM:dd HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out date);
            }
            catch { return false; }
        }

        // ---- Etiquetas ID3 (MP3) ----

        public static bool TryGetId3(string path, out string artist, out string title)
        {
            artist = "";
            title = "";
            try
            {
                byte[] bytes = System.IO.File.ReadAllBytes(path);
                if (bytes.Length >= 10 && bytes[0] == (byte)'I' && bytes[1] == (byte)'D' && bytes[2] == (byte)'3')
                {
                    int version = bytes[3];
                    int size = ((bytes[6] & 0x7F) << 21) | ((bytes[7] & 0x7F) << 14) | ((bytes[8] & 0x7F) << 7) | (bytes[9] & 0x7F);
                    int end = Math.Min(10 + size, bytes.Length);
                    int pos = 10;
                    while (pos + 10 <= end)
                    {
                        string id = Encoding.ASCII.GetString(bytes, pos, 4);
                        if (id[0] == '\0') break;
                        int frameSize = version >= 4
                            ? ((bytes[pos + 4] & 0x7F) << 21) | ((bytes[pos + 5] & 0x7F) << 14) | ((bytes[pos + 6] & 0x7F) << 7) | (bytes[pos + 7] & 0x7F)
                            : (bytes[pos + 4] << 24) | (bytes[pos + 5] << 16) | (bytes[pos + 6] << 8) | bytes[pos + 7];
                        if (frameSize <= 0 || pos + 10 + frameSize > end) break;
                        if (id == "TPE1" || id == "TIT2")
                        {
                            string text = DecodeId3Text(bytes, pos + 10, frameSize);
                            if (id == "TPE1") artist = text;
                            else title = text;
                        }
                        pos += 10 + frameSize;
                    }
                }
                if (string.IsNullOrWhiteSpace(artist) && string.IsNullOrWhiteSpace(title)
                    && bytes.Length >= 128
                    && bytes[^128] == (byte)'T' && bytes[^127] == (byte)'A' && bytes[^126] == (byte)'G')
                {
                    title = Encoding.Latin1.GetString(bytes, bytes.Length - 125, 30).Trim('\0', ' ');
                    artist = Encoding.Latin1.GetString(bytes, bytes.Length - 95, 30).Trim('\0', ' ');
                }
            }
            catch { }
            return !string.IsNullOrWhiteSpace(artist) || !string.IsNullOrWhiteSpace(title);
        }

        private static string DecodeId3Text(byte[] bytes, int off, int len)
        {
            if (len <= 1) return "";
            int enc = bytes[off];
            try
            {
                return enc switch
                {
                    1 => DecodeUtf16(bytes, off + 1, len - 1),
                    2 => Encoding.BigEndianUnicode.GetString(bytes, off + 1, len - 1).Trim('\0', ' '),
                    3 => Encoding.UTF8.GetString(bytes, off + 1, len - 1).Trim('\0', ' '),
                    _ => Encoding.Latin1.GetString(bytes, off + 1, len - 1).Trim('\0', ' '),
                };
            }
            catch { return ""; }
        }

        private static string DecodeUtf16(byte[] bytes, int off, int len)
        {
            if (len >= 2 && bytes[off] == 0xFF && bytes[off + 1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, off + 2, len - 2).Trim('\0', ' ');
            if (len >= 2 && bytes[off] == 0xFE && bytes[off + 1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, off + 2, len - 2).Trim('\0', ' ');
            return Encoding.Unicode.GetString(bytes, off, len).Trim('\0', ' ');
        }
    }
}
