using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace HashCalc
{
    public class MainForm : Form
    {
        private TabControl tabs;
        private TabPage tabFile;
        private TabPage tabText;

        private TextBox txtPath;
        private Button btnBrowse;
        private Label lblFileInfo;
        private ListView lvFile;
        private Button btnCalcFile;
        private Button btnCancelFile;
        private CheckBox chkUpperFile;
        private Button btnCopyFile;

        private ComboBox cmbEncoding;
        private TextBox txtInput;
        private Label lblTextInfo;
        private ListView lvText;
        private Button btnCalcText;
        private CheckBox chkUpperText;
        private Button btnCopyText;

        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblStatus;
        private ToolStripProgressBar progressBar;

        private BackgroundWorker worker;
        private HashResult lastFileResult;
        private HashResult lastTextResult;
        private bool computing;
        private string currentPath;
        private ToolStripMenuItem miFile, miOpen, miExit, miHelp, miAbout;
        private Label lblPath, lblEnc, lblHint;
        private ToolStripStatusLabel langLabel;
        private ComboBox cmbLang;
        private bool _langLoading;

        public MainForm()
        {
            BuildUi();
            LoadAppIcon();
        }

        private void LoadAppIcon()
        {
            try
            {
                System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                Stream s = asm.GetManifestResourceStream("icon256.ico");
                if (s != null)
                {
                    MemoryStream ms = new MemoryStream();
                    s.CopyTo(ms);
                    s.Close();
                    ms.Position = 0;
                    this.Icon = new Icon(ms);
                }
            }
            catch
            {
            }
        }

        private void BuildUi()
        {
            this.Text = Lang.T("app.title");
            this.ClientSize = new Size(820, 600);
            this.MinimumSize = new Size(680, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AllowDrop = true;

            BuildTabs();
            BuildStatusBar();
            BuildMenu();

            this.DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effect = DragDropEffects.Copy;
                else
                    e.Effect = DragDropEffects.None;
            };
            this.DragDrop += delegate(object s, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0 && File.Exists(files[0]))
                {
                    tabs.SelectedTab = tabFile;
                    txtPath.Text = files[0];
                    ComputeFile(files[0]);
                }
            };

            worker = new BackgroundWorker();
            worker.WorkerReportsProgress = true;
            worker.WorkerSupportsCancellation = true;
            worker.DoWork += worker_DoWork;
            worker.ProgressChanged += worker_ProgressChanged;
            worker.RunWorkerCompleted += worker_RunWorkerCompleted;

            ApplyLanguage();
        }

        private void BuildMenu()
        {
            MenuStrip menu = new MenuStrip();

            miFile = new ToolStripMenuItem(Lang.T("menu.file"));
            miOpen = new ToolStripMenuItem(Lang.T("menu.open"), null, delegate { OpenFile(); });
            miOpen.ShortcutKeys = Keys.Control | Keys.O;
            miExit = new ToolStripMenuItem(Lang.T("menu.exit"), null, delegate { this.Close(); });
            miFile.DropDownItems.Add(miOpen);
            miFile.DropDownItems.Add(new ToolStripSeparator());
            miFile.DropDownItems.Add(miExit);

            miHelp = new ToolStripMenuItem(Lang.T("menu.help"));
            miAbout = new ToolStripMenuItem(Lang.T("menu.about"), null, delegate { ShowAbout(); });
            miHelp.DropDownItems.Add(miAbout);

            menu.Items.Add(miFile);
            menu.Items.Add(miHelp);

            this.MainMenuStrip = menu;
            this.Controls.Add(menu);
        }

        private void BuildStatusBar()
        {
            statusStrip = new StatusStrip();
            lblStatus = new ToolStripStatusLabel();
            lblStatus.Spring = true;
            lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            progressBar = new ToolStripProgressBar();
            progressBar.Width = 220;
            progressBar.Visible = false;
            langLabel = new ToolStripStatusLabel();
            langLabel.Text = Lang.T("lang.label");

            cmbLang = new ComboBox();
            cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLang.Width = 110;
            for (int i = 0; i < Lang.Codes.Length; i++) cmbLang.Items.Add(Lang.DisplayName(Lang.Codes[i]));
            int ci = Array.IndexOf(Lang.Codes, Lang.CurrentCode);
            cmbLang.SelectedIndex = ci >= 0 ? ci : 0;
            cmbLang.SelectedIndexChanged += delegate { OnLanguageChanged(); };

            statusStrip.Items.Add(lblStatus);
            statusStrip.Items.Add(langLabel);
            statusStrip.Items.Add(new ToolStripControlHost(cmbLang));
            statusStrip.Items.Add(progressBar);
            this.Controls.Add(statusStrip);
        }

        private void BuildTabs()
        {
            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;

            tabFile = new TabPage(Lang.T("tab.file"));
            tabText = new TabPage(Lang.T("tab.text"));

            tabs.TabPages.Add(tabFile);
            tabs.TabPages.Add(tabText);

            BuildFileTab();
            BuildTextTab();

            this.Controls.Add(tabs);
        }

        private void BuildFileTab()
        {
            TableLayoutPanel root = NewRootLayout(4);
            root.RowStyles[2] = new RowStyle(SizeType.Percent, 100F);
            tabFile.Controls.Add(root);

            TableLayoutPanel pathRow = NewRowPanel();
            pathRow.ColumnCount = 3;
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            lblPath = new Label();
            lblPath.Text = Lang.T("file.path.label");
            lblPath.AutoSize = true;
            lblPath.Margin = new Padding(8, 12, 4, 0);

            txtPath = new TextBox();
            txtPath.Dock = DockStyle.Fill;
            txtPath.Margin = new Padding(4, 8, 4, 8);
            txtPath.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    ComputeFile(txtPath.Text);
                }
            };

            btnBrowse = new Button();
            btnBrowse.Text = Lang.T("file.browse");
            btnBrowse.AutoSize = true;
            btnBrowse.Margin = new Padding(4, 6, 8, 6);
            btnBrowse.Click += delegate { OpenFile(); };

            pathRow.Controls.Add(lblPath, 0, 0);
            pathRow.Controls.Add(txtPath, 1, 0);
            pathRow.Controls.Add(btnBrowse, 2, 0);
            root.Controls.Add(pathRow, 0, 0);

            lblFileInfo = new Label();
            lblFileInfo.Dock = DockStyle.Fill;
            lblFileInfo.AutoEllipsis = true;
            lblFileInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblFileInfo.Margin = new Padding(10, 2, 10, 6);
            lblFileInfo.Text = Lang.T("file.hint");
            root.Controls.Add(lblFileInfo, 0, 1);

            lvFile = NewResultList();
            lvFile.Dock = DockStyle.Fill;
            lvFile.Margin = new Padding(10, 4, 10, 4);
            lvFile.DoubleClick += delegate { CopyRowValue(lvFile); };
            AttachResultContextMenu(lvFile, delegate { return lastFileResult; }, delegate { return chkUpperFile.Checked; });
            root.Controls.Add(lvFile, 0, 2);

            TableLayoutPanel btnRow = NewRowPanel();
            btnRow.ColumnCount = 5;
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            btnCalcFile = NewButton(Lang.T("file.compute"), 100);
            btnCalcFile.Click += delegate { ComputeFile(txtPath.Text); };

            btnCancelFile = NewButton(Lang.T("file.cancel"), 80);
            btnCancelFile.Visible = false;
            btnCancelFile.Click += delegate { if (worker != null && worker.IsBusy) worker.CancelAsync(); };

            chkUpperFile = new CheckBox();
            chkUpperFile.Text = Lang.T("file.upper");
            chkUpperFile.AutoSize = true;
            chkUpperFile.Margin = new Padding(4, 10, 8, 6);
            chkUpperFile.CheckedChanged += delegate
            {
                if (lastFileResult != null) FillResults(lvFile, lastFileResult, chkUpperFile.Checked);
            };

            btnCopyFile = NewButton(Lang.T("file.copyall"), 100);
            btnCopyFile.Click += delegate { CopyAll(lastFileResult, chkUpperFile.Checked); };

            btnRow.Controls.Add(btnCalcFile, 0, 0);
            btnRow.Controls.Add(btnCancelFile, 1, 0);
            btnRow.Controls.Add(chkUpperFile, 3, 0);
            btnRow.Controls.Add(btnCopyFile, 4, 0);
            root.Controls.Add(btnRow, 0, 3);
        }

        private void BuildTextTab()
        {
            TableLayoutPanel root = NewRootLayout(5);
            root.RowStyles[1] = new RowStyle(SizeType.Percent, 50F);
            root.RowStyles[3] = new RowStyle(SizeType.Percent, 50F);
            tabText.Controls.Add(root);

            TableLayoutPanel encRow = NewRowPanel();
            encRow.ColumnCount = 4;
            encRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            encRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            encRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            encRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            lblEnc = new Label();
            lblEnc.Text = Lang.T("text.encoding.label");
            lblEnc.AutoSize = true;
            lblEnc.Margin = new Padding(8, 12, 4, 0);

            cmbEncoding = new ComboBox();
            cmbEncoding.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbEncoding.AutoSize = true;
            cmbEncoding.Margin = new Padding(4, 8, 4, 8);
            cmbEncoding.Items.Add("UTF-8");
            cmbEncoding.Items.Add("GBK / GB2312");
            cmbEncoding.Items.Add("Unicode (UTF-16 LE)");
            cmbEncoding.Items.Add("Unicode Big Endian (UTF-16 BE)");
            cmbEncoding.Items.Add("ASCII");
            cmbEncoding.SelectedIndex = 0;
            cmbEncoding.SelectedIndexChanged += delegate { UpdateTextInfo(); };

            lblHint = new Label();
            lblHint.Text = Lang.T("text.hint");
            lblHint.AutoSize = true;
            lblHint.ForeColor = Color.Gray;
            lblHint.Margin = new Padding(4, 14, 8, 0);

            encRow.Controls.Add(lblEnc, 0, 0);
            encRow.Controls.Add(cmbEncoding, 1, 0);
            encRow.Controls.Add(lblHint, 3, 0);
            root.Controls.Add(encRow, 0, 0);

            txtInput = new TextBox();
            txtInput.Dock = DockStyle.Fill;
            txtInput.Multiline = true;
            txtInput.ScrollBars = ScrollBars.Both;
            txtInput.WordWrap = true;
            txtInput.AcceptsTab = true;
            txtInput.Font = new Font("Consolas", 10F);
            txtInput.Margin = new Padding(10, 4, 10, 4);
            txtInput.TextChanged += delegate { UpdateTextInfo(); };
            root.Controls.Add(txtInput, 0, 1);

            lblTextInfo = new Label();
            lblTextInfo.Dock = DockStyle.Fill;
            lblTextInfo.AutoEllipsis = true;
            lblTextInfo.TextAlign = ContentAlignment.MiddleLeft;
            lblTextInfo.Margin = new Padding(10, 2, 10, 4);
            lblTextInfo.Text = Lang.Format("text.info.format", 0, "UTF-8", 0);
            root.Controls.Add(lblTextInfo, 0, 2);

            lvText = NewResultList();
            lvText.Dock = DockStyle.Fill;
            lvText.Margin = new Padding(10, 4, 10, 4);
            lvText.DoubleClick += delegate { CopyRowValue(lvText); };
            AttachResultContextMenu(lvText, delegate { return lastTextResult; }, delegate { return chkUpperText.Checked; });
            root.Controls.Add(lvText, 0, 3);

            TableLayoutPanel btnRow = NewRowPanel();
            btnRow.ColumnCount = 4;
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            btnCalcText = NewButton(Lang.T("file.compute"), 100);
            btnCalcText.Click += delegate { ComputeText(); };

            chkUpperText = new CheckBox();
            chkUpperText.Text = Lang.T("file.upper");
            chkUpperText.AutoSize = true;
            chkUpperText.Margin = new Padding(4, 10, 8, 6);
            chkUpperText.CheckedChanged += delegate
            {
                if (lastTextResult != null) FillResults(lvText, lastTextResult, chkUpperText.Checked);
            };

            btnCopyText = NewButton(Lang.T("file.copyall"), 100);
            btnCopyText.Click += delegate { CopyAll(lastTextResult, chkUpperText.Checked); };

            btnRow.Controls.Add(btnCalcText, 0, 0);
            btnRow.Controls.Add(chkUpperText, 2, 0);
            btnRow.Controls.Add(btnCopyText, 3, 0);
            root.Controls.Add(btnRow, 0, 4);
        }

        private TableLayoutPanel NewRootLayout(int rowCount)
        {
            TableLayoutPanel tlp = new TableLayoutPanel();
            tlp.Dock = DockStyle.Fill;
            tlp.ColumnCount = 1;
            tlp.RowCount = rowCount;
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            for (int i = 0; i < rowCount; i++)
            {
                tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }
            tlp.Padding = new Padding(4);
            return tlp;
        }

        private TableLayoutPanel NewRowPanel()
        {
            TableLayoutPanel tlp = new TableLayoutPanel();
            tlp.Dock = DockStyle.Fill;
            tlp.RowCount = 1;
            tlp.AutoSize = true;
            tlp.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return tlp;
        }

        private Button NewButton(string text, int width)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(width, 30);
            b.Margin = new Padding(6, 6, 6, 8);
            return b;
        }

        private ListView NewResultList()
        {
            ListView lv = new ListView();
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.MultiSelect = false;
            lv.GridLines = true;
            lv.ShowItemToolTips = true;
            lv.Columns.Add(Lang.T("col.algorithm"), 90, HorizontalAlignment.Left);
            lv.Columns.Add(Lang.T("col.value"), 400, HorizontalAlignment.Left);
            lv.SizeChanged += delegate
            {
                if (lv.Columns.Count == 2 && lv.ClientSize.Width > 200)
                {
                    int w = lv.ClientSize.Width - lv.Columns[0].Width - 44;
                    if (w > 120) lv.Columns[1].Width = w;
                }
            };
            return lv;
        }

        private void AttachResultContextMenu(ListView lv, Func<HashResult> getResult, Func<bool> upperGetter)
        {
            ContextMenuStrip cms = new ContextMenuStrip();
            ToolStripMenuItem miCopyValue = new ToolStripMenuItem(Lang.T("ctx.copyrow"), null, delegate { CopyRowValue(lv); });
            ToolStripMenuItem miCopyAll = new ToolStripMenuItem(Lang.T("ctx.copyall"), null, delegate
            {
                HashResult r = getResult();
                if (r != null) CopyAll(r, upperGetter());
                else SetStatus(Lang.T("status.nores"));
            });
            cms.Items.Add(miCopyValue);
            cms.Items.Add(miCopyAll);
            lv.ContextMenuStrip = cms;
        }

        private void OpenFile()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = Lang.T("dlg.title");
                dlg.Filter = Lang.T("dlg.filter");
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtPath.Text = dlg.FileName;
                    ComputeFile(dlg.FileName);
                }
            }
        }

        private void ComputeFile(string path)
        {
            if (computing)
            {
                SetStatus(Lang.T("status.busy"));
                return;
            }
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                MessageBox.Show(this, Lang.Format("msg.notfound.format", path), Lang.T("msg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            computing = true;
            currentPath = path;
            lastFileResult = null;
            lvFile.Items.Clear();
            lblFileInfo.Text = DescribeFile(path);
            btnCalcFile.Enabled = false;
            btnBrowse.Enabled = false;
            btnCancelFile.Visible = true;
            progressBar.Visible = true;
            progressBar.Maximum = 1000;
            progressBar.Value = 0;
            SetStatus(Lang.T("status.computing"));

            worker.RunWorkerAsync(path);
        }

        private void worker_DoWork(object sender, DoWorkEventArgs e)
        {
            BackgroundWorker bw = (BackgroundWorker)sender;
            string path = (string)e.Argument;
            try
            {
                HashResult r = HashCore.HashFile(path,
                    delegate(long read, long total) { bw.ReportProgress(0, new ProgressInfo(read, total)); },
                    delegate { return bw.CancellationPending; });
                e.Result = r;
            }
            catch (OperationCanceledException)
            {
                e.Cancel = true;
            }
            catch (Exception ex)
            {
                e.Result = ex;
            }
        }

        private void worker_ProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            ProgressInfo p = e.UserState as ProgressInfo;
            if (p != null && p.Total > 0)
            {
                long permille = p.Read * 1000 / p.Total;
                if (permille > 1000) permille = 1000;
                progressBar.Maximum = 1000;
                progressBar.Value = (int)permille;
                SetStatus(Lang.Format("status.progress.format", FormatSize(p.Read), FormatSize(p.Total), (permille / 10) + "." + (permille % 10)));
            }
        }

        private void worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            computing = false;
            btnCalcFile.Enabled = true;
            btnBrowse.Enabled = true;
            btnCancelFile.Visible = false;
            progressBar.Visible = false;

            if (e.Cancelled)
            {
                SetStatus(Lang.T("status.cancelled"));
                return;
            }
            if (e.Error != null)
            {
                SetStatus(Lang.T("status.err"));
                MessageBox.Show(this, Lang.Format("msg.calcfail.format", e.Error.Message), Lang.T("msg.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (e.Result is Exception)
            {
                SetStatus(Lang.T("status.err"));
                MessageBox.Show(this, Lang.Format("msg.calcfail.format", ((Exception)e.Result).Message), Lang.T("msg.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            lastFileResult = (HashResult)e.Result;
            FillResults(lvFile, lastFileResult, chkUpperFile.Checked);
            lblFileInfo.Text = DescribeFile(currentPath);
            SetStatus(Lang.T("status.done"));
        }

        private Encoding GetSelectedEncoding()
        {
            int idx = cmbEncoding.SelectedIndex;
            switch (idx)
            {
                case 1: return TextEncodings.Get("gbk");
                case 2: return TextEncodings.Get("unicode");
                case 3: return TextEncodings.Get("utf16be");
                case 4: return TextEncodings.Get("ascii");
                default: return TextEncodings.Get("utf8");
            }
        }

        private void ComputeText()
        {
            try
            {
                Encoding enc = GetSelectedEncoding();
                byte[] data = enc.GetBytes(txtInput.Text);
                HashResult r = HashCore.HashBytes(data);
                lastTextResult = r;
                FillResults(lvText, r, chkUpperText.Checked);
                UpdateTextInfo();
                SetStatus(Lang.T("status.done"));
            }
            catch (Exception ex)
            {
                SetStatus(Lang.T("status.err"));
                MessageBox.Show(this, Lang.Format("msg.calcfail.format", ex.Message), Lang.T("msg.error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateTextInfo()
        {
            if (txtInput == null || lblTextInfo == null || cmbEncoding == null) return;
            int chars = txtInput.Text.Length;
            int bytes = 0;
            string encName = "";
            try
            {
                Encoding enc = GetSelectedEncoding();
                bytes = enc.GetByteCount(txtInput.Text);
                encName = enc.WebName;
            }
            catch { bytes = 0; }
            lblTextInfo.Text = Lang.Format("text.info.format", chars, encName, bytes);
        }

        private void FillResults(ListView lv, HashResult r, bool upper)
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            AddRow(lv, "MD5", Fmt(r.Md5, upper));
            AddRow(lv, "SHA1", Fmt(r.Sha1, upper));
            AddRow(lv, "SHA256", Fmt(r.Sha256, upper));
            AddRow(lv, "CRC32", Fmt(r.Crc32, upper));
            lv.EndUpdate();
        }

        private void AddRow(ListView lv, string algo, string value)
        {
            ListViewItem item = new ListViewItem(algo);
            item.SubItems.Add(value);
            lv.Items.Add(item);
        }

        private string Fmt(string v, bool upper)
        {
            return upper ? v.ToUpperInvariant() : v;
        }

        private void CopyRowValue(ListView lv)
        {
            if (lv.SelectedItems.Count == 0) return;
            string val = lv.SelectedItems[0].SubItems[1].Text;
            SetClipboard(val);
        }

        private void CopyAll(HashResult r, bool upper)
        {
            if (r == null)
            {
                SetStatus(Lang.T("status.nores"));
                return;
            }
            string nl = Environment.NewLine;
            StringBuilder sb = new StringBuilder();
            sb.Append("MD5   : ").Append(Fmt(r.Md5, upper)).Append(nl);
            sb.Append("SHA1  : ").Append(Fmt(r.Sha1, upper)).Append(nl);
            sb.Append("SHA256: ").Append(Fmt(r.Sha256, upper)).Append(nl);
            sb.Append("CRC32 : ").Append(Fmt(r.Crc32, upper));
            SetClipboard(sb.ToString());
        }

        private void SetClipboard(string text)
        {
            try
            {
                Clipboard.SetText(text);
                SetStatus(Lang.T("status.copied"));
            }
            catch (Exception ex)
            {
                SetStatus(Lang.Format("status.copyfail.format", ex.Message));
            }
        }

        private string DescribeFile(string path)
        {
            try
            {
                FileInfo fi = new FileInfo(path);
                return Lang.Format("file.info.format", fi.FullName, FormatSize(fi.Length), fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"));
            }
            catch
            {
                return path;
            }
        }

        private static string FormatSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return (bytes / 1024.0).ToString("0.##") + " KB";
            if (bytes < 1024L * 1024 * 1024) return (bytes / (1024.0 * 1024)).ToString("0.##") + " MB";
            return (bytes / (1024.0 * 1024 * 1024)).ToString("0.##") + " GB";
        }

        private void SetStatus(string text)
        {
            if (lblStatus != null) lblStatus.Text = text;
        }
        private void OnLanguageChanged()
        {
            if (_langLoading) return;
            int idx = cmbLang.SelectedIndex;
            if (idx < 0 || idx >= Lang.Codes.Length) return;
            Lang.Set(Lang.Codes[idx]);
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            _langLoading = true;
            try
            {
                if (cmbLang != null)
                {
                    int ci = Array.IndexOf(Lang.Codes, Lang.CurrentCode);
                    if (ci >= 0) cmbLang.SelectedIndex = ci;
                }
            }
            finally { _langLoading = false; }

            this.Text = Lang.T("app.title");

            if (miFile != null) miFile.Text = Lang.T("menu.file");
            if (miOpen != null) miOpen.Text = Lang.T("menu.open");
            if (miExit != null) miExit.Text = Lang.T("menu.exit");
            if (miHelp != null) miHelp.Text = Lang.T("menu.help");
            if (miAbout != null) miAbout.Text = Lang.T("menu.about");
            if (langLabel != null) langLabel.Text = Lang.T("lang.label");

            if (tabFile != null) tabFile.Text = Lang.T("tab.file");
            if (tabText != null) tabText.Text = Lang.T("tab.text");

            if (lblPath != null) lblPath.Text = Lang.T("file.path.label");
            if (btnBrowse != null) btnBrowse.Text = Lang.T("file.browse");
            if (btnCalcFile != null) btnCalcFile.Text = Lang.T("file.compute");
            if (btnCancelFile != null) btnCancelFile.Text = Lang.T("file.cancel");
            if (chkUpperFile != null) chkUpperFile.Text = Lang.T("file.upper");
            if (btnCopyFile != null) btnCopyFile.Text = Lang.T("file.copyall");
            if (lvFile != null && lvFile.Columns.Count >= 2)
            {
                lvFile.Columns[0].Text = Lang.T("col.algorithm");
                lvFile.Columns[1].Text = Lang.T("col.value");
            }
            if (lblFileInfo != null)
            {
                if (currentPath != null && File.Exists(currentPath)) lblFileInfo.Text = DescribeFile(currentPath);
                else lblFileInfo.Text = Lang.T("file.hint");
            }

            if (lblEnc != null) lblEnc.Text = Lang.T("text.encoding.label");
            if (lblHint != null) lblHint.Text = Lang.T("text.hint");
            if (btnCalcText != null) btnCalcText.Text = Lang.T("file.compute");
            if (chkUpperText != null) chkUpperText.Text = Lang.T("file.upper");
            if (btnCopyText != null) btnCopyText.Text = Lang.T("file.copyall");
            if (lvText != null && lvText.Columns.Count >= 2)
            {
                lvText.Columns[0].Text = Lang.T("col.algorithm");
                lvText.Columns[1].Text = Lang.T("col.value");
            }

            UpdateTextInfo();

            if (!computing && lblStatus != null) lblStatus.Text = Lang.T("status.ready");
        }

        private void ShowAbout()
        {
            string nl = Environment.NewLine;
            MessageBox.Show(this,
                Lang.T("about.version") + nl + nl +
                Lang.T("about.desc") + nl +
                Lang.T("about.author") + nl +
                Lang.T("about.email") + nl +
                Lang.T("about.url") + nl + nl +
                Lang.T("about.note1") + nl +
                Lang.T("about.note2"),
                Lang.T("about.title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private sealed class ProgressInfo
        {
            public long Read;
            public long Total;
            public ProgressInfo(long read, long total) { Read = read; Total = total; }
        }
    }
}
