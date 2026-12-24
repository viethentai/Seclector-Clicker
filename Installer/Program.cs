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
        Application.Run(new InstallerForm());
    }
}

internal sealed class InstallerForm : Form
{
    private static readonly Color Ink = Color.FromArgb(28, 39, 57);
    private static readonly Color Muted = Color.FromArgb(101, 115, 134);
    private static readonly Color Accent = Color.FromArgb(37, 99, 235);
    private static readonly Color Surface = Color.FromArgb(246, 248, 251);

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

    public InstallerForm()
    {
        Text = "Cài đặt Seclector-Clicker";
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
            Text = "✓  Cài đặt ngoại tuyến\\n\\n✓  Đã kèm .NET Runtime\\n\\n✓  Đã kèm driver trình duyệt",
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
            RowCount = 10,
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
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 14));

        body.Controls.Add(new Label
        {
            Text = "Cài đặt Seclector-Clicker",
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 20F),
            Margin = new Padding(0, 2, 0, 0)
        }, 0, 0);

        body.Controls.Add(new Label
        {
            Text = "Chọn thư mục cài đặt. Bạn có thể đổi thư mục trước khi tiếp tục.",
            AutoSize = false,
            Dock = DockStyle.Fill,
            Height = 42,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10F),
            Margin = new Padding(2, 8, 0, 0)
        }, 0, 1);

        body.Controls.Add(new Label
        {
            Text = "Thư mục cài đặt",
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
            Text = "Chọn…",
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
        desktopShortcut.Text = "Tạo lối tắt trên màn hình Desktop";
        body.Controls.Add(desktopShortcut, 0, 5);

        body.Controls.Add(new Label
        {
            Text = "Lối tắt Menu Bắt đầu và mục gỡ cài đặt cũng sẽ được tạo.",
            AutoSize = true,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9F),
            Margin = new Padding(2, 12, 0, 0)
        }, 0, 6);

        status.ForeColor = Muted;
        status.Text = "Bộ cài đã kèm ứng dụng và driver trình duyệt cho Windows.";
        status.Margin = new Padding(2, 0, 0, 5);
        body.Controls.Add(status, 0, 8);
        progress.Dock = DockStyle.Fill;
        progress.Height = 8;
        progress.Margin = new Padding(2, 0, 0, 0);
        body.Controls.Add(progress, 0, 9);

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
        primaryButton.Text = "Cài đặt";
        primaryButton.Margin = Padding.Empty;
        primaryButton.FlatAppearance.BorderSize = 0;
        cancelButton.Text = "Hủy";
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
            Description = "Chọn thư mục cài đặt Seclector-Clicker.",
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
        status.Text = "Đang chuẩn bị tệp ứng dụng…";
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

            status.Text = "Đang cài đặt ứng dụng…";
            Directory.CreateDirectory(destination);
            ExtractSafely(archivePath, destination);

            var executable = Path.Combine(destination, "Auto Click Selector.exe");
            if (!File.Exists(executable))
                throw new InvalidDataException("Gói cài đặt không có tệp Auto Click Selector.exe.");

            CreateStartMenuShortcut(executable, destination);
            if (desktopShortcut.Checked)
                CreateDesktopShortcut(executable, destination);
            else
                RemoveDesktopShortcut();

            RegisterUninstaller(executable, destination);
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 100;
            status.Text = "Cài đặt hoàn tất. Seclector-Clicker đã sẵn sàng.";
            primaryButton.Text = "Mở ứng dụng";
            primaryButton.Enabled = true;
            cancelButton.Text = "Đóng";
            cancelButton.Enabled = true;
            primaryButton.Click -= InstallButtonClick;
            primaryButton.Click += RunApp;
        }
        catch (Exception ex)
        {
            progress.Style = ProgressBarStyle.Blocks;
            status.Text = "Cài đặt không thành công.";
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

    private static void ExtractSafely(string archivePath, string destination)
    {
        var root = Path.GetFullPath(destination);
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        using var archive = ZipFile.OpenRead(archivePath);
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
