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

internal sealed class RoundedButton : Button
{
    public RoundedButton()
    {
        // Use the standard WinForms flat button renderer: square corners,
        // with no custom rounded-path painting or window region clipping.
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        FlatAppearance.BorderSize = 0;
        TabStop = true;
    }
}

internal sealed class LanguagePicker : Form
{
    public bool English => language.SelectedIndex == 1;

    private readonly ComboBox language = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Font = new Font("Segoe UI", 9F),
        Width = 214,
        Height = 25,
        IntegralHeight = true,
        DropDownHeight = 280
    };

    public LanguagePicker()
    {
        Text = "Seclector-Clicker Setup";
        ClientSize = new Size(350, 100);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = SystemColors.Control;
        Font = new Font("Segoe UI", 9F);
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        Controls.Add(new Label
        {
            Text = "Vui lòng chọn ngôn ngữ để sử dụng trong quá trình cài đặt.",
            Location = new Point(12, 15),
            Size = new Size(326, 42),
            ForeColor = SystemColors.ControlText,
            Font = new Font("Segoe UI", 9F)
        });

        language.Items.AddRange(new object[] { "Tiếng Việt", "English" });
        language.SelectedIndex = 0;
        language.Location = new Point(12, 60);
        Controls.Add(language);

        var ok = new Button
        {
            Text = "OK",
            Location = new Point(257, 60),
            Size = new Size(81, 26),
            FlatStyle = FlatStyle.Standard,
            UseVisualStyleBackColor = true
        };
        ok.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(ok);

        AcceptButton = ok;
        CancelButton = ok;
    }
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

    private readonly CheckBox startShortcut = new() { Checked = true, AutoSize = true, ForeColor = Ink, Font = new Font("Segoe UI", 10F), Margin = new Padding(2, 8, 0, 0) };
    private readonly CheckBox uninstallEntry = new() { Checked = true, AutoSize = true, ForeColor = Ink, Font = new Font("Segoe UI", 10F), Margin = new Padding(2, 8, 0, 0) };

    private readonly RoundedButton primaryButton = new()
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

    private readonly RoundedButton cancelButton = new()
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
        primaryButton.Click += InstallButtonClick;
        cancelButton.Click += (_, _) => Close();
    }

    private void BuildLayout()
    {
        ClientSize = new Size(760, 500);
        MinimumSize = MaximumSize = new Size(760, 500);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 104,
            BackColor = Color.White,
            Padding = new Padding(30, 20, 30, 16)
        };
        Controls.Add(header);

        var appIcon = new PictureBox
        {
            Size = new Size(56, 56),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = Icon?.ToBitmap(),
            Location = new Point(30, 22)
        };
        header.Controls.Add(appIcon);

        header.Controls.Add(new Label
        {
            Text = T("Cài đặt Seclector-Clicker", "Seclector-Clicker Setup"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 17F),
            Location = new Point(102, 23)
        });
        header.Controls.Add(new Label
        {
            Text = T("Trình hướng dẫn cài đặt", "Installation wizard"),
            AutoSize = true,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9.5F),
            Location = new Point(104, 57)
        });

        var separator = new Panel
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = Color.FromArgb(224, 229, 236)
        };
        Controls.Add(separator);

        var content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(42, 28, 42, 20)
        };
        Controls.Add(content);

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            BackColor = Color.FromArgb(246, 247, 249),
            Padding = new Padding(30, 17, 30, 14)
        };
        Controls.Add(footer);
        footer.BringToFront();

        var title = new Label
        {
            Text = T("Chọn vị trí cài đặt", "Choose Install Location"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 15F),
            Location = new Point(42, 27)
        };
        content.Controls.Add(title);

        var description = new Label
        {
            Text = T(
                "Chọn thư mục để cài Seclector-Clicker, sau đó nhấn Cài đặt để tiếp tục.",
                "Choose the folder where Seclector-Clicker should be installed, then select Install to continue."),
            AutoSize = false,
            Size = new Size(630, 42),
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9.5F),
            Location = new Point(44, 62)
        };
        content.Controls.Add(description);

        content.Controls.Add(new Label
        {
            Text = T("Thư mục đích", "Destination folder"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Location = new Point(44, 126)
        });

        installPath.Location = new Point(44, 151);
        installPath.Size = new Size(540, 30);
        installPath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        content.Controls.Add(installPath);

        var browseButton = new Button
        {
            Text = T("Duyệt…", "Browse…"),
            Location = new Point(594, 150),
            Size = new Size(82, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            FlatStyle = FlatStyle.Standard,
            UseVisualStyleBackColor = true,
            Cursor = Cursors.Hand
        };
        browseButton.Click += Browse;
        content.Controls.Add(browseButton);

        var optionsTitle = new Label
        {
            Text = T("Tùy chọn bổ sung", "Additional options"),
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 9.5F),
            Location = new Point(44, 205)
        };
        content.Controls.Add(optionsTitle);

        desktopShortcut.Text = T("Tạo lối tắt trên màn hình Desktop", "Create a desktop shortcut");
        desktopShortcut.Location = new Point(44, 232);
        desktopShortcut.Margin = Padding.Empty;
        content.Controls.Add(desktopShortcut);

        startShortcut.Text = T("Tạo lối tắt trong Menu Bắt đầu", "Create a Start Menu shortcut");
        startShortcut.Location = new Point(44, 261);
        startShortcut.Margin = Padding.Empty;
        content.Controls.Add(startShortcut);

        uninstallEntry.Text = T("Thêm mục gỡ cài đặt trong Windows Settings", "Add an entry to Windows Settings for uninstall");
        uninstallEntry.Location = new Point(44, 290);
        uninstallEntry.Margin = Padding.Empty;
        content.Controls.Add(uninstallEntry);

        status.AutoSize = false;
        status.Location = new Point(44, 348);
        status.Size = new Size(630, 22);
        status.ForeColor = Muted;
        status.Font = new Font("Segoe UI", 9F);
        status.Text = T(
            "Bộ cài ngoại tuyến đã bao gồm ứng dụng và các thành phần cần thiết.",
            "The offline installer includes the app and its required components.");
        content.Controls.Add(status);

        progress.Location = new Point(44, 378);
        progress.Size = new Size(630, 12);
        progress.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        progress.Visible = false;
        content.Controls.Add(progress);

        var footerNote = new Label
        {
            Text = T("Seclector-Clicker", "Seclector-Clicker"),
            AutoSize = true,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 8.5F),
            Location = new Point(30, 27)
        };
        footer.Controls.Add(footerNote);

        primaryButton.Text = T("Cài đặt", "Install");
        primaryButton.Size = new Size(112, 36);
        primaryButton.Location = new Point(488, 19);
        primaryButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        primaryButton.FlatAppearance.BorderSize = 0;
        primaryButton.FlatStyle = FlatStyle.Flat;
        primaryButton.UseVisualStyleBackColor = false;
        primaryButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(29, 78, 216);
        primaryButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(30, 64, 175);
        primaryButton.BackColor = Accent;
        primaryButton.ForeColor = Color.White;
        primaryButton.Font = new Font("Segoe UI Semibold", 9.5F);

        cancelButton.Text = T("Hủy", "Cancel");
        cancelButton.Size = new Size(94, 36);
        cancelButton.Location = new Point(608, 19);
        cancelButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        cancelButton.FlatStyle = FlatStyle.Flat;
        cancelButton.UseVisualStyleBackColor = false;
        cancelButton.BackColor = Color.White;
        cancelButton.ForeColor = Ink;
        cancelButton.FlatAppearance.BorderSize = 1;
        cancelButton.FlatAppearance.BorderColor = Color.FromArgb(210, 216, 225);
        cancelButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(242, 245, 249);
        cancelButton.FlatAppearance.MouseDownBackColor = Color.FromArgb(230, 235, 242);

        footer.Controls.Add(primaryButton);
        footer.Controls.Add(cancelButton);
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

    private static GraphicsPath Rounded(Rectangle b, int r) { int d = r * 2; var p = new GraphicsPath(); p.AddArc(b.X, b.Y, d, d, 180, 90); p.AddArc(b.Right - d, b.Y, d, d, 270, 90); p.AddArc(b.Right - d, b.Bottom - d, d, d, 0, 90); p.AddArc(b.X, b.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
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
