using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WoWFontSetter
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                Environment.Exit(SelfTest.Run());
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private const string SettingsFileName = "WoWFontSetter.ini";
        private const string DevDefaultClientDir = @"D:\Games\wow335\world of warcraft 3.3.5a hd";
        private const string PreferredSystemFont = @"C:\Windows\Fonts\Deng.ttf";
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoZOrder = 0x0004;
        private const uint SwpNoActivate = 0x0010;
        private const uint SwpFrameChanged = 0x0020;
        private const uint RdwInvalidate = 0x0001;
        private const uint RdwAllChildren = 0x0080;
        private const uint RdwUpdateNow = 0x0100;
        private const uint RdwFrame = 0x0400;

        private static readonly string[] KeyTargets = new string[]
        {
            "frizqt__.ttf",
            "arialn.ttf",
            "friends.ttf",
            "morpheus.ttf",
            "skurri.ttf",
            "nim_____.ttf"
        };

        private static readonly string SampleText =
            "中文简体测试 任务装备 联盟部落 亡灵德鲁伊 圣骑士 萨满猎人 术士法师 战士龙龟";

        private readonly TextBox clientPathText = new TextBox();
        private readonly Button browseClientButton = new Button();
        private readonly ComboBox fontCombo = new ComboBox();
        private readonly TextBox fontPathText = new TextBox();
        private readonly Button browseFontButton = new Button();
        private readonly Button applyButton = new Button();
        private readonly Label statusLabel = new Label();
        private readonly Label previewLabel = new Label();
        private readonly TextBox logText = new TextBox();
        private readonly ToolTip tips = new ToolTip();
        private readonly List<FontChoice> fontChoices = new List<FontChoice>();

        public MainForm()
        {
            Text = "WoW 3.3.5 字体设置工具";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimizeBox = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = LogicalSize(920, 640);
            MinimumSize = LogicalSize(760, 560);
            BackColor = Color.FromArgb(23, 18, 14);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            LoadWindowIcon();
            BuildUi();
            LoadFontChoices();
            WireEvents();
            InitializeDefaults();
            Load += MainForm_Load;
            Shown += MainForm_Shown;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private int Logical(int value)
        {
            using (Graphics graphics = CreateGraphics())
            {
                return Math.Max(1, (int)Math.Ceiling(value * graphics.DpiX / 96F));
            }
        }

        private Size LogicalSize(int width, int height)
        {
            return new Size(Logical(width), Logical(height));
        }

        private Padding LogicalPadding(int left, int top, int right, int bottom)
        {
            return new Padding(Logical(left), Logical(top), Logical(right), Logical(bottom));
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            FitWindowToWorkingArea();
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            BeginInvoke(new Action(RefreshWindowFrame));
        }

        private void RefreshWindowFrame()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            SetWindowPos(
                Handle,
                IntPtr.Zero,
                0,
                0,
                0,
                0,
                SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RdwInvalidate | RdwAllChildren | RdwUpdateNow | RdwFrame);
            Refresh();
        }

        private void FitWindowToWorkingArea()
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int margin = Logical(16);
            int maxWidth = Math.Max(Logical(640), area.Width - margin * 2);
            int maxHeight = Math.Max(Logical(480), area.Height - margin * 2);

            MinimumSize = new Size(
                Math.Min(MinimumSize.Width, maxWidth),
                Math.Min(MinimumSize.Height, maxHeight));

            if (Width > maxWidth || Height > maxHeight)
            {
                Size = new Size(Math.Min(Width, maxWidth), Math.Min(Height, maxHeight));
            }

            int left = area.Left + (area.Width - Width) / 2;
            int top = area.Top + (area.Height - Height) / 2;
            left = Math.Max(area.Left + margin, Math.Min(left, area.Right - Width - margin));
            top = Math.Max(area.Top + margin, Math.Min(top, area.Bottom - Height - margin));
            Location = new Point(left, top);
        }

        private void BuildUi()
        {
            SuspendLayout();
            Controls.Clear();

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Color.FromArgb(23, 18, 14);
            root.ColumnCount = 1;
            root.RowCount = 2;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(156)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Controls.Add(root);

            BannerPanel banner = new BannerPanel(FindAssetPath("wow_splash.jpg"));
            banner.Dock = DockStyle.Fill;
            banner.Margin = new Padding(0);
            banner.Padding = LogicalPadding(32, 16, 32, 12);
            root.Controls.Add(banner, 0, 0);

            TableLayoutPanel bannerLayout = new TableLayoutPanel();
            bannerLayout.BackColor = Color.Transparent;
            bannerLayout.ColumnCount = 1;
            bannerLayout.RowCount = 3;
            bannerLayout.Dock = DockStyle.Fill;
            bannerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bannerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bannerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            banner.Controls.Add(bannerLayout);

            Label title = new Label();
            title.Text = "WoW 3.3.5 字体设置工具";
            title.Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.FromArgb(245, 225, 172);
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Margin = new Padding(0, 0, 0, Logical(6));
            bannerLayout.Controls.Add(title, 0, 0);

            Label subtitle = new Label();
            subtitle.Text = "只覆盖 6 个关键字体入口，自动备份，自动创建 Fonts 目录";
            subtitle.Font = new Font("Microsoft YaHei UI", 8.75F, FontStyle.Regular, GraphicsUnit.Point);
            subtitle.ForeColor = Color.FromArgb(234, 210, 164);
            subtitle.BackColor = Color.Transparent;
            subtitle.AutoSize = true;
            subtitle.Margin = new Padding(0, 0, 0, Logical(6));
            bannerLayout.Controls.Add(subtitle, 0, 1);

            Label targetInfo = new Label();
            targetInfo.Text = "关键入口：frizqt__.ttf / arialn.ttf / friends.ttf\r\nmorpheus.ttf / skurri.ttf / nim_____.ttf";
            targetInfo.Font = new Font("Consolas", 8F, FontStyle.Regular, GraphicsUnit.Point);
            targetInfo.ForeColor = Color.FromArgb(205, 178, 126);
            targetInfo.BackColor = Color.Transparent;
            targetInfo.Dock = DockStyle.Fill;
            targetInfo.Margin = new Padding(0);
            targetInfo.UseCompatibleTextRendering = true;
            bannerLayout.Controls.Add(targetInfo, 0, 2);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Margin = LogicalPadding(24, 18, 24, 24);
            body.Padding = LogicalPadding(24, 20, 24, 20);
            body.BackColor = Color.FromArgb(250, 244, 230);
            body.Paint += Body_Paint;
            root.Controls.Add(body, 0, 1);

            TableLayoutPanel fields = new TableLayoutPanel();
            fields.Dock = DockStyle.Fill;
            fields.ColumnCount = 3;
            fields.RowCount = 11;
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Logical(108)));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Logical(128)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(36)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(10)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(36)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(10)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(36)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(10)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(78)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(12)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(58)));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, Logical(12)));
            fields.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            body.Controls.Add(fields);

            Label clientLabel = MakeLabel("客户端目录", true);
            clientPathText.Dock = DockStyle.Fill;
            clientPathText.Margin = LogicalPadding(0, 4, 10, 4);
            browseClientButton.Text = "选择...";
            StyleSecondaryButton(browseClientButton);

            Label fontLabel = MakeLabel("简体字体", true);
            fontCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            fontCombo.Dock = DockStyle.Fill;
            fontCombo.Margin = LogicalPadding(0, 4, 10, 4);
            browseFontButton.Text = "自选...";
            StyleSecondaryButton(browseFontButton);

            Label pathLabel = MakeLabel("当前字体", false);
            fontPathText.Dock = DockStyle.Fill;
            fontPathText.Margin = LogicalPadding(0, 4, 0, 4);
            fontPathText.ReadOnly = true;
            fontPathText.BackColor = Color.FromArgb(255, 252, 244);

            Label previewTitle = MakeLabel("检测结果", false);
            previewLabel.Text = "选择字体后会在这里显示字形检测结果。";
            previewLabel.BorderStyle = BorderStyle.FixedSingle;
            previewLabel.BackColor = Color.FromArgb(255, 250, 238);
            previewLabel.ForeColor = Color.FromArgb(44, 33, 22);
            previewLabel.Dock = DockStyle.Fill;
            previewLabel.TextAlign = ContentAlignment.MiddleLeft;
            previewLabel.Padding = LogicalPadding(10, 6, 10, 6);
            previewLabel.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            previewLabel.UseCompatibleTextRendering = true;

            applyButton.Text = "应用";
            applyButton.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            applyButton.FlatStyle = FlatStyle.Flat;
            applyButton.FlatAppearance.BorderSize = 0;
            applyButton.BackColor = Color.FromArgb(142, 82, 30);
            applyButton.ForeColor = Color.White;
            applyButton.Dock = DockStyle.Fill;
            applyButton.Margin = LogicalPadding(10, 5, 0, 5);

            statusLabel.Text = "准备就绪。";
            statusLabel.ForeColor = Color.FromArgb(82, 62, 44);
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.UseCompatibleTextRendering = true;
            statusLabel.Margin = new Padding(0);

            logText.Dock = DockStyle.Fill;
            logText.Multiline = true;
            logText.ScrollBars = ScrollBars.Vertical;
            logText.ReadOnly = true;
            logText.BackColor = Color.FromArgb(255, 252, 245);
            logText.ForeColor = Color.FromArgb(57, 43, 32);
            logText.BorderStyle = BorderStyle.FixedSingle;
            logText.Margin = new Padding(0);

            fields.Controls.Add(clientLabel, 0, 0);
            fields.Controls.Add(clientPathText, 1, 0);
            fields.Controls.Add(browseClientButton, 2, 0);
            fields.Controls.Add(fontLabel, 0, 2);
            fields.Controls.Add(fontCombo, 1, 2);
            fields.Controls.Add(browseFontButton, 2, 2);
            fields.Controls.Add(pathLabel, 0, 4);
            fields.Controls.Add(fontPathText, 1, 4);
            fields.SetColumnSpan(fontPathText, 2);
            fields.Controls.Add(previewTitle, 0, 6);
            fields.Controls.Add(previewLabel, 1, 6);
            fields.SetColumnSpan(previewLabel, 2);
            fields.Controls.Add(statusLabel, 1, 8);
            fields.Controls.Add(applyButton, 2, 8);
            fields.Controls.Add(logText, 0, 10);
            fields.SetColumnSpan(logText, 3);

            tips.SetToolTip(browseClientButton, "选择 WoW 3.3.5 客户端根目录。工具会在这里查找 wow.exe 和 Fonts 目录。");
            tips.SetToolTip(fontCombo, "选择随工具准备好的简体中文字体，列表中使用中文名称显示。");
            tips.SetToolTip(browseFontButton, "选择一个你自己的普通 .ttf 字体文件。为兼容老客户端，不建议使用 .ttc。");
            tips.SetToolTip(applyButton, "自动检查字体、创建 Fonts 目录、备份原文件，然后只覆盖 6 个关键字体入口。");
            tips.SetToolTip(clientPathText, "目标客户端根目录。工具会记住上次选择；如果放在客户端目录内，也会自动识别。");
            tips.SetToolTip(fontPathText, "实际将被复制并改名覆盖到客户端 Fonts 目录的字体文件。");
            ResumeLayout(true);
        }

        private Label MakeLabel(string text, bool strong)
        {
            Label label = new Label();
            label.Text = text;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.ForeColor = Color.FromArgb(57, 43, 32);
            label.Font = new Font("Microsoft YaHei UI", strong ? 9.5F : 9F, strong ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Point);
            label.Dock = DockStyle.Fill;
            label.Margin = new Padding(0);
            label.UseCompatibleTextRendering = true;
            return label;
        }

        private void StyleSecondaryButton(Button button)
        {
            button.Dock = DockStyle.Fill;
            button.Margin = LogicalPadding(0, 3, 0, 3);
            button.FlatStyle = FlatStyle.System;
        }

        private static void Body_Paint(object sender, PaintEventArgs e)
        {
            Panel panel = (Panel)sender;
            Rectangle rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
            using (Pen pen = new Pen(Color.FromArgb(174, 129, 69)))
            {
                e.Graphics.DrawRectangle(pen, rect);
            }
        }

        private void WireEvents()
        {
            browseClientButton.Click += BrowseClientButton_Click;
            browseFontButton.Click += BrowseFontButton_Click;
            fontCombo.SelectedIndexChanged += FontCombo_SelectedIndexChanged;
            applyButton.Click += ApplyButton_Click;
        }

        private void InitializeDefaults()
        {
            string initialClientDir = ResolveInitialClientDir();
            if (!string.IsNullOrWhiteSpace(initialClientDir))
            {
                clientPathText.Text = initialClientDir;
            }

            if (fontCombo.Items.Count > 0)
            {
                fontCombo.SelectedIndex = 0;
            }

            Log("工具已启动。");
            Log("只会覆盖 6 个关键字体文件；缺少 Fonts 目录时会自动创建。");
            if (string.IsNullOrWhiteSpace(initialClientDir))
            {
                Status("请选择客户端目录。", false);
            }
            else
            {
                Status("已载入客户端目录。", false);
            }
        }

        private string ResolveInitialClientDir()
        {
            string saved = LoadSavedClientDir();
            if (Directory.Exists(saved))
            {
                return saved;
            }

            string fromAppLocation = FindClientFromAppLocation();
            if (!string.IsNullOrWhiteSpace(fromAppLocation))
            {
                return fromAppLocation;
            }

            if (Directory.Exists(DevDefaultClientDir))
            {
                return DevDefaultClientDir;
            }

            return string.Empty;
        }

        private string GetBrowseInitialDir()
        {
            if (Directory.Exists(clientPathText.Text))
            {
                return clientPathText.Text;
            }

            string fromAppLocation = FindClientFromAppLocation();
            if (!string.IsNullOrWhiteSpace(fromAppLocation))
            {
                return fromAppLocation;
            }

            if (Directory.Exists(@"D:\Games"))
            {
                return @"D:\Games";
            }

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            return Directory.Exists(desktop) ? desktop : string.Empty;
        }

        private static string LoadSavedClientDir()
        {
            foreach (string path in GetSettingsPaths())
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        if (line.StartsWith("ClientDir=", StringComparison.OrdinalIgnoreCase))
                        {
                            return line.Substring("ClientDir=".Length).Trim().Trim('"');
                        }
                    }
                }
                catch
                {
                }
            }

            return string.Empty;
        }

        private static void SaveClientDir(string clientDir)
        {
            if (string.IsNullOrWhiteSpace(clientDir))
            {
                return;
            }

            foreach (string path in GetSettingsPaths())
            {
                try
                {
                    string parent = Path.GetDirectoryName(path);
                    if (!string.IsNullOrWhiteSpace(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }

                    File.WriteAllText(path, "ClientDir=" + clientDir + Environment.NewLine, Encoding.UTF8);
                    return;
                }
                catch
                {
                }
            }
        }

        private static string[] GetSettingsPaths()
        {
            string appLocal = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SettingsFileName);
            return new string[] { appLocal };
        }

        private static string FindClientFromAppLocation()
        {
            string current = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 4 && !string.IsNullOrWhiteSpace(current); i++)
            {
                if (IsClientDir(current))
                {
                    return current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }

                DirectoryInfo parent = Directory.GetParent(current.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                current = parent == null ? string.Empty : parent.FullName;
            }

            return string.Empty;
        }

        private static bool IsClientDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
            {
                return false;
            }

            return File.Exists(Path.Combine(dir, "wow.exe")) || File.Exists(Path.Combine(dir, "Wow.exe"));
        }

        private void LoadFontChoices()
        {
            fontChoices.Clear();
            string fontDir = FindFolder("fonts");

            AddBundledFont("霞鹜文楷（简体楷体，推荐）", Path.Combine(fontDir, "LXGWWenKai-Regular.ttf"), "适合中文 UI，字库覆盖较完整。");
            AddBundledFont("思源宋体 CN（简体宋体）", Path.Combine(fontDir, "SourceHanSerifCN-Regular.ttf"), "静态 TTF，简体中文正文覆盖完整。");
            AddBundledFont("得意黑（简体标题黑体）", Path.Combine(fontDir, "SmileySans-Oblique.ttf"), "静态 TTF，适合标题风格；繁体覆盖较少。");

            if (File.Exists(PreferredSystemFont))
            {
                fontChoices.Add(new FontChoice("系统等线（本机简体字体）", PreferredSystemFont, "Windows 本机字体，兼容性较稳，不随工具分发。", false));
            }

            fontChoices.Add(new FontChoice("自选 .ttf 字体...", string.Empty, "手动选择一个普通 TrueType 字体。", true));

            fontCombo.Items.Clear();
            foreach (FontChoice choice in fontChoices)
            {
                fontCombo.Items.Add(choice);
            }
        }

        private void AddBundledFont(string displayName, string path, string note)
        {
            if (File.Exists(path))
            {
                fontChoices.Add(new FontChoice(displayName, path, note, false));
            }
        }

        private void BrowseClientButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择 WoW 3.3.5 客户端根目录";
                string initialDir = GetBrowseInitialDir();
                if (!string.IsNullOrWhiteSpace(initialDir))
                {
                    dialog.SelectedPath = initialDir;
                }

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    clientPathText.Text = dialog.SelectedPath;
                    SaveClientDir(dialog.SelectedPath);
                    Status("已选择客户端目录。", false);
                }
            }
        }

        private void BrowseFontButton_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择普通 TrueType 字体文件";
                dialog.Filter = "TrueType 字体 (*.ttf)|*.ttf|所有文件 (*.*)|*.*";
                dialog.InitialDirectory = Directory.Exists(@"C:\Windows\Fonts") ? @"C:\Windows\Fonts" : Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    SetCustomFont(dialog.FileName);
                }
            }
        }

        private void FontCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            FontChoice choice = fontCombo.SelectedItem as FontChoice;
            if (choice == null)
            {
                return;
            }

            if (choice.IsCustom)
            {
                browseFontButton.Enabled = true;
                if (string.IsNullOrWhiteSpace(fontPathText.Text))
                {
                    Status("请选择一个 .ttf 字体文件。", false);
                }
                return;
            }

            browseFontButton.Enabled = true;
            fontPathText.Text = choice.Path;
            FontInfo info;
            string error;
            if (TryReadFontInfo(choice.Path, out info, out error))
            {
                UpdateFontSummary(choice, info);
            }
            else
            {
                previewLabel.Text = "字体读取失败：" + error;
                Status("字体读取失败：" + error, true);
            }
        }

        private void SetCustomFont(string path)
        {
            FontChoice custom = null;
            foreach (FontChoice choice in fontChoices)
            {
                if (choice.IsCustom)
                {
                    custom = choice;
                    break;
                }
            }

            if (custom == null)
            {
                custom = new FontChoice("自选 .ttf 字体...", path, "手动选择一个普通 TrueType 字体。", true);
                fontChoices.Add(custom);
                fontCombo.Items.Add(custom);
            }

            custom.Path = path;
            fontCombo.SelectedItem = custom;
            fontPathText.Text = path;
            FontInfo info;
            string error;
            if (TryReadFontInfo(path, out info, out error))
            {
                UpdateFontSummary(custom, info);
            }
            else
            {
                previewLabel.Text = "字体读取失败：" + error;
                Status("字体读取失败：" + error, true);
            }
        }

        private void ApplyButton_Click(object sender, EventArgs e)
        {
            ApplyFont();
        }

        private void ApplyFont()
        {
            string clientDir = clientPathText.Text.Trim();
            string fontPath = fontPathText.Text.Trim();

            if (string.IsNullOrWhiteSpace(clientDir) || !Directory.Exists(clientDir))
            {
                Warn("客户端目录不存在。");
                return;
            }

            if (!File.Exists(Path.Combine(clientDir, "wow.exe")) && !File.Exists(Path.Combine(clientDir, "Wow.exe")))
            {
                DialogResult answer = MessageBox.Show(this,
                    "这个目录下没有找到 wow.exe。仍然继续吗？",
                    "确认客户端目录",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            if (string.IsNullOrWhiteSpace(fontPath) || !File.Exists(fontPath))
            {
                Warn("字体文件不存在。");
                return;
            }

            if (!string.Equals(Path.GetExtension(fontPath), ".ttf", StringComparison.OrdinalIgnoreCase))
            {
                Warn("请选择普通 .ttf 字体文件。为兼容 3.3.5 老客户端，不处理 .ttc 或 .otf。");
                return;
            }

            FontInfo info;
            string error;
            if (!TryReadFontInfo(fontPath, out info, out error))
            {
                Warn("字体读取失败：" + error);
                return;
            }

            if (info.MissingSampleChars.Count > 0)
            {
                DialogResult answer = MessageBox.Show(this,
                    "这个字体中文样本缺字 " + info.MissingSampleChars.Count + " 个，继续后游戏里可能仍有方块。是否继续？",
                    "字体缺字",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            if (IsWowRunning())
            {
                DialogResult answer = MessageBox.Show(this,
                    "检测到 Wow.exe 正在运行。建议完全退出游戏后再应用字体。是否继续？",
                    "游戏正在运行",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            string fontsDir = GetFontsDir(clientDir, true);
            string backupDir = MakeBackupDir(fontsDir);
            string tempFont = Path.Combine(Path.GetTempPath(), "wow_font_setter_" + Guid.NewGuid().ToString("N") + ".ttf");

            try
            {
                File.Copy(fontPath, tempFont, true);
                int backedUp = 0;
                foreach (string target in KeyTargets)
                {
                    string targetPath = Path.Combine(fontsDir, target);
                    if (File.Exists(targetPath))
                    {
                        File.Copy(targetPath, Path.Combine(backupDir, target), true);
                        backedUp++;
                    }

                    File.Copy(tempFont, targetPath, true);
                }

                Log("Fonts 目录：" + fontsDir);
                Log("备份目录：" + backupDir);
                Log("已备份 " + backedUp + " 个原字体，已覆盖 " + KeyTargets.Length + " 个关键入口。");
                SaveClientDir(clientDir);
                Status("应用完成。完全退出游戏后重新启动客户端。", false);
                MessageBox.Show(this,
                    "字体已应用完成。\r\n\r\n备份目录：\r\n" + backupDir,
                    "完成",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Warn("应用失败：" + ex.Message);
                MessageBox.Show(this, ex.Message, "应用失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                TryDelete(tempFont);
            }
        }

        private static string GetFontsDir(string clientDir, bool createIfMissing)
        {
            string upper = Path.Combine(clientDir, "Fonts");
            string lower = Path.Combine(clientDir, "fonts");

            if (Directory.Exists(upper))
            {
                return upper;
            }

            if (Directory.Exists(lower))
            {
                return lower;
            }

            if (createIfMissing)
            {
                Directory.CreateDirectory(upper);
            }

            return upper;
        }

        private static string MakeBackupDir(string fontsDir)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string basePath = Path.Combine(fontsDir, "_backup_wow_font_tool_" + stamp);
            string path = basePath;
            int suffix = 1;
            while (Directory.Exists(path))
            {
                path = basePath + "_" + suffix.ToString(CultureInfo.InvariantCulture);
                suffix++;
            }

            Directory.CreateDirectory(path);
            return path;
        }

        private static bool TryReadFontInfo(string path, out FontInfo info, out string error)
        {
            info = null;
            error = string.Empty;

            try
            {
                System.Windows.Media.GlyphTypeface glyph = new System.Windows.Media.GlyphTypeface(new Uri(path, UriKind.Absolute));
                List<string> missing = new List<string>();
                HashSet<char> seen = new HashSet<char>();
                foreach (char ch in SampleText.ToCharArray())
                {
                    if (char.IsWhiteSpace(ch) || seen.Contains(ch))
                    {
                        continue;
                    }

                    seen.Add(ch);
                    if (!glyph.CharacterToGlyphMap.ContainsKey((int)ch))
                    {
                        missing.Add(ch.ToString());
                    }
                }

                string familyName = "(unknown)";
                foreach (KeyValuePair<CultureInfo, string> pair in glyph.FamilyNames)
                {
                    familyName = pair.Value;
                    break;
                }

                info = new FontInfo(familyName, glyph.CharacterToGlyphMap.Count, missing);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private void UpdateFontSummary(FontChoice choice, FontInfo info)
        {
            string missing = info.MissingSampleChars.Count == 0
                ? "简体样本未发现缺字"
                : "样本缺字：" + string.Join("", info.MissingSampleChars.ToArray());

            previewLabel.Text = choice.Note + "  |  字体族：" + info.FamilyName + "  |  字形数：" + info.GlyphCount + "  |  " + missing;
            Status(choice.DisplayName + "，" + missing + "。", info.MissingSampleChars.Count > 0);
        }

        private void LoadWindowIcon()
        {
            string iconPath = FindAssetPath("wow.ico");
            if (File.Exists(iconPath))
            {
                try
                {
                    Icon = new Icon(iconPath);
                }
                catch
                {
                }
            }
        }

        private static bool IsWowRunning()
        {
            try
            {
                return Process.GetProcessesByName("wow").Length > 0 || Process.GetProcessesByName("Wow").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        private static string FindFolder(string name)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string local = Path.Combine(baseDir, name);
            if (Directory.Exists(local))
            {
                return local;
            }

            string source = Path.Combine(@"F:\1_projects\wow_projects\_tools\WoWFontSetter", name);
            if (Directory.Exists(source))
            {
                return source;
            }

            return local;
        }

        private static string FindAssetPath(string name)
        {
            string assetDir = FindFolder("assets");
            return Path.Combine(assetDir, name);
        }

        private void Status(string message, bool warning)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = warning ? Color.FromArgb(154, 87, 24) : Color.FromArgb(55, 95, 46);
            Log(message);
        }

        private void Warn(string message)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = Color.FromArgb(148, 42, 32);
            Log(message);
        }

        private void Log(string message)
        {
            logText.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + message + Environment.NewLine);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }
    }

    internal sealed class BannerPanel : Panel
    {
        private readonly Image image;

        public BannerPanel(string imagePath)
        {
            DoubleBuffered = true;
            if (File.Exists(imagePath))
            {
                try
                {
                    using (FileStream stream = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        using (Image loaded = Image.FromStream(stream))
                        {
                            image = new Bitmap(loaded);
                        }
                    }
                }
                catch
                {
                    image = null;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle rect = ClientRectangle;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (LinearGradientBrush fallback = new LinearGradientBrush(rect, Color.FromArgb(45, 32, 22), Color.FromArgb(110, 66, 26), LinearGradientMode.Horizontal))
            {
                e.Graphics.FillRectangle(fallback, rect);
            }

            if (image != null)
            {
                Rectangle drawRect = CoverRectangle(image.Size, rect);
                e.Graphics.DrawImage(image, drawRect);
            }

            using (LinearGradientBrush shade = new LinearGradientBrush(rect, Color.FromArgb(210, 10, 8, 6), Color.FromArgb(60, 10, 8, 6), LinearGradientMode.Horizontal))
            {
                e.Graphics.FillRectangle(shade, rect);
            }

            using (Pen line = new Pen(Color.FromArgb(177, 125, 50), 2))
            {
                e.Graphics.DrawLine(line, 0, rect.Bottom - 2, rect.Right, rect.Bottom - 2);
            }

            base.OnPaint(e);
        }

        private static Rectangle CoverRectangle(Size imageSize, Rectangle bounds)
        {
            float scale = Math.Max((float)bounds.Width / imageSize.Width, (float)bounds.Height / imageSize.Height);
            int width = (int)(imageSize.Width * scale);
            int height = (int)(imageSize.Height * scale);
            int x = bounds.X + (bounds.Width - width) / 2;
            int y = bounds.Y + (bounds.Height - height) / 2;
            return new Rectangle(x, y, width, height);
        }
    }

    internal sealed class FontChoice
    {
        public FontChoice(string displayName, string path, string note, bool isCustom)
        {
            DisplayName = displayName;
            Path = path;
            Note = note;
            IsCustom = isCustom;
        }

        public string DisplayName { get; private set; }
        public string Path { get; set; }
        public string Note { get; private set; }
        public bool IsCustom { get; private set; }

        public override string ToString()
        {
            return DisplayName;
        }
    }

    internal sealed class FontInfo
    {
        public FontInfo(string familyName, int glyphCount, List<string> missingSampleChars)
        {
            FamilyName = familyName;
            GlyphCount = glyphCount;
            MissingSampleChars = missingSampleChars;
        }

        public string FamilyName { get; private set; }
        public int GlyphCount { get; private set; }
        public List<string> MissingSampleChars { get; private set; }
    }

    internal static class SelfTest
    {
        public static int Run()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string fontDir = Path.Combine(baseDir, "fonts");
            string assetDir = Path.Combine(baseDir, "assets");

            if (!Directory.Exists(fontDir))
            {
                fontDir = @"F:\1_projects\wow_projects\_tools\WoWFontSetter\fonts";
            }

            if (!Directory.Exists(assetDir))
            {
                assetDir = @"F:\1_projects\wow_projects\_tools\WoWFontSetter\assets";
            }

            string[] requiredFonts = new string[]
            {
                "LXGWWenKai-Regular.ttf",
                "SourceHanSerifCN-Regular.ttf",
                "SmileySans-Oblique.ttf"
            };

            foreach (string font in requiredFonts)
            {
                string path = Path.Combine(fontDir, font);
                if (!File.Exists(path))
                {
                    return 10;
                }

                FontInfo info;
                string error;
                if (!MainFormTryReadFont(path, out info, out error) || info.MissingSampleChars.Count > 0)
                {
                    return 11;
                }
            }

            if (!File.Exists(Path.Combine(assetDir, "wow.ico")))
            {
                return 12;
            }

            if (!File.Exists(Path.Combine(assetDir, "wow_splash.jpg")))
            {
                return 13;
            }

            if (Directory.Exists(@"D:\Games\wow335\world of warcraft 3.3.5a hd"))
            {
                string clientDir = @"D:\Games\wow335\world of warcraft 3.3.5a hd";
                if (!File.Exists(Path.Combine(clientDir, "wow.exe")) && !File.Exists(Path.Combine(clientDir, "Wow.exe")))
                {
                    return 14;
                }
            }

            return 0;
        }

        private static bool MainFormTryReadFont(string path, out FontInfo info, out string error)
        {
            info = null;
            error = string.Empty;
            try
            {
                System.Windows.Media.GlyphTypeface glyph = new System.Windows.Media.GlyphTypeface(new Uri(path, UriKind.Absolute));
                string sample = "中文简体测试任务装备联盟部落圣骑士萨满猎人术士法师";
                List<string> missing = new List<string>();
                HashSet<char> seen = new HashSet<char>();
                foreach (char ch in sample.ToCharArray())
                {
                    if (seen.Contains(ch))
                    {
                        continue;
                    }

                    seen.Add(ch);
                    if (!glyph.CharacterToGlyphMap.ContainsKey((int)ch))
                    {
                        missing.Add(ch.ToString());
                    }
                }

                string familyName = "(unknown)";
                foreach (KeyValuePair<CultureInfo, string> pair in glyph.FamilyNames)
                {
                    familyName = pair.Value;
                    break;
                }

                info = new FontInfo(familyName, glyph.CharacterToGlyphMap.Count, missing);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
