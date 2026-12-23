using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal static class PolicyConsent
{
	private const string PolicyVersion = "1.0";
	private const string PolicyFileName = "policy-consent.json";

	public static bool EnsureAccepted()
	{
		string directory = AppBuild.DataDirectory;
		string path = Path.Combine(directory, PolicyFileName);
		try
		{
			if (File.Exists(path))
			{
				PolicyRecord? record = JsonSerializer.Deserialize<PolicyRecord>(File.ReadAllText(path));
				if (record?.Version == PolicyVersion && record.Accepted)
				{
					return true;
				}
			}
		}
		catch
		{
			// A damaged or unreadable consent file is treated as not accepted.
		}

		using PolicyDialog dialog = new PolicyDialog();
		if (dialog.ShowDialog() != DialogResult.OK)
		{
			return false;
		}

		try
		{
			Directory.CreateDirectory(directory);
			File.WriteAllText(path, JsonSerializer.Serialize(new PolicyRecord
			{
				Version = PolicyVersion,
				Accepted = true,
				AcceptedUtc = DateTime.UtcNow
			}, new JsonSerializerOptions { WriteIndented = true }));
		}
		catch
		{
			MessageBox.Show(
				"The policy was accepted for this session, but Windows could not save the local consent record. You may be asked again next time.",
				"Consent record could not be saved", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		return true;
	}

	private sealed class PolicyRecord
	{
		public string Version { get; set; } = PolicyVersion;
		public bool Accepted { get; set; }
		public DateTime AcceptedUtc { get; set; }
	}

	private sealed class PolicyDialog : Form
	{
		private readonly CheckBox _acknowledge;
		private Button? _agree;

		public PolicyDialog()
		{
			Text = "Szendo Macro - Use and Privacy Policy";
			StartPosition = FormStartPosition.CenterScreen;
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			ShowInTaskbar = true;
			ClientSize = new Size(860, 620);
			BackColor = Color.FromArgb(8, 15, 11);
			ForeColor = Color.White;
			Font = new Font("Segoe UI", 9f);

			Label title = new Label
			{
				Location = new Point(28, 22),
				Size = new Size(804, 36),
				Text = "SZENDO MACRO  /  FIRST-RUN POLICY",
				ForeColor = Color.FromArgb(74, 219, 108),
				Font = new Font("Segoe UI", 15f, FontStyle.Bold)
			};
			Controls.Add(title);

			Label subtitle = new Label
			{
				Location = new Point(30, 62),
				Size = new Size(800, 28),
				Text = "Please read this notice before using the macro, telemetry and tweak features.",
				ForeColor = Color.FromArgb(164, 184, 173),
				Font = new Font("Segoe UI", 9f)
			};
			Controls.Add(subtitle);

			RichTextBox policy = new RichTextBox
			{
				Location = new Point(28, 102),
				Size = new Size(804, 380),
				ReadOnly = true,
				BorderStyle = BorderStyle.FixedSingle,
				BackColor = Color.FromArgb(12, 24, 17),
				ForeColor = Color.FromArgb(239, 247, 241),
				Font = new Font("Segoe UI", 9f),
				DetectUrls = false,
				WordWrap = true,
				ScrollBars = RichTextBoxScrollBars.Vertical,
				Text = PolicyText
			};
			Controls.Add(policy);

			_acknowledge = new CheckBox
			{
				Location = new Point(30, 500),
				Size = new Size(800, 26),
				Text = "I have read and understand this notice, and I will use Szendo Macro responsibly.",
				ForeColor = Color.FromArgb(239, 247, 241),
				// WinForms CheckBox does not support transparent backgrounds on
				// every Windows theme. Use the policy surface color instead so the
				// first-run consent screen cannot crash during construction.
				BackColor = Color.FromArgb(5, 8, 6),
				AutoSize = false
			};
			_acknowledge.CheckedChanged += delegate { if (_agree != null) _agree.Enabled = _acknowledge.Checked; };
			Controls.Add(_acknowledge);

			Button cancel = new Button
			{
				Location = new Point(560, 548),
				Size = new Size(120, 38),
				Text = "Exit",
				DialogResult = DialogResult.Cancel,
				FlatStyle = FlatStyle.Flat,
				BackColor = Color.FromArgb(28, 43, 33),
				ForeColor = Color.White
			};
			Controls.Add(cancel);

			Button agree = new Button
			{
				Location = new Point(694, 548),
				Size = new Size(138, 38),
				Text = "I Agree",
				DialogResult = DialogResult.OK,
				Enabled = false,
				FlatStyle = FlatStyle.Flat,
				BackColor = Color.FromArgb(54, 190, 86),
				ForeColor = Color.FromArgb(4, 18, 8)
			};
			_agree = agree;
			Controls.Add(agree);
			AcceptButton = agree;
			CancelButton = cancel;
		}

		private const string PolicyText =
"IMPORTANT NOTICE\n\n" +
"Szendo Macro is an input-automation and configuration utility. It can generate keyboard, mouse and supported controller input on this Windows computer, display local hardware telemetry, and offer optional Windows configuration suggestions. Use it only with software and games where this type of input is allowed. You are responsible for following the rules, terms of service and anti-cheat policies of every game or service you use.\n\n" +
"USE AT YOUR OWN RISK\n\n" +
"Macro timing, controller support, Windows settings and game updates can behave differently on different computers. No performance, compatibility, rank or uninterrupted-operation guarantee is made. Test a new bind in a safe area, keep backups, and stop using a feature if it causes lag, missed input, instability, overheating or unexpected behavior. You remain responsible for changes you choose to apply and for any consequences of using the software.\n\n" +
"PRIVACY AND LOCAL DATA\n\n" +
"The application is designed not to intentionally collect or transmit your private files, private messages, passwords or raw keystroke history to the developer. Profiles, preferences, crash reports, local consent records and other app data are stored on this Windows user account. The telemetry panel reads CPU/RAM/GPU usage and available temperatures locally for display; these values are not uploaded by the app. If you enable Discord verification, the app may contact Discord to check server membership and roles. Optional Discord Rich Presence can show the app status to Discord and can be disabled in Settings.\n\n" +
"CREDENTIALS AND TOKENS\n\n" +
"Never paste passwords, recovery codes or private keys into the app. If you choose to save a Discord bot token, the app stores it through Windows Credential Manager for the current Windows account rather than writing it to the normal settings file. You are responsible for revoking a token in the Discord Developer Portal if you believe it was exposed.\n\n" +
"TWEAKS AND RESTORE POINTS\n\n" +
"Tweak cards explain the two supplied BAT files. Only conservative, reversible user-level changes are offered as direct actions. Driver, Defender, boot, service, network-policy and game-file changes are shown as information instead of being executed silently. When a Windows tweak is selected, the app asks whether you want an official restore point first; Windows may request administrator permission. A restore point is not a complete backup, so keep your own backups as well.\n\n" +
"NO PRIVATE SUPPORT PROMISE\n\n" +
"This notice does not promise that the app will be available, error-free or suitable for every device. If you do not accept these terms or are not permitted to use the software under your local rules, choose Exit. You can remove the app and its local data through normal Windows file and app-management tools.";
	}
}
