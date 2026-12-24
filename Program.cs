using System.Diagnostics;
using System.Text;
using AutoClickSelector.Services;
using AutoClickSelector.UI.Forms;

namespace AutoClickSelector;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase))
        {
            RunUninstaller();
            return;
        }

        if (args.Contains("--selftest"))
        {
            string stepFile = Path.Combine(AppContext.BaseDirectory, "selftest-step.txt");

            try
            {
                File.WriteAllText(stepFile, "entered Main\n");
                ApplicationConfiguration.Initialize();
                File.AppendAllText(stepFile, "initialized WinForms\n");

                using (var form = new MainForm())
                {
                    File.AppendAllText(stepFile, "constructed form\n");

                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(-32000, -32000);
                    form.Show();

                    for (int i = 0; i < 6; i++)
                    {
                        Application.DoEvents();
                        Thread.Sleep(40);
                    }

                    form.Hide();
                    File.AppendAllText(stepFile, "shown and hidden form\n");
                }

                File.AppendAllText(stepFile, "disposed form; self-test passed\n");
                Environment.ExitCode = 0;
            }
            catch (Exception exception)
            {
                Environment.ExitCode = 1;

                try
                {
                    File.AppendAllText(stepFile, "FAILED: " + exception + "\n");
                }
                catch (Exception)
                {
                }
            }

            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, eventArgs) => ReportFatal(eventArgs.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) =>
            ReportFatal(eventArgs.ExceptionObject as Exception);

        Application.Run(new MainForm());
    }

    private static void RunUninstaller()
    {
        ApplicationConfiguration.Initialize();
        var answer = MessageBox.Show(
            "Remove Seclector-Clicker and its shortcuts from this computer?",
            "Uninstall Seclector-Clicker",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes)
            return;

        string installDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        string encodedDirectory = Convert.ToBase64String(Encoding.UTF8.GetBytes(installDirectory));
        string script = $"""
            $root = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('{encodedDirectory}'))
            Start-Sleep -Seconds 2
            Get-Process -Name 'Auto Click Selector' -ErrorAction SilentlyContinue | Stop-Process -Force
            Start-Sleep -Milliseconds 500
            $startMenu = Join-Path ([Environment]::GetFolderPath('StartMenu')) 'Programs\Seclector-Clicker.lnk'
            $desktop = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Seclector-Clicker.lnk'
            Remove-Item -LiteralPath $startMenu -Force -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath $desktop -Force -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Seclector-Clicker' -Recurse -Force -ErrorAction SilentlyContinue
            Remove-Item -LiteralPath $root -Recurse -Force
            """;

        var systemPowerShell = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            "WindowsPowerShell", "v1.0", "powershell.exe");
        var startInfo = new ProcessStartInfo(systemPowerShell)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-ExecutionPolicy");
        startInfo.ArgumentList.Add("Bypass");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add(script);

        try
        {
            Process.Start(startInfo);
            MessageBox.Show(
                "Seclector-Clicker is being removed.",
                "Uninstall Seclector-Clicker",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Windows could not start the uninstaller.\n\n{exception.Message}",
                "Uninstall Seclector-Clicker",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static void ReportFatal(Exception? exception)
    {
        string detail = exception?.GetBaseException().Message
            ?? Localization.T("Không có thông tin chi tiết.");

        string text = Localization.F(
            "Ứng dụng gặp lỗi không mong đợi:\n\n{0}\n\nNếu lỗi lặp lại, hãy gửi nội dung này cho nhà phát triển.",
            detail);

        try
        {
            MessageBox.Show(text, "Auto Click Selector", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception)
        {
        }
    }
}
