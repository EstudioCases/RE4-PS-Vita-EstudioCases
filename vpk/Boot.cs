using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace EstudioCases
{
    internal static partial class Vpk
    {
        const int Menu = 0xb7a000, Buttons = 0xb86000, LabelCode = 0xb8a000;

        // Solo se incluyen las rutinas nuevas. La tabla de glifos y sus píxeles
        // se obtienen de font/common_p.fnt dentro de data.pak en el PC del usuario.
        static void Font(byte[] b, string root)
        {
            byte[] f = Segment(Path.Combine(root, "data.pak"), 1795115008, 98848,
                "4b376ea6d2361f3fb2d74bfe5eb65f3b51dc32700968dcf1e17d27bef4ad0fed");
            int pixels = Menu + 9364;
            Action<int, int> insert = delegate (int code, int cell)
            {
                int origin = 160 + (cell / 32) * 32 * 512 + (cell % 32) * 16;
                int left = f[0x180a0 + 2 * cell], right = f[0x180a1 + 2 * cell];
                int x0 = 32, y0 = 32, x1 = 0, y1 = 0;
                for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        if (((f[origin + y * 512 + x / 2] >> (4 * (x & 1))) & 15) == 0) continue;
                        x0 = Math.Min(x0, x & ~1);
                        x1 = Math.Max(x1, (x + 2) & ~1);
                        y0 = Math.Min(y0, y);
                        y1 = Math.Max(y1, y + 1);
                    }
                int metric = Menu + 7076 + 8 * code;
                Set16(b, metric, pixels - (Menu + 9364));
                b[metric + 2] = (byte)(x0 - left);
                b[metric + 3] = (byte)y0;
                b[metric + 4] = (byte)(x1 - x0);
                b[metric + 5] = (byte)(y1 - y0);
                b[metric + 6] = (byte)(right - left);
                for (int y = y0; y < y1; y++)
                {
                    Buffer.BlockCopy(f, origin + y * 512 + x0 / 2, b, pixels, (x1 - x0) / 2);
                    pixels += (x1 - x0) / 2;
                }
            };
            for (int i = 0; i < 26; i++) insert('A' + i, 39 + i);
            for (int i = 0; i < 26; i++) insert('a' + i, 65 + i);
            for (int i = 0; i < 10; i++) insert('0' + i, 3 + i);
            const string symbols = ".,:-+/!?<>*@#$%&~{}";
            int[] cells = { 21, 20, 13, 17, 16, 18, 25, 26, 33, 34, 1, 183, 184, 185, 190, 168, 169, 170, 171 };
            for (int i = 0; i < symbols.Length; i++) insert(symbols[i], cells[i]);
            int extended = 128;
            foreach (int i in new[] { 111, 112, 113, 114, 115, 117, 118, 119, 120, 121, 139, 140, 127, 133 })
                insert(extended++, i);
            if (pixels != Menu + 29286) throw new InvalidDataException("Métricas de fuente incorrectas.");
        }

        static void Exchange(byte[] b, int p, int q, int count)
        {
            for (int i = 0; i < count; i++)
            {
                byte tmp = b[p + i];
                b[p + i] = b[q + i];
                b[q + i] = tmp;
            }
        }

        // Reconstrucción de la ayuda de botones desde text.bin de cada idioma.
        // Las etiquetas del juego no forman parte del instalador.
        static void Labels(byte[] b, string root)
        {
            int header = LabelCode + 56, cursor = header + 16 * 10;
            Action<string, int, int, string> append = delegate (string lang, int pos, int n, string sha)
            {
                var old = Segment(Path.Combine(root, "langs", lang, "lang.pak"), pos, n, sha);
                var revised = (byte[])old.Clone();
                if (lang == "esp")
                {
                    int dest = 72;
                    foreach (char c in "AMERICANO (PS3) * aceptar, ~ volver.")
                    {
                        int id = c == '*' ? 313 : c == '~' ? 312 : c == '3' ? 134 : c + 96;
                        // Letras, espacio, paréntesis, coma y punto.
                        if (c >= 'A' && c <= 'Z') id = c + 102;
                        else if (c == '(' || c == ')') id = c + 112;
                        else if (c == ',' || c == '.') id = c == ',' ? 148 : 149;
                        Set16(revised, dest, id);
                        dest += 2;
                    }
                    Set16(revised, dest, 8);
                    Set16(revised, dest + 2, 1);
                }
                else
                {
                    var keys = new List<int>();
                    for (int j = 0; j < n; j += 2)
                    {
                        int c = BitConverter.ToUInt16(old, j);
                        if (c == 311 || c == 312 || c == 313 || c == 318 ||
                            c == 0xf0b7 || c == 0xf0b8 || c == 0xf0b9 || c == 0xf0be) keys.Add(j);
                    }
                    Exchange(revised, keys[2], keys[3], 2);
                }
                Buffer.BlockCopy(old, 2, b, header, 2);
                Buffer.BlockCopy(old, 12, b, header + 2, 2);
                Set32(b, header + 4, cursor + n - header - 16);
                Set32(b, header + 8, cursor - header - 16);
                Set32(b, header + 12, n / 2);
                Buffer.BlockCopy(old, 0, b, cursor, n);
                Buffer.BlockCopy(revised, 0, b, cursor + n, n);
                cursor = (cursor + 2 * n + 3) & ~3;
                header += 16;
            };
            append("chs", 12952488, 68, "98bbf50d814c89f5e4f3cbf3c504154f281ddf58839772791f94de5e2394c15a");
            append("cht", 12940202, 68, "20499cec3e952847133c8e711b7131afac848704601316f1ea4e00318b08c881");
            append("esp", 23090642, 148, "658718531e595730b7ed46126d14e7764fdb9d0ec34e9523a9588125a1a271ab");
            append("fra", 26215748, 146, "4a2ebd0fdb2f0459861b13a15f1969b39b629361adcccbeedb12852f8657ca6f");
            append("ger", 26150154, 166, "cea6fa8895577f854d95d897ef61c7b61702e5955dedcd45689bb6fb583352b5");
            append("ita", 26185742, 146, "ef86d8617c23007453155a5803929335743651ef6c539b0cd2d7a85a78a66231");
            append("jpn", 32623094, 112, "c573eda2de1e32edfc7445b8a96ee74db91254a8b0201546691d8a4cb354d560");
            append("ptb", 22275434, 142, "dd37a3dd4c591b9f8e4e6280f07cc159675b4d82a5d5b5b3fbfad4830603fa1b");
            append("rus", 24332610, 158, "0137f5d258348148f8dc815443d60eb8883d39202534f9d0a8f3c9e017c1710c");
        }

        static void Jump(byte[] b, int from, int to, bool link)
        {
            int delta = to - from - 4;
            int sign = (delta >> 24) & 1;
            int j1 = 1 ^ ((delta >> 23) & 1) ^ sign;
            int j2 = 1 ^ ((delta >> 22) & 1) ^ sign;
            Set16(b, from, 0xf000 | (sign << 10) | ((delta >> 12) & 1023));
            Set16(b, from + 2, (link ? 0xd000 : 0x9000) | (j1 << 13) | (j2 << 11) | ((delta >> 1) & 2047));
        }

        static void Controller(byte[] b)
        {
            foreach (int loc in new[] { 0x2947a0, 0x294eb8, 0x295192 }) Jump(b, loc, Buttons, true);
            foreach (int loc in new[] { 0x453c2, 0x45814, 0x45850 }) b[loc] ^= 0x10;
            foreach (int loc in new[] { 0x4588c, 0x462de }) b[loc] ^= 0x18;
            Set32(b, 0x4572a, 0x01d4ff56);
            Set32(b, 0x457c4, 0x41baff59);

            Exchange(b, 0x337ea6, 0x337eca, 4);
            Exchange(b, 0xa0dc1e, 0xa0dc48, 2);
            Exchange(b, 0x43fbc, 0x43fc2, 4);
            Exchange(b, 0x4425a, 0x44264, 8);
            Exchange(b, 0x44e02, 0x44e0e, 2);
            Exchange(b, 0x44e2a, 0x44e36, 2);
            Exchange(b, 0x4589c, 0x458a8, 4);
            Exchange(b, 0x4599a, 0x459a6, 4);
            Exchange(b, 0x4a18a, 0x4a1e8, 2);
            Exchange(b, 0x4a89c, 0x4a8ac, 2);
            Exchange(b, 0x4b7ee, 0x4b844, 2);

            // Las instrucciones desplazadas se recuperan del VPK local.
            Buffer.BlockCopy(b, 0x45944, b, LabelCode + 46, 6);
            Jump(b, LabelCode + 52, 0x4594a, false);
            Jump(b, 0x45944, LabelCode, false);
            Set16(b, 0x45948, 0xbf00);
            Action<int, int, int> profile = delegate (int p, int saved, int offset)
            {
                Buffer.BlockCopy(b, p, b, Menu + saved, 4);
                Jump(b, p, Menu + offset, false);
            };
            profile(0x33798c, 80, 80);
            profile(0x33824e, 112, 112);
            profile(0x802be, 168, 148);
            profile(0x80630, 196, 176);
        }

        static byte[] MakeBoot(byte[] archive, string root)
        {
            const int newEnd = 0xb8b000, data = 0xb79c50, moved = data + 0x20000, rel = 18326352;
            var b = new byte[BootSize + 12];
            Buffer.BlockCopy(archive, BootStart, b, 0, BootSize);
            Buffer.BlockCopy(b, data, b, moved, 0x1f620);
            Array.Clear(b, 0xb78d4c, newEnd - 0xb78d4c);

            var code = Check(Resource("EC.Menu"), "14a174ca8287514037c06e4251316cf4f6f31dfe7693875ad87257e1381d2328",
                "Recurso del menú incorrecto.");
            var icons = Check(Resource("EC.Botones"), "c8bb248b386cb26f068b5b5a2a8980b883a031596005bb01253eaa624f51a30f",
                "Recurso de los botones incorrecto.");
            Buffer.BlockCopy(code, 0, b, Menu, 7076);
            Buffer.BlockCopy(code, 7076, b, Menu + 8356, 1008);
            Buffer.BlockCopy(code, 8084, b, LabelCode, 46);
            Buffer.BlockCopy(icons, 0, b, Buttons, icons.Length);
            Font(b, root);
            Labels(b, root);
            Controller(b);

            var calls = new Dictionary<int, int> {
                {0x1805f0,0xb7b19c}, {0x21f084,0xb7b19c}, {0x334ec4,0xb7af0c},
                {0x27fe02,0xb7b218}, {0x334c1a,0xb7b218}, {0x32fdc8,0xb7b44c},
                {0x32fb56,0xb7b4ac}, {0x32fef6,0xb7b55c}, {0x32fd98,0xb7b528},
                {0x160484,Menu+4}, {0x1604cc,Menu+4}
            };
            foreach (int p in new[] { 0x368600, 0x3dd50c, 0x43dce8, 0x43e200, 0x4408b8, 0x47df48, 0x8c73e8 })
                calls.Add(p, Menu + 26);
            foreach (int p in new[] { 0x3933ae, 0x3940ec, 0x444586 })
                calls.Add(p, Menu + 48);
            foreach (var call in calls) Jump(b, call.Key, call.Value, true);
            for (int r = rel; r < BootSize; r += 12)
            {
                int dest;
                if (BitConverter.ToInt32(b, r) == 0xa00 &&
                    calls.TryGetValue(BitConverter.ToInt32(b, r + 8) + 0x2000, out dest))
                    Set32(b, r + 4, dest - 0x2003);
            }
            Set32(b, BootSize, 0x210);
            Set32(b, BootSize + 4, 0xe71e90);
            Set32(b, BootSize + 8, Menu + 76 - 0x2000);
            foreach (int p in new[] { 0xe0, 0x1034 })
            {
                Set32(b, p + 16, newEnd - 0x2000);
                Set32(b, p + 20, newEnd - 0x2000);
                Set32(b, p + 36, moved - 0x1000);
                Set32(b, p + 52, 0xe71f00);
                Set32(b, p + 80, b.Length - rel);
            }
            Set32(b, 0x148, newEnd - 0x2000);
            Set32(b, 0x160, moved);
            Set32(b, 0x188, b.Length - rel);
            Set32(b, 24, b.Length - 4096);
            Set32(b, 32, b.Length);
            using (var h = SHA256.Create())
                Buffer.BlockCopy(h.ComputeHash(b, 4096, b.Length - 4096), 0, b, 0x1d4, 32);

            return Check(b, BootHash, "El ejecutable generado no coincide con la versión verificada.");
        }
    }
}
