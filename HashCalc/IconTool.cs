using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.IO;

internal static class IconTool
{
    private static void Main(string[] args)
    {
        string cmd = args[0];
        if (cmd == "probe") Probe(args[1]);
        else if (cmd == "makeico") MakeIco(args[1], args[2], args[3]);
        else if (cmd == "showico") ShowIco(args[1], args[2]);
        else Console.WriteLine("unknown cmd");
    }

    private static int Lum(int r, int g, int b) { return (r * 299 + g * 587 + b * 114) / 1000; }

    private static int[] LoadPixels(string path, out int w, out int h)
    {
        Image img = Image.FromFile(path);
        w = img.Width; h = img.Height;
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(img, new Rectangle(0, 0, w, h));
        }
        img.Dispose();
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] px = new int[w * h];
        Marshal.Copy(bd.Scan0, px, 0, w * h);
        bmp.UnlockBits(bd);
        bmp.Dispose();
        return px;
    }

    private static void PrintP(int[] px, int w, int x, int y, string label)
    {
        int c = px[y * w + x];
        int r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF, a = (c >> 24) & 0xFF;
        Console.WriteLine(label + " rgb(" + r + "," + g + "," + b + ") a=" + a + " lum=" + Lum(r, g, b));
    }

    private static void Probe(string path)
    {
        int w, h;
        int[] px = LoadPixels(path, out w, out h);
        Console.WriteLine("size=" + w + "x" + h);
        PrintP(px, w, 0, 0, "TL");
        PrintP(px, w, w - 1, 0, "TR");
        PrintP(px, w, w / 2, 0, "TopMid");
        PrintP(px, w, 0, h / 2, "LeftMid");
        PrintP(px, w, w / 2, h / 2, "Center");
        PrintP(px, w, (int)(w * 0.25), (int)(h * 0.25), "Q25");
        PrintP(px, w, (int)(w * 0.75), (int)(h * 0.75), "Q75");
    }

    private static void MakeIco(string src, string outIco, string preview)
    {
        int w, h;
        int[] px = LoadPixels(src, out w, out h);
        // 蓝色系包围盒：B >= R+30 且 B >= 60；行/列至少 8 个像素才算内容
        int[] rowCnt = new int[h];
        int[] colCnt = new int[w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int c = px[y * w + x];
                int r = (c >> 16) & 0xFF, b = c & 0xFF;
                if (b >= r + 30 && b >= 60) { rowCnt[y]++; colCnt[x]++; }
            }
        int minX = -1, maxX = -1, minY = -1, maxY = -1;
        for (int x = 0; x < w; x++) if (colCnt[x] >= 8) { if (minX < 0) minX = x; maxX = x; }
        for (int y = 0; y < h; y++) if (rowCnt[y] >= 8) { if (minY < 0) minY = y; maxY = y; }
        if (minX < 0 || minY < 0) throw new Exception("no blue content");
        int cw = maxX - minX + 1, ch = maxY - minY + 1;
        int side = Math.Max(cw, ch);
        int ox = minX - (side - cw) / 2;
        int oy = minY - (side - ch) / 2;
        Console.WriteLine("crop side=" + side + " origin=(" + ox + "," + oy + ") blueWH=" + cw + "x" + ch);

        int[] lumSq = new int[side * side];
        bool[] whiteBg = new bool[side * side];
        int[] rgbSq = new int[side * side];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int sx = ox + x, sy = oy + y;
                int c = 0;
                if (sx >= 0 && sy >= 0 && sx < w && sy < h) c = px[sy * w + sx];
                int r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
                int idx = y * side + x;
                lumSq[idx] = Lum(r, g, b);
                whiteBg[idx] = (sx < 0 || sy < 0 || sx >= w || sy >= h) || (r > 120 && g > 120 && b > 120);
                rgbSq[idx] = (r << 16) | (g << 8) | b;
            }

        // 从裁切块边缘泛洪“近白”像素 = 白底（字母被蓝色包围，泛洪到不了）
        bool[] outside = new bool[side * side];
        int[] stack = new int[side * side];
        int top = 0;
        for (int x = 0; x < side; x++)
        {
            if (whiteBg[x]) { outside[x] = true; stack[top++] = x; }
            int bIdx = (side - 1) * side + x;
            if (whiteBg[bIdx]) { outside[bIdx] = true; stack[top++] = bIdx; }
        }
        for (int y = 0; y < side; y++)
        {
            int lIdx = y * side;
            if (whiteBg[lIdx] && !outside[lIdx]) { outside[lIdx] = true; stack[top++] = lIdx; }
            int rIdx = y * side + side - 1;
            if (whiteBg[rIdx] && !outside[rIdx]) { outside[rIdx] = true; stack[top++] = rIdx; }
        }
        while (top > 0)
        {
            int idx = stack[--top];
            int x = idx % side, y = idx / side;
            if (x > 0) { int n = idx - 1; if (!outside[n] && whiteBg[n]) { outside[n] = true; stack[top++] = n; } }
            if (x < side - 1) { int n = idx + 1; if (!outside[n] && whiteBg[n]) { outside[n] = true; stack[top++] = n; } }
            if (y > 0) { int n = idx - side; if (!outside[n] && whiteBg[n]) { outside[n] = true; stack[top++] = n; } }
            if (y < side - 1) { int n = idx + side; if (!outside[n] && whiteBg[n]) { outside[n] = true; stack[top++] = n; } }
        }
        long outCount = 0;
        for (int i = 0; i < outside.Length; i++) if (outside[i]) outCount++;
        Console.WriteLine("outsidePixels=" + outCount + " ratio=" + (100.0 * outCount / outside.Length).ToString("F2") + "%");

        int[] sq = new int[side * side];
        for (int i = 0; i < sq.Length; i++)
            sq[i] = outside[i] ? 0 : (255 << 24) | rgbSq[i];

        // 预览：256 合成到白底与灰底
        int[] big = Resize(sq, side, 256);
        using (Bitmap bmp = new Bitmap(256 * 2 + 12, 256, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.White);
                using (SolidBrush sb = new SolidBrush(Color.FromArgb(85, 85, 85))) g.FillRectangle(sb, 268, 0, 256, 256);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (Bitmap tmp = IntToBmp(big, 256))
                {
                    g.DrawImage(tmp, 0, 0, 256, 256);
                    g.DrawImage(tmp, 268, 0, 256, 256);
                }
            }
            bmp.Save(preview, ImageFormat.Png);
        }
        Console.WriteLine("preview=" + preview);

        int[] sizes = new int[] { 16, 24, 32, 48, 64, 128, 256 };
        byte[][] datas = new byte[sizes.Length][];
        for (int i = 0; i < sizes.Length; i++)
        {
            int[] scaled = (sizes[i] == side) ? sq : Resize(sq, side, sizes[i]);
            datas[i] = EncodeIcoImage(scaled, sizes[i]);
        }
        using (MemoryStream ms = new MemoryStream())
        {
            BinaryWriter bw = new BinaryWriter(ms);
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);
            uint offset = (uint)(6 + 16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)datas[i].Length);
                bw.Write(offset);
                offset += (uint)datas[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++) bw.Write(datas[i]);
            bw.Flush();
            File.WriteAllBytes(outIco, ms.ToArray());
        }
        // 独立 256 图标（供窗口图标，高分辨率下更清晰）
        byte[] d256 = datas[sizes.Length - 1];
        using (MemoryStream ms2 = new MemoryStream())
        {
            BinaryWriter bw2 = new BinaryWriter(ms2);
            bw2.Write((ushort)0);
            bw2.Write((ushort)1);
            bw2.Write((ushort)1);
            bw2.Write((byte)0);
            bw2.Write((byte)0);
            bw2.Write((byte)0);
            bw2.Write((byte)0);
            bw2.Write((ushort)1);
            bw2.Write((ushort)32);
            bw2.Write((uint)d256.Length);
            bw2.Write((uint)22);
            bw2.Write(d256);
            bw2.Flush();
            string miniPath = Path.Combine(Path.GetDirectoryName(outIco), "icon256.ico");
            File.WriteAllBytes(miniPath, ms2.ToArray());
            Console.WriteLine("mini=" + miniPath + " bytes=" + new FileInfo(miniPath).Length);
        }
        Console.WriteLine("ico=" + outIco + " bytes=" + new FileInfo(outIco).Length);
    }

    private static int[] Resize(int[] src, int sw, int dw)
    {
        Bitmap a = IntToBmp(src, sw);
        int cur = sw;
        while (cur > dw * 2)
        {
            int nh = cur / 2;
            Bitmap nb = new Bitmap(nh, nh, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(nb))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(a, 0, 0, nh, nh);
            }
            a.Dispose();
            a = nb;
            cur = nh;
        }
        Bitmap b = new Bitmap(dw, dw, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(a, 0, 0, dw, dw);
        }
        a.Dispose();
        BitmapData bd = b.LockBits(new Rectangle(0, 0, dw, dw), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int[] outPx = new int[dw * dw];
        Marshal.Copy(bd.Scan0, outPx, 0, dw * dw);
        b.UnlockBits(bd);
        b.Dispose();
        return outPx;
    }

    private static Bitmap IntToBmp(int[] px, int side)
    {
        Bitmap b = new Bitmap(side, side, PixelFormat.Format32bppArgb);
        BitmapData bd = b.LockBits(new Rectangle(0, 0, side, side), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(px, 0, bd.Scan0, px.Length);
        b.UnlockBits(bd);
        return b;
    }

    private static byte[] EncodeIcoImage(int[] px, int size)
    {
        int maskRowBytes = ((size + 31) / 32) * 4;
        int imgSize = 40 + size * size * 4 + size * maskRowBytes;
        byte[] data = new byte[imgSize];
        int p = 0;
        WriteI32(data, ref p, 40);
        WriteI32(data, ref p, size);
        WriteI32(data, ref p, size * 2);
        WriteI16(data, ref p, 1);
        WriteI16(data, ref p, 32);
        WriteI32(data, ref p, 0);
        WriteI32(data, ref p, 0);
        WriteI32(data, ref p, 0);
        WriteI32(data, ref p, 0);
        WriteI32(data, ref p, 0);
        WriteI32(data, ref p, 0);
        for (int y = size - 1; y >= 0; y--)
            for (int x = 0; x < size; x++)
            {
                int c = px[y * size + x];
                data[p++] = (byte)(c & 0xFF);
                data[p++] = (byte)((c >> 8) & 0xFF);
                data[p++] = (byte)((c >> 16) & 0xFF);
                data[p++] = (byte)((c >> 24) & 0xFF);
            }
        for (int y = size - 1; y >= 0; y--)
        {
            int rowStart = p;
            for (int mb = 0; mb < maskRowBytes; mb++) data[p++] = 0;
            for (int x = 0; x < size; x++)
            {
                int c = px[y * size + x];
                int alpha = (c >> 24) & 0xFF;
                if (alpha < 128) data[rowStart + x / 8] |= (byte)(1 << (x % 8));
            }
        }
        return data;
    }

    private static void ShowIco(string icoPath, string outPng)
    {
        using (Icon ic = new Icon(icoPath, 256, 256))
        {
            using (Bitmap bmp = new Bitmap(256 * 2 + 12, 256, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(85, 85, 85))) g.FillRectangle(sb, 268, 0, 256, 256);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (Bitmap t = ic.ToBitmap())
                    {
                        g.DrawImage(t, 0, 0, 256, 256);
                        g.DrawImage(t, 268, 0, 256, 256);
                    }
                }
                bmp.Save(outPng, ImageFormat.Png);
            }
        }
        Console.WriteLine("preview=" + outPng);
    }

    private static void WriteI32(byte[] d, ref int p, int v)
    {
        d[p++] = (byte)(v & 0xFF);
        d[p++] = (byte)((v >> 8) & 0xFF);
        d[p++] = (byte)((v >> 16) & 0xFF);
        d[p++] = (byte)((v >> 24) & 0xFF);
    }

    private static void WriteI16(byte[] d, ref int p, int v)
    {
        d[p++] = (byte)(v & 0xFF);
        d[p++] = (byte)((v >> 8) & 0xFF);
    }
}