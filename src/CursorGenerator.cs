using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace NeonCyberpunkCursors
{
    class CursorSpec
    {
        public string Id;
        public string DisplayName;
        public string RegistryKey;
        public int HotX256;
        public int HotY256;
        public Action<Graphics, Graphics, float> DrawFrame; // (emissionG, bodyG, t in [0,1))
    }

    class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadCursorFromFile(string lpFileName);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool DestroyCursor(IntPtr hCursor);

        const int CANVAS = 256;
        const int FRAMES = 120;   // 120 frames per 1.0s cycle for TRUE 120 FPS playback!
        const uint JIF_RATE = 1;  // Fastest native Windows .ani hardware tick (1 jiffy)

        // Cute Candy-Neon Cyberpunk Palette (Soft Aqua, Candy Pink, Dreamy Lavender, Berry Jelly Fill)
        static readonly Color ColCyan = Color.FromArgb(255, 45, 245, 255);
        static readonly Color ColMagenta = Color.FromArgb(255, 255, 75, 185);
        static readonly Color ColViolet = Color.FromArgb(255, 182, 102, 255);
        static readonly Color ColMint = Color.FromArgb(255, 110, 255, 212);
        static readonly Color ColPeach = Color.FromArgb(255, 255, 168, 210);
        static readonly Color ColHotWhite = Color.FromArgb(255, 248, 252, 255);
        static readonly Color ColJellyDark = Color.FromArgb(255, 22, 19, 44);
        static readonly Color ColJellyMid = Color.FromArgb(255, 42, 34, 78);
        static readonly Color ColCoralRed = Color.FromArgb(255, 255, 68, 128);
        static readonly Color ColStarGold = Color.FromArgb(255, 255, 218, 110);

        static int Main(string[] args)
        {
            string rootDir = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
            string cursorsDir = Path.Combine(rootDir, "Cursors");
            string previewAssetsDir = Path.Combine(rootDir, "src", "preview_assets");
            Directory.CreateDirectory(cursorsDir);
            Directory.CreateDirectory(previewAssetsDir);

            List<CursorSpec> specs = BuildSpecs();
            Console.WriteLine("Generating " + specs.Count + " Cute Rounded Neon cursors (120-frame 120fps strips + max-rate multi-DPI .ani)...");

            int cols = 3;
            int rows = (specs.Count + cols - 1) / cols;
            int cardW = 300, cardH = 120;
            using (Bitmap sheet = new Bitmap(cols * cardW, rows * cardH, PixelFormat.Format32bppArgb))
            using (Graphics sg = Graphics.FromImage(sheet))
            {
                sg.SmoothingMode = SmoothingMode.HighQuality;
                sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                sg.Clear(Color.FromArgb(255, 14, 13, 28));

                for (int sIdx = 0; sIdx < specs.Count; sIdx++)
                {
                    CursorSpec spec = specs[sIdx];
                    byte[][] curFrameArr = new byte[FRAMES][];
                    Bitmap[] stripFrames64 = new Bitmap[FRAMES];

                    Parallel.For(0, FRAMES, f =>
                    {
                        float t = (float)f / FRAMES;
                        using (Bitmap hiRes = RenderFrame256(spec, t))
                        using (Bitmap b48 = DownsampleAlphaWeighted(hiRes, 48))
                        using (Bitmap b32 = DownsampleAlphaWeighted(hiRes, 32))
                        {
                            Bitmap b64 = DownsampleAlphaWeighted(hiRes, 64);
                            curFrameArr[f] = BuildMultiResCur(
                                new Bitmap[] { b64, b48, b32 },
                                new int[] {
                                    spec.HotX256 * 64 / 256,
                                    spec.HotX256 * 48 / 256,
                                    spec.HotX256 * 32 / 256
                                },
                                new int[] {
                                    spec.HotY256 * 64 / 256,
                                    spec.HotY256 * 48 / 256,
                                    spec.HotY256 * 32 / 256
                                }
                            );
                            stripFrames64[f] = b64;
                        }
                    });

                    // For Windows .ani (where 1 jiffy = 1/60s max kernel tick), pack 60 even frames so 1 loop = 1.0s snappy speed
                    List<byte[]> curFrames = new List<byte[]>(FRAMES / 2);
                    for (int f = 0; f < FRAMES; f += 2)
                        curFrames.Add(curFrameArr[f]);

                    Bitmap frame0Bmp64 = (Bitmap)stripFrames64[0].Clone();
                    Bitmap frameMidBmp64 = (Bitmap)stripFrames64[FRAMES / 3].Clone();

                    // Save full 120-frame strip (7680x64) for true 120 FPS preview
                    using (Bitmap strip = new Bitmap(FRAMES * 64, 64, PixelFormat.Format32bppArgb))
                    using (Graphics stripG = Graphics.FromImage(strip))
                    {
                        stripG.CompositingMode = CompositingMode.SourceCopy;
                        for (int f = 0; f < FRAMES; f++)
                        {
                            stripG.DrawImageUnscaled(stripFrames64[f], f * 64, 0);
                            stripFrames64[f].Dispose();
                        }
                        string stripPath = Path.Combine(previewAssetsDir, spec.Id + "_strip.png");
                        strip.Save(stripPath, ImageFormat.Png);
                    }

                    string curPath = Path.Combine(cursorsDir, spec.Id + ".cur");
                    string aniPath = Path.Combine(cursorsDir, spec.Id + ".ani");
                    File.WriteAllBytes(curPath, curFrames[0]);
                    byte[] aniBytes = BuildAniFile(curFrames, JIF_RATE, "Cute Neon Bubble - " + spec.DisplayName, "Neon Cyberpunk Studio");
                    File.WriteAllBytes(aniPath, aniBytes);

                    IntPtr hCur = LoadCursorFromFile(curPath);
                    IntPtr hAni = LoadCursorFromFile(aniPath);
                    bool okCur = hCur != IntPtr.Zero;
                    bool okAni = hAni != IntPtr.Zero;
                    if (okCur) DestroyCursor(hCur);
                    if (okAni) DestroyCursor(hAni);

                    Console.WriteLine(string.Format("  [{0,2}/{1}] {2,-14} -> .cur ({3}) .ani ({4}, {5} KB)",
                        sIdx + 1, specs.Count, spec.Id, okCur ? "OK" : "FAIL", okAni ? "OK" : "FAIL", aniBytes.Length / 1024));

                    if (!okCur || !okAni)
                        return 2;

                    // QA Card
                    int cx = (sIdx % cols) * cardW;
                    int cy = (sIdx / cols) * cardH;
                    using (SolidBrush darkB = new SolidBrush(Color.FromArgb(255, 18, 16, 36)))
                    using (SolidBrush lightB = new SolidBrush(Color.FromArgb(255, 246, 246, 253)))
                    using (Pen borderP = new Pen(Color.FromArgb(255, 65, 55, 110), 1f))
                    using (Font font = new Font("Segoe UI", 9.5f, FontStyle.Bold))
                    using (SolidBrush txtB = new SolidBrush(ColCyan))
                    {
                        sg.FillRectangle(darkB, cx + 4, cy + 4, (cardW - 8) / 2, cardH - 8);
                        sg.FillRectangle(lightB, cx + 4 + (cardW - 8) / 2, cy + 4, (cardW - 8) / 2, cardH - 8);
                        sg.DrawRectangle(borderP, cx + 4, cy + 4, cardW - 8, cardH - 8);
                        sg.DrawString(spec.Id + " (" + spec.DisplayName + ")", font, txtB, cx + 10, cy + 8);

                        if (frame0Bmp64 != null)
                        {
                            sg.DrawImage(frame0Bmp64, cx + 22, cy + 36, 64, 64);
                            sg.DrawImage(frame0Bmp64, cx + 165, cy + 36, 64, 64);
                            int hx = spec.HotX256 * 64 / 256;
                            int hy = spec.HotY256 * 64 / 256;
                            using (Pen hp = new Pen(Color.FromArgb(210, 255, 0, 70), 1f))
                            {
                                sg.DrawLine(hp, cx + 165 + hx - 3, cy + 36 + hy, cx + 165 + hx + 3, cy + 36 + hy);
                                sg.DrawLine(hp, cx + 165 + hx, cy + 36 + hy - 3, cx + 165 + hx, cy + 36 + hy + 3);
                            }
                            frame0Bmp64.Dispose();
                        }
                        if (frameMidBmp64 != null)
                        {
                            sg.DrawImage(frameMidBmp64, cx + 88, cy + 36, 64, 64);
                            frameMidBmp64.Dispose();
                        }
                    }
                }

                string qaPath = Path.Combine(previewAssetsDir, "qa_contact_sheet.png");
                sheet.Save(qaPath, ImageFormat.Png);
                Console.WriteLine("Saved QA contact sheet: " + qaPath);
            }

            return 0;
        }

        // =========================================================================
        // RENDER PIPELINE: 256x256 Vector + Soft Drop Shadow + Dual Neon Bloom
        // =========================================================================
        static Bitmap RenderFrame256(CursorSpec spec, float t)
        {
            using (Bitmap emission = new Bitmap(CANVAS, CANVAS, PixelFormat.Format32bppArgb))
            using (Bitmap body = new Bitmap(CANVAS, CANVAS, PixelFormat.Format32bppArgb))
            {
                using (Graphics eg = Graphics.FromImage(emission))
                using (Graphics bg = Graphics.FromImage(body))
                {
                    ConfigureGraphics(eg);
                    ConfigureGraphics(bg);
                    eg.Clear(Color.Transparent);
                    bg.Clear(Color.Transparent);
                    spec.DrawFrame(eg, bg, t);
                }

                using (Bitmap shadow = ExtractShadow(body, 3, 5, 0.45f))
                using (Bitmap shadowBlur = BoxBlurSeparable(shadow, 6, 2))
                using (Bitmap wideBloom = BoxBlurSeparable(emission, 12, 3))
                using (Bitmap tightBloom = BoxBlurSeparable(emission, 4, 2))
                {
                    Bitmap result = new Bitmap(CANVAS, CANVAS, PixelFormat.Format32bppArgb);
                    CompositeLayers(result, shadowBlur, wideBloom, tightBloom, body);
                    return result;
                }
            }
        }

        static void ConfigureGraphics(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        }

        static Bitmap ExtractShadow(Bitmap src, int dx, int dy, float opacity)
        {
            Bitmap dst = new Bitmap(CANVAS, CANVAS, PixelFormat.Format32bppArgb);
            BitmapData sData = src.LockBits(new Rectangle(0, 0, CANVAS, CANVAS), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dData = dst.LockBits(new Rectangle(0, 0, CANVAS, CANVAS), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] sBuf = new byte[CANVAS * CANVAS * 4];
            byte[] dBuf = new byte[CANVAS * CANVAS * 4];
            Marshal.Copy(sData.Scan0, sBuf, 0, sBuf.Length);

            for (int y = 0; y < CANVAS; y++)
            {
                int ty = y + dy;
                if (ty < 0 || ty >= CANVAS) continue;
                for (int x = 0; x < CANVAS; x++)
                {
                    int tx = x + dx;
                    if (tx < 0 || tx >= CANVAS) continue;
                    byte a = sBuf[(y * CANVAS + x) * 4 + 3];
                    if (a == 0) continue;
                    int di = (ty * CANVAS + tx) * 4;
                    dBuf[di + 0] = 28;
                    dBuf[di + 1] = 10;
                    dBuf[di + 2] = 22;
                    dBuf[di + 3] = (byte)Math.Min(255, (int)(a * opacity));
                }
            }

            Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
            src.UnlockBits(sData);
            dst.UnlockBits(dData);
            return dst;
        }

        static Bitmap BoxBlurSeparable(Bitmap src, int radius, int iterations)
        {
            int w = src.Width, h = src.Height;
            BitmapData sData = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] raw = new byte[w * h * 4];
            Marshal.Copy(sData.Scan0, raw, 0, raw.Length);
            src.UnlockBits(sData);

            int n = w * h;
            float[] r = new float[n], g = new float[n], b = new float[n], a = new float[n];
            float[] tr = new float[n], tg = new float[n], tb = new float[n], ta = new float[n];

            for (int i = 0; i < n; i++)
            {
                float al = raw[i * 4 + 3] / 255f;
                b[i] = raw[i * 4 + 0] * al;
                g[i] = raw[i * 4 + 1] * al;
                r[i] = raw[i * 4 + 2] * al;
                a[i] = raw[i * 4 + 3];
            }

            float inv = 1f / (2 * radius + 1);
            for (int it = 0; it < iterations; it++)
            {
                for (int y = 0; y < h; y++)
                {
                    int row = y * w;
                    float sr = 0, sg = 0, sb = 0, sa = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int cx = k < 0 ? 0 : (k >= w ? w - 1 : k);
                        int idx = row + cx;
                        sr += r[idx]; sg += g[idx]; sb += b[idx]; sa += a[idx];
                    }
                    for (int x = 0; x < w; x++)
                    {
                        int outIdx = row + x;
                        tr[outIdx] = sr * inv; tg[outIdx] = sg * inv; tb[outIdx] = sb * inv; ta[outIdx] = sa * inv;
                        int remX = x - radius; if (remX < 0) remX = 0;
                        int addX = x + radius + 1; if (addX >= w) addX = w - 1;
                        sr += r[row + addX] - r[row + remX];
                        sg += g[row + addX] - g[row + remX];
                        sb += b[row + addX] - b[row + remX];
                        sa += a[row + addX] - a[row + remX];
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sr = 0, sg = 0, sb = 0, sa = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int cy = k < 0 ? 0 : (k >= h ? h - 1 : k);
                        int idx = cy * w + x;
                        sr += tr[idx]; sg += tg[idx]; sb += tb[idx]; sa += ta[idx];
                    }
                    for (int y = 0; y < h; y++)
                    {
                        int outIdx = y * w + x;
                        r[outIdx] = sr * inv; g[outIdx] = sg * inv; b[outIdx] = sb * inv; a[outIdx] = sa * inv;
                        int remY = y - radius; if (remY < 0) remY = 0;
                        int addY = y + radius + 1; if (addY >= h) addY = h - 1;
                        sr += tr[addY * w + x] - tr[remY * w + x];
                        sg += tg[addY * w + x] - tg[remY * w + x];
                        sb += tb[addY * w + x] - tb[remY * w + x];
                        sa += ta[addY * w + x] - ta[remY * w + x];
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                float al = a[i];
                if (al < 0.5f)
                {
                    raw[i * 4 + 0] = 0; raw[i * 4 + 1] = 0; raw[i * 4 + 2] = 0; raw[i * 4 + 3] = 0;
                }
                else
                {
                    float factor = 255f / al;
                    raw[i * 4 + 0] = ClampByte(b[i] * factor);
                    raw[i * 4 + 1] = ClampByte(g[i] * factor);
                    raw[i * 4 + 2] = ClampByte(r[i] * factor);
                    raw[i * 4 + 3] = ClampByte(al);
                }
            }

            Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData dData = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(raw, 0, dData.Scan0, raw.Length);
            dst.UnlockBits(dData);
            return dst;
        }

        static void CompositeLayers(Bitmap dst, Bitmap shadow, Bitmap wideBloom, Bitmap tightBloom, Bitmap body)
        {
            int n = CANVAS * CANVAS;
            byte[] bShadow = ReadBytes(shadow);
            byte[] bWide = ReadBytes(wideBloom);
            byte[] bTight = ReadBytes(tightBloom);
            byte[] bBody = ReadBytes(body);
            byte[] outBuf = new byte[n * 4];

            for (int i = 0; i < n; i++)
            {
                float pr = 0, pg = 0, pb = 0, pa = 0;
                BlendOver(ref pr, ref pg, ref pb, ref pa, bShadow, i * 4, 1.0f);
                BlendGlow(ref pr, ref pg, ref pb, ref pa, bWide, i * 4, 0.95f);
                BlendGlow(ref pr, ref pg, ref pb, ref pa, bTight, i * 4, 1.15f);
                BlendOver(ref pr, ref pg, ref pb, ref pa, bBody, i * 4, 1.0f);

                if (pa < 1f / 255f)
                {
                    outBuf[i * 4 + 0] = 0; outBuf[i * 4 + 1] = 0; outBuf[i * 4 + 2] = 0; outBuf[i * 4 + 3] = 0;
                }
                else
                {
                    if (pa > 1f) pa = 1f;
                    outBuf[i * 4 + 0] = ClampByte((pb / pa) * 255f);
                    outBuf[i * 4 + 1] = ClampByte((pg / pa) * 255f);
                    outBuf[i * 4 + 2] = ClampByte((pr / pa) * 255f);
                    outBuf[i * 4 + 3] = ClampByte(pa * 255f);
                }
            }

            BitmapData dData = dst.LockBits(new Rectangle(0, 0, CANVAS, CANVAS), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(outBuf, 0, dData.Scan0, outBuf.Length);
            dst.UnlockBits(dData);
        }

        static void BlendOver(ref float dr, ref float dg, ref float db, ref float da, byte[] src, int idx, float alphaBoost)
        {
            float sa = (src[idx + 3] / 255f) * alphaBoost;
            if (sa <= 0f) return;
            if (sa > 1f) sa = 1f;
            float sb = (src[idx + 0] / 255f) * sa;
            float sg = (src[idx + 1] / 255f) * sa;
            float sr = (src[idx + 2] / 255f) * sa;
            float inv = 1f - sa;
            dr = sr + dr * inv; dg = sg + dg * inv; db = sb + db * inv; da = sa + da * inv;
        }

        static void BlendGlow(ref float dr, ref float dg, ref float db, ref float da, byte[] src, int idx, float boost)
        {
            float sa = (src[idx + 3] / 255f) * boost;
            if (sa <= 0f) return;
            if (sa > 1f) sa = 1f;
            float sb = (src[idx + 0] / 255f) * sa;
            float sg = (src[idx + 1] / 255f) * sa;
            float sr = (src[idx + 2] / 255f) * sa;
            dr = sr + dr * (1f - sr * 0.6f);
            dg = sg + dg * (1f - sg * 0.6f);
            db = sb + db * (1f - sb * 0.6f);
            da = sa + da * (1f - sa);
            if (dr > da) dr = da; if (dg > da) dg = da; if (db > da) db = da;
        }

        static byte[] ReadBytes(Bitmap bmp)
        {
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[bmp.Width * bmp.Height * 4];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            bmp.UnlockBits(bd);
            return buf;
        }

        static Bitmap DownsampleAlphaWeighted(Bitmap src256, int targetSize)
        {
            byte[] sBuf = ReadBytes(src256);
            byte[] dBuf = new byte[targetSize * targetSize * 4];
            float scale = (float)CANVAS / targetSize;

            for (int ty = 0; ty < targetSize; ty++)
            {
                float y0 = ty * scale, y1 = (ty + 1) * scale;
                int iy0 = (int)Math.Floor(y0), iy1 = Math.Min(CANVAS, (int)Math.Ceiling(y1));
                for (int tx = 0; tx < targetSize; tx++)
                {
                    float x0 = tx * scale, x1 = (tx + 1) * scale;
                    int ix0 = (int)Math.Floor(x0), ix1 = Math.Min(CANVAS, (int)Math.Ceiling(x1));
                    float sumW = 0f, sumA = 0f, sumR = 0f, sumG = 0f, sumB = 0f;
                    for (int sy = iy0; sy < iy1; sy++)
                    {
                        float wy = Math.Min(sy + 1, y1) - Math.Max(sy, y0);
                        for (int sx = ix0; sx < ix1; sx++)
                        {
                            float wx = Math.Min(sx + 1, x1) - Math.Max(sx, x0);
                            float w = wx * wy;
                            int si = (sy * CANVAS + sx) * 4;
                            float a = sBuf[si + 3];
                            sumW += w; sumA += a * w;
                            sumB += sBuf[si + 0] * a * w;
                            sumG += sBuf[si + 1] * a * w;
                            sumR += sBuf[si + 2] * a * w;
                        }
                    }
                    int di = (ty * targetSize + tx) * 4;
                    float outA = sumA / sumW;
                    if (outA < 1.0f)
                    {
                        dBuf[di + 0] = 0; dBuf[di + 1] = 0; dBuf[di + 2] = 0; dBuf[di + 3] = 0;
                    }
                    else
                    {
                        dBuf[di + 0] = ClampByte(sumB / sumA);
                        dBuf[di + 1] = ClampByte(sumG / sumA);
                        dBuf[di + 2] = ClampByte(sumR / sumA);
                        dBuf[di + 3] = ClampByte(outA);
                    }
                }
            }

            Bitmap dst = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb);
            BitmapData dData = dst.LockBits(new Rectangle(0, 0, targetSize, targetSize), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(dBuf, 0, dData.Scan0, dBuf.Length);
            dst.UnlockBits(dData);
            return dst;
        }

        static byte ClampByte(float v)
        {
            if (v <= 0f) return 0;
            if (v >= 255f) return 255;
            return (byte)(v + 0.5f);
        }

        // =========================================================================
        // BINARY ENCODERS: Multi-DPI .CUR & 60 FPS .ANI
        // =========================================================================
        static byte[] BuildMultiResCur(Bitmap[] bmps, int[] hotXs, int[] hotYs)
        {
            int count = bmps.Length;
            List<byte[]> dibs = new List<byte[]>(count);
            for (int i = 0; i < count; i++)
                dibs.Add(Encode32BppCursorDib(bmps[i]));

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)2);
                bw.Write((ushort)count);

                int offset = 6 + count * 16;
                for (int i = 0; i < count; i++)
                {
                    int w = bmps[i].Width, h = bmps[i].Height;
                    bw.Write((byte)(w >= 256 ? 0 : w));
                    bw.Write((byte)(h >= 256 ? 0 : h));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)hotXs[i]);
                    bw.Write((ushort)hotYs[i]);
                    bw.Write((uint)dibs[i].Length);
                    bw.Write((uint)offset);
                    offset += dibs[i].Length;
                }
                for (int i = 0; i < count; i++)
                    bw.Write(dibs[i]);
                return ms.ToArray();
            }
        }

        static byte[] Encode32BppCursorDib(Bitmap bmp)
        {
            int w = bmp.Width, h = bmp.Height;
            byte[] px = ReadBytes(bmp);
            int andStride = ((w + 31) / 32) * 4;
            int xorSize = w * h * 4;
            int andSize = andStride * h;

            using (MemoryStream ms = new MemoryStream(40 + xorSize + andSize))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write((uint)40);
                bw.Write((int)w);
                bw.Write((int)(h * 2));
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)0);
                bw.Write((uint)(xorSize + andSize));
                bw.Write((int)0); bw.Write((int)0); bw.Write((uint)0); bw.Write((uint)0);

                for (int y = h - 1; y >= 0; y--)
                    bw.Write(px, y * w * 4, w * 4);

                byte[] andRow = new byte[andStride];
                for (int y = h - 1; y >= 0; y--)
                {
                    Array.Clear(andRow, 0, andStride);
                    for (int x = 0; x < w; x++)
                    {
                        if (px[(y * w + x) * 4 + 3] == 0)
                            andRow[x >> 3] |= (byte)(0x80 >> (x & 7));
                    }
                    bw.Write(andRow);
                }
                return ms.ToArray();
            }
        }

        static byte[] BuildAniFile(List<byte[]> curFrames, uint jifRate, string title, string author)
        {
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("RIFF"));
                bw.Write((uint)0);
                bw.Write(Encoding.ASCII.GetBytes("ACON"));
                bw.Write(BuildInfoListChunk(title, author));

                bw.Write(Encoding.ASCII.GetBytes("anih"));
                bw.Write((uint)36);
                bw.Write((uint)36);
                bw.Write((uint)curFrames.Count);
                bw.Write((uint)curFrames.Count);
                bw.Write((uint)0); bw.Write((uint)0);
                bw.Write((uint)32); bw.Write((uint)1);
                bw.Write((uint)jifRate);
                bw.Write((uint)1);

                uint framPayloadSize = 4;
                foreach (byte[] f in curFrames)
                    framPayloadSize += (uint)(8 + f.Length + (f.Length % 2));

                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                bw.Write(framPayloadSize);
                bw.Write(Encoding.ASCII.GetBytes("fram"));

                foreach (byte[] f in curFrames)
                {
                    bw.Write(Encoding.ASCII.GetBytes("icon"));
                    bw.Write((uint)f.Length);
                    bw.Write(f);
                    if ((f.Length % 2) == 1) bw.Write((byte)0);
                }

                long totalLen = ms.Length;
                ms.Position = 4;
                bw.Write((uint)(totalLen - 8));
                return ms.ToArray();
            }
        }

        static byte[] BuildInfoListChunk(string title, string author)
        {
            byte[] inam = Encoding.ASCII.GetBytes(title + "\0");
            byte[] iart = Encoding.ASCII.GetBytes(author + "\0");
            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(Encoding.ASCII.GetBytes("LIST"));
                uint sz = (uint)(4 + 8 + inam.Length + (inam.Length % 2) + 8 + iart.Length + (iart.Length % 2));
                bw.Write(sz);
                bw.Write(Encoding.ASCII.GetBytes("INFO"));
                bw.Write(Encoding.ASCII.GetBytes("INAM"));
                bw.Write((uint)inam.Length); bw.Write(inam);
                if ((inam.Length % 2) == 1) bw.Write((byte)0);
                bw.Write(Encoding.ASCII.GetBytes("IART"));
                bw.Write((uint)iart.Length); bw.Write(iart);
                if ((iart.Length % 2) == 1) bw.Write((byte)0);
                return ms.ToArray();
            }
        }

        // =========================================================================
        // CUTE ROUNDED BUBBLE / JELLY GEOMETRY & SHADING HELPERS
        // =========================================================================
        static Color LerpColor(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        static Color CandyPhaseColor(float phase)
        {
            phase = phase - (float)Math.Floor(phase);
            if (phase < 0.3333f)
                return LerpColor(ColCyan, ColViolet, phase * 3f);
            if (phase < 0.6667f)
                return LerpColor(ColViolet, ColMagenta, (phase - 0.3333f) * 3f);
            return LerpColor(ColMagenta, ColCyan, (phase - 0.6667f) * 3f);
        }

        static LinearGradientBrush MakeCandyBrush(RectangleF bounds, float t, float angleOffset)
        {
            Color c1 = CandyPhaseColor(t);
            Color c2 = CandyPhaseColor(t + 0.45f);
            LinearGradientBrush br = new LinearGradientBrush(bounds, c1, c2, angleOffset + t * 360f, true);
            ColorBlend cb = new ColorBlend(3);
            cb.Colors = new Color[] { c1, CandyPhaseColor(t + 0.22f), c2 };
            cb.Positions = new float[] { 0f, 0.5f, 1f };
            br.InterpolationColors = cb;
            return br;
        }

        static LinearGradientBrush MakeJellyFillBrush(RectangleF bounds)
        {
            return new LinearGradientBrush(bounds, ColJellyMid, ColJellyDark, 55f);
        }

        // Smooth squircle/Bezier corner-rounded closed polygon (zero sharp corners!)
        static GraphicsPath CreateRoundedPolygon(PointF[] pts, float[] cornerRadii)
        {
            int n = pts.Length;
            GraphicsPath gp = new GraphicsPath();
            PointF[] entryPts = new PointF[n];
            PointF[] exitPts = new PointF[n];
            PointF[] ctrl1Pts = new PointF[n];
            PointF[] ctrl2Pts = new PointF[n];

            for (int i = 0; i < n; i++)
            {
                PointF prev = pts[(i - 1 + n) % n];
                PointF curr = pts[i];
                PointF next = pts[(i + 1) % n];

                float dx1 = prev.X - curr.X, dy1 = prev.Y - curr.Y;
                float dx2 = next.X - curr.X, dy2 = next.Y - curr.Y;
                float len1 = (float)Math.Sqrt(dx1 * dx1 + dy1 * dy1);
                float len2 = (float)Math.Sqrt(dx2 * dx2 + dy2 * dy2);

                float r = cornerRadii[i < cornerRadii.Length ? i : cornerRadii.Length - 1];
                float maxD = Math.Min(len1, len2) * 0.46f;
                float d = Math.Min(r, maxD);

                float ux1 = dx1 / Math.Max(0.001f, len1), uy1 = dy1 / Math.Max(0.001f, len1);
                float ux2 = dx2 / Math.Max(0.001f, len2), uy2 = dy2 / Math.Max(0.001f, len2);

                entryPts[i] = new PointF(curr.X + ux1 * d, curr.Y + uy1 * d);
                exitPts[i] = new PointF(curr.X + ux2 * d, curr.Y + uy2 * d);
                // Smooth G2-like puffy squircle control points
                ctrl1Pts[i] = new PointF(curr.X + ux1 * d * 0.22f, curr.Y + uy1 * d * 0.22f);
                ctrl2Pts[i] = new PointF(curr.X + ux2 * d * 0.22f, curr.Y + uy2 * d * 0.22f);
            }

            gp.StartFigure();
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                gp.AddBezier(entryPts[i], ctrl1Pts[i], ctrl2Pts[i], exitPts[i]);
                gp.AddLine(exitPts[i], entryPts[next]);
            }
            gp.CloseFigure();
            return gp;
        }

        static void StrokeAndFillJellyPath(Graphics eg, Graphics bg, GraphicsPath path, RectangleF bounds, float t, float borderW = 9.0f, float glowW = 16f)
        {
            using (LinearGradientBrush neonBr = MakeCandyBrush(bounds, t, 30f))
            using (LinearGradientBrush jellyBr = MakeJellyFillBrush(bounds))
            using (Pen emitPen = new Pen(neonBr, glowW) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen darkOuter = new Pen(Color.FromArgb(215, 10, 8, 24), borderW + 4.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen rimPen = new Pen(neonBr, borderW) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen corePen = new Pen(Color.FromArgb(205, 250, 252, 255), borderW * 0.36f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                eg.DrawPath(emitPen, path);
                bg.DrawPath(darkOuter, path);
                bg.FillPath(jellyBr, path);
                bg.DrawPath(rimPen, path);
                bg.DrawPath(corePen, path);
            }
        }

        // Cute glowing bubble pearl with shiny specular highlight!
        static void DrawJellyBubble(Graphics eg, Graphics bg, float cx, float cy, float r, Color col)
        {
            using (SolidBrush eb = new SolidBrush(col))
            using (SolidBrush midB = new SolidBrush(LerpColor(col, ColHotWhite, 0.35f)))
            using (SolidBrush shineB = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                eg.FillEllipse(eb, cx - r * 1.55f, cy - r * 1.55f, r * 3.1f, r * 3.1f);
                bg.FillEllipse(eb, cx - r, cy - r, r * 2f, r * 2f);
                bg.FillEllipse(midB, cx - r * 0.68f, cy - r * 0.68f, r * 1.36f, r * 1.36f);
                // Tiny top-left glossy anime highlight dot
                bg.FillEllipse(shineB, cx - r * 0.48f, cy - r * 0.48f, r * 0.58f, r * 0.58f);
            }
        }

        // Cute chubby 4-point twinkling star sparkle (✦ with soft round tips)
        static void DrawCuteSparkle(Graphics eg, Graphics bg, float cx, float cy, float r, float rotDeg, Color col)
        {
            if (r < 1.5f) return;
            GraphicsState se = eg.Save(), sb = bg.Save();
            eg.TranslateTransform(cx, cy); eg.RotateTransform(rotDeg);
            bg.TranslateTransform(cx, cy); bg.RotateTransform(rotDeg);

            PointF[] starPts = new PointF[]
            {
                new PointF(0, -r),
                new PointF(r * 0.34f, -r * 0.34f),
                new PointF(r, 0),
                new PointF(r * 0.34f, r * 0.34f),
                new PointF(0, r),
                new PointF(-r * 0.34f, r * 0.34f),
                new PointF(-r, 0),
                new PointF(-r * 0.34f, -r * 0.34f)
            };
            using (GraphicsPath sp = CreateRoundedPolygon(starPts, new float[] { r * 0.25f }))
            using (SolidBrush eb = new SolidBrush(col))
            using (SolidBrush wb = new SolidBrush(ColHotWhite))
            {
                eg.FillPath(eb, sp);
                bg.FillPath(eb, sp);
                bg.FillEllipse(wb, -r * 0.28f, -r * 0.28f, r * 0.56f, r * 0.56f);
            }

            eg.Restore(se); bg.Restore(sb);
        }

        // Cute mini rounded heart inside cursor!
        static void DrawMiniHeart(Graphics eg, Graphics bg, float cx, float cy, float size, Color col)
        {
            using (GraphicsPath hp = new GraphicsPath())
            {
                float s = size;
                hp.StartFigure();
                hp.AddBezier(
                    new PointF(cx, cy + s * 0.75f),
                    new PointF(cx - s * 1.15f, cy + s * 0.1f),
                    new PointF(cx - s * 0.95f, cy - s * 0.85f),
                    new PointF(cx, cy - s * 0.32f));
                hp.AddBezier(
                    new PointF(cx, cy - s * 0.32f),
                    new PointF(cx + s * 0.95f, cy - s * 0.85f),
                    new PointF(cx + s * 1.15f, cy + s * 0.1f),
                    new PointF(cx, cy + s * 0.75f));
                hp.CloseFigure();

                using (SolidBrush eb = new SolidBrush(col))
                using (SolidBrush wb = new SolidBrush(Color.FromArgb(190, 255, 240, 250)))
                {
                    eg.FillPath(eb, hp);
                    bg.FillPath(eb, hp);
                    bg.FillEllipse(wb, cx - s * 0.42f, cy - s * 0.38f, s * 0.32f, s * 0.26f);
                }
            }
        }

        // Plump Chubby Gummy-Candy Rounded Arrow (round ears + round pill tail, zero sharp/boxy corners!)
        static void DrawCuteBubblePointer(Graphics eg, Graphics bg, float hotX, float hotY, float scale, float t)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
            float bounce = 1.0f + 0.025f * (float)Math.Sin(t * Math.PI * 2.0);

            float ox = hotX - 5f * scale;
            float oy = hotY - 6f * scale;
            float s = scale * bounce;

            PointF[] raw = new PointF[]
            {
                new PointF(ox + 0 * s,   oy + 0 * s),     // Plump rounded nose tip
                new PointF(ox + 4 * s,   oy + 146 * s),   // Plump rounded left ear
                new PointF(ox + 44 * s,  oy + 120 * s),   // Soft inner left curve
                new PointF(ox + 64 * s,  oy + 170 * s),   // Chubby capsule tail left
                new PointF(ox + 102 * s, oy + 153 * s),   // Chubby capsule tail right
                new PointF(ox + 80 * s,  oy + 104 * s),   // Soft inner right curve
                new PointF(ox + 128 * s, oy + 98 * s),    // Plump rounded right ear
            };
            float[] radii = new float[] { 17f * s, 26f * s, 12f * s, 22f * s, 22f * s, 12f * s, 26f * s };

            RectangleF bounds = new RectangleF(ox - 12, oy - 12, 160 * s + 24, 190 * s + 24);
            using (GraphicsPath bubbleArrow = CreateRoundedPolygon(raw, radii))
            {
                StrokeAndFillJellyPath(eg, bg, bubbleArrow, bounds, t, 8.8f * scale, 15.5f * scale);
            }

            // Glossy curved jelly highlight pill along upper-left edge
            using (Pen glossPen = new Pen(Color.FromArgb(145, 255, 255, 255), 5.6f * scale) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                bg.DrawLine(glossPen, ox + 20 * s, oy + 38 * s, ox + 21 * s, oy + 82 * s);
            }

            // Cute glowing pulsing mini heart inside the chubby belly!
            Color heartCol = LerpColor(ColMagenta, ColCyan, pulse);
            DrawMiniHeart(eg, bg, ox + 52 * s, oy + 78 * s, (13.0f + 2.2f * pulse) * scale, heartCol);
        }

        // Cute Orbiting Candy Bubbles Spinner (replaces mechanical sharp arcs!)
        static void DrawBubbleOrbitSpinner(Graphics eg, Graphics bg, float cx, float cy, float radius, int bubbleCount, float t, bool drawCenterMascot)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);

            // Soft plump circular dark-berry jelly cushion underneath
            using (SolidBrush cushion = new SolidBrush(Color.FromArgb(215, 20, 17, 42)))
            using (Pen softRim = new Pen(Color.FromArgb(110, ColViolet), 4.5f))
            {
                float cr = radius * 1.18f;
                bg.FillEllipse(cushion, cx - cr, cy - cr, cr * 2f, cr * 2f);
                bg.DrawEllipse(softRim, cx - cr, cy - cr, cr * 2f, cr * 2f);
            }

            // Orbiting plump candy bubbles chasing smoothly at 60 FPS
            for (int i = 0; i < bubbleCount; i++)
            {
                float frac = (float)i / bubbleCount;
                double ang = (t + frac) * Math.PI * 2.0;
                float bx = cx + (float)Math.Cos(ang) * radius;
                float by = cy + (float)Math.Sin(ang) * radius;

                float wave = 0.5f + 0.5f * (float)Math.Sin((t - frac) * Math.PI * 2.0);
                float br = radius * (0.19f + 0.11f * wave);
                Color bCol = CandyPhaseColor(frac + t);
                DrawJellyBubble(eg, bg, bx, by, br, bCol);
            }

            if (drawCenterMascot)
            {
                // Cute twinkling chubby 4-point star in the center!
                DrawCuteSparkle(eg, bg, cx, cy, radius * (0.34f + 0.08f * pulse), t * 90f, ColStarGold);
            }
            else
            {
                DrawJellyBubble(eg, bg, cx, cy, radius * (0.20f + 0.05f * pulse), ColHotWhite);
            }
        }

        // Chubby Pill-Capsule Double Resize Arrow (soft rounded caps, bouncy pearl center!)
        static void DrawCutePillResize(Graphics eg, Graphics bg, float angleDeg, float t)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
            float spread = 4.5f * pulse;

            GraphicsState stE = eg.Save(), stB = bg.Save();
            eg.TranslateTransform(128f, 128f); eg.RotateTransform(angleDeg);
            bg.TranslateTransform(128f, 128f); bg.RotateTransform(angleDeg);

            RectangleF bounds = new RectangleF(-56, -106, 112, 212);

            PointF[] pts = new PointF[]
            {
                new PointF(0,   -98 - spread),   // Rounded North nose
                new PointF(44,  -44 - spread),   // Plump North-East ear
                new PointF(18,  -46 - spread),   // Chubby stem top-right
                new PointF(18,   46 + spread),   // Chubby stem bottom-right
                new PointF(44,   44 + spread),   // Plump South-East ear
                new PointF(0,    98 + spread),   // Rounded South nose
                new PointF(-44,  44 + spread),   // Plump South-West ear
                new PointF(-18,  46 + spread),   // Chubby stem bottom-left
                new PointF(-18, -46 - spread),   // Chubby stem top-left
                new PointF(-44, -44 - spread),   // Plump North-West ear
            };
            float[] radii = new float[] { 16f, 16f, 10f, 10f, 16f, 16f, 16f, 10f, 10f, 16f };

            using (GraphicsPath pillArrow = CreateRoundedPolygon(pts, radii))
            {
                StrokeAndFillJellyPath(eg, bg, pillArrow, bounds, t, 8.2f, 15f);
            }

            // Cute bouncy candy bubbles inside the chubby stem
            float travel = 26f + 16f * pulse;
            DrawJellyBubble(eg, bg, 0, -travel, 5.2f, ColCyan);
            DrawJellyBubble(eg, bg, 0,  travel, 5.2f, ColMagenta);
            DrawJellyBubble(eg, bg, 0, 0, 8.5f + 1.5f * pulse, ColStarGold);

            eg.Restore(stE); bg.Restore(stB);
        }

        // Cute Cartoon Pudgy Bubble Glove Hand!
        static GraphicsPath BuildPudgyCartoonHandPath(float tipX, float tipY)
        {
            GraphicsPath gp = new GraphicsPath();
            float x = tipX;
            float y = tipY;

            // Plump round index finger (width 34, full round dome at top)
            gp.AddArc(x - 17, y, 34, 34, 180, 180);
            gp.AddLine(x + 17, y + 17, x + 17, y + 66);
            // Chubby rounded middle finger bean
            gp.AddArc(x + 17, y + 58, 28, 28, 185, 175);
            // Chubby rounded ring finger bean
            gp.AddArc(x + 45, y + 68, 26, 28, 185, 175);
            // Chubby rounded pinky bean + pudgy round right palm cheek
            gp.AddBezier(
                new PointF(x + 71, y + 82),
                new PointF(x + 92, y + 92),
                new PointF(x + 92, y + 150),
                new PointF(x + 56, y + 174));
            // Soft rounded wrist bottom curve (no flat hard corner!)
            gp.AddBezier(
                new PointF(x + 56, y + 174),
                new PointF(x + 28, y + 186),
                new PointF(x - 2,  y + 186),
                new PointF(x - 24, y + 170));
            // Pudgy round thumb cheek curving out smoothly
            gp.AddBezier(
                new PointF(x - 24, y + 170),
                new PointF(x - 58, y + 146),
                new PointF(x - 66, y + 106),
                new PointF(x - 48, y + 88));
            // Round thumb dome back into index finger base
            gp.AddBezier(
                new PointF(x - 48, y + 88),
                new PointF(x - 32, y + 74),
                new PointF(x - 18, y + 88),
                new PointF(x - 17, y + 98));
            gp.AddLine(x - 17, y + 98, x - 17, y + 17);
            gp.CloseFigure();
            return gp;
        }

        static void DrawCutePudgyHand(Graphics eg, Graphics bg, float tipX, float tipY, float scale, float t)
        {
            float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
            GraphicsState stE = eg.Save(), stB = bg.Save();

            eg.TranslateTransform(tipX, tipY); eg.ScaleTransform(scale, scale); eg.TranslateTransform(-tipX, -tipY);
            bg.TranslateTransform(tipX, tipY); bg.ScaleTransform(scale, scale); bg.TranslateTransform(-tipX, -tipY);

            // Soft cute bubble ripple halo around fingertip
            float rr = 20f + 7f * pulse;
            using (Pen rpE = new Pen(Color.FromArgb((int)(185 - 75 * pulse), ColCyan), 6.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen rpB = new Pen(Color.FromArgb((int)(210 - 85 * pulse), ColCyan), 4.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                eg.DrawArc(rpE, tipX - rr, tipY + 14 - rr, rr * 2, rr * 2, 175, 190);
                bg.DrawArc(rpB, tipX - rr, tipY + 14 - rr, rr * 2, rr * 2, 175, 190);
            }

            RectangleF bounds = new RectangleF(tipX - 72, tipY - 6, 174, 200);
            using (GraphicsPath hand = BuildPudgyCartoonHandPath(tipX, tipY))
            {
                StrokeAndFillJellyPath(eg, bg, hand, bounds, t, 8.2f, 15f);
            }

            // Cute glowing pink heart right on the pudgy palm!
            DrawMiniHeart(eg, bg, tipX + 20f, tipY + 128f, 16f + 2.5f * pulse, ColMagenta);
            // Glossy jelly dot on fingertip
            DrawJellyBubble(eg, bg, tipX, tipY + 15f, 5.0f, ColCyan);

            eg.Restore(stE); bg.Restore(stB);
        }

        // =========================================================================
        // ALL 17 CUTE ROUNDED BUBBLE NEON CURSOR SPECS (60 FPS)
        // =========================================================================
        static List<CursorSpec> BuildSpecs()
        {
            List<CursorSpec> list = new List<CursorSpec>();

            // 1. Normal Select
            list.Add(new CursorSpec
            {
                Id = "normal",
                DisplayName = "Normal Select",
                RegistryKey = "Arrow",
                HotX256 = 32,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCuteBubblePointer(eg, bg, 32f, 32f, 1.0f, t);
                    // Tiny twinkling star near tail cheek
                    float tw = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    DrawCuteSparkle(eg, bg, 146f, 76f, 7f + 4.5f * tw, t * 90f, ColStarGold);
                }
            });

            // 2. Help Select
            list.Add(new CursorSpec
            {
                Id = "help",
                DisplayName = "Help Select",
                RegistryKey = "Help",
                HotX256 = 32,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCuteBubblePointer(eg, bg, 32f, 32f, 0.86f, t);
                    float bob = 5f * (float)Math.Sin(t * Math.PI * 2.0);
                    float qx = 186f, qy = 160f + bob;

                    // Plump round candy bubble badge
                    using (GraphicsPath circle = new GraphicsPath())
                    {
                        circle.AddEllipse(qx - 44, qy - 44, 88, 88);
                        StrokeAndFillJellyPath(eg, bg, circle, new RectangleF(qx - 48, qy - 48, 96, 96), t + 0.3f, 7.5f, 13f);
                    }

                    // Chubby rounded '?' with round dot
                    using (GraphicsPath qp = new GraphicsPath())
                    {
                        qp.AddArc(qx - 15, qy - 25, 30, 25, 190, 245);
                        qp.AddLine(qx + 4, qy - 2, qx, qy + 6);
                        using (Pen qe = new Pen(ColMagenta, 13f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        using (Pen qb = new Pen(ColHotWhite, 7.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        {
                            eg.DrawPath(qe, qp);
                            bg.DrawPath(qe, qp);
                            bg.DrawPath(qb, qp);
                        }
                    }
                    DrawJellyBubble(eg, bg, qx, qy + 23, 6.0f, ColCyan);
                }
            });

            // 3. Working in Background
            list.Add(new CursorSpec
            {
                Id = "working",
                DisplayName = "Working in Background",
                RegistryKey = "AppStarting",
                HotX256 = 32,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCuteBubblePointer(eg, bg, 32f, 32f, 0.85f, t);
                    DrawBubbleOrbitSpinner(eg, bg, 184f, 166f, 38f, 5, t, false);
                }
            });

            // 4. Busy
            list.Add(new CursorSpec
            {
                Id = "busy",
                DisplayName = "Busy",
                RegistryKey = "Wait",
                HotX256 = 128,
                HotY256 = 128,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawBubbleOrbitSpinner(eg, bg, 128f, 128f, 66f, 6, t, true);
                }
            });

            // 5. Precision Select (4 plump rounded petals + glowing pearl center)
            list.Add(new CursorSpec
            {
                Id = "precision",
                DisplayName = "Precision Select",
                RegistryKey = "Crosshair",
                HotX256 = 128,
                HotY256 = 128,
                DrawFrame = (eg, bg, t) =>
                {
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);

                    // 4 orbiting pastel micro-bubbles at 45 deg diagonals (90 deg per loop = seamless!)
                    for (int i = 0; i < 4; i++)
                    {
                        double a = (45.0 + i * 90.0 + t * 90.0) * Math.PI / 180.0;
                        float rOrbit = 68f + 4f * pulse;
                        DrawJellyBubble(eg, bg, 128f + (float)Math.Cos(a) * rOrbit, 128f + (float)Math.Sin(a) * rOrbit, 6.5f, ColMagenta);
                    }

                    // 4 plump pill capsules pointing inward
                    int[,] pills = new int[,] {
                        {128, 34, 128, 86}, {128, 170, 128, 222},
                        {34, 128, 86, 128}, {170, 128, 222, 128}
                    };
                    using (Pen darkP = new Pen(Color.FromArgb(230, 16, 12, 34), 22f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen emitP = new Pen(ColCyan, 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen bodyP = new Pen(ColCyan, 11f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen coreP = new Pen(ColHotWhite, 5.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            eg.DrawLine(emitP, pills[i, 0], pills[i, 1], pills[i, 2], pills[i, 3]);
                            bg.DrawLine(darkP, pills[i, 0], pills[i, 1], pills[i, 2], pills[i, 3]);
                            bg.DrawLine(bodyP, pills[i, 0], pills[i, 1], pills[i, 2], pills[i, 3]);
                            bg.DrawLine(coreP, pills[i, 0], pills[i, 1], pills[i, 2], pills[i, 3]);
                        }
                    }

                    DrawJellyBubble(eg, bg, 128f, 128f, 6.5f, ColMagenta);
                }
            });

            // 6. Text Select (Cute Chubby Pill-Capsule I-Beam)
            list.Add(new CursorSpec
            {
                Id = "text",
                DisplayName = "Text Select",
                RegistryKey = "IBeam",
                HotX256 = 128,
                HotY256 = 128,
                DrawFrame = (eg, bg, t) =>
                {
                    float wave = (float)Math.Sin(t * Math.PI * 2.0);
                    Color cMain = CandyPhaseColor(t * 0.5f);

                    using (Pen darkP = new Pen(Color.FromArgb(235, 16, 12, 34), 24f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen emitP = new Pen(cMain, 18f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen bodyP = new Pen(ColCyan, 12f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen coreP = new Pen(ColHotWhite, 5.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        int[,] caps = new int[,] {
                            { 98, 44, 158, 44 },
                            { 128, 44, 128, 212 },
                            { 98, 212, 158, 212 }
                        };
                        for (int pass = 0; pass < 4; pass++)
                        {
                            Pen p = pass == 0 ? emitP : (pass == 1 ? darkP : (pass == 2 ? bodyP : coreP));
                            Graphics targetG = pass == 0 ? eg : bg;
                            for (int i = 0; i < 3; i++)
                                targetG.DrawLine(p, caps[i, 0], caps[i, 1], caps[i, 2], caps[i, 3]);
                        }
                    }

                    // Cute round candy pearl gliding along the stem
                    DrawJellyBubble(eg, bg, 128f, 128f + 54f * wave, 9.0f, ColMagenta);
                }
            });

            // 7. Handwriting (Chubby Cute Crayon / Magic Bubble Wand Pen!)
            list.Add(new CursorSpec
            {
                Id = "handwriting",
                DisplayName = "Handwriting",
                RegistryKey = "NWPen",
                HotX256 = 32,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    GraphicsState se = eg.Save(), sb = bg.Save();
                    eg.TranslateTransform(32f, 32f); eg.RotateTransform(45f);
                    bg.TranslateTransform(32f, 32f); bg.RotateTransform(45f);

                    // Plump rounded crayon body with round dome eraser end!
                    PointF[] pts = new PointF[]
                    {
                        new PointF(-4, 0),
                        new PointF(42, -23),
                        new PointF(182, -24),
                        new PointF(204, 0),
                        new PointF(182, 24),
                        new PointF(42, 23)
                    };
                    float[] radii = new float[] { 8f, 18f, 22f, 24f, 22f, 18f };
                    using (GraphicsPath crayon = CreateRoundedPolygon(pts, radii))
                    {
                        StrokeAndFillJellyPath(eg, bg, crayon, new RectangleF(-12, -32, 224, 64), t, 8.0f, 14.5f);
                    }

                    // Cute pastel candy stripes & mini heart on the chubby pen
                    DrawMiniHeart(eg, bg, 108f, 0f, 13f + 2f * pulse, ColMagenta);
                    DrawJellyBubble(eg, bg, 2f, 0f, 6.2f + 1.5f * pulse, ColCyan);
                    DrawCuteSparkle(eg, bg, 166f, 0f, 9f + 3f * pulse, t * 90f, ColStarGold);

                    eg.Restore(se); bg.Restore(sb);
                }
            });

            // 8. Unavailable (Plump Pillowy Donut Badge with cute gentle wobble!)
            list.Add(new CursorSpec
            {
                Id = "unavailable",
                DisplayName = "Unavailable",
                RegistryKey = "No",
                HotX256 = 128,
                HotY256 = 128,
                DrawFrame = (eg, bg, t) =>
                {
                    float wobble = 7f * (float)Math.Sin(t * Math.PI * 2.0);
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    Color candyRed = LerpColor(ColCoralRed, ColMagenta, pulse);
                    float r = 72f;

                    GraphicsState se = eg.Save(), sb = bg.Save();
                    eg.TranslateTransform(128f, 128f); eg.RotateTransform(wobble);
                    bg.TranslateTransform(128f, 128f); bg.RotateTransform(wobble);

                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(195, 28, 14, 34)))
                    using (Pen darkP = new Pen(Color.FromArgb(235, 16, 8, 24), 30f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen emitP = new Pen(candyRed, 22f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen bodyP = new Pen(candyRed, 16f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (Pen coreP = new Pen(Color.FromArgb(225, 255, 235, 245), 6.0f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        bg.FillEllipse(fill, -r, -r, r * 2, r * 2);
                        eg.DrawEllipse(emitP, -r, -r, r * 2, r * 2);
                        bg.DrawEllipse(darkP, -r, -r, r * 2, r * 2);
                        bg.DrawEllipse(bodyP, -r, -r, r * 2, r * 2);
                        bg.DrawEllipse(coreP, -r, -r, r * 2, r * 2);

                        float d = r * 0.62f;
                        eg.DrawLine(emitP, -d, -d, d, d);
                        bg.DrawLine(darkP, -d, -d, d, d);
                        bg.DrawLine(bodyP, -d, -d, d, d);
                        bg.DrawLine(coreP, -d, -d, d, d);
                    }

                    // Glossy jelly highlight arc on top-left of donut
                    using (Pen shine = new Pen(Color.FromArgb(160, 255, 255, 255), 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        bg.DrawArc(shine, -r, -r, r * 2, r * 2, 200, 45);
                    }

                    eg.Restore(se); bg.Restore(sb);
                }
            });

            // 9..12. Plump Pill Resize Cursors
            list.Add(new CursorSpec { Id = "vert", DisplayName = "Vertical Resize", RegistryKey = "SizeNS", HotX256 = 128, HotY256 = 128, DrawFrame = (eg, bg, t) => DrawCutePillResize(eg, bg, 0f, t) });
            list.Add(new CursorSpec { Id = "horz", DisplayName = "Horizontal Resize", RegistryKey = "SizeWE", HotX256 = 128, HotY256 = 128, DrawFrame = (eg, bg, t) => DrawCutePillResize(eg, bg, 90f, t) });
            list.Add(new CursorSpec { Id = "dgn1", DisplayName = "Diagonal Resize 1", RegistryKey = "SizeNWSE", HotX256 = 128, HotY256 = 128, DrawFrame = (eg, bg, t) => DrawCutePillResize(eg, bg, -45f, t) });
            list.Add(new CursorSpec { Id = "dgn2", DisplayName = "Diagonal Resize 2", RegistryKey = "SizeNESW", HotX256 = 128, HotY256 = 128, DrawFrame = (eg, bg, t) => DrawCutePillResize(eg, bg, 45f, t) });

            // 13. Move (Plump 4-Petal Rounded Clover + Round Candy Center Cushion!)
            list.Add(new CursorSpec
            {
                Id = "move",
                DisplayName = "Move",
                RegistryKey = "SizeAll",
                HotX256 = 128,
                HotY256 = 128,
                DrawFrame = (eg, bg, t) =>
                {
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    float spread = 4f * pulse;

                    for (int dir = 0; dir < 4; dir++)
                    {
                        GraphicsState se = eg.Save(), sb = bg.Save();
                        eg.TranslateTransform(128f, 128f); eg.RotateTransform(dir * 90f);
                        bg.TranslateTransform(128f, 128f); bg.RotateTransform(dir * 90f);

                        PointF[] petal = new PointF[]
                        {
                            new PointF(0,   -104 - spread),
                            new PointF(38,  -56 - spread),
                            new PointF(15,  -56 - spread),
                            new PointF(15,  -26),
                            new PointF(-15, -26),
                            new PointF(-15, -56 - spread),
                            new PointF(-38, -56 - spread)
                        };
                        using (GraphicsPath head = CreateRoundedPolygon(petal, new float[] { 15f, 15f, 8f, 8f, 8f, 8f, 15f }))
                        {
                            StrokeAndFillJellyPath(eg, bg, head, new RectangleF(-44, -112, 88, 92), t + dir * 0.15f, 7.2f, 13f);
                        }
                        eg.Restore(se); bg.Restore(sb);
                    }

                    // Plump ROUND center cushion (NOT a sharp square!)
                    using (GraphicsPath roundCore = new GraphicsPath())
                    {
                        roundCore.AddEllipse(128 - 25, 128 - 25, 50, 50);
                        StrokeAndFillJellyPath(eg, bg, roundCore, new RectangleF(98, 98, 60, 60), t, 7.2f, 13f);
                    }
                    DrawCuteSparkle(eg, bg, 128f, 128f, 13f + 2.5f * pulse, t * 90f, ColStarGold);
                }
            });

            // 14. Alternate Select (Chubby Rounded Upward Droplet!)
            list.Add(new CursorSpec
            {
                Id = "alternate",
                DisplayName = "Alternate Select",
                RegistryKey = "UpArrow",
                HotX256 = 128,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    float pulse = 0.5f + 0.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    PointF[] pts = new PointF[]
                    {
                        new PointF(128, 25),   // Rounded nose apex aligns at (128, 32)
                        new PointF(196, 136),  // Plump right cheek
                        new PointF(152, 126),
                        new PointF(152, 198),  // Rounded bottom-right foot
                        new PointF(104, 198),  // Rounded bottom-left foot
                        new PointF(104, 126),
                        new PointF(60,  136)   // Plump left cheek
                    };
                    float[] radii = new float[] { 18f, 26f, 12f, 22f, 22f, 12f, 26f };
                    using (GraphicsPath up = CreateRoundedPolygon(pts, radii))
                    {
                        StrokeAndFillJellyPath(eg, bg, up, new RectangleF(52, 20, 152, 190), t, 8.5f, 15f);
                    }
                    DrawMiniHeart(eg, bg, 128f, 118f - 8f * pulse, 15f + 2f * pulse, ColMagenta);
                }
            });

            // 15. Link Select (Cute Pudgy Bubble Glove Hand!)
            list.Add(new CursorSpec
            {
                Id = "link",
                DisplayName = "Link Select",
                RegistryKey = "Hand",
                HotX256 = 96,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCutePudgyHand(eg, bg, 96f, 32f, 1.0f, t);
                }
            });

            // 16. Location Select (Cute Pudgy Hand + Plump Balloon Location Pin)
            list.Add(new CursorSpec
            {
                Id = "pin",
                DisplayName = "Location Select",
                RegistryKey = "Pin",
                HotX256 = 96,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCutePudgyHand(eg, bg, 96f, 32f, 0.85f, t);

                    float bob = 4.5f * (float)Math.Sin(t * Math.PI * 2.0);
                    float px = 196f, py = 158f + bob;

                    // Soft circular puddle ripple
                    float rr = 12f + 22f * t;
                    int ra = (int)(220 * (1f - t));
                    using (Pen rp = new Pen(Color.FromArgb(ra, ColCyan), 5.5f))
                    {
                        eg.DrawEllipse(rp, px - rr, 220f - rr * 0.45f, rr * 2, rr * 0.9f);
                        bg.DrawEllipse(rp, px - rr, 220f - rr * 0.45f, rr * 2, rr * 0.9f);
                    }

                    // Plump round balloon pin (rounded bottom tip too!)
                    PointF[] pinPts = new PointF[]
                    {
                        new PointF(px, py - 34),
                        new PointF(px + 32, py - 10),
                        new PointF(px + 24, py + 18),
                        new PointF(px, py + 50),
                        new PointF(px - 24, py + 18),
                        new PointF(px - 32, py - 10)
                    };
                    using (GraphicsPath pin = CreateRoundedPolygon(pinPts, new float[] { 26f, 24f, 18f, 12f, 18f, 24f }))
                    {
                        StrokeAndFillJellyPath(eg, bg, pin, new RectangleF(px - 36, py - 38, 72, 92), t + 0.25f, 7.0f, 12.5f);
                    }
                    DrawJellyBubble(eg, bg, px, py - 2, 9.5f, ColCyan);
                }
            });

            // 17. Person Select (Cute Pudgy Hand + Chibi Round Mascot Blob!)
            list.Add(new CursorSpec
            {
                Id = "person",
                DisplayName = "Person Select",
                RegistryKey = "Person",
                HotX256 = 96,
                HotY256 = 32,
                DrawFrame = (eg, bg, t) =>
                {
                    DrawCutePudgyHand(eg, bg, 96f, 32f, 0.85f, t);

                    float bob = 3.0f * (float)Math.Sin(t * Math.PI * 2.0);
                    float ux = 196f, uy = 176f + bob;

                    using (GraphicsPath head = new GraphicsPath())
                    using (GraphicsPath bodyBean = new GraphicsPath())
                    {
                        // Plump round chibi head + cute rounded bean body
                        head.AddEllipse(ux - 22, uy - 40, 44, 42);
                        bodyBean.AddArc(ux - 34, uy + 4, 68, 46, 180, 180);
                        bodyBean.AddArc(ux - 34, uy + 16, 68, 26, 0, 180);
                        bodyBean.CloseFigure();

                        RectangleF bnd = new RectangleF(ux - 40, uy - 44, 80, 92);
                        StrokeAndFillJellyPath(eg, bg, bodyBean, bnd, t + 0.4f, 6.8f, 12f);
                        StrokeAndFillJellyPath(eg, bg, head, bnd, t + 0.4f, 6.8f, 12f);
                    }

                    // Cute glowing chibi eyes & pink blush cheeks!
                    DrawJellyBubble(eg, bg, ux - 8f, uy - 19f, 3.4f, ColCyan);
                    DrawJellyBubble(eg, bg, ux + 8f, uy - 19f, 3.4f, ColCyan);
                    using (SolidBrush blush = new SolidBrush(Color.FromArgb(210, ColMagenta)))
                    {
                        bg.FillEllipse(blush, ux - 16f, uy - 14f, 6.5f, 4.5f);
                        bg.FillEllipse(blush, ux + 9.5f, uy - 14f, 6.5f, 4.5f);
                    }
                }
            });

            return list;
        }
    }
}
