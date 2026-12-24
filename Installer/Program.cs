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
        Text = "Seclector-Clicker Setup";
        ClientSize = new Size(780, 500);
        MinimumSize = new Size(780, 500);
        MaximumSize = new Size(780, 500);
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
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = Ink, Padding = new Padding(28, 30, 24, 24) };
        shell.Controls.Add(sidebar, 0, 0);

        var appIcon = new PictureBox
        {
            Size = new Size(58, 58),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = Icon?.ToBitmap(),
            Location = new Point(28, 34)
        };
        sidebar.Controls.Add(appIcon);

        var brand = new Label
        {
            Text = "Seclector-Clicker",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 16F),
            AutoSize = true,
            Location = new Point(28, 112)
        };
        sidebar.Controls.Add(brand);

        var tagline = new Label
        {
            Text = "Windows installer",
            ForeColor = Color.FromArgb(185, 198, 216),
            Font = new Font("Segoe UI", 10F),
            AutoSize = true,
            Location = new Point(30, 148)
        };
        sidebar.Controls.Add(tagline);

        var features = new Label
        {
            Text = "✓  Offline installation\n\n✓  .NET runtime included\n\n✓  Browser driver included",
            ForeColor = Color.FromArgb(226, 233, 242),
            Font = new Font("Segoe UI", 9.5F),
            AutoSize = true,
            Location = new Point(30, 220)
        };
        sidebar.Controls.Add(features);

        var content = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(36, 34, 36, 24) };
        shell.Controls.Add(content, 1, 0);

        var heading = new Label
        {
            Text = "Install Seclector-Clicker",
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 20F),
            Location = new Point(36, 34)
        };
        content.Controls.Add(heading);

        var introduction = new Label
        {
            Text = "Choose where to install the app. You can change this folder before continuing.",
            AutoSize = false,
            Size = new Size(470, 48),
            ForeColor = Muted,
            Font = new Font("Segoe UI", 10F),
            Location = new Point(38, 82)
        };
        content.Controls.Add(introduction);

        var folderLabel = new Label
        {
            Text = "Installation folder",
            AutoSize = true,
            ForeColor = Ink,
            Font = new Font("Segoe UI Semibold", 10F),
            Location = new Point(38, 166)
        };
        content.Controls.Add(folderLabel);

        installPath.Location = new Point(38, 194);
        installPath.Size = new Size(375, 32);
        content.Controls.Add(installPath);

        var browseButton = new Button
        {
            Text = "Browse…",
            Location = new Point(423, 191),
            Size = new Size(96, 37),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Ink,
            Font = new Font("Segoe UI", 9.5F),
            Cursor = Cursors.Hand
        };
        browseButton.Click += Browse;
        content.Controls.Add(browseButton);

        desktopShortcut.Location = new Point(39, 253);
        content.Controls.Add(desktopShortcut);

        var info = new Label
        {
            Text = "A Start menu shortcut and an uninstall entry will also be created.",
            AutoSize = true,
            ForeColor = Muted,
            Font = new Font("Segoe UI", 9F),
            Location = new Point(39, 287)
        };
        content.Controls.Add(info);

        status.Location = new Point(39, 344);
        content.Controls.Add(status);

        progress.Location = new Point(39, 371);
        progress.Size = new Size(480, 8);
        content.Controls.Add(progress);

        var footer = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 70,
            BackColor = Surface
        };
        content.Controls.Add(footer);
        footer.BringToFront();

        cancelButton.Location = new Point(291, 15);
        primaryButton.Location = new Point(401, 15);
        footer.Controls.Add(cancelButton);
        footer.Controls.Add(primaryButton);
    }

    private void Browse(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Choose the folder where Seclector-Clicker will be installed.",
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
            MessageBox.Show(this, "Choose an installation folder first.", Text,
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
            MessageBox.Show(this, $"The installation folder is not valid.\n\n{ex.Message}", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        primaryButton.Enabled = false;
        cancelButton.Enabled = false;
        desktopShortcut.Enabled = false;
        status.Text = "Preparing app files…";
        progress.Visible = true;
        progress.Style = ProgressBarStyle.Marquee;
        var archivePath = Path.Combine(Path.GetTempPath(), $"Seclector-Clicker-{Guid.NewGuid():N}.zip");

        try
        {
            var payload = System.Reflection.Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("SeclectorClickerSetup.payload.zip")
                ?? throw new InvalidDataException("The installer does not contain its app payload.");

            await using (payload)
            await using (var target = new FileStream(archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await payload.CopyToAsync(target);

            status.Text = "Installing application files…";
            Directory.CreateDirectory(destination);
            ExtractSafely(archivePath, destination);

            var executable = Path.Combine(destination, "Auto Click Selector.exe");
            if (!File.Exists(executable))
                throw new InvalidDataException("The installer payload did not contain Auto Click Selector.exe.");

            CreateStartMenuShortcut(executable, destination);
            if (desktopShortcut.Checked)
                CreateDesktopShortcut(executable, destination);
            else
                RemoveDesktopShortcut();

            RegisterUninstaller(executable, destination);
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 100;
            status.Text = "Installation complete. Seclector-Clicker is ready.";
            primaryButton.Text = "Run app";
            primaryButton.Enabled = true;
            cancelButton.Text = "Close";
            cancelButton.Enabled = true;
            primaryButton.Click -= InstallButtonClick;
            primaryButton.Click += RunApp;
        }
        catch (Exception ex)
        {
            progress.Style = ProgressBarStyle.Blocks;
            status.Text = "Installation failed.";
            MessageBox.Show(this,
                $"Could not install Seclector-Clicker. The installer may be damaged; download it again and retry.\n\n{ex.Message}",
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
        key.SetValue("UninstallString", $"\\"{executable}\\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
}
