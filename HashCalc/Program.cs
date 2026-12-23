using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace HashCalc
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        private const int SW_HIDE = 0;

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length > 0)
            {
                Environment.ExitCode = Cli.Run(args);
                return;
            }

            IntPtr hwnd = GetConsoleWindow();
            if (hwnd != IntPtr.Zero) ShowWindow(hwnd, SW_HIDE);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Lang.Load();
            Application.Run(new MainForm());
        }
    }

    internal static class Cli
    {
        public static int Run(string[] args)
        {
            string text = null;
            string encName = "utf8";
            bool useText = false;
            bool fromStdin = false;
            List<string> files = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--text" || a == "-t")
                {
                    if (i + 1 >= args.Length) { Console.Error.WriteLine("Error: --text requires an argument"); return 2; }
                    text = args[++i];
                    useText = true;
                }
                else if (a == "--encoding" || a == "-e")
                {
                    if (i + 1 >= args.Length) { Console.Error.WriteLine("Error: --encoding requires an argument"); return 2; }
                    encName = args[++i];
                }
                else if (a == "--help" || a == "-h" || a == "/?")
                {
                    PrintUsage();
                    return 0;
                }
                else if (a == "-")
                {
                    fromStdin = true;
                    useText = true;
                }
                else
                {
                    files.Add(a);
                }
            }

            try
            {
                if (useText)
                {
                    if (text == null && fromStdin) text = Console.In.ReadToEnd();
                    if (text == null) { Console.Error.WriteLine("Error: no text provided"); return 2; }

                    Encoding enc = TextEncodings.Get(encName);
                    byte[] data = enc.GetBytes(text);
                    HashResult r = HashCore.HashBytes(data);
                    Print("TEXT [" + enc.WebName + ", " + data.Length + " bytes]", r);
                    return 0;
                }

                if (files.Count == 0)
                {
                    PrintUsage();
                    return 2;
                }

                foreach (string f in files)
                {
                    if (!File.Exists(f))
                    {
                        Console.Error.WriteLine("Error: file not found: " + f);
                        return 1;
                    }
                    HashResult r = HashCore.HashFile(f);
                    FileInfo fi = new FileInfo(f);
                    Print("FILE [" + f + ", " + fi.Length + " bytes]", r);
                }
                return 0;
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                return 2;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                return 1;
            }
        }

        private static void Print(string header, HashResult r)
        {
            Console.WriteLine("== " + header);
            Console.WriteLine("  MD5   : " + r.Md5);
            Console.WriteLine("  SHA1  : " + r.Sha1);
            Console.WriteLine("  SHA256: " + r.Sha256);
            Console.WriteLine("  CRC32 : " + r.Crc32);
            Console.WriteLine();
        }

        private static void PrintUsage()
        {
            Console.WriteLine("HashCalc 1.1 - MD5 / SHA1 / SHA256 / CRC32 for files and text");
            Console.WriteLine();
            Console.WriteLine("Usage:");
            Console.WriteLine("  HashCalc.exe <file1> [file2 ...]         Hash one or more files");
            Console.WriteLine("  HashCalc.exe --text <string> [-e enc]    Hash text");
            Console.WriteLine("  HashCalc.exe -                           Read text from stdin (UTF-8)");
            Console.WriteLine("  HashCalc.exe                             Launch GUI when no arguments");
            Console.WriteLine();
            Console.WriteLine("Encoding (-e): utf8 | gbk | unicode | utf16be | ascii   (default utf8)");
            Console.WriteLine();
            Console.WriteLine("Author: hkeyabc <admin@hkeyabc.com>");
            Console.WriteLine("Source: https://github.com/hkeyabc/HashCalc");
        }
    }
}
