using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class Program
{
	private static int _crashDialogShown;

	[STAThread]
	private static void Main(string[] args)
	{
		// Windows launches the installed executable with /uninstall from
		// Installed Apps and the Start Menu shortcut. Handle that before the
		// single-instance mutex, policy screen, or Discord gate so uninstall
		// still works when the macro is already running.
		if (args.Any(static arg => arg.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
		{
			ApplicationConfiguration.Initialize();
			InstalledUninstaller.Run();
			return;
		}
		string devVersion = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "dev";
		string mutexName = AppBuild.IsDeveloperBuild ? "Local\\SZENDO_SzendoMacro_Dev_" + devVersion : "Local\\SZENDO_SzendoMacro";
		using Mutex instanceMutex = new Mutex(true, mutexName, out bool createdNew);
		if (!createdNew)
		{
			MessageBox.Show("Szendo Macro is already running. Check the system tray for its window.", "Already running", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}

		ApplicationConfiguration.Initialize();
		Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
		Application.ThreadException += OnThreadException;
		AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
		TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
		try
		{
			RunApplication(args);
		}
		catch (Exception exception)
		{
			ReportException(exception, "Startup");
		}
	}

	private static void RunApplication(string[] args)
	{
		Task cleanupTask;
		try
		{
			// A previous auto-update downloads a ~309 MB setup into temp. Once the new
			// version is running, permanently wipe that setup so it does not stay on
			// disk. Runs in the background so the big overwrite cannot delay startup,
			// and retries briefly in case the installer is still exiting.
			cleanupTask = Task.Run(delegate
			{
				try
				{
					UpdateService.CleanupDownloadedInstallers(secureWipe: true, retryAttempts: 12);
				}
				catch (Exception exception)
				{
					RecordRecoverableException(exception, "Cleaning up downloaded update setup");
				}
			});
		}
		catch (Exception exception)
		{
			RecordRecoverableException(exception, "Cleaning up downloaded update setup");
			cleanupTask = Task.CompletedTask;
		}
		if (!PolicyConsent.EnsureAccepted())
		{
			return;
		}
		// Start the update check before the Discord gate. The gate runs first in
		// older releases, so users blocked by an outdated membership check could
		// never reach the auto-updater and stayed stuck on the broken build.
		Task<bool> startupUpdateTask = StartStartupUpdateAsync(cleanupTask);
	#if !SZENDO_DEV_BUILD
		if (!DiscordMembershipGate.EnsureMemberAtStartup())
		{
			WaitForStartupUpdateBeforeExit(startupUpdateTask);
			return;
		}
	#endif
		LicenseTier licenseTier;
		string licenseStatus;
#if SZENDO_DEV_BUILD
		licenseTier = LicenseTier.Dev;
		licenseStatus = "DEV BUILD: all modules and configuration are unlocked.";
#else
		licenseTier = DiscordMembershipGate.CurrentRank;
		licenseStatus = licenseTier switch
		{
			LicenseTier.Dev => "Dev rank verified through Discord. All modules and configuration are unlocked.",
			LicenseTier.Owner => "Owner role verified through Discord. Full access is unlocked.",
			LicenseTier.Booster => "Booster role verified through Discord. Full access is unlocked.",
			LicenseTier.Vip => "VIP role verified through Discord. Reset Building is unlocked.",
			_ => "Discord sign-in verified. Free access is active; a server role unlocks rank features."
		};
#endif
		MainForm form = new MainForm(args.Any((string arg) => arg.Equals("--tray", StringComparison.OrdinalIgnoreCase)), licenseTier, licenseStatus);
		bool startupUpdateHandled = false;
		form.Shown += delegate
		{
			if (startupUpdateHandled)
			{
				return;
			}
			startupUpdateHandled = true;
			_ = RunStartupUpdateCheckAsync(form, startupUpdateTask);
		};
		Application.Run(form);
	}

	private static Task<bool> StartStartupUpdateAsync(Task cleanupTask)
	{
		try
		{
			return Task.Run(async delegate
			{
				try
				{
					// Never race the stale-setup cleanup in temp against a fresh download.
					await cleanupTask.ConfigureAwait(false);
				}
				catch
				{
				}
				try
				{
					return await UpdateService.CheckAndStartSetupAsync().ConfigureAwait(false);
				}
				catch (Exception exception)
				{
					RecordRecoverableException(exception, "Startup update check");
					return false;
				}
			});
		}
		catch (Exception exception)
		{
			RecordRecoverableException(exception, "Startup update check");
			return Task.FromResult(false);
		}
	}

	private static void WaitForStartupUpdateBeforeExit(Task<bool> updateTask)
	{
		try
		{
			if (updateTask.IsCompleted)
			{
				return;
			}
			using Form waitForm = new Form
			{
				Text = "Szendo Macro",
				FormBorderStyle = FormBorderStyle.FixedSingle,
				ControlBox = false,
				StartPosition = FormStartPosition.CenterScreen,
				ClientSize = new Size(430, 118),
				BackColor = Color.FromArgb(17, 24, 32),
				ForeColor = Color.White,
				Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
				ShowInTaskbar = true
			};
			Label statusLabel = new Label
			{
				Text = "Checking for a newer Szendo Macro version...",
				AutoSize = false,
				Left = 20,
				Top = 18,
				Width = 390,
				Height = 24,
				ForeColor = Color.White,
				BackColor = Color.Transparent
			};
			ProgressBar progress = new ProgressBar
			{
				Style = ProgressBarStyle.Marquee,
				MarqueeAnimationSpeed = 30,
				Left = 20,
				Top = 58,
				Width = 390,
				Height = 18
			};
			waitForm.Controls.Add(statusLabel);
			waitForm.Controls.Add(progress);
			waitForm.Show();
			waitForm.Refresh();
			while (!updateTask.IsCompleted && !waitForm.IsDisposed)
			{
				Application.DoEvents();
				Thread.Sleep(25);
			}
			bool updateStarted = false;
			try
			{
				updateStarted = updateTask.GetAwaiter().GetResult();
			}
			catch
			{
			}
			if (updateStarted && !waitForm.IsDisposed)
			{
				statusLabel.Text = "A newer version was found. Installing the update...";
				waitForm.Refresh();
				for (int i = 0; i < 60 && !waitForm.IsDisposed; i++)
				{
					Application.DoEvents();
					Thread.Sleep(50);
				}
			}
			if (!waitForm.IsDisposed)
			{
				waitForm.Close();
			}
		}
		catch (Exception exception)
		{
			RecordRecoverableException(exception, "Waiting for startup update");
		}
	}

	private static async Task RunStartupUpdateCheckAsync(MainForm form, Task<bool> updateTask)
	{
		try
		{
			if (!await updateTask)
			{
				return;
			}
			if (form.IsDisposed || form.Disposing)
			{
				return;
			}
			if (!form.IsHandleCreated)
			{
				Application.Exit();
				return;
			}
			try
			{
				form.BeginInvoke(new Action(Application.Exit));
			}
			catch (InvalidOperationException)
			{
				Application.Exit();
			}
		}
		catch (Exception exception)
		{
			// The app must still open when the optional update check fails.
			RecordRecoverableException(exception, "Startup update check");
		}
	}

	private static void OnThreadException(object? sender, ThreadExceptionEventArgs e)
	{
		ReportException(e.Exception, "Windows Forms UI thread");
	}

	private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
	{
		Exception exception = e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString() ?? "Unknown unhandled error.");
		ReportException(exception, e.IsTerminating ? "Fatal application error" : "Unhandled application error");
	}

	private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
	{
		ReportException(e.Exception, "Background task", showDialog: false);
		e.SetObserved();
	}

	private static void ReportException(Exception exception, string source, bool showDialog = true)
	{
		string reportPath = WriteCrashReport(exception, source);
		if (showDialog && Interlocked.Exchange(ref _crashDialogShown, 1) == 0)
		{
			MessageBox.Show(
				"An unexpected error occurred. Details were saved to:\n" + reportPath + "\n\n" + exception.Message,
				"Szendo Macro error",
				MessageBoxButtons.OK,
				MessageBoxIcon.Error);
		}
	}

	internal static void RecordRecoverableException(Exception exception, string source)
	{
		_ = WriteCrashReport(exception, source);
	}

	private static string WriteCrashReport(Exception exception, string source)
	{
		try
		{
			string directory = Path.Combine(AppBuild.DataDirectory, "crash-reports");
			Directory.CreateDirectory(directory);
			string path = Path.Combine(directory, "crash-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N")[..8] + ".txt");
			StringBuilder report = new StringBuilder();
			report.AppendLine("Szendo Macro " + typeof(Program).Assembly.GetName().Version);
			report.AppendLine("Source: " + source);
			report.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
			report.AppendLine("OS: " + Environment.OSVersion);
			report.AppendLine("64-bit OS: " + Environment.Is64BitOperatingSystem);
			report.AppendLine(".NET: " + Environment.Version);
			report.AppendLine();
			report.AppendLine(exception.ToString());
			File.WriteAllText(path, report.ToString(), Encoding.UTF8);
			return path;
		}
		catch
		{
			return "the crash log could not be written";
		}
	}
}
