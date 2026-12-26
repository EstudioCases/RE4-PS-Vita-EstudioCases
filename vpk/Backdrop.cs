using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace EstudioCases
{
    internal static partial class Vpk
    {
        // Decodifica cinco texturas del paquete de idioma del usuario. La
        // imagen de Estudio Cases es el único recurso gráfico que se incluye.
        private sealed class Backdrop
        {
            const int W = 960, H = 544;
            static readonly int[] rules = { 112, 401, 478 };
            readonly byte[] title, option;
            readonly int[] cloud, marble;

            public Backdrop(string root)
            {
                string pak = Path.Combine(root, "langs", "esp", "lang.pak");
                option = Segment(pak, 12691456, 298304, "225e8a9a1f16b8268ef26094305caed913e5e51c9a6281de679d51ad087a30f0");
                title = Segment(pak, 14839808, 2700416, "c4cdd5015463ee537425899b09e0013955b83f58683121f7fabcee91249ef214");
                cloud = Texture(title, 0xdbe80, 0, 0, W, H);
                marble = Texture(option, 0x3f260, 0, 0, W, H);
            }

            static int Five(int n) { return ((n & 31) * 255 + 15) / 31; }
            static int Rgb565(int n)
            {
                return (255 << 24) | (Five(n >> 11) << 16) | ((((n >> 5) & 63) * 255 / 63) << 8) | Five(n);
            }

            static int Mix(int a, int b, int mul, int div)
            {
                return (255 << 24) | (((mul * ((a >> 16) & 255) + ((b >> 16) & 255)) / div) << 16)
                    | (((mul * ((a >> 8) & 255) + ((b >> 8) & 255)) / div) << 8)
                    | (mul * (a & 255) + (b & 255)) / div;
            }

            static int[] Decode(byte[] src, int at, out int width, out int height)
            {
                int header = at + BitConverter.ToInt32(src, at + 12);
                int pal = at + BitConverter.ToInt32(src, at + 16);
                width = BitConverter.ToUInt16(src, header + 2);
                height = BitConverter.ToUInt16(src, header);
                int fmt = BitConverter.ToInt32(src, header + 4);
                int pixels = at + BitConverter.ToInt32(src, header + 8);
                int stride = (width + 7) & ~7;
                int[] image = new int[width * height];
                if (fmt == 14)
                {
                    // Bloques BC1 lineales de 4 x 4, alineados a ocho píxeles.
                    int[] colors = new int[4];
                    for (int y = 0; y < height; y += 4)
                        for (int x = 0; x < width; x += 4)
                        {
                            int p = pixels + 8 * ((y / 4) * (stride / 4) + x / 4);
                            int a = BitConverter.ToUInt16(src, p), b = BitConverter.ToUInt16(src, p + 2);
                            colors[0] = Rgb565(a);
                            colors[1] = Rgb565(b);
                            colors[2] = a > b ? Mix(colors[0], colors[1], 2, 3) : Mix(colors[0], colors[1], 1, 2);
                            colors[3] = a > b ? Mix(colors[1], colors[0], 2, 3) : 0;
                            for (int j = 0; j < 4 && j + y < height; j++)
                                for (int i = 0; i < 4 && i + x < width; i++)
                                    image[(y + j) * width + x + i] = colors[(src[p + 4 + j] >> (2 * i)) & 3];
                        }
                }
                else
                {
                    // Texturas indexadas de 4 u 8 bits con paleta RGB5A3.
                    int n = BitConverter.ToInt32(src, pal);
                    int start = at + BitConverter.ToInt32(src, pal + 8);
                    int[] colors = new int[n];
                    for (int i = 0; i < n; i++)
                    {
                        int v = (src[start + 2 * i] << 8) + src[start + 2 * i + 1];
                        colors[i] = v >= 32768
                            ? (255 << 24) | (Five(v >> 10) << 16) | (Five(v >> 5) << 8) | Five(v)
                            : (((v >> 12) * 255 / 7) << 24) | ((((v >> 8) & 15) * 17) << 16)
                                | ((((v >> 4) & 15) * 17) << 8) | ((v & 15) * 17);
                    }
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                        {
                            int i = y * stride + x;
                            int index = fmt == 8 ? (src[pixels + i / 2] >> (4 * (i & 1))) & 15 : src[pixels + i];
                            image[y * width + x] = colors[index];
                        }
                }
                return image;
            }

            static int[] Texture(byte[] src, int offset, int x, int y, int w, int h)
            {
                int width, height;
                int[] pixels = Decode(src, offset, out width, out height);
                using (var b = new Bitmap(width, height, PixelFormat.Format32bppArgb))
                {
                    var r = new Rectangle(0, 0, width, height);
                    var data = b.LockBits(r, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                    b.UnlockBits(data);
                    return Draw(b, x, y, w, h);
                }
            }

            static int[] Draw(Bitmap input, int x, int y, int w, int h)
            {
                using (var layer = new Bitmap(W, H, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(layer))
                    using (var attr = new ImageAttributes())
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        attr.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(input, new Rectangle(x, y, w, h), 0, 0, input.Width, input.Height, GraphicsUnit.Pixel, attr);
                    }
                    int[] output = new int[W * H];
                    var data = layer.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    Marshal.Copy(data.Scan0, output, 0, W * H);
                    layer.UnlockBits(data);
                    return output;
                }
            }

            static byte[] Rgba(int[] px)
            {
                byte[] v = new byte[W * H * 4];
                for (int i = 0; i < px.Length; i++)
                {
                    v[4 * i] = (byte)(px[i] >> 16);
                    v[4 * i + 1] = (byte)(px[i] >> 8);
                    v[4 * i + 2] = (byte)px[i];
                    v[4 * i + 3] = 255;
                }
                return v;
            }

            static double sat(double v) { return Math.Max(0, Math.Min(1, v)); }
            static int bytev(double v) { return (int)Math.Max(0, Math.Min(255, v + .5)); }
            static int pix(double r, double g, double b) { return unchecked((int)0xff000000) | (bytev(r) << 16) | (bytev(g) << 8) | bytev(b); }
            static double soft(double x) { x = sat(x); return x * x * (3 - 2 * x); }
            static double ss(double x) { return x * x; }
            static double noise(int x, int y) { uint n = (uint)(x + 13437 * y + 523); n = (n ^ (n >> 16)) * 0x7feb352d; n = (n ^ (n >> 15)) * 0x846ca68b; n = n ^ (n >> 16); return (n & 65535) / 32767.5 - 1; }
            static int blend(int basec, int over, double strength, double intensity)
            {
                double a = (((uint)over) >> 24) / 255.0 * strength;
                if (a <= 0) return basec;
                double c = 1 - a; a *= intensity;
                return pix(((basec >> 16) & 255) * c + ((over >> 16) & 255) * a, ((basec >> 8) & 255) * c + ((over >> 8) & 255) * a, (basec & 255) * c + (over & 255) * a);
            }
            static double red(int c) { return (c >> 16) & 255; }
            static double green(int c) { return (c >> 8) & 255; }
            static double blue(int c) { return c & 255; }
            static double lum(int c) { return .27 * red(c) + .6 * green(c) + .13 * blue(c); }
            public byte[] Intro()
            {
                int[] emblem;
                using (var png = new MemoryStream(Resource("EC.Logo")))
                using (var bitmap = new Bitmap(png))
                    emblem = Draw(bitmap, 306, 104, 348, 337);
                int[] buf = new int[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        double d = ss((x - 480) / 303.0) + ss((y - 272) / 249.0);
                        double r = Math.Exp(-.85 * d * d);
                        double glow = Math.Exp(-.88 * d);
                        double vapor = lum(cloud[i]);
                        double detail = (lum(marble[i]) - 24) * .29 + noise(x, y) * 5;
                        double v = 2 + (glow * .34 + .65 * r) * (202 + detail) + .26 * vapor * soft((2.3 - d));
                        double border = .14 + .86 * soft(Math.Min(y, 543 - y) / 89.0);
                        double bg = v * border;
                        int c = pix(bg * 1.03, bg * 1.02, bg * .946);
                        buf[i] = blend(c, emblem[i], 1, 1);
                    }
                return Rgba(buf);
            }
            public byte[] Options()
            {
                int[] four = Texture(title, 0x4fd20, 56, 47, 215, 333), letter = Texture(option, 0x1ce80, 452, 42, 320, 58);
                int[] village = Texture(title, 0x1d96a0, -26, -15, 1152, 461), buf = new int[W * H];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        double edge = soft((1.61 - ss((x - 480) / 490.0) - ss((y - 242) / 300.0)) / .99);
                        double v = lum(village[i]);
                        double left = soft((382 - x + (lum(marble[i]) - 22) * .86) / 260.0);
                        double lit = soft(1 - ss((y - 225) / 269.0));
                        double ash = (.12 + .78 * edge) * soft((440 - y) / 155.0) * left;
                        double n = noise(x, y);
                        double factor = (.22 + .51 * edge + .08 * n) * (.95 - .62 * left);
                        double streak = ss(soft((y - 378) / 90.0));
                        double gray = 4.5 + lit * 3.35 + n * 2.9;
                        double R = red(marble[i]) * factor + gray + ash * (v * .57 + 4);
                        double G = green(marble[i]) * factor + gray * .82 + ash * (v * .47 + 5);
                        double B = blue(marble[i]) * factor + gray * .72 + ash * (v * .33 + 6);
                        double edge2 = (.68 + .32 * edge) * (1 - .53 * streak);
                        int c = pix(R * edge2, G * edge2, B * edge2);
                        if (x > 5 && y > 6 && ((uint)four[i - 5 - 6 * W] >> 24) > 32) c = blend(c, pix(0, 0, 0), .7, 1);
                        c = blend(c, four[i], .985, 1.05);
                        c = blend(c, letter[i], 1, 1.19);
                        // Basamento del texto y filetes de metal del menú.
                        if (y >= 402 && y < 478) c = blend(c, pix(0, 0, 0), .5, 1);
                        foreach (int line in rules)
                        {
                            int d = Math.Abs(y - line);
                            if (d > 2) continue;
                            int l = line == 112 ? 315 : 35, r = line == 112 ? 905 : 925;
                            double m = soft(Math.Min(x - l, r - x) / 71.0);
                            c = blend(c, pix(190, 157, 115), m * (d == 0 ? .72 : .08) * (.82 + .24 * n), 1);
                        }
                        buf[i] = c;
                    }
                return Rgba(buf);
            }
        }
    }
}
