using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.IO.Compression;
using Microsoft.Win32;

namespace SeclectorClickerSetup;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var picker = new LanguagePicker();
        if (picker.ShowDialog() == DialogResult.OK) Application.Run(new InstallerForm(picker.English));
    }
}

internal sealed class LanguagePicker : Form
{
    public bool English { get; private set; }
    public LanguagePicker()
    {
        Text = "Seclector-Clicker Setup"; ClientSize = new Size(500, 280); FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = Color.White;
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(new Label { Text = "Choose your language / Chọn ngôn ngữ", Dock = DockStyle.Top, Height = 115, TextAlign = ContentAlignment.BottomCenter, Font = new Font("Segoe UI Semibold", 18F), ForeColor = Color.FromArgb(28,39,57) });
        Controls.Add(new Label { Text = "Select a language to continue / Chọn ngôn ngữ để tiếp tục", Dock = DockStyle.Top, Height = 55, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10F), ForeColor = Color.FromArgb(101,115,134) });
        var row = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(48,15,0,0), WrapContents = false };
        var vi = ButtonFor("Tiếng Việt"); var en = ButtonFor("English");
        vi.Click += (_,_) => { English = false; DialogResult = DialogResult.OK; Close(); };
        en.Click += (_,_) => { English = true; DialogResult = DialogResult.OK; Close(); };
        row.Controls.Add(vi); row.Controls.Add(en); Controls.Add(row); ApplyCorners();
    }
    private static Button ButtonFor(string text) { var b = new Button { Text=text, Width=180, Height=48, BackColor=Color.FromArgb(37,99,235), ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI Semibold",11F), Margin=new Padding(0,0,20,0) }; b.FlatAppearance.BorderSize=0; return b; }
    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplyCorners(); }
    private void ApplyCorners() { if (Width>0 && Height>0) { using var p=Rounded(ClientRectangle,14); Region=new Region(p); } }
    private static GraphicsPath Rounded(Rectangle b, int r) { int d=r*2; var p=new GraphicsPath(); p.AddArc(b.X,b.Y,d,d,180,90); p.AddArc(b.Right-d,b.Y,d,d,270,90); p.AddArc(b.Right-d,b.Bottom-d,d,d,0,90); p.AddArc(b.X,b.Bottom-d,d,d,90,90); p.CloseFigure(); return p; }
}

internal sealed class InstallerForm : Form
{
    private static readonly Color Ink = Color.FromArgb(28, 39, 57);
    private static readonly Color Muted = Color.FromArgb(101, 115, 134);
    private static readonly Color Accent = Color.FromArgb(37, 99, 235);
    private static readonly Color Surface = Color.FromArgb(246, 248, 251);

    private readonly bool english;
    private string T(string vi, string en) => english ? en : vi;
    private readonly TextBox installPath = new()
    {
        Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Seclector-Clicker"),
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 10F),
        Height = 32
    };

    private readonly Label status = new()
    {
        AutoSize = true,
        ForeColor = Muted,
        Text = "Setup includes the app and its Windows browser driver."
    };

    private readonly ProgressBar progress = new()
    {
        Dock = DockStyle.Fill,
        Minimum = 0,
        Maximum = 100,
        Value = 0,
        Visible = false
    };

    private readonly CheckBox desktopShortcut = new()
    {
        Text = "Create a desktop shortcut",
        Checked = true,
        AutoSize = true,
        ForeColor = Ink,
        Font = new Font("Segoe UI", 10F)
    };

    private readonly CheckBox startShortcut = new() { Checked=true, AutoSize=true, ForeColor=Ink, Font=new Font("Segoe UI",10F), Margin=new Padding(2,8,0,0) };
    private readonly CheckBox uninstallEntry = new() { Checked=true, AutoSize=true, ForeColor=Ink, Font=new Font("Segoe UI",10F), Margin=new Padding(2,8,0,0) };

    private readonly Button primaryButton = new()
    {
        Text = "Install",
        Width = 126,
        Height = 40,
        BackColor = Accent,
        ForeColor = Color.White,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI Semibold", 10F),
        Cursor = Cursors.Hand
    };

    private readonly Button cancelButton = new()
    {
        Text = "Cancel",
        Width = 100,
        Height = 40,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 10F),
        Cursor = Cursors.Hand
    };

    public InstallerForm(bool isEnglish)
    {
        english = isEnglish;
        Text = T("Cài đặt Seclector-Clicker", "Seclector-Clicker Setup");
        ClientSize = new Size(840, 520);
        MinimumSize = new Size(840, 520);
        MaximumSize = new Size(840, 520);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F);
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        BuildLayout();
        ApplyCorners();
        primaryButton.Click += InstallButtonClick;
        cancelButton.Click += (_, _) => Close();
    }

    private void BuildLayout()
    {
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 248));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Ink, Padding = new Padding(30, 32, 24, 24) };
        shell.Controls.Add(sidebar, 0, 0);

        var appIcon = new PictureBox
        {
            Size = new Size(60, 60),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = Icon?.ToBitmap(),
            Location = new Point(30, 34)
        };
        sidebar.Controls.Add(appIcon);

        sidebar.Controls.Add(new Label
        {
            Text = "Seclector-Clicker",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 16F),
            AutoSize = true,
            Location = new Point(30, 112)
        });

        sidebar.Controls.Add(new Label
        {
            Text = "Trình cài đặt Windows",
            ForeColor = Color.FromArgb(185, 198, 216),
            Font = new Font("Segoe UI", 10F),
            AutoSize = true,
            Location = new Point(32, 149)
        });

        sidebar.Controls.Add(new Label
        {
            Text = "✓  Cài đặt ngoại tuyến\n\n✓  Đã kèm .NET Runtime\n\n✓  Đã kèm driver trình duyệt",
            ForeColor = Color.FromArgb(226, 233, 242),
            Font = new Font("Segoe UI", 9.5F),
            AutoSize = true,
            Location = new Point(32, 220)
        });

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(40, 32, 40, 24)
        };
        shell.Controls.Add(content, 1, 0);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 11,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        body.Controls.Add(new Label
        {
            Text = T("Cài đặt Seclector-Clicker", "Install Seclector-Clicker"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 20F),
            Margin = new Padding(0, 2, 0, 0)
        }, 0, 0);

        body.Controls.Add(new Label
        {
            Text = T("Chọn thư mục cài đặt. Bạn có thể đổi thư mục trước khi tiếp tục.", "Choose where to install the app. You can change this folder before continuing."),
            AutoSize = false,
            Dock = DockStyle.Fill,
            Height = 42,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10F),
            Margin = new Padding(2, 8, 0, 0)
        }, 0, 1);

        body.Controls.Add(new Label
        {
            Text = T("Thư mục cài đặt", "Installation folder"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 10F),
            Margin = new Padding(2, 0, 0, 7)
        }, 0, 3);

        var folderRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 0),
            Padding = Padding.Empty
        };
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        folderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 102));
        installPath.Dock = DockStyle.Fill;
        installPath.Margin = new Padding(2, 0, 12, 0);
        folderRow.Controls.Add(installPath, 0, 0);

        var browseButton = new Button
        {
            Text = T("Chọn…", "Browse…"),
            Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Ink,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F),
            Cursor = Cursors.Hand,
            Margin = Padding.Empty
        };
        browseButton.FlatAppearance.BorderColor = Color.FromArgb(205, 214, 225);
        browseButton.Click += Browse;
        folderRow.Controls.Add(browseButton, 1, 0);
        body.Controls.Add(folderRow, 0, 4);

        desktopShortcut.Margin = new Padding(2, 17, 0, 0);
        desktopShortcut.Text = T("Tạo lối tắt trên màn hình Desktop", "Create a desktop shortcut");
        body.Controls.Add(desktopShortcut, 0, 5);

        startShortcut.Text = T("Tạo lối tắt trong Menu Bắt đầu", "Create a Start Menu shortcut");
        uninstallEntry.Text = T("Tạo mục gỡ cài đặt trong Cài đặt Windows", "Add an uninstall entry in Windows Settings");
        body.Controls.Add(startShortcut, 0, 6);
        body.Controls.Add(uninstallEntry, 0, 7);


        status.ForeColor = Muted;
        status.Text = "Bộ cài đã kèm ứng dụng và driver trình duyệt cho Windows.";
        status.Margin = new Padding(2, 0, 0, 5);
        status.Text = T("Bộ cài đã kèm ứng dụng và driver trình duyệt cho Windows.", "The app and Windows browser driver are included.");
        body.Controls.Add(status, 0, 9);
        progress.Dock = DockStyle.Fill;
        progress.Height = 10;
        progress.Margin = new Padding(2, 0, 0, 0);
        body.Controls.Add(progress, 0, 10);

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            BackColor = Surface,
            Padding = new Padding(0, 14, 0, 0)
        };

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 245,
            Height = 54,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        primaryButton.Text = T("Cài đặt", "Install");
        primaryButton.Margin = Padding.Empty;
        primaryButton.FlatAppearance.BorderSize = 0;
        cancelButton.Text = T("Hủy", "Cancel");
        cancelButton.Margin = new Padding(0, 0, 12, 0);
        actions.Controls.Add(primaryButton);
        actions.Controls.Add(cancelButton);
        footer.Controls.Add(actions);

        content.Controls.Add(body);
        content.Controls.Add(footer);
        footer.BringToFront();
    }

    private void Browse(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = T("Chọn thư mục cài đặt Seclector-Clicker.", "Choose the Seclector-Clicker installation folder."),
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(installPath.Text)
                ? installPath.Text
                : Path.GetDirectoryName(installPath.Text) ?? installPath.Text
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            installPath.Text = Path.Combine(dialog.SelectedPath, "Seclector-Clicker");
    }

    private async Task InstallAsync()
    {
        if (!Environment.Is64BitOperatingSystem)
        {
            MessageBox.Show(this, "Seclector-Clicker requires 64-bit Windows.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        if (string.IsNullOrWhiteSpace(installPath.Text))
        {
            MessageBox.Show(this, "Vui lòng chọn thư mục cài đặt.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string destination;
        try
        {
            destination = Path.GetFullPath(installPath.Text.Trim());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Thư mục cài đặt không hợp lệ.\n\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        primaryButton.Enabled = false;
        cancelButton.Enabled = false;
        desktopShortcut.Enabled = false;
        status.Text = T("Đang chuẩn bị tệp ứng dụng…", "Preparing app files…");
        progress.Visible = true;
        progress.Style = ProgressBarStyle.Marquee;
        var archivePath = Path.Combine(Path.GetTempPath(), $"Seclector-Clicker-{Guid.NewGuid():N}.zip");

        try
        {
            var payload = System.Reflection.Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("SeclectorClickerSetup.payload.zip")
                ?? throw new InvalidDataException("Bộ cài không có dữ liệu ứng dụng.");

            await using (payload)
            await using (var target = new FileStream(archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await payload.CopyToAsync(target);

            status.Text = T("Đang giải nén ứng dụng…", "Extracting app files…");
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 0;
            Directory.CreateDirectory(destination);
            await Task.Run(() => ExtractSafely(archivePath, destination, value => BeginInvoke(new Action(() => progress.Value = value))));

            var executable = Path.Combine(destination, "Auto Click Selector.exe");
            if (!File.Exists(executable))
                throw new InvalidDataException("Gói cài đặt không có tệp Auto Click Selector.exe.");

            if (startShortcut.Checked) CreateStartMenuShortcut(executable, destination);
            if (desktopShortcut.Checked)
                CreateDesktopShortcut(executable, destination);
            else
                RemoveDesktopShortcut();

            if (uninstallEntry.Checked) RegisterUninstaller(executable, destination);
            else RemoveUninstallerEntry();
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 100;
            status.Text = T("Cài đặt hoàn tất. Seclector-Clicker đã sẵn sàng.", "Installation complete. Seclector-Clicker is ready.");
            primaryButton.Text = T("Mở ứng dụng", "Launch app");
            primaryButton.Enabled = true;
            cancelButton.Text = T("Đóng", "Close");
            cancelButton.Enabled = true;
            primaryButton.Click -= InstallButtonClick;
            primaryButton.Click += RunApp;
        }
        catch (Exception ex)
        {
            progress.Style = ProgressBarStyle.Blocks;
            status.Text = T("Cài đặt không thành công.", "Installation failed.");
            MessageBox.Show(this,
                $"Không thể cài Seclector-Clicker. Bộ cài có thể bị lỗi; hãy tải lại rồi thử lại.\n\n{ex.Message}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            primaryButton.Enabled = true;
            cancelButton.Enabled = true;
            desktopShortcut.Enabled = true;
        }
        finally
        {
            if (File.Exists(archivePath))
                File.Delete(archivePath);
        }
    }

    private async void InstallButtonClick(object? sender, EventArgs e) => await InstallAsync();

    private void RunApp(object? sender, EventArgs e)
    {
        var executable = Path.Combine(Path.GetFullPath(installPath.Text.Trim()), "Auto Click Selector.exe");
        if (File.Exists(executable))
            Process.Start(new ProcessStartInfo(executable) { UseShellExecute = true });
    }

    private static void ExtractSafely(string archivePath, string destination, Action<int> reportProgress)
    {
        var root = Path.GetFullPath(destination);
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        using var archive = ZipFile.OpenRead(archivePath);
        int total = Math.Max(1, archive.Entries.Count), done = 0;
        foreach (var entry in archive.Entries)
        {
            var outputPath = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!outputPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(outputPath, root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The installer payload contains an invalid path.");

            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(outputPath);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            using var input = entry.Open();
            using var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
            input.CopyTo(output);
            reportProgress(Math.Min(95, ++done * 95 / total));
        }
    }

    private static void CreateStartMenuShortcut(string executable, string workingDirectory)
    {
        var programs = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs");
        Directory.CreateDirectory(programs);
        CreateShortcut(Path.Combine(programs, "Seclector-Clicker.lnk"), executable, workingDirectory);
    }

    private static void CreateDesktopShortcut(string executable, string workingDirectory)
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        CreateShortcut(Path.Combine(desktop, "Seclector-Clicker.lnk"), executable, workingDirectory);
    }

    private static void CreateShortcut(string shortcutPath, string executable, string workingDirectory)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            throw new InvalidOperationException("Windows could not create a shortcut.");

        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = executable;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.IconLocation = executable;
        shortcut.Description = "Start Seclector-Clicker";
        shortcut.Save();
    }

    private static GraphicsPath Rounded(Rectangle b, int r) { int d=r*2; var p=new GraphicsPath(); p.AddArc(b.X,b.Y,d,d,180,90); p.AddArc(b.Right-d,b.Y,d,d,270,90); p.AddArc(b.Right-d,b.Bottom-d,d,d,0,90); p.AddArc(b.X,b.Bottom-d,d,d,90,90); p.CloseFigure(); return p; }
    protected override void OnResize(EventArgs e) { base.OnResize(e); ApplyCorners(); }
    private void ApplyCorners() { if (Width>0 && Height>0) { using var p=Rounded(ClientRectangle,14); Region=new Region(p); } }
    private static void RemoveUninstallerEntry() { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Seclector-Clicker", false); }

    private static void RemoveDesktopShortcut()
    {
        var shortcutPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "Seclector-Clicker.lnk");
        if (File.Exists(shortcutPath))
            File.Delete(shortcutPath);
    }

    private static void RegisterUninstaller(string executable, string installDirectory)
    {
        const string uninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Seclector-Clicker";
        using var key = Registry.CurrentUser.CreateSubKey(uninstallKeyPath, writable: true)
            ?? throw new InvalidOperationException("Windows could not register the uninstall entry.");

        key.SetValue("DisplayName", "Seclector-Clicker");
        key.SetValue("DisplayVersion", "1.1.0");
        key.SetValue("Publisher", "viethentai");
        key.SetValue("InstallLocation", installDirectory);
        key.SetValue("DisplayIcon", executable);
        key.SetValue("UninstallString", $"\"{executable}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
}
