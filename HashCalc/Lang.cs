using System;
using System.Collections.Generic;
using System.IO;

namespace HashCalc
{
    /// <summary>多语言支持。默认英语，并记住上次选择的语言。</summary>
    public static class Lang
    {
        /// <summary>支持的语言代码（第一项为默认语言）。</summary>
        public static readonly string[] Codes = new string[]
        {
            "en", "zh-CN", "zh-TW"
        };

        private static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>();
        private static readonly Dictionary<string, Dictionary<string, string>> Tables =
            new Dictionary<string, Dictionary<string, string>>();

        private static Dictionary<string, string> _current;
        private static string _code = "en";

        /// <summary>当前生效的语言代码。</summary>
        public static string CurrentCode { get { return _code; } }

        static Lang()
        {
            DisplayNames["en"] = "English";
            DisplayNames["zh-CN"] = "简体中文";
            DisplayNames["zh-TW"] = "繁體中文";

            Tables["en"] = Tbl(
                "status.err", "Error computing.",
                "msg.tip", "Tip",
                "msg.error", "Error",
                "ctx.copyrow", "Copy row value",
                "ctx.copyall", "Copy all results",
                "dlg.title", "Select file to hash",
                "dlg.filter", "All files (*.*)|*.*",
                "app.title", "HashCalc - File/Text MD5 · SHA1 · SHA256 · CRC32",
                "menu.file", "File(&F)",
                "menu.open", "Open File...(&O)",
                "menu.exit", "Exit(&X)",
                "menu.help", "Help(&H)",
                "menu.about", "About(&A)",
                "tab.file", "File",
                "tab.text", "Text",
                "file.path.label", "File path:",
                "file.browse", "Browse...",
                "file.hint", "Drag & drop a file here, or type a path and press Enter.",
                "file.info.format", "{0}    Size: {1}    Modified: {2}",
                "col.algorithm", "Algorithm",
                "col.value", "Value",
                "file.compute", "Compute",
                "file.cancel", "Cancel",
                "file.upper", "Uppercase",
                "file.copyall", "Copy All",
                "text.encoding.label", "Encoding:",
                "text.hint", "Hashed exactly as typed (including line breaks and spaces)",
                "text.info.format", "Characters: {0}    Encoding: {1}    Bytes: {2}",
                "status.ready", "Ready. Select a file or enter text, then click Compute.",
                "status.computing", "Computing...",
                "status.progress.format", "Computing: {0} / {1} ({2}%)",
                "status.done", "Done.",
                "status.cancelled", "Cancelled.",
                "status.copied", "Copied to clipboard.",
                "status.copyfail.format", "Copy failed: {0}",
                "status.nores", "No results to copy. Compute first.",
                "status.busy", "Already computing, please wait...",
                "msg.notfound.format", "File not found: {0}",
                "msg.calcfail.format", "Computation failed: {0}",
                "about.version", "HashCalc 1.1",
                "about.desc", "File / text MD5 · SHA1 · SHA256 · CRC32 hash tool",
                "about.note1", "Portable, no installation. Runs on .NET Framework; double-click to start.",
                "about.note2", "Supports drag & drop, streaming for large files, and multiple text encodings.",
                "about.author", "Author: hkeyabc",
                "about.email", "Email: admin@hkeyabc.com",
                "about.url", "Website: https://github.com/hkeyabc/HashCalc",
                "about.title", "About HashCalc",
                "lang.label", "Language:"
            );
            Tables["zh-CN"] = Tbl(
                "status.err", "计算出错。",
                "msg.tip", "提示",
                "msg.error", "错误",
                "ctx.copyrow", "复制本行值",
                "ctx.copyall", "复制全部结果",
                "dlg.title", "选择要计算哈希的文件",
                "dlg.filter", "所有文件 (*.*)|*.*",
                "app.title", "HashCalc - 文件/文本 MD5 · SHA1 · SHA256 · CRC32 校验工具",
                "menu.file", "文件(&F)",
                "menu.open", "打开文件...(&O)",
                "menu.exit", "退出(&X)",
                "menu.help", "帮助(&H)",
                "menu.about", "关于(&A)",
                "tab.file", "文件",
                "tab.text", "文本",
                "file.path.label", "文件路径:",
                "file.browse", "浏览...",
                "file.hint", "支持将文件拖拽到窗口，或输入路径后按回车。",
                "file.info.format", "{0}    大小: {1}    修改: {2}",
                "col.algorithm", "算法",
                "col.value", "值",
                "file.compute", "计算哈希",
                "file.cancel", "取消",
                "file.upper", "大写显示",
                "file.copyall", "复制全部",
                "text.encoding.label", "编码:",
                "text.hint", "按文本框中的内容原样计算（含换行与空格）",
                "text.info.format", "字符数: {0}    编码: {1}    字节数: {2}",
                "status.ready", "就绪。选择文件或输入文本后点击“计算哈希”。",
                "status.computing", "正在计算...",
                "status.progress.format", "正在计算: {0} / {1} ({2}%)",
                "status.done", "完成。",
                "status.cancelled", "已取消。",
                "status.copied", "已复制到剪贴板。",
                "status.copyfail.format", "复制失败：{0}",
                "status.nores", "没有可复制的结果，请先计算。",
                "status.busy", "正在计算中，请稍候...",
                "msg.notfound.format", "文件不存在：{0}",
                "msg.calcfail.format", "计算失败：{0}",
                "about.version", "HashCalc 1.1",
                "about.desc", "文件 / 文本 MD5 · SHA1 · SHA256 · CRC32 校验工具",
                "about.note1", "绿色免安装，基于 .NET Framework，双击即可运行。",
                "about.note2", "支持拖放文件、大文件流式计算、多种文本编码。",
                "about.author", "作者：hkeyabc",
                "about.email", "邮箱：admin@hkeyabc.com",
                "about.url", "网址：https://github.com/hkeyabc/HashCalc",
                "about.title", "关于 HashCalc",
                "lang.label", "语言:"
            );
            Tables["zh-TW"] = Tbl(
                "status.err", "計算錯誤。",
                "msg.tip", "提示",
                "msg.error", "錯誤",
                "ctx.copyrow", "複製本行值",
                "ctx.copyall", "複製全部結果",
                "dlg.title", "選擇要計算雜湊的檔案",
                "dlg.filter", "所有檔案 (*.*)|*.*",
                "app.title", "HashCalc - 檔案/文字 MD5 · SHA1 · SHA256 · CRC32 檢查工具",
                "menu.file", "檔案(&F)",
                "menu.open", "開啟檔案...(&O)",
                "menu.exit", "結束(&X)",
                "menu.help", "說明(&H)",
                "menu.about", "關於(&A)",
                "tab.file", "檔案",
                "tab.text", "文字",
                "file.path.label", "檔案路徑:",
                "file.browse", "瀏覽...",
                "file.hint", "可將檔案拖曳至視窗，或輸入路徑後按 Enter。",
                "file.info.format", "{0}    大小: {1}    修改: {2}",
                "col.algorithm", "演算法",
                "col.value", "值",
                "file.compute", "計算雜湊",
                "file.cancel", "取消",
                "file.upper", "大寫顯示",
                "file.copyall", "複製全部",
                "text.encoding.label", "編碼:",
                "text.hint", "依文字方塊中的內容原樣計算（含換行與空白）",
                "text.info.format", "字元數: {0}    編碼: {1}    位元組數: {2}",
                "status.ready", "就緒。請選擇檔案或輸入文字後點擊「計算雜湊」。",
                "status.computing", "正在計算...",
                "status.progress.format", "正在計算: {0} / {1} ({2}%)",
                "status.done", "完成。",
                "status.cancelled", "已取消。",
                "status.copied", "已複製到剪貼簿。",
                "status.copyfail.format", "複製失敗：{0}",
                "status.nores", "沒有可複製的結果，請先計算。",
                "status.busy", "正在計算中，請稍候...",
                "msg.notfound.format", "檔案不存在：{0}",
                "msg.calcfail.format", "計算失敗：{0}",
                "about.version", "HashCalc 1.1",
                "about.desc", "檔案 / 文字 MD5 · SHA1 · SHA256 · CRC32 檢查工具",
                "about.note1", "綠色免安裝，基於 .NET Framework，雙擊即可執行。",
                "about.note2", "支援拖放檔案、大檔案串流計算、多種文字編碼。",
                "about.author", "作者：hkeyabc",
                "about.email", "郵箱：admin@hkeyabc.com",
                "about.url", "網址：https://github.com/hkeyabc/HashCalc",
                "about.title", "關於 HashCalc",
                "lang.label", "語言:"
            );
        }

        private static Dictionary<string, string> Tbl(params string[] kv)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
            return d;
        }

        /// <summary>语言的显示名（用于语言下拉框）。</summary>
        public static string DisplayName(string code)
        {
            string n;
            return DisplayNames.TryGetValue(code, out n) ? n : code;
        }

        /// <summary>取当前语言下指定键的文本；缺失时回退英语，仍无则返回键名。</summary>
        public static string T(string key)
        {
            string v;
            if (_current != null && _current.TryGetValue(key, out v)) return v;
            string en;
            if (Tables["en"].TryGetValue(key, out en)) return en;
            return key;
        }

        /// <summary>取格式化文本（含 {0}、{1}... 占位符）。</summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        /// <summary>启动时加载上次的语言设置（默认英语）。</summary>
        public static void Load()
        {
            string code = "en";
            try
            {
                string file = ReadPath();
                if (file != null && File.Exists(file))
                {
                    foreach (string line in File.ReadAllLines(file))
                    {
                        int i = line.IndexOf('=');
                        if (i > 0 && line.Substring(0, i).Trim().Equals("language", StringComparison.OrdinalIgnoreCase))
                            code = line.Substring(i + 1).Trim();
                    }
                }
            }
            catch { code = "en"; }
            Apply(code);
        }

        /// <summary>切换语言并保存设置。</summary>
        public static void Set(string code)
        {
            Apply(code);
            Save();
        }

        private static void Apply(string code)
        {
            Dictionary<string, string> t;
            if (!Tables.TryGetValue(code, out t)) { code = "en"; t = Tables["en"]; }
            _current = t;
            _code = code;
        }

        private static void Save()
        {
            try
            {
                string path = WritePath();
                if (path == null) return;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, "language=" + _code + Environment.NewLine);
            }
            catch { }
        }

        /// <summary>读取路径：优先程序目录（便携），否则 %APPDATA%。</summary>
        private static string ReadPath()
        {
            try
            {
                string dir = Path.GetDirectoryName(typeof(Lang).Assembly.Location);
                if (!string.IsNullOrEmpty(dir))
                {
                    string p = Path.Combine(dir, "HashCalc.settings");
                    if (File.Exists(p)) return p;
                }
            }
            catch { }
            return Path.Combine(AppDataDir(), "settings.ini");
        }

        /// <summary>写入路径：优先程序目录（便携），不可写则回退 %APPDATA%。</summary>
        private static string WritePath()
        {
            try
            {
                string dir = Path.GetDirectoryName(typeof(Lang).Assembly.Location);
                if (!string.IsNullOrEmpty(dir))
                {
                    string probe = Path.Combine(dir, ".hashcalc_probe");
                    try
                    {
                        File.WriteAllText(probe, "");
                        File.Delete(probe);
                        return Path.Combine(dir, "HashCalc.settings");
                    }
                    catch { }
                }
            }
            catch { }
            return Path.Combine(AppDataDir(), "settings.ini");
        }

        private static string AppDataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HashCalc");
        }
    }
}

