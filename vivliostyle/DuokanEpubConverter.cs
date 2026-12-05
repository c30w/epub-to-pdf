using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace DuokanEpubConverter
{
    public class DeviceProfile
    {
        public string Name;
        public string Suffix;
        public string Size;
        public string Margin;
        public string FontSize;
        public bool DefaultChecked;

        public override string ToString()
        {
            return Name;
        }
    }

    public class MainForm : Form
    {
        private ListBox lstFiles;
        private Button btnAddFiles, btnAddFolder, btnClearFiles;
        private CheckBox chkSameAsSource;
        private TextBox txtOutputDir, txtFontsDir, txtFontSize, txtTimeout;
        private Button btnBrowseOut, btnBrowseFonts;
        private CheckedListBox clbDevices;
        private CheckBox chkKeepOrigFont, chkAllowProxy;
        private Button btnStart, btnStop;
        private ProgressBar progressBar;
        private TextBox txtLog;

        private readonly string workDir;
        private volatile bool cancelRequested = false;
        private Process currentProc = null;

        private readonly List<DeviceProfile> devices = new List<DeviceProfile>
        {
            new DeviceProfile { Name = "Kindle Paperwhite 5 (6.8\" 300PPI)", Suffix = "KPW5", Size = "104.65mm,139.53mm", Margin = "6mm 5.5mm 6mm 5.5mm", FontSize = "10pt", DefaultChecked = true },
            new DeviceProfile { Name = "Kindle Paperwhite 3/4 (6.0\" 300PPI)", Suffix = "KPW4", Size = "90.76mm,122.60mm", Margin = "5mm 4.5mm 5mm 4.5mm", FontSize = "9.2pt", DefaultChecked = false },
            new DeviceProfile { Name = "Kindle Oasis 2/3 (7.0\" 300PPI)", Suffix = "Oasis", Size = "107.02mm,142.24mm", Margin = "6mm 5.5mm 6mm 5.5mm", FontSize = "10pt", DefaultChecked = false },
            new DeviceProfile { Name = "Kindle Scribe (10.2\" 300PPI)", Suffix = "Scribe", Size = "157.48mm,209.97mm", Margin = "10mm 9mm 10mm 9mm", FontSize = "11.5pt", DefaultChecked = false },
            new DeviceProfile { Name = "Kobo Clara HD / 2E / BW (6.0\" 300PPI)", Suffix = "ClaraHD", Size = "90.76mm,122.60mm", Margin = "5mm 4.5mm 5mm 4.5mm", FontSize = "9.2pt", DefaultChecked = true },
            new DeviceProfile { Name = "Kobo Libra 2 / Colour (7.0\" 300PPI)", Suffix = "Libra", Size = "107.02mm,142.24mm", Margin = "6mm 5.5mm 6mm 5.5mm", FontSize = "10pt", DefaultChecked = false },
            new DeviceProfile { Name = "Kobo Sage / Forma (8.0\" 300PPI)", Suffix = "Sage", Size = "121.92mm,162.56mm", Margin = "7mm 6.5mm 7mm 6.5mm", FontSize = "10.5pt", DefaultChecked = false },
            new DeviceProfile { Name = "Kobo Elipsa / 2E (10.3\" 227PPI)", Suffix = "Elipsa", Size = "157.10mm,209.47mm", Margin = "10mm 9mm 10mm 9mm", FontSize = "11.5pt", DefaultChecked = false }
        };

        public MainForm()
        {
            workDir = AppDomain.CurrentDomain.BaseDirectory;
            InitializeUI();
        }

        private void InitializeUI()
        {
            Text = "多看精排 EPUB3 -> 墨水屏专属 PDF 转换器 (Vivliostyle)";
            Size = new Size(860, 720);
            MinimumSize = new Size(780, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;

            int pad = 12;

            // 1. 输入文件区
            GroupBox grpInput = new GroupBox { Text = "1. 待转换 EPUB 书籍（可直接拖入文件或文件夹到窗口）", Left = pad, Top = pad, Width = 820, Height = 150, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            lstFiles = new ListBox { Left = 10, Top = 22, Width = 680, Height = 115, HorizontalScrollbar = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom };
            btnAddFiles = new Button { Text = "添加 EPUB...", Left = 700, Top = 22, Width = 108, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnAddFolder = new Button { Text = "添加文件夹...", Left = 700, Top = 60, Width = 108, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnClearFiles = new Button { Text = "清空列表", Left = 700, Top = 98, Width = 108, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right };

            btnAddFiles.Click += delegate { AddEpubFiles(); };
            btnAddFolder.Click += delegate { AddEpubFolder(); };
            btnClearFiles.Click += delegate { lstFiles.Items.Clear(); };

            grpInput.Controls.AddRange(new Control[] { lstFiles, btnAddFiles, btnAddFolder, btnClearFiles });
            Controls.Add(grpInput);

            // 2. 设备选择区 + 路径参数区
            GroupBox grpDevices = new GroupBox { Text = "2. 适配设备（可单选 / 多选）", Left = pad, Top = 170, Width = 370, Height = 200, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            clbDevices = new CheckedListBox { Left = 10, Top = 22, Width = 350, Height = 166, CheckOnClick = true };
            for (int i = 0; i < devices.Count; i++)
            {
                clbDevices.Items.Add(devices[i], devices[i].DefaultChecked);
            }
            grpDevices.Controls.Add(clbDevices);
            Controls.Add(grpDevices);

            GroupBox grpOpts = new GroupBox { Text = "3. 目录与排版参数", Left = 394, Top = 170, Width = 438, Height = 200, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            chkSameAsSource = new CheckBox { Text = "输出到源文件同目录", Left = 12, Top = 22, Width = 200, Checked = true };
            chkSameAsSource.CheckedChanged += delegate
            {
                txtOutputDir.Enabled = !chkSameAsSource.Checked;
                btnBrowseOut.Enabled = !chkSameAsSource.Checked;
            };

            Label lblOut = new Label { Text = "输出目录:", Left = 12, Top = 52, Width = 66 };
            txtOutputDir = new TextBox { Left = 80, Top = 48, Width = 272, Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnBrowseOut = new Button { Text = "浏览", Left = 360, Top = 46, Width = 64, Height = 25, Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnBrowseOut.Click += delegate { BrowseFolder(txtOutputDir); };

            Label lblFonts = new Label { Text = "字体目录:", Left = 12, Top = 86, Width = 66 };
            txtFontsDir = new TextBox { Left = 80, Top = 82, Width = 272, Text = Path.Combine(workDir, "open-fonts"), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            btnBrowseFonts = new Button { Text = "浏览", Left = 360, Top = 80, Width = 64, Height = 25, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnBrowseFonts.Click += delegate { BrowseFolder(txtFontsDir); };

            Label lblFont = new Label { Text = "自定义字号:", Left = 12, Top = 122, Width = 75 };
            txtFontSize = new TextBox { Left = 90, Top = 118, Width = 80, Text = "" };
            Label lblFontTip = new Label { Text = "(留空按设备默认, 如 10pt)", Left = 176, Top = 122, Width = 220, ForeColor = Color.DimGray };

            Label lblTime = new Label { Text = "超时(秒):", Left = 12, Top = 154, Width = 75 };
            txtTimeout = new TextBox { Left = 90, Top = 150, Width = 80, Text = "1800" };

            chkKeepOrigFont = new CheckBox { Text = "保留原书字号", Left = 185, Top = 152, Width = 115 };
            chkAllowProxy = new CheckBox { Text = "允许走代理", Left = 305, Top = 152, Width = 110 };

            grpOpts.Controls.AddRange(new Control[]
            {
                chkSameAsSource, lblOut, txtOutputDir, btnBrowseOut,
                lblFonts, txtFontsDir, btnBrowseFonts,
                lblFont, txtFontSize, lblFontTip,
                lblTime, txtTimeout, chkKeepOrigFont, chkAllowProxy
            });
            Controls.Add(grpOpts);

            // 3. 操作按钮与进度条
            btnStart = new Button { Text = "开始转换", Left = pad, Top = 380, Width = 140, Height = 34, BackColor = Color.FromArgb(0, 120, 215), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnStop = new Button { Text = "停止", Left = 164, Top = 380, Width = 90, Height = 34, Enabled = false };
            progressBar = new ProgressBar { Left = 266, Top = 384, Width = 566, Height = 26, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

            btnStart.Click += delegate { StartConversion(); };
            btnStop.Click += delegate { StopConversion(); };

            Controls.AddRange(new Control[] { btnStart, btnStop, progressBar });

            // 4. 实时日志窗口
            txtLog = new TextBox
            {
                Left = pad,
                Top = 424,
                Width = 820,
                Height = 244,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(24, 24, 24),
                ForeColor = Color.FromArgb(230, 230, 230),
                Font = new Font("Consolas", 9F),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(txtLog);
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            string[] dropped = (string[])e.Data.GetData(DataFormats.FileDrop);
            foreach (string path in dropped)
            {
                AddPath(path);
            }
        }

        private void AddPath(string path)
        {
            if (File.Exists(path) && path.EndsWith(".epub", StringComparison.OrdinalIgnoreCase))
            {
                if (!lstFiles.Items.Contains(path)) lstFiles.Items.Add(path);
            }
            else if (Directory.Exists(path))
            {
                foreach (string f in Directory.GetFiles(path, "*.epub", SearchOption.TopDirectoryOnly))
                {
                    if (!lstFiles.Items.Contains(f)) lstFiles.Items.Add(f);
                }
            }
        }

        private void AddEpubFiles()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "EPUB 电子书 (*.epub)|*.epub";
                ofd.Multiselect = true;
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    foreach (string f in ofd.FileNames) AddPath(f);
                }
            }
        }

        private void AddEpubFolder()
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK) AddPath(fbd.SelectedPath);
            }
        }

        private void BrowseFolder(TextBox target)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (Directory.Exists(target.Text)) fbd.SelectedPath = target.Text;
                if (fbd.ShowDialog() == DialogResult.OK) target.Text = fbd.SelectedPath;
            }
        }

        private void AppendLog(string line)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(AppendLog), line);
                return;
            }
            txtLog.AppendText(line + Environment.NewLine);
        }

        private void SetUiRunning(bool running)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(SetUiRunning), running);
                return;
            }
            btnStart.Enabled = !running;
            btnStop.Enabled = running;
            btnAddFiles.Enabled = !running;
            btnAddFolder.Enabled = !running;
            btnClearFiles.Enabled = !running;
            clbDevices.Enabled = !running;
        }

        private void UpdateProgress(int value, int max)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int, int>(UpdateProgress), value, max);
                return;
            }
            progressBar.Maximum = Math.Max(1, max);
            progressBar.Value = Math.Min(value, progressBar.Maximum);
        }

        private void StopConversion()
        {
            cancelRequested = true;
            try
            {
                if (currentProc != null && !currentProc.HasExited)
                {
                    currentProc.Kill();
                }
            }
            catch { }
            AppendLog("[已请求中止转换]");
        }

        private void StartConversion()
        {
            if (lstFiles.Items.Count == 0)
            {
                MessageBox.Show("请先添加或拖入至少一本 EPUB 书籍。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            List<DeviceProfile> selectedDevices = new List<DeviceProfile>();
            foreach (object item in clbDevices.CheckedItems)
            {
                selectedDevices.Add((DeviceProfile)item);
            }
            if (selectedDevices.Count == 0)
            {
                MessageBox.Show("请至少选择一个目标设备型号。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<string> epubs = new List<string>();
            foreach (object item in lstFiles.Items) epubs.Add((string)item);

            bool sameAsSource = chkSameAsSource.Checked;
            string customOutDir = txtOutputDir.Text.Trim();
            string fontsDir = txtFontsDir.Text.Trim();
            string customFontSize = txtFontSize.Text.Trim();
            bool keepOrigFont = chkKeepOrigFont.Checked;
            bool allowProxy = chkAllowProxy.Checked;
            int timeoutSec = 1800;
            int.TryParse(txtTimeout.Text.Trim(), out timeoutSec);
            if (timeoutSec < 60) timeoutSec = 1800;

            if (!sameAsSource && string.IsNullOrEmpty(customOutDir))
            {
                MessageBox.Show("请选择自定义输出目录，或勾选「输出到源文件同目录」。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            txtLog.Clear();
            cancelRequested = false;
            SetUiRunning(true);

            Thread worker = new Thread(delegate ()
            {
                RunBatch(epubs, selectedDevices, sameAsSource, customOutDir, fontsDir, customFontSize, keepOrigFont, allowProxy, timeoutSec);
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void EnsureFontsJunction(string fontsDir)
        {
            if (string.IsNullOrEmpty(fontsDir) || !Directory.Exists(fontsDir)) return;
            string linkPath = Path.Combine(workDir, "fonts");
            if (Directory.Exists(linkPath))
            {
                try
                {
                    FileAttributes attrs = File.GetAttributes(linkPath);
                    if ((attrs & FileAttributes.ReparsePoint) != 0)
                    {
                        RunCommand("cmd.exe", string.Format("/c rmdir \"{0}\"", linkPath), true);
                    }
                    else
                    {
                        return;
                    }
                }
                catch { return; }
            }
            RunCommand("cmd.exe", string.Format("/c mklink /J \"{0}\" \"{1}\"", linkPath, fontsDir), true);
        }

        private int RunCommand(string fileName, string arguments, bool silent)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = fileName;
            psi.Arguments = arguments;
            psi.WorkingDirectory = workDir;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                currentProc = p;
                p.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
                {
                    if (!silent && !string.IsNullOrEmpty(e.Data)) AppendLog(e.Data);
                };
                p.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e)
                {
                    if (!silent && !string.IsNullOrEmpty(e.Data)) AppendLog(e.Data);
                };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                p.WaitForExit();
                currentProc = null;
                return p.ExitCode;
            }
        }

        private void CleanupTempFiles(string tempFontCss)
        {
            try
            {
                if (!string.IsNullOrEmpty(tempFontCss) && File.Exists(tempFontCss))
                {
                    File.Delete(tempFontCss);
                }
            }
            catch { }

            // 清理 Vivliostyle 遗留的 .vs-* 临时解压目录
            try
            {
                string[] dirs = Directory.GetDirectories(workDir, ".vs-*");
                foreach (string d in dirs)
                {
                    try { Directory.Delete(d, true); } catch { }
                }
            }
            catch { }
        }

        private void RunBatch(
            List<string> epubs,
            List<DeviceProfile> selectedDevices,
            bool sameAsSource,
            string customOutDir,
            string fontsDir,
            string customFontSize,
            bool keepOrigFont,
            bool allowProxy,
            int timeoutSec)
        {
            int totalTasks = epubs.Count * selectedDevices.Count;
            int doneTasks = 0;
            UpdateProgress(0, totalTasks);

            string analyzerScript = Path.Combine(workDir, "duokan-analyzer.mjs");
            string semanticCss = Path.Combine(workDir, "duokan-semantic.css");
            string vivlioCmd = Path.Combine(workDir, @"node_modules\.bin\vivliostyle.cmd");

            if (!File.Exists(vivlioCmd) || !File.Exists(analyzerScript) || !File.Exists(semanticCss))
            {
                AppendLog("错误：请确保程序位于 vivliostyle 目录内，且存在 duokan-analyzer.mjs、duokan-semantic.css 和 node_modules。");
                SetUiRunning(false);
                return;
            }

            EnsureFontsJunction(fontsDir);

            foreach (string epub in epubs)
            {
                if (cancelRequested) break;

                string baseName = Path.GetFileNameWithoutExtension(epub);
                string outDir = sameAsSource ? Path.GetDirectoryName(epub) : customOutDir;
                if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);

                string tempFontCss = Path.Combine(workDir, string.Format("_tmp_fonts_{0}.css", Guid.NewGuid().ToString("N")));

                try
                {
                    AppendLog("============================================================");
                    AppendLog("正在分析多看字体映射: " + Path.GetFileName(epub));
                    int analyzeCode = RunCommand("node", string.Format("\"{0}\" \"{1}\" \"{2}\"", analyzerScript, epub, tempFontCss), false);
                    if (analyzeCode != 0 || !File.Exists(tempFontCss))
                    {
                        AppendLog("[警告] 字体分析失败，跳过本书: " + Path.GetFileName(epub));
                        doneTasks += selectedDevices.Count;
                        UpdateProgress(doneTasks, totalTasks);
                        continue;
                    }

                    foreach (DeviceProfile dev in selectedDevices)
                    {
                        if (cancelRequested) break;

                        string outPdf = Path.Combine(outDir, string.Format("{0}_{1}.pdf", baseName, dev.Suffix));
                        string fontSize = string.IsNullOrEmpty(customFontSize) ? dev.FontSize : customFontSize;
                        string dynamicCss = keepOrigFont
                            ? string.Format("@page {{ margin: {0}; }}", dev.Margin)
                            : string.Format("@page {{ margin: {0}; }} html {{ font-size: {1}; }}", dev.Margin, fontSize);

                        AppendLog(string.Format("\n>>> 转换中 [{0}] -> {1}", dev.Suffix, outPdf));

                        StringBuilder args = new StringBuilder();
                        args.AppendFormat("/c \"\"{0}\" build \"{1}\" -s {2} --user-style \"{3}\" --style \"{4}\" --css \"{5}\" --timeout {6}",
                            vivlioCmd, epub, dev.Size, semanticCss, tempFontCss, dynamicCss, timeoutSec);
                        if (!allowProxy)
                        {
                            args.Append(" --proxy-server direct://");
                        }
                        args.AppendFormat(" -o \"{0}\"\"", outPdf);

                        int code = RunCommand("cmd.exe", args.ToString(), false);
                        if (code == 0)
                            AppendLog(string.Format("[成功] {0}", outPdf));
                        else
                            AppendLog(string.Format("[失败] {0} (ExitCode={1})", Path.GetFileName(epub), code));

                        doneTasks++;
                        UpdateProgress(doneTasks, totalTasks);
                    }
                }
                finally
                {
                    // 自动清理本书产生的临时字体 CSS 和 Vivliostyle 临时目录
                    CleanupTempFiles(tempFontCss);
                }
            }

            CleanupTempFiles(null);
            AppendLog("\n============================================================");
            AppendLog(cancelRequested ? "任务已中止，临时文件已清理。" : "全部转换完成，临时附属文件已自动清理！");
            SetUiRunning(false);
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}