using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;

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
    private const string PackageUrl =
        "https://github.com/viethentai/Seclector-Clicker/releases/latest/download/Seclector-Clicker-win-x64.zip";

    private readonly TextBox installPath = new()
    {
        Dock = DockStyle.Fill,
        Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "Seclector-Clicker")
    };

    private readonly Label status = new()
    {
        AutoSize = true,
        Text = "The installer downloads the app and Windows Playwright driver."
    };

    private readonly ProgressBar progress = new()
    {
        Dock = DockStyle.Fill,
        Minimum = 0,
        Maximum = 100,
        Value = 0
    };

    private readonly Button installButton = new()
    {
        Text = "Install",
        AutoSize = true
    };

    public InstallerForm()
    {
        Text = "Seclector-Clicker Setup";
        Width = 560;
        Height = 220;
        MinimumSize = new Size(520, 220);
        StartPosition = FormStartPosition.CenterScreen;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 3,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(new Label { Text = "Install folder:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        layout.Controls.Add(installPath, 1, 0);
        var browseButton = new Button { Text = "Browse…", AutoSize = true };
        browseButton.Click += Browse;
        layout.Controls.Add(browseButton, 2, 0);
        layout.Controls.Add(status, 0, 1);
        layout.SetColumnSpan(status, 3);
        layout.Controls.Add(progress, 0, 2);
        layout.SetColumnSpan(progress, 3);
        layout.Controls.Add(installButton, 2, 3);
        installButton.Click += async (_, _) => await InstallAsync();
        Controls.Add(layout);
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

        var destination = Path.GetFullPath(installPath.Text.Trim());
        if (string.IsNullOrWhiteSpace(installPath.Text))
        {
            MessageBox.Show(this, "Choose an installation folder first.", Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        installButton.Enabled = false;
        status.Text = "Connecting to GitHub…";
        progress.Value = 0;

        var archivePath = Path.Combine(Path.GetTempPath(), $"Seclector-Clicker-{Guid.NewGuid():N}.zip");

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Seclector-Clicker-Setup/1.0");
            using var response = await client.GetAsync(PackageUrl, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            var total = response.Content.Headers.ContentLength;
            await using (var source = await response.Content.ReadAsStreamAsync())
            await using (var target = new FileStream(archivePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[128 * 1024];
                long received = 0;
                int count;
                status.Text = total is > 0
                    ? $"Downloading app files… 0 / {FormatSize(total.Value)}"
                    : "Downloading app files…";

                while ((count = await source.ReadAsync(buffer)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, count));
                    received += count;
                    if (total is > 0)
                    {
                        progress.Value = (int)Math.Clamp(received * 100 / total.Value, 0, 100);
                        status.Text = $"Downloading app files… {FormatSize(received)} / {FormatSize(total.Value)}";
                    }
                }
            }

            status.Text = "Installing app files…";
            progress.Style = ProgressBarStyle.Marquee;
            Directory.CreateDirectory(destination);
            ExtractSafely(archivePath, destination);

            var executable = Path.Combine(destination, "Auto Click Selector.exe");
            if (!File.Exists(executable))
                throw new InvalidDataException("The downloaded package did not contain Auto Click Selector.exe.");

            CreateStartMenuShortcut(executable, destination);
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 100;
            status.Text = "Installation complete. A Start menu shortcut is ready.";
            installButton.Text = "Run app";
            installButton.Enabled = true;
            installButton.Click -= InstallButtonClick;
            installButton.Click += RunApp;
        }
        catch (Exception ex)
        {
            progress.Style = ProgressBarStyle.Blocks;
            status.Text = "Installation failed.";
            MessageBox.Show(this,
                $"Could not install Seclector-Clicker. Check your internet connection and try again.\n\n{ex.Message}",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            installButton.Enabled = true;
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
                throw new InvalidDataException("The downloaded package contains an invalid path.");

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

        var shortcutPath = Path.Combine(programs, "Seclector-Clicker.lnk");
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
            return;

        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = executable;
        shortcut.WorkingDirectory = workingDirectory;
        shortcut.IconLocation = executable;
        shortcut.Save();
    }

    private static string FormatSize(long bytes) =>
        $"{bytes / (1024d * 1024d):0.0} MB";
}
