using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace HashCalc
{
    /// <summary>四种哈希算法的计算结果。</summary>
    public sealed class HashResult
    {
        public string Md5;
        public string Sha1;
        public string Sha256;
        public string Crc32;   // 8 位小写十六进制
        public long Size;      // 参与计算的字节数
    }

    /// <summary>
    /// CRC-32 计算器：IEEE 802.3 反射多项式 0xEDB88320，初始值 0xFFFFFFFF，结果异或 0xFFFFFFFF。
    /// 与 zip/gzip/PKZIP 及常见 CRC32 工具一致（校验值 "123456789" -> 0xCBF43926）。
    /// </summary>
    public sealed class Crc32Calculator
    {
        public static readonly uint[] Table = BuildTable();
        private uint crc = 0xFFFFFFFFu;

        private static uint[] BuildTable()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int k = 0; k < 8; k++)
                {
                    if ((c & 1u) != 0) c = 0xEDB88320u ^ (c >> 1);
                    else c >>= 1;
                }
                table[i] = c;
            }
            return table;
        }

        public void Update(byte[] buffer, int offset, int count)
        {
            uint[] t = Table;
            uint c = crc;
            int end = offset + count;
            for (int i = offset; i < end; i++)
            {
                c = (c >> 8) ^ t[(c ^ buffer[i]) & 0xFF];
            }
            crc = c;
        }

        public uint Final()
        {
            return crc ^ 0xFFFFFFFFu;
        }

        public void Reset()
        {
            crc = 0xFFFFFFFFu;
        }
    }

    /// <summary>核心计算逻辑：计算 MD5 / SHA1 / SHA256 / CRC32。</summary>
    public static class HashCore
    {
        // 小于等于此阈值的文件一次性读入内存计算（单次遍历，带进度与取消）；
        // 更大的文件改用流式计算，避免占用过多内存。
        private const long MEMORY_LIMIT = 512L * 1024 * 1024;

        /// <summary>计算内存中一段字节的四种哈希值。</summary>
        public static HashResult HashBytes(byte[] data)
        {
            using (MD5 md5 = MD5.Create())
            using (SHA1 sha1 = SHA1.Create())
            using (SHA256 sha256 = SHA256.Create())
            {
                HashResult r = new HashResult();
                r.Md5 = ToHex(md5.ComputeHash(data));
                r.Sha1 = ToHex(sha1.ComputeHash(data));
                r.Sha256 = ToHex(sha256.ComputeHash(data));

                Crc32Calculator crc = new Crc32Calculator();
                crc.Update(data, 0, data.Length);
                r.Crc32 = crc.Final().ToString("x8");
                r.Size = data.Length;
                return r;
            }
        }

        /// <summary>计算文件的四种哈希值。</summary>
        public static HashResult HashFile(string path)
        {
            return HashFile(path, null, null);
        }

        /// <summary>
        /// 计算文件的四种哈希值。
        /// progress(readBytes, totalBytes) 每读一块回调一次；isCancelled() 返回 true 时中止。
        /// </summary>
        public static HashResult HashFile(string path, Action<long, long> progress, Func<bool> isCancelled)
        {
            long size = new FileInfo(path).Length;
            if (size <= MEMORY_LIMIT)
            {
                return HashFileInMemory(path, size, progress, isCancelled);
            }
            return HashFileStreaming(path, size, progress, isCancelled);
        }

        // 小文件：单次读入内存，一次遍历算出全部四种值。
        private static HashResult HashFileInMemory(string path, long size, Action<long, long> progress, Func<bool> isCancelled)
        {
            byte[] data = new byte[(int)size];
            long read = 0;
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                while (read < size)
                {
                    if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
                    int toRead = (int)Math.Min(4 * 1024 * 1024, size - read);
                    int n = fs.Read(data, (int)read, toRead);
                    if (n <= 0) break;
                    read += n;
                    if (progress != null) progress(read, size);
                }
            }
            return HashBytes(data);
        }

        // 大文件：流式计算，内存占用恒定，避免 OOM。
        private static HashResult HashFileStreaming(string path, long size, Action<long, long> progress, Func<bool> isCancelled)
        {
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (MD5 md5 = MD5.Create())
            using (SHA1 sha1 = SHA1.Create())
            using (SHA256 sha256 = SHA256.Create())
            {
                HashResult r = new HashResult();

                fs.Seek(0, SeekOrigin.Begin);
                r.Md5 = ToHex(md5.ComputeHash(fs));
                fs.Seek(0, SeekOrigin.Begin);
                r.Sha1 = ToHex(sha1.ComputeHash(fs));
                fs.Seek(0, SeekOrigin.Begin);
                r.Sha256 = ToHex(sha256.ComputeHash(fs));

                // CRC32 分块计算，此阶段提供进度与取消。
                fs.Seek(0, SeekOrigin.Begin);
                Crc32Calculator crc = new Crc32Calculator();
                byte[] buffer = new byte[4 * 1024 * 1024];
                long rd = 0;
                int n;
                while ((n = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (isCancelled != null && isCancelled()) throw new OperationCanceledException();
                    crc.Update(buffer, 0, n);
                    rd += n;
                    if (progress != null) progress(rd, size);
                }
                r.Crc32 = crc.Final().ToString("x8");
                r.Size = size;
                return r;
            }
        }

        public static string ToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }
    }

    /// <summary>文本编码支持（GUI 与命令行共用）。</summary>
    public static class TextEncodings
    {
        public static Encoding Get(string key)
        {
            string k = (key ?? "").Trim().ToLowerInvariant();
            switch (k)
            {
                case "utf8":
                case "utf-8":
                    return new UTF8Encoding(false);          // 不带 BOM
                case "gbk":
                case "gb2312":
                case "gb18030":
                case "936":
                    return Encoding.GetEncoding(936);
                case "unicode":
                case "utf-16le":
                case "utf16le":
                case "utf-16":
                    return Encoding.Unicode;                 // UTF-16 LE，不带 BOM
                case "utf16be":
                case "utf-16be":
                    return Encoding.BigEndianUnicode;        // UTF-16 BE
                case "ascii":
                    return Encoding.ASCII;
                default:
                    throw new ArgumentException("不支持的编码: " + key + "（可用: utf8, gbk, unicode, utf16be, ascii）");
            }
        }
    }
}