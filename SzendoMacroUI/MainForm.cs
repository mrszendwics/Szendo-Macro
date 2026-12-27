using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Security;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using SzendoTweaks.Security;

namespace SzendoMacroUI;

internal sealed class MainForm : Form
{
	private const int DoubleEditMinimumPulseMs = 12;

	private const int DoubleEditMinimumRepeatMs = 40;

	private const int PickupMinimumRepeatDelayMs = 25;

	private const int AutoPlaceMinimumRepeatDelayMs = 25;

	private const int DefaultMacroDelayMs = 1;

	private sealed class MacroSettingsFile
	{
		public int DelayMs { get; set; } = DefaultMacroDelayMs;

		public int? DragDelayMs { get; set; }

		public int? PickupDelayMs { get; set; }

		public int? PickaxeDelayMs { get; set; }

		public int? ShotgunDelayMs { get; set; }

		public int? SprintDelayMs { get; set; }

		public int? AutoPlaceDelayMs { get; set; }

		public int? DoubleEditDelayMs { get; set; }

		public int? ResetBuildingDelayMs { get; set; }

		public int[]? SelectedMacros { get; set; } = Array.Empty<int>();

		public int DragTrigger { get; set; } = 81;

		public int? DragTriggerKind { get; set; }

		public int? DragTriggerGamepadButton { get; set; }

		public int? DragTriggerGamepadIndex { get; set; }

		public int DragAction { get; set; } = 57;

		public int DragActionKind { get; set; }

		public int? PickupTrigger { get; set; } = 69;

		public int? PickupTriggerKind { get; set; }

		public int? PickupTriggerGamepadButton { get; set; }

		public int? PickupTriggerGamepadIndex { get; set; }

		public int? PickupAction { get; set; } = 69;

		public int? PickupActionKind { get; set; } = 0;

		public int PickaxeEditTrigger { get; set; } = 70;

		public int? PickaxeEditTriggerKind { get; set; }

		public int? PickaxeEditTriggerGamepadButton { get; set; }

		public int? PickaxeEditTriggerGamepadIndex { get; set; }

		public int PickaxeAction { get; set; } = 49;

		public int PickaxeActionKind { get; set; }

		public int ShotgunEditTrigger { get; set; } = 70;

		public int? ShotgunEditTriggerKind { get; set; }

		public int? ShotgunEditTriggerGamepadButton { get; set; }

		public int? ShotgunEditTriggerGamepadIndex { get; set; }

		public int ShotgunAction { get; set; } = 50;

		public int ShotgunActionKind { get; set; }

		public int SprintEditTrigger { get; set; } = 70;

		public int? SprintEditTriggerKind { get; set; }

		public int? SprintEditTriggerGamepadButton { get; set; }

		public int? SprintEditTriggerGamepadIndex { get; set; }

		public int SprintAction { get; set; } = 16;

		public int SprintActionKind { get; set; }

		public int? WallKey { get; set; }

		public int? FloorKey { get; set; }

		public int? StairsKey { get; set; }

		public int? RoofKey { get; set; }

		public int?[]? BuildingGamepadButtons { get; set; }

		public int?[]? BuildingGamepadIndices { get; set; }

		public int?[]? BuildingTriggerKinds { get; set; }

		public int PlaceKind { get; set; } = 1;

		public int PlaceKey { get; set; }

		public int DoubleEditTrigger { get; set; } = 81;

		public int? DoubleEditTriggerKind { get; set; }

		public int? DoubleEditTriggerGamepadButton { get; set; }

		public int? DoubleEditTriggerGamepadIndex { get; set; }

		public int DoubleEditKey1Kind { get; set; }

		public int DoubleEditKey1 { get; set; } = 87;

		public int DoubleEditKey2Kind { get; set; }

		public int DoubleEditKey2 { get; set; } = 69;

		public int ResetBuildingTrigger { get; set; } = 81;

		public int? ResetBuildingTriggerGamepadButton { get; set; }

		public int? ResetBuildingTriggerGamepadIndex { get; set; }

		public int? ResetBuildingActivationTrigger { get; set; }

		public int? ResetBuildingActivationTriggerKind { get; set; }

		public int? ResetBuildingActivationTriggerGamepadButton { get; set; }

		public int? ResetBuildingActivationTriggerGamepadIndex { get; set; }

		public int? ResetBuildingEditBindKind { get; set; }

		public int? ResetBuildingEditBindKey { get; set; }

		public int ResetBuildingBindKind { get; set; } = 7;

		public int ResetBuildingBindKey { get; set; }

		public int QuickStopKind { get; set; }

		public int QuickStopKey { get; set; } = 119;
	}

	private sealed class ProfileCollectionFile
	{
		public string ActiveProfile { get; set; } = "Default";

		public Dictionary<string, MacroSettingsFile> Profiles { get; set; } = new Dictionary<string, MacroSettingsFile>(StringComparer.OrdinalIgnoreCase);
	}

	private sealed class AppPreferencesFile
	{
		public int UiScalePercent { get; set; } = 100;

		public string? AccentColorHex { get; set; }

		public string? BackgroundColorHex { get; set; }

		public string? CardColorHex { get; set; }

		public string? TextColorHex { get; set; }

		public string? MutedColorHex { get; set; }

		public string? FontFamily { get; set; }

		public bool AmbientLightingEnabled { get; set; } = true;

		public int? BackgroundEffectMode { get; set; }

		public int BackgroundEffectIntensityPercent { get; set; } = 100;

		public bool AnimationsEnabled { get; set; } = true;

		public bool ButtonHoverGlowEnabled { get; set; } = true;

		public int? ButtonSurfaceMode { get; set; }

		public int BorderContrastPercent { get; set; } = 100;

		public int AnimationSpeedPercent { get; set; } = 100;

		public int CornerScalePercent { get; set; } = 100;

		public bool DiscordRichPresenceEnabled { get; set; } = true;

		public string Language { get; set; } = "English";

		public string TemperatureUnit { get; set; } = "Celsius";

		public bool StartMinimizedToTray { get; set; }

		public bool MinimizeToTrayOnClose { get; set; } = true;

		public bool TweakRestorePromptShown { get; set; }
	}

	private readonly RankGradientLabel _headerStatus = new RankGradientLabel();

	private readonly Label _saveIndicator = new Label();

	private readonly Label _sidebarStatus = new Label();

	private readonly Label _sidebarDetail = new Label();

	private readonly StatusDot _sidebarDot = new StatusDot();

	private readonly Panel _pageHost = new Panel();

	private readonly Dictionary<MacroMode, Panel> _pages = new Dictionary<MacroMode, Panel>();
	private readonly Dictionary<MacroMode, RoundedButton> _dashboardToggles = new Dictionary<MacroMode, RoundedButton>();
	private readonly Dictionary<MacroMode, SettingsCheckBox> _dashboardSelections = new Dictionary<MacroMode, SettingsCheckBox>();
	private readonly Dictionary<MacroMode, Label> _dashboardBindLabels = new Dictionary<MacroMode, Label>();
	private RoundedButton? _dashboardTab;
	private RoundedButton? _editTab;
	private RoundedButton? _buildTab;
	private RoundedButton? _settingsTab;
	private RoundedButton? _toolsTab;
	private RoundedButton? _aboutTab;
	private readonly Dictionary<Keys, RoundedButton> _keyboardKeycaps = new Dictionary<Keys, RoundedButton>();
	private readonly Dictionary<Keys, RoundedButton> _mouseKeycaps = new Dictionary<Keys, RoundedButton>();
	private readonly Dictionary<Keys, Timer> _dashboardMouseReleaseTimers = new Dictionary<Keys, Timer>();
	private readonly HashSet<Keys> _dashboardMouseButtonsDown = new HashSet<Keys>();
	private RoundedButton? _mouseWheelKeycap;
	private readonly Timer _dashboardWheelTimer = new Timer { Interval = 180 };
	private Label? _dashboardKeyboardValue;
	private Label? _dashboardMouseValue;
	private bool _discordRichPresenceEnabled = true;

	private SettingsCheckBox? _discordRichPresenceCheck;

	private Timer? _telemetryTimer;
	private bool _telemetryReadInProgress;
	private TelemetryRing? _tweakCpuRing;
	private TelemetryRing? _tweakGpuRing;
	private TelemetryRing? _tweakRamRing;
	private FlowLayoutPanel? _tweakFilterButtons;
	private MacroListScrollPanel? _tweakScrollPanel;
	private readonly Dictionary<string, RoundedButton> _tweakFilterButtonMap = new Dictionary<string, RoundedButton>(StringComparer.OrdinalIgnoreCase);
	private string _tweakFilterKey = "ALL TWEAKS";
	private Panel? _tweakPage;
	private Label? _tweakTelemetryHeading;
	private Label? _tweakRestoreDescription;
	private Label? _tweakFilterCaption;
	private RoundedPanel? _tweakTelemetryPanel;
	private RoundedPanel? _tweakRestorePanel;
	private RoundedButton? _tweakRestoreButton;
	private FlowLayoutPanel? _footerTabRow;
	private Label? _footerBrandLabel;
	private readonly List<(RoundedPanel Card, string Category)> _tweakCards = new List<(RoundedPanel Card, string Category)>();
	private ComboBox? _languageCombo;
	private string _language = "English";
	private string _temperatureUnit = "Celsius";
	private bool _restorePointCreatedForSession;
	private bool _restorePointPromptShown;
	private readonly HashSet<string> _appliedTweakIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<MacroMode, RoundedButton> _navButtons = new Dictionary<MacroMode, RoundedButton>();

	private readonly HashSet<MacroMode> _selectedModes = new HashSet<MacroMode>();

	private readonly Dictionary<string, MacroSettingsFile> _profiles = new Dictionary<string, MacroSettingsFile>(StringComparer.OrdinalIgnoreCase);

	private readonly Dictionary<MacroMode, RoundedButton> _startButtons = new Dictionary<MacroMode, RoundedButton>();

	private readonly Dictionary<MacroMode, Label> _pageStatuses = new Dictionary<MacroMode, Label>();

	private readonly List<Control> _bindingControls = new List<Control>();

	private readonly List<Control> _licensedSettingsControls = new List<Control>();

	private readonly List<Control> _ownerSettingsSections = new List<Control>();

	private readonly HashSet<TriggerBind> _heldInputs = new HashSet<TriggerBind>();

	private readonly HashSet<MacroMode> _activeModes = new HashSet<MacroMode>();

	private readonly Dictionary<TriggerBind, Timer> _wheelReleaseTimers = new Dictionary<TriggerBind, Timer>();

	private readonly Dictionary<MacroMode, MacroRuntimeState> _runtime = Enum.GetValues<MacroMode>().ToDictionary((MacroMode mode) => mode, (MacroMode mode) => new MacroRuntimeState(mode));

	private readonly Dictionary<MacroMode, NumericUpDown> _delayInputs = new Dictionary<MacroMode, NumericUpDown>();

	private readonly ToolTip _toolTip = new ToolTip();

	private readonly Dictionary<MacroMode, int> _modeDelays = new Dictionary<MacroMode, int>
	{
		[MacroMode.Drag] = DefaultMacroDelayMs,
		[MacroMode.Pickup] = DefaultMacroDelayMs,
		[MacroMode.PickaxeEdit] = DefaultMacroDelayMs,
		[MacroMode.ShotgunEdit] = DefaultMacroDelayMs,
		[MacroMode.SprintEdit] = DefaultMacroDelayMs,
		[MacroMode.AutoPlace] = DefaultMacroDelayMs,
		[MacroMode.ResetBuilding] = DefaultMacroDelayMs,
		[MacroMode.DoubleEdit] = DefaultMacroDelayMs
	};

	private readonly Dictionary<MacroMode, string> _macroNames = new Dictionary<MacroMode, string>
	{
		[MacroMode.Drag] = "Drag Macro",
		[MacroMode.Pickup] = "Pickup Macro",
		[MacroMode.PickaxeEdit] = "Pickaxe Edit",
		[MacroMode.ShotgunEdit] = "Shotgun Edit",
		[MacroMode.SprintEdit] = "Sprint Edit",
		[MacroMode.AutoPlace] = "Auto Place",
		[MacroMode.DoubleEdit] = "Double Edit",
		[MacroMode.ResetBuilding] = "Reset Building"
	};

	private readonly RoundedButton[] _buildingButtons = new RoundedButton[4];

	private readonly TriggerBind?[] _buildingKeys = new TriggerBind?[4];

	private RoundedButton? _startSelectedButton;

	private RoundedButton? _quickStopButton;

	private RoundedButton? _profileActionsButton;

	private ContextMenuStrip? _profileMenu;

	private readonly List<ToolStripMenuItem> _profileActionItems = new List<ToolStripMenuItem>();

	private RoundedButton? _helpButton;

	private RoundedButton? _resetDefaultsButton;

	private RoundedPanel? _settingsLockedNotice;

	private Label? _settingsLockedMessage;

	private RoundedPanel? _licensePanel;

	private RoundedPanel? _updatePanel;

	private RoundedButton? _restoreBackupButton;

	private Label? _licenseStatusLabel;

	private RoundedButton? _activateLicenseButton;

	private RoundedButton? _updateButton;

	private Label? _updateStatusLabel;

	private UpdateRelease? _pendingUpdate;

	private bool _updateOperationInProgress;

	private TextBox? _botTokenInput;

	private Label? _botTokenStatus;

	private ComboBox? _profileCombo;

	private ComboBox? _uiScaleCombo;

	private SettingsCheckBox? _startWithWindowsCheck;

	private SettingsCheckBox? _startMinimizedCheck;

	private SettingsCheckBox? _closeToTrayCheck;

	private NotifyIcon? _trayIcon;

	private ContextMenuStrip? _trayMenu;

	private ToolStripMenuItem? _trayStatusItem;

	private ToolStripMenuItem? _trayQuickStopItem;

	private Timer? _trayNotificationTimer;

	private StatusDot.MacroActiveToast? _macroActiveToast;

	private bool _exitRequested;

	private string _activeProfile = "Default";

	private bool _updatingProfileCombo;

	private bool _applyingSettings;

	private bool _startInTrayOnLaunch;

	private bool _startWithWindows;

	private bool _startMinimizedToTray;

	private bool _minimizeToTrayOnClose = true;

	private bool _updatingStartupOptions;

	private bool _isCapturingBind;

	private LicenseTier _licenseTier;

	private bool _licenseRequestInProgress;

	private bool _rankRefreshInProgress;

	private int _membershipCheckFailures;

	private string _licenseStatusMessage = "No rank is active. Macros are free; ask a server admin to assign a rank in Discord to unlock rank features.";

	private int _uiScalePercent = 100;

	private int _appliedUiScalePercent = 100;

	private readonly string[] _buildingNames = new string[4] { "WALL", "FLOOR", "STAIRS", "ROOF" };

	private TriggerBind _dragTrigger = TriggerBind.Keyboard(Keys.Q);

	private OutputBind _dragAction = new OutputBind(OutputKind.Keyboard, Keys.D9);

	private TriggerBind? _pickupTrigger = TriggerBind.Keyboard(Keys.E);

	private OutputBind? _pickupAction = OutputBind.Keyboard(Keys.E);

	private TriggerBind _pickaxeEditTrigger = TriggerBind.Keyboard(Keys.F);

	private OutputBind _pickaxeAction = new OutputBind(OutputKind.Keyboard, Keys.D1);

	private TriggerBind _shotgunEditTrigger = TriggerBind.Keyboard(Keys.F);

	private OutputBind _shotgunAction = new OutputBind(OutputKind.Keyboard, Keys.D2);

	private TriggerBind _sprintEditTrigger = TriggerBind.Keyboard(Keys.F);

	private OutputBind _sprintAction = new OutputBind(OutputKind.Keyboard, Keys.ShiftKey);

	private OutputBind _placeBind = OutputBind.LeftMouse;

	private TriggerBind _doubleEditTrigger = TriggerBind.Keyboard(Keys.Q);

	private OutputBind _doubleEditKey1 = OutputBind.Keyboard(Keys.W);

	private OutputBind _doubleEditKey2 = OutputBind.Keyboard(Keys.E);

	private TriggerBind _resetBuildingTrigger = TriggerBind.Keyboard(Keys.F6);

	private OutputBind _resetBuildingEditBind = OutputBind.Keyboard(Keys.Q);

	private OutputBind _resetBuildingBind = new OutputBind(OutputKind.MouseWheelDown);

	private static readonly OutputBind DefaultQuickStopBind = OutputBind.Keyboard(Keys.F8);

	private OutputBind _quickStopBind = DefaultQuickStopBind;

	private bool _legacyMouseToggleCleared;

	private RoundedButton? _dragTriggerButton;

	private RoundedButton? _dragActionButton;

	private RoundedButton? _pickupTriggerButton;

	private RoundedButton? _pickupActionButton;

	private RoundedButton? _pickaxeEditTriggerButton;

	private RoundedButton? _pickaxeButton;

	private RoundedButton? _shotgunEditTriggerButton;

	private RoundedButton? _shotgunButton;

	private RoundedButton? _sprintEditTriggerButton;

	private RoundedButton? _sprintButton;

	private RoundedButton? _placeBindButton;

	private RoundedButton? _doubleEditTriggerButton;

	private RoundedButton? _doubleEditKey1Button;

	private RoundedButton? _doubleEditKey2Button;

	private RoundedButton? _resetBuildingTriggerButton;

	private RoundedButton? _resetBuildingEditButton;

	private RoundedButton? _resetBuildingBindButton;

	private KeyboardHook? _keyboardHook;

	private GamepadMonitor? _gamepadMonitor;

	private MacroMode? _activeMode;

	private bool _isActive;

	private RoundedButton? _minimizeWindowButton;

	private RoundedButton? _fullscreenWindowButton;

	private RoundedButton? _closeWindowButton;

	private Rectangle _windowedBounds;

	private bool _isFullscreen;

	private bool _topMostBeforeFullscreen;

	private readonly System.Windows.Forms.Timer _membershipCheckTimer = new System.Windows.Forms.Timer();

	private readonly Image? _brandLogo;

	private readonly string _settingsPath = Path.Combine(AppBuild.DataDirectory, "settings.json");

	private readonly string _profilesPath = Path.Combine(AppBuild.DataDirectory, "profiles.json");

	private readonly string _profilesBackupPath = Path.Combine(AppBuild.DataDirectory, "profiles.backup.json");

	private readonly string _preferencesPath = Path.Combine(AppBuild.DataDirectory, "preferences.json");

	private const string StartupRunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string StartupValueName = AppBuild.StartupValueName;

#if SZENDO_DEV_BUILD
	private const string LegacyStartupValueName = "Szendo Macro Dev (legacy)";
#else
	private const string LegacyStartupValueName = "SZENDO Macro Premium";
#endif

	private const int PageWidth = 940;
	private const int DefaultWindowWidth = 1600;
	private const int DefaultWindowHeight = 980;
	private const int TweakMaxContentWidth = 1480;

	private const int HalfCardWidth = 462;

	private bool HasFullRoleAccess => DiscordMembershipGate.HasFullAccessRole;

	private bool HasSettingsAccess => AppBuild.IsDeveloperBuild || HasFullRoleAccess || _licenseTier is LicenseTier.Owner or LicenseTier.Booster or LicenseTier.Dev;

	// Tweaks can change Windows settings and therefore require the elevated
	// ranks. VIP and Free users keep the tab visible, but it stays locked.
	private bool HasTweaksAccess => AppBuild.IsDeveloperBuild || HasFullRoleAccess || _licenseTier is LicenseTier.Owner or LicenseTier.Booster or LicenseTier.Dev;

	private bool HasResetBuildingAccess => AppBuild.IsDeveloperBuild || HasFullRoleAccess || DiscordMembershipGate.HasResetBuildingRole || _licenseTier != LicenseTier.None;

	private bool HasDoubleEditAccess => AppBuild.IsDeveloperBuild || HasFullRoleAccess || _licenseTier is LicenseTier.Owner or LicenseTier.Booster or LicenseTier.Dev;

	protected override CreateParams CreateParams
	{
		get
		{
			CreateParams createParams = base.CreateParams;
			createParams.ClassStyle |= 131072;
			return createParams;
		}
	}

	private static string AppVersion => UpdateService.CurrentVersionText;

	private static Size GetFittedWindowSize(int scalePercent)
	{
		int requestedWidth = (int)Math.Round((double)DefaultWindowWidth * scalePercent / 100.0);
		int requestedHeight = (int)Math.Round((double)DefaultWindowHeight * scalePercent / 100.0);
		Rectangle workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, requestedWidth + 24, requestedHeight + 24);
		return new Size(Math.Min(requestedWidth, Math.Max(800, workArea.Width - 24)), Math.Min(requestedHeight, Math.Max(720, workArea.Height - 24)));
	}

	public MainForm(bool startInTray = false, LicenseTier licenseTier = LicenseTier.None, string? licenseStatus = null)
	{
		_startInTrayOnLaunch = startInTray;
		_licenseTier = licenseTier;
		_licenseStatusMessage = licenseStatus ?? _licenseStatusMessage;
		LoadPreferences();
		LoadSettings();
		_brandLogo = LoadBrandLogo();
		Text = AppBuild.DisplayName;
		try
		{
			base.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or System.Security.SecurityException or System.ComponentModel.Win32Exception)
		{
			base.Icon = SystemIcons.Application;
		}
		base.StartPosition = FormStartPosition.CenterScreen;
		base.FormBorderStyle = FormBorderStyle.None;
		base.MaximizeBox = false;
		base.MinimizeBox = true;
		base.ClientSize = GetFittedWindowSize(100);
		BackColor = Palette.Border;
		Font = new Font(Palette.FontFamily, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
		BuildInterface();
		// ApplySettings ran before the pages existed, so sync every bind button
		// (including the Auto Place building triggers and Pickup cards) with the
		// loaded profile once the controls are built.
		ApplySettings(_profiles[_activeProfile]);
		ApplyLanguageUi();
		if (_legacyMouseToggleCleared)
		{
			SaveSettings();
		}
		_dashboardWheelTimer.Tick += delegate
		{
			try
			{
				_dashboardWheelTimer.Stop();
				SetDashboardKeycapState(_mouseWheelKeycap, isDown: false);
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Dashboard mouse wheel indicator");
			}
		};
		ApplyUiScale(_uiScalePercent);
		InitializeTrayIcon();
		foreach (MacroRuntimeState state in _runtime.Values)
		{
			state.DelayTimer.Tick += delegate
			{
				RunTimerTickSafely(state.Mode, "Delay", () => DelayTimerTick(state.Mode));
			};
			state.PulseTimer.Tick += delegate
			{
				RunTimerTickSafely(state.Mode, "Pulse", () => PulseTimerTick(state.Mode));
			};
			state.RepeatTimer.Tick += delegate
			{
				RunTimerTickSafely(state.Mode, "Repeat", () => RepeatTimerTick(state.Mode));
			};
		}
		_membershipCheckTimer.Interval = 600000;
		_membershipCheckTimer.Tick += delegate
		{
			_ = RunUiActionAsync(async delegate
			{
				_membershipCheckTimer.Stop();
				if (_rankRefreshInProgress)
				{
					_membershipCheckTimer.Start();
					return;
				}
			_rankRefreshInProgress = true;
			bool terminate = false;
			try
			{
				bool stillMember = await DiscordMembershipGate.CheckMembershipAsync(force: false);
				if (IsDisposed || Disposing)
				{
					terminate = true;
					return;
				}
				if (!stillMember)
				{
					StopMacro();
					stillMember = await TryRestoreMembershipAsync(alreadyCheckedNotMember: true);
					if (IsDisposed || Disposing)
					{
						terminate = true;
						return;
					}
				}
				if (!stillMember)
				{
					_membershipCheckFailures = 0;
					terminate = true;
					Application.Exit();
					return;
				}
				_membershipCheckFailures = 0;
				if (AppBuild.IsDeveloperBuild)
				{
					ApplyLicenseAccess(LicenseTier.Dev, "DEV BUILD: all modules and configuration are unlocked.");
				}
				else
				{
					LicenseTier tier = DiscordMembershipGate.CurrentRank;
					ApplyLicenseAccess(tier, GetDiscordRankStatus(tier));
				}
			}
			catch (Exception exception)
			{
				_membershipCheckFailures++;
				Program.RecordRecoverableException(exception, "Periodic Discord membership verification");
				if (_membershipCheckFailures >= 3)
				{
					StopMacro();
					DiscordMembershipGate.MarkMembershipUnavailable();
					_licenseStatusMessage = "Discord verification is unavailable. Macros are paused and the app will keep retrying.";
				}
				else
				{
					_licenseStatusMessage = _licenseTier == LicenseTier.None
						? "Discord verification is temporarily unavailable. Retrying automatically."
						: "Using the last confirmed rank while Discord reconnects.";
				}
				if (!IsDisposed && !Disposing)
				{
					RefreshLicenseControls();
					SetStatus();
				}
			}
			finally
			{
				_rankRefreshInProgress = false;
				if (!terminate && !IsDisposed && !Disposing)
				{
					_membershipCheckTimer.Start();
				}
			}
			}, "Periodic Discord membership verification");
		};
		base.FormClosing += HandleFormClosing;
		base.Shown += delegate
		{
			DiscordMembershipGate.UiSynchronizationContext = System.Threading.SynchronizationContext.Current;
			try
			{
				EnsureKeyboardHook();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Starting keyboard and mouse listener");
			}
			try
			{
				EnsureDashboardGamepadMonitor();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Starting controller listener");
			}
			try
			{
				DiscordRichPresence.SetEnabled(_discordRichPresenceEnabled);
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Starting Discord Rich Presence");
			}
			if (!AppBuild.IsDeveloperBuild)
			{
				try
				{
					_membershipCheckTimer.Start();
				}
				catch (ObjectDisposedException)
				{
				}
			}
		};
		base.FormClosed += delegate
		{
			DiscordMembershipGate.UiSynchronizationContext = null;
			try
			{
				StopMacro();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Stopping macros while closing");
			}
			try
			{
				StopWheelReleaseTimers();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Disposing wheel release timers");
			}
			foreach (MacroRuntimeState runtimeState in _runtime.Values)
			{
				try
				{
					StopRuntimeTimers(runtimeState);
					runtimeState.DelayTimer.Dispose();
					runtimeState.PulseTimer.Dispose();
					runtimeState.RepeatTimer.Dispose();
				}
				catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
				{
					Program.RecordRecoverableException(exception, "Disposing macro runtime timers");
				}
			}
			_membershipCheckTimer.Stop();
			_membershipCheckTimer.Dispose();
			_telemetryTimer?.Stop();
			_telemetryTimer?.Dispose();
			_dashboardWheelTimer.Stop();
			_dashboardWheelTimer.Dispose();
			foreach (Timer mouseTimer in _dashboardMouseReleaseTimers.Values)
			{
				mouseTimer.Stop();
				mouseTimer.Dispose();
			}
			_dashboardMouseReleaseTimers.Clear();
			ReleaseInputListeners();
			_trayNotificationTimer?.Stop();
			_trayNotificationTimer?.Dispose();
			_macroActiveToast?.Dispose();
			_profileMenu?.Dispose();
			_trayMenu?.Dispose();
			if (_trayIcon != null)
			{
				_trayIcon.Visible = false;
				_trayIcon.Dispose();
			}
			_toolTip.Dispose();
			_brandLogo?.Dispose();
			DiscordRichPresence.SetEnabled(false);
		};
		SetStatus();
		ShowPage(MacroMode.Dashboard);
		SaveSettings();
		if (!_startInTrayOnLaunch)
		{
			return;
		}
		base.Shown += delegate
		{
			base.ShowInTaskbar = false;
			Hide();
			if (_trayIcon != null)
			{
				_trayIcon.Visible = true;
			}
		};
	}

	protected override void OnSizeChanged(EventArgs e)
	{
		base.OnSizeChanged(e);
		RoundedGeometry.UpdateRegion(this, _isFullscreen ? 0 : Palette.ScaleCornerRadius(12));
	}

	private static Image? LoadBrandLogo()
	{
		try
		{
			using Stream? stream = typeof(MainForm).Assembly.GetManifestResourceStream("SzendoMacroUI.SZENDO_Logo.png");
			if (stream == null)
			{
				return null;
			}
			using Bitmap original = new Bitmap(stream);
			return new Bitmap(original);
		}
		catch (Exception exception) when (exception is ArgumentException or IOException or OutOfMemoryException or System.Security.SecurityException)
		{
			Program.RecordRecoverableException(exception, "Loading brand logo");
			return null;
		}
	}

	private void BuildInterface()
	{
		base.Padding = new Padding(1);
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 3,
			Margin = Padding.Empty,
			Padding = Padding.Empty,
			BackColor = Palette.Background
		};
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 68f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));
		base.Controls.Add(tableLayoutPanel);
		Control control = BuildHeader();
		tableLayoutPanel.Controls.Add(control, 0, 0);
		BuildNavigationControls();
		tableLayoutPanel.Controls.Add(BuildContent(), 0, 1);
		tableLayoutPanel.Controls.Add(BuildBottomNavigation(), 0, 2);
		EnableWindowDrag(control);
	}

	private void BuildNavigationControls()
	{
		MacroMode[] modes =
		{
			MacroMode.Drag, MacroMode.Pickup, MacroMode.PickaxeEdit, MacroMode.ShotgunEdit,
			MacroMode.SprintEdit, MacroMode.AutoPlace, MacroMode.DoubleEdit,
			MacroMode.ResetBuilding, MacroMode.AboutUs, MacroMode.Settings, MacroMode.Dashboard
		};
		Panel parkingPanel = new Panel();
		for (int i = 0; i < modes.Length; i++)
		{
			AddNavButton(parkingPanel, modes[i], ModeTitle(modes[i]), i * 90,
				selectable: modes[i] is not MacroMode.AboutUs and not MacroMode.Settings and not MacroMode.Dashboard);
		}
		_startSelectedButton = new RoundedButton
		{
			Size = new Size(82, 42), Text = "START ALL", FillColor = Palette.Green,
			HoverColor = Palette.GreenHover, TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), CornerRadius = 8
		};
		_startSelectedButton.Click += delegate { ToggleSelectedMacros(); };
		_quickStopButton = new RoundedButton
		{
			Size = new Size(82, 42), Text = "STOP: F8", FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover, TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), CornerRadius = 8,
			AccessibleName = "Start and stop bind",
			AccessibleDescription = "This key starts selected macros when idle and stops all running macros when pressed again."
		};
		_quickStopButton.Click += delegate
		{
			CaptureOutput("Quick Stop bind", delegate(OutputBind bind)
			{
				_quickStopBind = bind;
				UpdateQuickStopCaption();
				SaveSettings();
			}, delegate
			{
				_quickStopBind = OutputBind.Keyboard(Keys.None);
				UpdateQuickStopCaption();
				SaveSettings();
			}, allowMouseButtons: false);
		};
		_bindingControls.Add(_quickStopButton);
		UpdateQuickStopCaption();
	}

	private Control BuildBottomNavigation()
	{
		Panel footer = new Panel { Dock = DockStyle.Fill, BackColor = Palette.Header, Padding = new Padding(14, 7, 14, 7) };
		Panel divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Palette.Border };
		footer.Controls.Add(divider);
		_footerBrandLabel = new Label { Location = new Point(8, 15), Size = new Size(172, 28), Text = "SZENDO MACRO", ForeColor = Palette.White, Font = new Font(Palette.FontFamily, 9f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent };
		footer.Controls.Add(_footerBrandLabel);
		_startSelectedButton!.Text = "START ALL";
		_startSelectedButton.Size = new Size(112, 40);
		_startSelectedButton.Location = new Point(184, 9);
		_startSelectedButton.Margin = Padding.Empty;
		footer.Controls.Add(_startSelectedButton);
		_quickStopButton!.Size = new Size(106, 40);
		_quickStopButton.Location = new Point(304, 9);
		_quickStopButton.Margin = Padding.Empty;
		footer.Controls.Add(_quickStopButton);
		FlowLayoutPanel row = new FlowLayoutPanel { Size = new Size(780, 44), Location = new Point(footer.ClientSize.Width - 794, 8), Anchor = AnchorStyles.Top | AnchorStyles.Left, WrapContents = false, FlowDirection = FlowDirection.LeftToRight, BackColor = Palette.Header, Padding = Padding.Empty, Margin = Padding.Empty, AutoScroll = false };
		_footerTabRow = row;
		footer.Controls.Add(row);
		_dashboardTab = CreateBottomTab("MACRO", 130, delegate { ShowPage(MacroMode.Dashboard); });
		_editTab = CreateBottomTab("EDIT MACROS", 144, delegate { ShowPage(MacroMode.DoubleEdit); });
		_buildTab = CreateBottomTab("BUILD MACROS", 160, delegate { ShowPage(MacroMode.AutoPlace); });
		_toolsTab = CreateBottomTab("TWEAKS", 108, OpenTweaksPage);
		_settingsTab = CreateBottomTab("SETTINGS", 110, delegate { ShowPage(MacroMode.Settings); });
		_dashboardTab.NavigationGlyph = "⌨";
		_editTab.NavigationGlyph = "✎";
		_buildTab.NavigationGlyph = "⌂";
		_toolsTab.NavigationGlyph = "⚡";
		_settingsTab.NavigationGlyph = "⚙";
		row.Controls.Add(_dashboardTab);
		row.Controls.Add(_editTab);
		row.Controls.Add(_buildTab);
		row.Controls.Add(_toolsTab);
		row.Controls.Add(_settingsTab);
		// Quick Guide is intentionally kept in the header and in each macro's info button.
		// The last footer slot is reserved for About, matching the original layout.
		_aboutTab = CreateBottomTab("ABOUT", 92, delegate { ShowPage(MacroMode.AboutUs); });
		_aboutTab.NavigationGlyph = "i";
		row.Controls.Add(_aboutTab);
		footer.SizeChanged += delegate { LayoutFooterTabs(footer); };
		LayoutFooterTabs(footer);
		return footer;
	}

	private void OpenTweaksPage()
	{
		if (!HasTweaksAccess)
		{
			ShowTweaksRankRequired();
			return;
		}
		ShowPage(MacroMode.Tools);
		if (_tweakPage != null && !_tweakPage.IsDisposed)
		{
			_tweakPage.BringToFront();
			_tweakPage.Invalidate();
		}
	}

	private void LayoutFooterTabs(Control footer)
	{
		if (_footerTabRow == null)
		{
			return;
		}
		int footerWidth = Math.Max(0, footer.ClientSize.Width);
		// Keep the action buttons and the navigation strip in separate regions.
		// The previous centered strip started at x=333 on a 1440px footer, which
		// covered TOGGLE F8 and clipped the MACRO label to "CRO".
		bool compact = footerWidth < 1120;
		int rowLeft = compact ? 12 : 424;
		int rowWidth = compact
			? Math.Max(0, Math.Min(780, footerWidth - 24))
			: Math.Max(0, Math.Min(780, footerWidth - rowLeft - 14));
		_footerTabRow.Size = new Size(rowWidth, 44);
		_footerTabRow.Location = new Point(compact ? Math.Max(12, (footerWidth - rowWidth) / 2) : rowLeft, 8);

		// On narrow windows the full-width tab strip gets priority, so the optional
		// footer branding/start controls never cover the tab names.
		if (_footerBrandLabel != null) _footerBrandLabel.Visible = !compact;
		if (_startSelectedButton != null) _startSelectedButton.Visible = !compact;
		if (_quickStopButton != null) _quickStopButton.Visible = !compact;

		RoundedButton[] tabs = _footerTabRow.Controls.OfType<RoundedButton>().ToArray();
		if (tabs.Length == 0)
		{
			return;
		}
		int[] preferred = { 130, 144, 160, 108, 110, 92 };
		int marginTotal = tabs.Length * 6;
		int contentWidth = Math.Max(0, rowWidth - marginTotal);
		int preferredTotal = preferred.Take(tabs.Length).Sum();
		for (int i = 0; i < tabs.Length; i++)
		{
			int width = preferred.Length == tabs.Length
				? (int)Math.Round((double)contentWidth * preferred[i] / preferredTotal)
				: Math.Max(72, contentWidth / tabs.Length);
			tabs[i].Margin = new Padding(3, 0, 3, 0);
			tabs[i].Size = new Size(Math.Max(72, width), 42);
			tabs[i].Font = new Font(Palette.FontFamily, rowWidth < 700 ? 6.7f : 7.5f, FontStyle.Bold);
		}
	}

	private RoundedButton CreateBottomTab(string text, int width, Action action)
	{
		RoundedButton button = new RoundedButton
		{
			Size = new Size(width, 42), Text = text, FillColor = Palette.Sidebar,
			HoverColor = Palette.CardAlt, TextColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 7, NavigationStyle = true, MacroSelectable = false,
			Margin = new Padding(3, 0, 3, 0)
		};
		button.Click += delegate { action(); };
		return button;
	}

	private Control BuildHeader()
	{
		PremiumHeaderPanel obj = new PremiumHeaderPanel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Header,
			Controls = 
			{
				(Control?)new PictureBox
				{
					Location = new Point(18, 6),
					Size = new Size(136, 56),
					Image = _brandLogo,
					SizeMode = PictureBoxSizeMode.Zoom,
					BackColor = Color.Transparent
				},
				(Control?)new Label
				{
					AutoSize = true,
					Location = new Point(163, 28),
					Text = "SZENDO MACRO",
					ForeColor = Palette.White,
					Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold)
				},
				(Control?)new Panel
				{
					Location = new Point(286, 17),
					Size = new Size(1, 34),
					BackColor = Palette.Border
				},
				(Control?)new Label
				{
					AutoSize = true,
					Location = new Point(302, 8),
					Text = "PROFILE",
					ForeColor = Palette.Muted,
					Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold)
				}
			}
		};
		_profileCombo = new ComboBox
		{
			Location = new Point(298, 27),
			Size = new Size(164, 29),
			DropDownStyle = ComboBoxStyle.DropDownList,
			FlatStyle = FlatStyle.Flat,
			DrawMode = DrawMode.OwnerDrawFixed,
			ItemHeight = 20,
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			IntegralHeight = false,
			DropDownHeight = 240
		};
		RefreshProfileCombo();
		_profileCombo.DrawItem += DrawProfileComboItem;
		_profileCombo.SelectedIndexChanged += delegate
		{
			ChangeProfileFromCombo();
		};
		obj.Controls.Add(_profileCombo);
		AddDarkComboArrow(_profileCombo, obj);
		_profileMenu = new ContextMenuStrip
		{
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 9f, FontStyle.Regular),
			Padding = new Padding(4),
			ShowImageMargin = false,
			Renderer = new ToolStripProfessionalRenderer(new ProfileMenuColorTable())
		};
		AddProfileMenuItem("Create profile", AddProfile);
		AddProfileMenuItem("Duplicate profile", DuplicateProfile);
		AddProfileMenuItem("Rename profile", RenameCurrentProfile);
		_profileMenu.Items.Add(new ToolStripSeparator());
		AddProfileMenuItem("Export profile...", ExportCurrentProfile);
		AddProfileMenuItem("Import profile...", ImportProfile);
		_profileMenu.Items.Add(new ToolStripSeparator());
		AddProfileMenuItem("Delete profile", DeleteCurrentProfile).ForeColor = Color.FromArgb(255, 143, 132);
		_profileActionsButton = new RoundedButton
		{
			Location = new Point(470, 27),
			Size = new Size(112, 29),
			Text = "PROFILE TOOLS",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 7,
			AccessibleName = "Profile tools",
			AccessibleDescription = "Create, copy, rename, export, import, or delete a profile."
		};
		_profileActionsButton.Click += delegate
		{
			_profileMenu.Show(_profileActionsButton, new Point(0, _profileActionsButton.Height));
		};
		_toolTip.SetToolTip(_profileActionsButton, _profileActionsButton.AccessibleDescription);
		obj.Controls.Add(_profileActionsButton);
		_helpButton = new RoundedButton
		{
			Location = new Point(590, 27),
			Size = new Size(82, 29),
			Text = "QUICK GUIDE",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 6.8f, FontStyle.Bold),
			CornerRadius = 7
		};
		_helpButton.Click += delegate
		{
			ShowQuickStart();
		};
		_toolTip.SetToolTip(_helpButton, "Quick Start guide");
		obj.Controls.Add(_helpButton);
		RoundedPanel roundedPanel = MakeCard(1054, 18, 132, 34, Palette.Card);
		roundedPanel.Radius = 14;
		_sidebarDot.Location = new Point(12, 12);
		_sidebarDot.Size = new Size(10, 10);
		_sidebarDot.DotColor = Palette.Green;
		_sidebarDot.Pulse = _isActive;
		roundedPanel.Controls.Add(_sidebarDot);
		_headerStatus.AutoSize = false;
		_headerStatus.Location = new Point(30, 5);
		_headerStatus.Size = new Size(88, 24);
		_headerStatus.TextAlign = ContentAlignment.MiddleLeft;
		_headerStatus.Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold);
		roundedPanel.Controls.Add(_headerStatus);
		obj.Controls.Add(roundedPanel);
		RoundedButton roundedButton = new RoundedButton
		{
			Location = new Point(1196, 18),
			Size = new Size(130, 34),
			Text = "SAVE BINDS",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 8
		};
		roundedButton.Click += delegate
		{
			SaveSettings(manual: true);
		};
		obj.Controls.Add(roundedButton);
		_minimizeWindowButton = CreateWindowButton("—", Point.Empty, close: false);
		_fullscreenWindowButton = CreateWindowButton("□", Point.Empty, close: false, fullscreen: true);
		_closeWindowButton = CreateWindowButton("×", Point.Empty, close: true);
		obj.Controls.Add(_minimizeWindowButton);
		obj.Controls.Add(_fullscreenWindowButton);
		obj.Controls.Add(_closeWindowButton);
		obj.SizeChanged += delegate { PositionWindowButtons(obj); };
		PositionWindowButtons(obj);
		return obj;
	}

	private void PositionWindowButtons(Control header)
	{
		if (_minimizeWindowButton == null || _fullscreenWindowButton == null || _closeWindowButton == null)
		{
			return;
		}
		int margin = Math.Max(6, _closeWindowButton.Width / 4);
		int gap = Math.Max(4, _closeWindowButton.Width / 5);
		int top = Math.Max(6, (_closeWindowButton.Height * 2) / 7);
		int right = header.ClientSize.Width - margin;
		if (right <= margin)
		{
			return;
		}
		_closeWindowButton.Location = new Point(right - _closeWindowButton.Width, top);
		right = _closeWindowButton.Left - gap;
		_fullscreenWindowButton.Location = new Point(right - _fullscreenWindowButton.Width, top);
		right = _fullscreenWindowButton.Left - gap;
		_minimizeWindowButton.Location = new Point(right - _minimizeWindowButton.Width, top);
	}

	private void ToggleFullscreen()
	{
		if (_isFullscreen)
		{
			_isFullscreen = false;
			base.WindowState = FormWindowState.Normal;
			base.TopMost = _topMostBeforeFullscreen;
			if (_windowedBounds.Width > 0 && _windowedBounds.Height > 0)
			{
				base.Bounds = _windowedBounds;
			}
		}
		else
		{
			_windowedBounds = base.WindowState == FormWindowState.Normal ? base.Bounds : base.RestoreBounds;
			_topMostBeforeFullscreen = base.TopMost;
			_isFullscreen = true;
			base.WindowState = FormWindowState.Normal;
			base.TopMost = true;
			base.Bounds = Screen.FromControl(this).Bounds;
		}
		UpdateFullscreenButton();
		RoundedGeometry.UpdateRegion(this, _isFullscreen ? 0 : Palette.ScaleCornerRadius(12));
	}

	private void UpdateFullscreenButton()
	{
		if (_fullscreenWindowButton != null && !_fullscreenWindowButton.IsDisposed)
		{
			_fullscreenWindowButton.Text = _isFullscreen ? "❐" : "□";
			_fullscreenWindowButton.AccessibleName = _isFullscreen ? "Exit fullscreen" : "Fullscreen";
			_toolTip.SetToolTip(_fullscreenWindowButton, _isFullscreen ? "Exit fullscreen" : "Fullscreen");
		}
	}

	private ToolStripMenuItem AddProfileMenuItem(string text, Action action)
	{
		ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(text)
		{
			Padding = new Padding(8, 6, 8, 6),
			AccessibleName = text
		};
		toolStripMenuItem.Click += delegate
		{
			action();
		};
		_profileActionItems.Add(toolStripMenuItem);
		_profileMenu.Items.Add(toolStripMenuItem);
		return toolStripMenuItem;
	}

	private static void DrawProfileComboItem(object? sender, DrawItemEventArgs e)
	{
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush brush = new SolidBrush(((e.State & DrawItemState.Selected) != DrawItemState.None) ? Palette.CardAlt : Palette.CardSolid))
		{
			e.Graphics.FillRectangle(brush, e.Bounds);
		}
		if (e.Index < 0)
		{
			return;
		}
		ComboBox comboBox = (ComboBox)sender;
		using SolidBrush solidBrush = new SolidBrush(((e.State & DrawItemState.Disabled) != DrawItemState.None) ? Palette.Muted : Palette.White);
		Rectangle bounds = Rectangle.Inflate(e.Bounds, -8, 0);
		TextRenderer.DrawText(e.Graphics, comboBox.GetItemText(comboBox.Items[e.Index]), comboBox.Font, bounds, solidBrush.Color, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
	}

	private static void AddDarkComboArrow(ComboBox comboBox, Control parent)
	{
		Panel arrow = new Panel
		{
			Size = new Size(22, Math.Max(18, comboBox.Height)),
			BackColor = Palette.CardSolid,
			Cursor = Cursors.Hand,
			AccessibleRole = AccessibleRole.PushButton,
			AccessibleName = "Open list",
			TabStop = false
		};
		void UpdateBounds(object? _, EventArgs __)
		{
			arrow.Location = new Point(comboBox.Right - arrow.Width - 1, comboBox.Top + Math.Max(0, (comboBox.Height - arrow.Height) / 2));
			arrow.Enabled = comboBox.Enabled;
		}
		bool hovered = false;
		arrow.Paint += delegate(object? _, PaintEventArgs e)
		{
			Color surface = hovered ? Palette.CardAlt : Palette.CardSolid;
			using SolidBrush brush = new SolidBrush(surface);
			e.Graphics.FillRectangle(brush, arrow.ClientRectangle);
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			float cx = arrow.ClientSize.Width / 2f;
			float cy = arrow.ClientSize.Height / 2f;
			using Pen pen = new Pen(arrow.Enabled ? Palette.Teal : Palette.Muted, 1.8f)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			};
			e.Graphics.DrawLines(pen, new[] { new PointF(cx - 4, cy - 1), new PointF(cx, cy + 3), new PointF(cx + 4, cy - 1) });
		};
		arrow.MouseEnter += delegate
		{
			hovered = true;
			arrow.Invalidate();
		};
		arrow.MouseLeave += delegate
		{
			hovered = false;
			arrow.Invalidate();
		};
		arrow.Click += delegate
		{
			if (comboBox.Enabled)
			{
				comboBox.Focus();
				comboBox.DroppedDown = !comboBox.DroppedDown;
			}
		};
		comboBox.LocationChanged += UpdateBounds;
		comboBox.SizeChanged += UpdateBounds;
		comboBox.EnabledChanged += UpdateBounds;
		parent.Controls.Add(arrow);
		arrow.BringToFront();
		UpdateBounds(null, EventArgs.Empty);
	}

	private static void AddDarkNumericArrow(NumericUpDown input, Control parent)
	{
		Panel arrow = new Panel
		{
			Size = new Size(22, Math.Max(18, input.Height - 2)),
			BackColor = Palette.CardSolid,
			Cursor = Cursors.Hand,
			AccessibleRole = AccessibleRole.SpinButton,
			AccessibleName = "Adjust delay",
			TabStop = false
		};
		bool hovered = false;
		int hoveredHalf = 0;
		int pressedDirection = 0;
		Timer repeat = new Timer { Interval = 400 };
		void UpdateBounds(object? _, EventArgs __)
		{
			arrow.Location = new Point(input.Right - arrow.Width - 2, input.Top + Math.Max(1, (input.Height - arrow.Height) / 2));
			arrow.Enabled = input.Enabled;
		}
		void ChangeValue()
		{
			if (!input.Enabled || pressedDirection == 0)
			{
				return;
			}
			if (pressedDirection > 0)
			{
				input.UpButton();
			}
			else
			{
				input.DownButton();
			}
		}
		repeat.Tick += delegate
		{
			repeat.Interval = 80;
			ChangeValue();
		};
		arrow.Paint += delegate(object? _, PaintEventArgs e)
		{
			int half = arrow.ClientSize.Height / 2;
			using SolidBrush background = new SolidBrush(Palette.CardSolid);
			e.Graphics.FillRectangle(background, arrow.ClientRectangle);
			if (hovered)
			{
				using SolidBrush highlight = new SolidBrush(Palette.CardAlt);
				e.Graphics.FillRectangle(highlight, new Rectangle(0, hoveredHalf == 0 ? 0 : half, arrow.ClientSize.Width, Math.Max(1, half)));
			}
			using Pen divider = new Pen(Palette.Border, 1f);
			e.Graphics.DrawLine(divider, 5, half, arrow.ClientSize.Width - 5, half);
			using Pen glyph = new Pen(arrow.Enabled ? Palette.Teal : Palette.Muted, 1.7f)
			{
				StartCap = LineCap.Round,
				EndCap = LineCap.Round
			};
			float centerX = arrow.ClientSize.Width / 2f;
			float upperY = half / 2f;
			float lowerY = half + half / 2f;
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			e.Graphics.DrawLines(glyph, new[] { new PointF(centerX - 4, upperY + 2), new PointF(centerX, upperY - 2), new PointF(centerX + 4, upperY + 2) });
			e.Graphics.DrawLines(glyph, new[] { new PointF(centerX - 4, lowerY - 2), new PointF(centerX, lowerY + 2), new PointF(centerX + 4, lowerY - 2) });
		};
		arrow.MouseEnter += delegate
		{
			hovered = true;
			arrow.Invalidate();
		};
		arrow.MouseLeave += delegate
		{
			hovered = false;
			hoveredHalf = 0;
			pressedDirection = 0;
			repeat.Stop();
			arrow.Invalidate();
		};
		arrow.MouseMove += delegate(object? _, MouseEventArgs e)
		{
			int half = e.Y < arrow.ClientSize.Height / 2 ? 0 : 1;
			if (hoveredHalf != half)
			{
				hoveredHalf = half;
				arrow.Invalidate();
			}
		};
		arrow.MouseDown += delegate(object? _, MouseEventArgs e)
		{
			if (e.Button != MouseButtons.Left || !input.Enabled)
			{
				return;
			}
			pressedDirection = e.Y < arrow.ClientSize.Height / 2 ? 1 : -1;
			input.Focus();
			ChangeValue();
			repeat.Interval = 400;
			repeat.Start();
		};
		arrow.MouseUp += delegate
		{
			pressedDirection = 0;
			repeat.Stop();
		};
		arrow.MouseWheel += delegate(object? _, MouseEventArgs e)
		{
			if (input.Enabled && e.Delta != 0)
			{
				if (e.Delta > 0) input.UpButton(); else input.DownButton();
			}
		};
		input.LocationChanged += UpdateBounds;
		input.SizeChanged += UpdateBounds;
		input.EnabledChanged += UpdateBounds;
		arrow.Disposed += delegate
		{
			repeat.Stop();
			repeat.Dispose();
		};
		parent.Controls.Add(arrow);
		arrow.BringToFront();
		UpdateBounds(null, EventArgs.Empty);
	}

	private RoundedButton CreateWindowButton(string text, Point location, bool close, bool fullscreen = false)
	{
		RoundedButton roundedButton = new RoundedButton();
		roundedButton.Location = location;
		roundedButton.Size = new Size(30, 28);
		roundedButton.Text = text;
		roundedButton.FillColor = Palette.Card;
		roundedButton.HoverColor = (close ? Color.FromArgb(168, 57, 57) : Palette.CardAlt);
		roundedButton.GlowColor = close ? Color.FromArgb(255, 95, 88) : Palette.Green;
		roundedButton.TextColor = Palette.White;
		roundedButton.Font = new Font(Palette.FontFamily, close ? 14f : 12f, FontStyle.Regular);
		roundedButton.AccessibleName = (fullscreen ? "Fullscreen" : (close ? "Close" : "Minimize"));
		_toolTip.SetToolTip(roundedButton, roundedButton.AccessibleName);
		roundedButton.Click += delegate
		{
			if (close)
			{
				Close();
			}
			else if (fullscreen)
			{
				ToggleFullscreen();
			}
			else
			{
				base.WindowState = FormWindowState.Minimized;
			}
		};
		return roundedButton;
	}

	private void InitializeTrayIcon()
	{
		_trayMenu = new ContextMenuStrip
		{
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 9f, FontStyle.Regular),
			Padding = new Padding(6),
			ShowImageMargin = false,
			ShowCheckMargin = false,
			ShowItemToolTips = true,
			CanOverflow = false,
			DropShadowEnabled = true,
			Renderer = new TrayMenuRenderer(_brandLogo)
		};
		_trayMenu.Opened += delegate
		{
			RoundedGeometry.UpdateRegion(_trayMenu, 12);
		};
		ToolStripMenuItem value = CreateTrayMenuItem("SZENDO TWEAKS", "brand", 62, enabled: false);
		ToolStripMenuItem toolStripMenuItem = CreateTrayMenuItem("READY", "status", 42, enabled: false);
		toolStripMenuItem.AccessibleDescription = "Profile · " + _activeProfile;
		_trayStatusItem = toolStripMenuItem;
		ToolStripMenuItem value2 = CreateTrayMenuItem("QUICK ACTIONS", "section", 28, enabled: false);
		ToolStripMenuItem toolStripMenuItem2 = CreateTrayMenuItem("Open application", "open", 42);
		toolStripMenuItem2.AccessibleDescription = "Bring the Szendo Tweaks window to the front";
		toolStripMenuItem2.Click += delegate
		{
			RestoreFromTray();
		};
		_trayQuickStopItem = CreateTrayMenuItem("Start selected macros", "toggle", 42);
		_trayQuickStopItem.Click += delegate
		{
			ActivateQuickStop();
		};
		ToolStripMenuItem toolStripMenuItem3 = CreateTrayMenuItem("Quit application", "exit", 42);
		toolStripMenuItem3.AccessibleDescription = "Close Szendo Tweaks";
		toolStripMenuItem3.Click += delegate
		{
			ExitFromTray();
		};
		_trayMenu.Items.Add(value);
		_trayMenu.Items.Add(toolStripMenuItem);
		_trayMenu.Items.Add(CreateTraySeparator());
		_trayMenu.Items.Add(value2);
		_trayMenu.Items.Add(toolStripMenuItem2);
		_trayMenu.Items.Add(_trayQuickStopItem);
		_trayMenu.Items.Add(CreateTraySeparator());
		_trayMenu.Items.Add(toolStripMenuItem3);
		_trayIcon = new NotifyIcon
		{
			Icon = (base.Icon ?? SystemIcons.Application),
			Text = "Szendo Macro",
			ContextMenuStrip = _trayMenu,
			Visible = false
		};
		_trayIcon.DoubleClick += delegate
		{
			RestoreFromTray();
		};
		_trayIcon.MouseClick += delegate(object? _, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				RestoreFromTray();
			}
		};
		UpdateQuickStopCaption();
	}

	private static ToolStripMenuItem CreateTrayMenuItem(string text, string role, int height, bool enabled = true)
	{
		return new ToolStripMenuItem(text)
		{
			AutoSize = false,
			Size = new Size(286, height),
			Margin = new Padding(2),
			Padding = Padding.Empty,
			TextAlign = ContentAlignment.MiddleLeft,
			Enabled = enabled,
			ForeColor = Palette.White,
			Tag = role,
			AccessibleName = text
		};
	}

	private static ToolStripSeparator CreateTraySeparator()
	{
		return new ToolStripSeparator
		{
			AutoSize = false,
			Size = new Size(286, 9),
			Margin = new Padding(2, 3, 2, 3)
		};
	}

	private void UpdateTrayStatus()
	{
		if (_trayStatusItem != null)
		{
			string text = string.Join(", ", _activeModes.OrderBy((MacroMode mode) => mode).Select(ModeTitle));
			_trayStatusItem.Text = (_isActive ? ("ACTIVE  ·  " + text) : ("READY  ·  PROFILE: " + _activeProfile));
			_trayStatusItem.AccessibleDescription = (_isActive ? text : ("Profile · " + _activeProfile));
			UpdateTrayQuickStopCaption();
		}
	}

	private void RestoreFromTray()
	{
		if (_trayIcon != null)
		{
			_trayIcon.Visible = false;
		}
		base.ShowInTaskbar = true;
		Show();
		base.WindowState = FormWindowState.Normal;
		Activate();
		_ = RunUiActionAsync(RefreshAccessAfterTrayRestoreAsync, "Discord verification after tray restore");
	}

	private async Task RefreshAccessAfterTrayRestoreAsync()
	{
		if (AppBuild.IsDeveloperBuild || _rankRefreshInProgress || IsDisposed || Disposing)
		{
			return;
		}

		_rankRefreshInProgress = true;
		_membershipCheckTimer.Stop();
		bool terminate = false;
		try
		{
			bool trayStillMember = await DiscordMembershipGate.CheckMembershipAsync(force: false);
			if (!trayStillMember)
			{
				StopMacro();
				trayStillMember = await TryRestoreMembershipAsync(alreadyCheckedNotMember: true);
				if (IsDisposed || Disposing)
				{
					terminate = true;
					return;
				}
			}
			if (!trayStillMember)
			{
				_membershipCheckFailures = 0;
				terminate = true;
				Application.Exit();
				return;
			}

			_membershipCheckFailures = 0;
			if (AppBuild.IsDeveloperBuild)
			{
				ApplyLicenseAccess(LicenseTier.Dev, "DEV BUILD: all modules and configuration are unlocked.");
				return;
			}

			LicenseTier tier = DiscordMembershipGate.CurrentRank;
			ApplyLicenseAccess(tier, GetDiscordRankStatus(tier));
		}
		catch (Exception exception)
		{
			_membershipCheckFailures++;
			Program.RecordRecoverableException(exception, "Discord verification after tray restore");
			if (_membershipCheckFailures >= 3)
			{
				StopMacro();
				DiscordMembershipGate.MarkMembershipUnavailable();
				_licenseStatusMessage = "Discord verification is unavailable. Macros are paused and the app will keep retrying.";
			}
			else
			{
				_licenseStatusMessage = _licenseTier == LicenseTier.None
					? "Discord verification is temporarily unavailable. Retrying automatically."
					: "Using the last confirmed rank while Discord reconnects.";
			}
			RefreshLicenseControls();
			SetStatus();
		}
		finally
		{
			_rankRefreshInProgress = false;
			if (!terminate && !IsDisposed && !Disposing)
			{
				_membershipCheckTimer.Start();
			}
		}
	}

	private void ExitFromTray()
	{
		_exitRequested = true;
		Close();
	}

	private void ActivateQuickStop()
	{
		if (_isActive)
		{
			StopMacro();
			ShowQuickStopNotification();
		}
		else
		{
			StartSelectedMacros();
		}
	}

	private void ShowQuickStopNotification()
	{
		if (_trayIcon == null)
		{
			return;
		}
		bool visible = _trayIcon.Visible;
		_trayIcon.Visible = true;
		_trayIcon.ShowBalloonTip(2200, "Quick Stop", "All active macros have been stopped.", ToolTipIcon.Info);
		if (!visible)
		{
			if (_trayNotificationTimer == null)
			{
				_trayNotificationTimer = new Timer
				{
					Interval = 3000
				};
			}
			_trayNotificationTimer.Stop();
			_trayNotificationTimer.Tick -= HideTemporaryTrayIcon;
			_trayNotificationTimer.Tick += HideTemporaryTrayIcon;
			_trayNotificationTimer.Start();
		}
	}

	private void HideTemporaryTrayIcon(object? sender, EventArgs e)
	{
		_trayNotificationTimer?.Stop();
		if (base.Visible && !_exitRequested && _trayIcon != null)
		{
			_trayIcon.Visible = false;
		}
	}

	private void HandleFormClosing(object? sender, FormClosingEventArgs e)
	{
		StopAmbientAnimations(this);
		if (e.CloseReason == CloseReason.UserClosing && !_exitRequested && _minimizeToTrayOnClose)
		{
			e.Cancel = true;
			base.ShowInTaskbar = false;
			Hide();
			if (_trayIcon != null)
			{
				_trayIcon.Visible = true;
				_trayIcon.ShowBalloonTip(1800, "Szendo Macro", "The app is still running. Right-click the tray icon and choose Exit (X) to quit.", ToolTipIcon.Info);
			}
			SaveSettings();
		}
		else
		{
			if (e.CloseReason == CloseReason.UserClosing || _exitRequested)
			{
				base.ShowInTaskbar = false;
				Hide();
			}
			StopMacro();
			SaveSettings();
			if (_trayIcon != null)
			{
				_trayIcon.Visible = false;
			}
		}
	}

	private static void StopAmbientAnimations(Control root)
	{
		if (root is PremiumHeaderPanel header)
		{
			header.StopAmbientAnimation();
		}
		if (root is PremiumSidebarPanel sidebar)
		{
			sidebar.StopAmbientAnimation();
		}
		foreach (Control child in root.Controls)
		{
			StopAmbientAnimations(child);
		}
	}

	private void EnableWindowDrag(Control control)
	{
		if (!(control is ButtonBase) && !(control is ComboBox) && !(control is TextBoxBase) && !(control is NumericUpDown))
		{
			control.MouseDown += delegate(object? _, MouseEventArgs e)
			{
				if (e.Button == MouseButtons.Left)
				{
					Native.ReleaseCapture();
					Native.SendMessage(base.Handle, 161, new IntPtr(2), IntPtr.Zero);
				}
			};
		}
		foreach (Control control2 in control.Controls)
		{
			EnableWindowDrag(control2);
		}
	}

	private Control BuildSidebar()
	{
		PremiumSidebarPanel premiumSidebarPanel = new PremiumSidebarPanel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Sidebar
		};
		TableLayoutPanel tableLayoutPanel = new TableLayoutPanel
		{
			Dock = DockStyle.Fill,
			ColumnCount = 1,
			RowCount = 4,
			Margin = Padding.Empty,
			Padding = Padding.Empty,
			BackColor = Palette.Sidebar
		};
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 108f));
		tableLayoutPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 164f));
		premiumSidebarPanel.Controls.Add(tableLayoutPanel);
		Panel panel = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Sidebar
		};
		panel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 18),
			Text = "MACRO WORKSPACE",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold)
		});
		tableLayoutPanel.Controls.Add(panel, 0, 0);
		MacroListScrollPanel macroListScrollPanel = new MacroListScrollPanel
		{
			Dock = DockStyle.Fill
		};
		MacroMode[] array = new MacroMode[8]
		{
			MacroMode.Drag,
			MacroMode.Pickup,
			MacroMode.PickaxeEdit,
			MacroMode.ShotgunEdit,
			MacroMode.SprintEdit,
			MacroMode.AutoPlace,
			MacroMode.DoubleEdit,
			MacroMode.ResetBuilding
		};
		macroListScrollPanel.SetContentHeight(8 + array.Length * 56);
		for (int i = 0; i < array.Length; i++)
		{
			AddNavButton(macroListScrollPanel, array[i], ModeTitle(array[i]), 4 + i * 56);
		}
		tableLayoutPanel.Controls.Add(macroListScrollPanel, 0, 1);
		Panel panel2 = new Panel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Sidebar
		};
		AddNavButton(panel2, MacroMode.AboutUs, "About Us", 0, selectable: false);
		AddNavButton(panel2, MacroMode.Settings, "Settings", 52, selectable: false);
		tableLayoutPanel.Controls.Add(panel2, 0, 2);
		RoundedPanel roundedPanel = MakeCard(0, 0, 236, 164, Palette.Card);
		roundedPanel.Dock = DockStyle.Fill;
		roundedPanel.Margin = Padding.Empty;
		tableLayoutPanel.Controls.Add(roundedPanel, 0, 3);
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(17, 14),
			Text = "PROFILE STATUS",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold)
		});
		_sidebarStatus.Location = new Point(17, 40);
		_sidebarStatus.AutoSize = true;
		_sidebarStatus.Text = "Ready";
		_sidebarStatus.ForeColor = Palette.White;
		_sidebarStatus.Font = new Font(Palette.FontFamily, 13f, FontStyle.Bold);
		roundedPanel.Controls.Add(_sidebarStatus);
		_startSelectedButton = new RoundedButton
		{
			Location = new Point(126, 36),
			Size = new Size(92, 36),
			Text = "START ALL",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 8
		};
		_startSelectedButton.Click += delegate
		{
			ToggleSelectedMacros();
		};
		roundedPanel.Controls.Add(_startSelectedButton);
		_sidebarDetail.Location = new Point(17, 70);
		_sidebarDetail.AutoSize = false;
		_sidebarDetail.Size = new Size(104, 30);
		_sidebarDetail.Text = "Settings saved locally";
		_sidebarDetail.ForeColor = Palette.Muted;
		_sidebarDetail.Font = new Font(Palette.FontFamily, 7.5f);
		roundedPanel.Controls.Add(_sidebarDetail);
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(126, 76),
			Text = "START / STOP",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold)
		});
		_quickStopButton = new RoundedButton
		{
			Location = new Point(126, 92),
			Size = new Size(92, 29),
			Text = "TOGGLE: F8",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 7,
			AccessibleName = "Start and stop bind",
			AccessibleDescription = "This key starts the selected macros when idle and stops all running macros when pressed again."
		};
		_quickStopButton.Click += delegate
		{
			CaptureOutput("Quick Stop bind", delegate(OutputBind bind)
			{
				_quickStopBind = bind;
				UpdateQuickStopCaption();
				SaveSettings();
			}, delegate
			{
				_quickStopBind = OutputBind.Keyboard(Keys.None);
				UpdateQuickStopCaption();
				SaveSettings();
			}, allowMouseButtons: false);
		};
		_bindingControls.Add(_quickStopButton);
		roundedPanel.Controls.Add(_quickStopButton);
		UpdateQuickStopCaption();
		_saveIndicator.AutoSize = true;
		_saveIndicator.Location = new Point(17, 137);
		_saveIndicator.Text = "●  AUTO-SAVED";
		_saveIndicator.ForeColor = Palette.Green;
		_saveIndicator.Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold);
		roundedPanel.Controls.Add(_saveIndicator);
		return premiumSidebarPanel;
	}

	private void AddNavButton(Control parent, MacroMode mode, string text, int top, bool selectable = true)
	{
		RoundedButton roundedButton = new RoundedButton();
		roundedButton.Location = new Point(16, top);
		roundedButton.Size = new Size(200, 48);
		roundedButton.Text = text;
		roundedButton.NavigationStyle = true;
		RoundedButton roundedButton2 = roundedButton;
		bool flag = selectable;
		if (flag)
		{
			MacroMode macroMode = mode;
			bool flag2 = (uint)(macroMode - 6) <= 1u;
			flag = !flag2;
		}
		roundedButton2.MacroSelectable = flag;
		roundedButton.MacroSelected = _selectedModes.Contains(mode);
		roundedButton.FillColor = Palette.Sidebar;
		roundedButton.HoverColor = Palette.CardAlt;
		roundedButton.TextColor = Palette.Muted;
		roundedButton.Font = new Font(Palette.FontFamily, 9f, FontStyle.Bold);
		roundedButton.NavigationLocked = (mode == MacroMode.ResetBuilding && !HasResetBuildingAccess)
			|| (mode == MacroMode.Settings && !HasSettingsAccess);
		roundedButton.NavigationGlyph = mode switch
		{
			MacroMode.Drag => "01", 
			MacroMode.Pickup => "02", 
			MacroMode.PickaxeEdit => "03", 
			MacroMode.ShotgunEdit => "04", 
			MacroMode.SprintEdit => "05", 
			MacroMode.AutoPlace => "06", 
			MacroMode.DoubleEdit => "07", 
			MacroMode.ResetBuilding => "08", 
			MacroMode.AboutUs => "i", 
			MacroMode.Settings => "⚙", 
			MacroMode.Tools => "⚡",
			_ => "•", 
		};
		RoundedButton button = roundedButton;
		button.AccessibleDescription = mode == MacroMode.ResetBuilding && !HasResetBuildingAccess
			? "Locked. An active VIP, Booster, Owner, or Dev rank is required."
			: mode == MacroMode.Settings && !HasSettingsAccess
				? "Settings are locked. This page remains available for rank activation. Booster, Owner, or Dev unlocks settings."
				: (button.MacroSelectable ? "Click to open. Use the small square on the right, or Ctrl+Space, to include in Start All." : ("Open " + text));
		button.MacroSelectionChanged += delegate
		{
			if (button.MacroSelected)
			{
				_selectedModes.Add(mode);
			}
			else
			{
				_selectedModes.Remove(mode);
			}
			if (_dashboardSelections.TryGetValue(mode, out SettingsCheckBox? dashboardSelection))
			{
				dashboardSelection.Checked = button.MacroSelected;
			}
			if (!_applyingSettings)
			{
				SaveSettings();
			}
		};
		button.Click += delegate
		{
			ShowPage(mode);
		};
		parent.Controls.Add(button);
		_navButtons[mode] = button;
		_toolTip.SetToolTip(button, button.AccessibleDescription);
	}

	private Control BuildContent()
	{
		_pageHost.Dock = DockStyle.Fill;
		_pageHost.BackColor = Palette.Background;
		_pageHost.Padding = new Padding(28, 26, 28, 24);
		_pageHost.AutoScroll = false;
		_pages[MacroMode.Drag] = BuildDragPage();
		_pages[MacroMode.Pickup] = BuildPickupPage();
		_pages[MacroMode.PickaxeEdit] = BuildPickaxePage();
		_pages[MacroMode.ShotgunEdit] = BuildShotgunPage();
		_pages[MacroMode.SprintEdit] = BuildSprintPage();
		_pages[MacroMode.AutoPlace] = BuildAutoPlacePage();
		_pages[MacroMode.DoubleEdit] = BuildDoubleEditPage();
		_pages[MacroMode.ResetBuilding] = BuildResetBuildingPage();
		_pages[MacroMode.AboutUs] = BuildAboutPage();
		_pages[MacroMode.Settings] = BuildSettingsPage();
		_pages[MacroMode.Dashboard] = BuildDashboardPage();
		_pages[MacroMode.Tools] = BuildToolsPage();
		foreach (Panel value in _pages.Values)
		{
			_pageHost.Controls.Add(value);
		}
		return _pageHost;
	}

	private Panel BuildDashboardPage()
	{
		Panel page = CreatePage("SZENDO MACRO", "Premium input engine · keyboard, mouse, and controller binds.", "LIVE INPUT");
		AddDashboardModuleCard(page, MacroMode.Drag, "DRAG MACRO", "Hold a select edit bind", 0, 98, 302, 108);
		AddDashboardModuleCard(page, MacroMode.Pickup, "PICK UP", "Repeat pickup while held", 0, 220, 302, 108);
		AddDashboardModuleCard(page, MacroMode.AutoPlace, "AUTO PLACE", "Place on configured triggers", 0, 342, 302, 108);
		AddDashboardModuleCard(page, MacroMode.SprintEdit, "SPRINT EDIT", "Sprint after an edit", 0, 464, 302, 108);

		RoundedPanel keyboard = MakeCard(322, 98, 696, 320, Palette.Card);
		keyboard.Controls.Add(new Label { AutoSize = true, Location = new Point(24, 16), Text = "KEYBOARD", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Color.Transparent });
		void AddKeyRow((Keys Key, string Text, int Width)[] entries, int y)
		{
			int rowWidth = entries.Sum(entry => entry.Width) + Math.Max(0, entries.Length - 1) * 3;
			int x = 18 + Math.Max(0, (454 - rowWidth) / 2);
			foreach ((Keys Key, string Text, int Width) entry in entries)
			{
				AddDashboardKeycap(keyboard, entry.Key, entry.Text, new Point(x, y), new Size(entry.Width, 29));
				x += entry.Width + 3;
			}
		}
		AddKeyRow(new[] { (Keys.Escape, "Esc", 35), (Keys.F1, "F1", 30), (Keys.F2, "F2", 30), (Keys.F3, "F3", 30), (Keys.F4, "F4", 30), (Keys.F5, "F5", 30), (Keys.F6, "F6", 30), (Keys.F7, "F7", 30), (Keys.F8, "F8", 30) }, 48);
		AddKeyRow(new[] { (Keys.Oemtilde, "`", 28), (Keys.D1, "1", 28), (Keys.D2, "2", 28), (Keys.D3, "3", 28), (Keys.D4, "4", 28), (Keys.D5, "5", 28), (Keys.D6, "6", 28), (Keys.D7, "7", 28), (Keys.D8, "8", 28), (Keys.D9, "9", 28), (Keys.D0, "0", 28), (Keys.OemMinus, "-", 28), (Keys.Back, "⌫", 32) }, 83);
		AddKeyRow(new[] { (Keys.Tab, "Tab", 42), (Keys.Q, "Q", 30), (Keys.W, "W", 30), (Keys.E, "E", 30), (Keys.R, "R", 30), (Keys.T, "T", 30), (Keys.Y, "Y", 30), (Keys.U, "U", 30), (Keys.I, "I", 30), (Keys.O, "O", 30), (Keys.P, "P", 30), (Keys.OemOpenBrackets, "[", 28) }, 118);
		AddKeyRow(new[] { (Keys.CapsLock, "Caps", 42), (Keys.A, "A", 30), (Keys.S, "S", 30), (Keys.D, "D", 30), (Keys.F, "F", 30), (Keys.G, "G", 30), (Keys.H, "H", 30), (Keys.J, "J", 30), (Keys.K, "K", 30), (Keys.L, "L", 30), (Keys.Enter, "Enter", 42) }, 153);
		AddKeyRow(new[] { (Keys.LShiftKey, "Shift", 48), (Keys.Z, "Z", 30), (Keys.X, "X", 30), (Keys.C, "C", 30), (Keys.V, "V", 30), (Keys.B, "B", 30), (Keys.N, "N", 30), (Keys.M, "M", 30), (Keys.RShiftKey, "Shift", 48) }, 188);
		AddKeyRow(new[] { (Keys.Space, "SPACE", 220) }, 223);
		keyboard.Controls.Add(new Panel { Location = new Point(490, 38), Size = new Size(1, 252), BackColor = Palette.Border });
		keyboard.Controls.Add(new Label { AutoSize = true, Location = new Point(514, 16), Text = "MOUSE", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Color.Transparent });
		RoundedPanel mouse = MakeCard(502, 45, 172, 246, Palette.CardAlt);
		mouse.Radius = 48;
		AddDashboardMouseKeycap(mouse, Keys.LButton, "LMB", new Point(18, 19), new Size(58, 94));
		_mouseWheelKeycap = AddDashboardMouseKeycap(mouse, Keys.MButton, "", new Point(78, 14), new Size(16, 34));
		_mouseWheelKeycap.AccessibleName = "Scroll wheel";
		_mouseWheelKeycap.Paint += delegate(object? _, PaintEventArgs e)
		{
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			Color wheelColor = _mouseWheelKeycap.FillColor == Palette.Green ? Color.FromArgb(5, 20, 8) : Palette.Muted;
			using Pen wheel = new Pen(wheelColor, 1.5f);
			wheel.StartCap = LineCap.Round;
			wheel.EndCap = LineCap.Round;
			e.Graphics.DrawEllipse(wheel, 4, 4, Math.Max(5, _mouseWheelKeycap.ClientSize.Width - 9), Math.Max(12, _mouseWheelKeycap.ClientSize.Height - 9));
			e.Graphics.DrawLine(wheel, 8, 10, 8, 16);
		};
		_toolTip.SetToolTip(_mouseWheelKeycap, "Scroll wheel · live input indicator");
		AddDashboardMouseKeycap(mouse, Keys.RButton, "RMB", new Point(96, 19), new Size(58, 94));
		AddDashboardMouseKeycap(mouse, Keys.XButton1, "X1", new Point(8, 123), new Size(30, 30));
		AddDashboardMouseKeycap(mouse, Keys.XButton2, "X2", new Point(8, 161), new Size(30, 30));
		keyboard.Controls.Add(mouse);
		RoundedPanel deviceStatus = MakeCard(322, 438, 696, 70, Palette.Card);
	#if SZENDO_CONTROLLER_BUILD
		_dashboardKeyboardValue = AddDashboardStatusLine(deviceStatus, "CONTROLLER", "Waiting for controller…", 18);
		_dashboardMouseValue = null;
	#else
		_dashboardKeyboardValue = AddDashboardStatusLine(deviceStatus, "KEYBOARD", InputDeviceCatalog.GetKeyboardSummary(), 5);
		_dashboardMouseValue = AddDashboardStatusLine(deviceStatus, "MOUSE", InputDeviceCatalog.GetMouseSummary(), 34);
	#endif
		page.Controls.Add(keyboard);
		page.Controls.Add(deviceStatus);

		AddDashboardModuleCard(page, MacroMode.ShotgunEdit, "SHOTGUN PULLOUT", "Weapon slot after edit", 1038, 98, 312, 104);
		AddDashboardModuleCard(page, MacroMode.PickaxeEdit, "PICKAXE PULLOUT", "Pickaxe bind after edit", 1038, 216, 312, 104);
		AddDashboardModuleCard(page, MacroMode.DoubleEdit, "DOUBLE EDIT", "Two edit inputs in sequence", 1038, 334, 312, 104);
		AddDashboardModuleCard(page, MacroMode.ResetBuilding, "RESET BUILDING", "Edit then reset", 1038, 452, 312, 104);
		UpdateDashboardMacroBadges();
		return page;
	}

	private void UpdateTelemetry(object? sender, EventArgs e)
	{
		try
		{
			if (_tweakCpuRing == null || _tweakGpuRing == null || _tweakRamRing == null || _tweakCpuRing.IsDisposed || _tweakGpuRing.IsDisposed || _tweakRamRing.IsDisposed) return;
			if (_telemetryReadInProgress) return;
			_telemetryReadInProgress = true;
			_ = RunUiActionAsync(UpdateTelemetryCoreAsync, "System telemetry update");
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			_telemetryReadInProgress = false;
			Program.RecordRecoverableException(exception, "System telemetry update");
		}
	}

	private async Task UpdateTelemetryCoreAsync()
	{
		try
		{
			SystemTelemetrySnapshot snapshot = await Task.Run(SystemTelemetry.Read);
			if (IsDisposed || Disposing) return;
			if (_tweakCpuRing == null || _tweakGpuRing == null || _tweakRamRing == null || _tweakCpuRing.IsDisposed || _tweakGpuRing.IsDisposed || _tweakRamRing.IsDisposed) return;
			_tweakCpuRing.SetValue(snapshot.CpuPercent, "CPU");
			_tweakRamRing.SetValue(snapshot.MemoryPercent, "RAM");
			_tweakGpuRing.SetValue(snapshot.GpuPercent > 0 ? snapshot.GpuPercent : null, "GPU");
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// Telemetry is informational; a hardware query failure must not crash the app.
			Program.RecordRecoverableException(exception, "System telemetry update");
		}
		finally
		{
			_telemetryReadInProgress = false;
		}
	}

	// Every asynchronous UI action is awaited inside this guard instead of an
	// async void event handler. An unexpected failure is written to the crash
	// report folder while the window stays open and usable.
	private async Task RunUiActionAsync(Func<Task> action, string source)
	{
		try
		{
			await action();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, source);
		}
	}

	private int GetTweakContentWidth()
	{
		int viewportWidth = _tweakScrollPanel?.ClientSize.Width ?? _tweakPage?.ClientSize.Width ?? 0;
		if (viewportWidth < 1)
		{
			viewportWidth = base.ClientSize.Width - _pageHost.Padding.Horizontal - 12;
		}
		return Math.Clamp(viewportWidth - 12, 700, TweakMaxContentWidth);
	}

	private Panel BuildToolsPage()
	{
		Panel page = CreatePage("Tweaks", "Reversible input, ping and FPS optimizations plus the BAT reference entries.", "50+ OPTIONS");
		page.AutoScroll = false;
		_tweakPage = page;
		_tweakCards.Clear();
		int tweakContentWidth = GetTweakContentWidth();
		_tweakTelemetryPanel = MakeCard(0, 94, tweakContentWidth, 136, Palette.CardAlt);
		RoundedPanel telemetry = _tweakTelemetryPanel;
		_tweakTelemetryHeading = new Label { AutoSize = true, Location = new Point(20, 12), Text = "LIVE SYSTEM USAGE", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Color.Transparent };
		telemetry.Controls.Add(_tweakTelemetryHeading);
		_tweakCpuRing = new TelemetryRing { Location = new Point(24, 34), Size = new Size(470, 94) };
		_tweakRamRing = new TelemetryRing { Location = new Point(510, 34), Size = new Size(470, 94) };
		_tweakGpuRing = new TelemetryRing { Location = new Point(996, 34), Size = new Size(470, 94) };
		telemetry.Controls.Add(_tweakCpuRing);
		telemetry.Controls.Add(_tweakRamRing);
		telemetry.Controls.Add(_tweakGpuRing);
		page.Controls.Add(telemetry);

		_tweakRestorePanel = MakeCard(0, 244, tweakContentWidth, 62, Palette.Card);
		RoundedPanel restore = _tweakRestorePanel;
		_tweakRestoreDescription = new Label { Location = new Point(20, 12), Size = new Size(1190, 38), Text = "Create an official Windows restore point before applying a tweak. Windows may request administrator permission.", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 8.5f), BackColor = Color.Transparent };
		restore.Controls.Add(_tweakRestoreDescription);
		_tweakRestoreButton = new RoundedButton { Location = new Point(tweakContentWidth - 194, 14), Size = new Size(174, 34), Text = "CREATE RESTORE POINT", FillColor = Palette.CardAlt, HoverColor = Palette.GreenHover, TextColor = Palette.White, Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold), CornerRadius = 7 };
		RoundedButton restoreButton = _tweakRestoreButton;
		restoreButton.Click += delegate { _ = RunUiActionAsync(CreateRestorePointAsync, "Creating a restore point"); };
		restore.Controls.Add(restoreButton);
		page.Controls.Add(restore);

		_tweakFilterCaption = new Label { AutoSize = true, Location = new Point(0, 326), Text = "FILTER", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Color.Transparent };
		page.Controls.Add(_tweakFilterCaption);
		_tweakFilterButtons = new FlowLayoutPanel
		{
			Location = new Point(72, 314),
			Size = new Size(tweakContentWidth - 72, 38),
			FlowDirection = FlowDirection.LeftToRight,
			WrapContents = false,
			BackColor = Color.Transparent,
			Padding = Padding.Empty,
			Margin = Padding.Empty,
			AutoScroll = false
		};
		page.Controls.Add(_tweakFilterButtons);
		RebuildTweakFilterButtons();
		_tweakScrollPanel = new MacroListScrollPanel
		{
			Location = new Point(0, 360),
			Size = new Size(tweakContentWidth, 100),
			Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
			BackColor = Palette.Background,
			Padding = Padding.Empty,
			Margin = Padding.Empty
		};
		page.Controls.Add(_tweakScrollPanel);

		int cardWidth = 350;
		var definitions = new[]
		{
			// 42qvqvv.bat — input optimizer
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Disable mouse acceleration", "SAFE", "Raw 1:1 mouse movement by setting Windows acceleration thresholds to zero.", "INPUT_LATENCY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Disable trails / ClickLock", "SAFE", "Turns off pointer trails, ClickLock and snap-to-button for cleaner mouse movement. Skip if you rely on those accessibility options.", "MOUSE_FEEDBACK", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Zero mouse hover delay", "SAFE", "Sets the Windows hover timeout to zero for faster hover feedback.", "INPUT_LATENCY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Increase mouse data queue", "SAFE", "Raises the mouse class data queue to 200 for high-polling-rate mice. Requires administrator; restart Windows to apply.", "INPUT_QUEUE", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Keyboard repeat delay / rate", "SAFE", "Sets the keyboard repeat delay to zero and the repeat rate to the Windows maximum.", "INPUT_LATENCY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Accessibility shortcut popups", "SAFE", "Disables the Sticky, Filter and Toggle Keys hotkey shortcuts so they cannot interrupt a match. Skip if you use these features.", "ACCESSIBILITY_KEYS", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Increase keyboard data queue", "SAFE", "Raises the keyboard class data queue to 200 for rapid input bursts. Requires administrator; restart Windows to apply.", "INPUT_QUEUE", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "USB selective suspend", "SAFE", "Disables USB selective suspend in the active power plan so mouse, keyboard and controller polling stay awake. Requires administrator.", "USB_SUSPEND", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Per-device input power management", "INFO", "Inspects HID power-management entries for mouse and keyboard devices. No driver or firmware setting is changed here.", "INFO:Input device power", "INFO"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Touch keyboard service", "INFO", "The BAT can disable TabletInputService; this app only explains the trade-off and leaves Windows services unchanged.", "INFO:Touch keyboard service", "INFO"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Instant focus recovery", "SAFE", "Clears ForegroundLockTimeout and hover activation so the game window regains focus and clicks immediately.", "FOCUS_RECOVERY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "X-Mouse off", "SAFE", "Turns off activate-window-by-hover and restores instant click-to-focus for the active window.", "FOCUS_RECOVERY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Zero menu / window animation delay", "SAFE", "Sets MenuShowDelay to zero for faster Windows menus.", "INPUT_LATENCY", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Force NumLock at login", "INFO", "Would set NumLock on at login for the current and default profile; no change is made automatically.", "INFO:NumLock at login", "INFO"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Connected input diagnostics", "INFO", "Shows whether Windows reports a mouse or keyboard as USB, Bluetooth, HID or built-in input.", "DEVICE_INFO", "VIEW INFO"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "SystemResponsiveness / MMCSS", "SAFE", "Sets the Games MMCSS task to high priority with SystemResponsiveness=0 and NetworkThrottlingIndex off. Requires administrator.", "MMCSS_GAMES", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Power throttling", "SAFE", "Turns off Windows EcoQoS power throttling so background work cannot cap the game or input threads. Requires administrator.", "POWER_THROTTLING", "APPLY"),
			("INPUT / 42Q", "Mouse, keyboard and focus controls from the input optimizer.", "Game Bar / Game DVR overlay", "INFO", "Explains the overlay hook setting; recording features can be affected, so the app does not disable it silently.", "INFO:Game Bar overlay", "INFO"),

			// mmsrr6v.bat — safe gaming / system suite
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "GPU scheduling priority / MMCSS", "SAFE", "Sets GPU Priority=8, Priority=6, Scheduling Category=High and SFIO Priority=High with SystemResponsiveness=0. Requires administrator.", "MMCSS_GAMES", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "CPU core parking", "SAFE", "Stops Windows parking CPU cores in the active power plan by setting CPMINCORES to 100. Requires administrator.", "CORE_PARKING", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Timer / Dynamic Tick advice", "INFO", "Read-only timer advice. BCD or timer changes are intentionally not run by the app.", "INFO:Timer advice", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Foreground scheduling preference", "SAFE", "Sets Win32PrioritySeparation to 38 for short, foreground-biased CPU quanta. Requires administrator.", "CPU_SCHEDULING", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "MSI mode for GPU / network", "INFO", "Driver-specific interrupt-mode advice. No device registry is edited by this card.", "INFO:MSI mode", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Windows Game Mode", "SAFE", "Enables the per-user Windows Game Mode preference and keeps security, updates and drivers enabled.", "GAME_MODE", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Disable Game DVR / background recording", "SAFE", "Turns off Game DVR capture, background recording and Game Bar startup through user settings and policy. Requires administrator.", "GAME_DVR", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Disable background apps & suggestions", "SAFE", "Stops background apps, silent app suggestions and consumer tips from competing with the game. Requires administrator.", "BACKGROUND_APPS", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "GPU driver tweaks", "INFO", "Explains NVIDIA/AMD/Intel driver checks. Driver control-panel settings are left to the user.", "INFO:GPU driver tweaks", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "HAGS (test)", "SAFE", "Disables Hardware-accelerated GPU scheduling (HwSchMode=1). Results vary by GPU; restart Windows and compare FPS before keeping it. Requires administrator.", "HAGS_OFF", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Fullscreen optimizations", "SAFE", "Forces fullscreen optimizations off through the per-user GameConfigStore flags. Some games gain latency, others lose; revert from the backup if needed.", "FULLSCREEN_OPT", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Clear shader cache", "INFO", "Clearing a shader cache can cause first-run stutter while it rebuilds; the app leaves it untouched.", "INFO:Shader cache", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "SSD / SysMain tuning", "INFO", "Read-only advice for SSD-aware Prefetch/SysMain behavior. Windows default is preserved.", "INFO:SysMain tuning", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "NTFS / TRIM / drive schedule", "INFO", "Displays what the BAT checks: NTFS status, TRIM and drive optimization schedule. No disk policy is changed.", "INFO:Storage checks", "INFO"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Visual effects / transparency", "SAFE", "Turns off Windows animations, transparency and visual effects for a lighter desktop compositor. Sign out to finish applying Start menu changes.", "VISUAL_FX", "APPLY"),
			("FPS / GRAPHICS", "Performance, graphics and game-profile entries from the second BAT file.", "Fortnite config presets", "INFO", "The BAT can edit GameUserSettings.ini, Engine.ini and read-only flags. The app never changes game files silently.", "INFO:Fortnite config presets", "INFO"),

			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "TCP / Nagle latency tweak", "SAFE", "Sets TcpAckFrequency=1, TCPNoDelay=1 and TcpDelAckTicks=0 on every TCP/IP interface to cut Nagle and delayed-ACK latency. Requires administrator.", "TCP_NODELAY", "APPLY"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "TCP global latency profile", "SAFE", "Disables TCP heuristics and ECN, keeps normal receive-window autotuning and turns off TCP timestamps. Requires administrator.", "TCP_GLOBAL", "APPLY"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "DNS / cache advice", "INFO", "Explains DNS and cache checks while preserving the current DNS configuration.", "INFO:DNS advice", "INFO"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "Network adapter optimization", "SAFE", "Turns off Energy Efficient Ethernet, Green Ethernet, interrupt moderation and adapter power saving on active physical adapters. Driver support varies.", "NIC_PROFILE", "APPLY"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "QoS traffic priority", "INFO", "The BAT deliberately adds no QoS policy. This card documents that choice.", "INFO:QoS", "INFO"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "Ultimate performance plan", "SAFE", "Activates the hidden Ultimate Performance power plan for the current session; the previous plan is saved in the backup folder. Requires administrator.", "ULTIMATE_PERF", "APPLY"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "USB / PCIe power advice", "INFO", "Documents USB selective-suspend and PCIe link-power advice; no laptop power setting is changed.", "INFO:USB and PCIe power", "INFO"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "PCIe ASPM off (max link performance)", "SAFE", "Forces PCI Express link power management to maximum performance in the active power plan to reduce device wake latency. Requires administrator.", "PCIE_ASPM", "APPLY"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "Network stack repair", "INFO", "Winsock/TCP reset needs a restart and can interrupt connectivity, so the card is read-only.", "INFO:Network stack repair", "INFO"),
			("NETWORK / POWER", "Network and power entries are shown with their safety notes before any action.", "Quick DNS / ARP flush", "SAFE", "Flushes the Windows DNS resolver cache and ARP table so stale lookups do not delay a reconnect. No network settings are changed.", "DNS_FLUSH", "APPLY"),

			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Disable non-essential services", "INFO", "The BAT proposes service changes. Services are left untouched because disabling the wrong one can break Windows.", "INFO:Windows services", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Startup / background apps", "INFO", "Explains startup cleanup. The app does not remove startup entries or close user programs.", "INFO:Startup apps", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Consumer features / ads / tips", "INFO", "Documents the optional Windows suggestions policy; no policy is changed automatically.", "INFO:Consumer features", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Widgets / Copilot / Recall", "INFO", "Explains the optional feature switches without disabling Windows components.", "INFO:Widgets and Copilot", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Windows Update advice", "INFO", "Windows Update remains enabled. The BAT's pause/reset suggestions require a manual decision.", "INFO:Windows Update", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Defender exclusion advice", "INFO", "No Defender exclusion is added. Exclusions reduce protection and should only be managed manually for a trusted folder.", "INFO:Defender exclusion", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Driver update advice", "INFO", "Read-only reminder to use the hardware vendor or Windows Update for drivers.", "INFO:Driver updates", "INFO"),
			("PRIVACY / WINDOWS", "Windows services, privacy, cleanup and security-sensitive entries from the BAT file.", "Clean Szendo app files", "SAFE", "Removes only old Szendo Macro temporary files and crash reports. Windows and game files are not touched.", "CLEAN_APP", "CLEAN UP"),

			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Registry backup manager", "INFO", "Documents the BAT backup/export workflow. Szendo's safe actions export touched user keys first.", "INFO:Registry backups", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Restore / revert backups", "INFO", "The BAT can import saved registry and game-file backups. The macro UI never overwrites those files automatically.", "INFO:Restore backups", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "View optimization log", "INFO", "Documents the BAT optimization log. Szendo keeps recoverable app errors separately and does not hide command output.", "INFO:Optimization log", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Hardware / OS report", "INFO", "Reports CPU, GPU, RAM, storage, Secure Boot, TPM and HVCI status without changing the system.", "INFO:Hardware / OS report", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Benchmark before / after", "INFO", "Explains the repeatable before/after snapshots for RAM, CPU, disk queue and process count.", "INFO:Benchmark snapshots", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "DISM + SFC repair", "INFO", "Windows integrity repair can take minutes and may need elevation; it is not started from the macro UI.", "INFO:DISM and SFC", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Reset Windows Update components", "INFO", "Renaming update caches is disruptive and may require a restart, so it remains a documented manual action.", "INFO:Update cache reset", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Reset Microsoft Store cache", "INFO", "Documents wsreset.exe; no Store process is started by the macro UI.", "INFO:Microsoft Store reset", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "CPU C-States advice", "INFO", "Disabling idle states can raise temperature and cause throttling; this card is read-only.", "INFO:CPU C-States", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Boot / shutdown advice", "INFO", "Boot animation and hung-app timeout changes do not improve in-game input; no boot setting is changed.", "INFO:Boot and shutdown", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics, restore and benchmark entries from both BAT files.", "Memory Compression tuning", "INFO", "The BAT adapts Memory Compression to RAM size. It is left at the Windows default to avoid paging or CPU regressions.", "INFO:Memory Compression", "INFO"),
			("DIAGNOSTICS / RECOVERY", "Backups, diagnostics and recovery entries from both BAT files.", "Safe FPS / input-lag checklist", "INFO", "Read-only checklist: stable FPS cap, test one setting at a time, keep security and thermal limits enabled.", "INFO:Safe FPS checklist", "INFO")
		};
		Label? tweakCountBadge = page.Controls.OfType<Label>().FirstOrDefault(label => label.Location == new Point(690, 22));
		if (tweakCountBadge != null)
		{
			tweakCountBadge.Text = $"{definitions.Length} TWEAKS";
		}
		string? currentCategory = null;
		int y = 0;
		int row = 0;
		foreach (var item in definitions)
		{
			if (!string.Equals(currentCategory, item.Item1, StringComparison.Ordinal))
			{
				if (currentCategory != null)
				{
					if (row % 4 != 0) y += 184;
						y += 12;
				}
				currentCategory = item.Item1;
				row = 0;
			}
			int x = (row % 4) * 331;
			AddTweakCard(_tweakScrollPanel, item.Item3, item.Item4, item.Item5, item.Item6, x, y, cardWidth, 170, item.Item7, item.Item1);
			row++;
			if (row % 4 == 0) y += 184;
		}
		if (row % 4 != 0) y += 184;
		_tweakScrollPanel.CaptureLayout(y + 16);
		ApplyTweakFilter("ALL TWEAKS");
		page.Resize += delegate
		{
			_tweakScrollPanel?.SetBounds(0, 360, page.ClientSize.Width, Math.Max(100, page.ClientSize.Height - 360));
			LayoutTweakCards(_tweakFilterKey);
		};
		_telemetryTimer ??= new Timer { Interval = 4000 };
		_telemetryTimer.Tick -= UpdateTelemetry;
		_telemetryTimer.Tick += UpdateTelemetry;
		// Started on demand by ShowPage only while the Tools page is visible.
		// Spawning nvidia-smi.exe every 4 seconds during gameplay caused hitching.
		return page;
	}

	private static void AddTweakCategory(Control page, string title, int x, int y, string subtitle)
	{
		// Category chips were removed from the card list. Filtering is handled by the pill buttons above it.
	}

	private void AddTweakCard(Control page, string title, string badge, string description, string tweakId, int x, int y, int width, int height, string buttonText, string category)
	{
		RoundedPanel card = MakeCard(x, y, width, height, Palette.Card);
		card.Tag = category;
		// Labels use the solid card colour instead of a transparent background.
		// A transparent label forces WinForms to repaint the whole card gradient
		// behind its text, which made wheel scrolling on this page crawl. The
		// card gradient only differs from Palette.Card by a few shades, so the
		// opaque label backgrounds are visually identical and far cheaper.
		card.Controls.Add(new Label { Location = new Point(20, 16), Size = new Size(width - 128, 28), Text = title, ForeColor = Palette.White, Font = new Font(Palette.FontFamily, 9.5f, FontStyle.Bold), BackColor = Palette.Card, AutoEllipsis = true });
		Label badgeLabel = new Label { AutoSize = true, Location = new Point(width - 104, 18), Text = badge, ForeColor = Palette.White, BackColor = Palette.CardAlt, Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold), Padding = new Padding(5, 3, 5, 3) };
		card.Controls.Add(badgeLabel);
		card.Controls.Add(new Label { Location = new Point(20, 52), Size = new Size(width - 40, 70), Text = description, ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7.7f), BackColor = Palette.Card });
		Label status = new Label { AutoSize = true, Location = new Point(20, height - 31), Text = _appliedTweakIds.Contains(tweakId) ? "Applied" : "Ready", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Palette.Card };
		card.Controls.Add(status);
		RoundedButton action = new RoundedButton { Location = new Point(width - 122, height - 42), Size = new Size(102, 30), Text = "APPLY", FillColor = Palette.Green, HoverColor = Palette.GreenHover, TextColor = Color.FromArgb(5, 20, 8), Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), CornerRadius = 7 };
		action.Click += delegate { _ = RunUiActionAsync(() => ApplyTweakCardAsync(tweakId, action, status), "Applying tweak " + tweakId); };
		card.Controls.Add(action);
		page.Controls.Add(card);
		_tweakCards.Add((card, category));
	}

	private void RebuildTweakFilterButtons()
	{
		if (_tweakFilterButtons == null)
		{
			return;
		}
		_tweakFilterButtons.SuspendLayout();
		_tweakFilterButtons.Controls.Clear();
		_tweakFilterButtonMap.Clear();
		string[] labels = GetTweakFilterLabels();
		using Font measureFont = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold);
		for (int i = 0; i < labels.Length; i++)
		{
			string key = GetTweakFilterKey(i);
			int width = Math.Clamp(TextRenderer.MeasureText(labels[i], measureFont).Width + 30, 82, 220);
			RoundedButton button = new RoundedButton
			{
				Size = new Size(width, 32),
				Text = labels[i],
				FillColor = Palette.Sidebar,
				HoverColor = Palette.CardAlt,
				TextColor = Palette.Muted,
				Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
				CornerRadius = 16,
				Margin = new Padding(0, 0, 8, 0),
				AccessibleName = labels[i],
				AccessibleDescription = "Filter the tweak cards by category."
			};
			button.Click += delegate
			{
				_tweakFilterKey = key;
				ApplyTweakFilter(key);
			};
			_tweakFilterButtonMap[key] = button;
			_tweakFilterButtons.Controls.Add(button);
		}
		_tweakFilterButtons.ResumeLayout();
		UpdateTweakFilterButtonState();
	}

	private void UpdateTweakFilterButtonState()
	{
		foreach (KeyValuePair<string, RoundedButton> item in _tweakFilterButtonMap)
		{
			bool selected = string.Equals(item.Key, _tweakFilterKey, StringComparison.OrdinalIgnoreCase);
			item.Value.FillColor = selected ? Palette.Green : Palette.Sidebar;
			item.Value.HoverColor = selected ? Palette.GreenHover : Palette.CardAlt;
			item.Value.TextColor = selected ? Color.FromArgb(5, 20, 8) : Palette.Muted;
			item.Value.Invalidate();
		}
	}

	private void LayoutTweakChrome(int contentWidth)
	{
		if (_tweakTelemetryPanel != null) _tweakTelemetryPanel.Size = new Size(contentWidth, 136);
		int ringGap = 16;
		int ringWidth = Math.Max(190, (contentWidth - 48 - ringGap * 2) / 3);
		_tweakCpuRing?.SetBounds(24, 34, ringWidth, 94);
		_tweakRamRing?.SetBounds(24 + ringWidth + ringGap, 34, ringWidth, 94);
		_tweakGpuRing?.SetBounds(24 + (ringWidth + ringGap) * 2, 34, ringWidth, 94);
		if (_tweakRestorePanel != null) _tweakRestorePanel.Size = new Size(contentWidth, 62);
		if (_tweakRestoreDescription != null)
		{
			_tweakRestoreDescription.Size = new Size(Math.Max(180, contentWidth - 214), 38);
		}
		if (_tweakRestoreButton != null)
		{
			_tweakRestoreButton.Location = new Point(Math.Max(200, contentWidth - 194), 14);
		}
		if (_tweakFilterButtons != null)
		{
			_tweakFilterButtons.Width = Math.Max(500, contentWidth - 72);
		}
	}

	private void LayoutTweakCards(string filter)
	{
		if (_tweakPage == null)
		{
			return;
		}
		string category = filter switch
		{
			"FPS & PERFORMANCE" or "FPS ÉS TELJESÍTMÉNY" or "FPS & LEISTUNG" or "FPS I WYDAJNOŚĆ" or "FPS & LATENCY" or "FPS & LATENZ" or "FPS I OPÓŹNIENIA" => "FPS / GRAPHICS",
			"NETWORK & POWER" or "HÁLÓZAT ÉS ENERGIA" or "NETZWERK & ENERGIE" or "SIEĆ I ZASILANIE" or "NETWORK & PING" or "NETZWERK & PING" or "SIEĆ I PING" => "NETWORK / POWER",
			"PRIVACY & WINDOWS" or "ADATVÉDELEM ÉS WINDOWS" or "DATENSCHUTZ & WINDOWS" or "PRYWATNOŚĆ I WINDOWS" or "PRIVACY & SECURITY" or "DATENSCHUTZ & SICHERHEIT" or "PRYWATNOŚĆ I BEZPIECZEŃSTWO" => "PRIVACY / WINDOWS",
			"DIAGNOSTICS" or "DIAGNOSZTIKA" or "DIAGNOSE" or "DIAGNOSTYKA" or "QUALITY OF LIFE" or "LEBENSQUALITÄT" or "JAKOŚĆ ŻYCIA" => "DIAGNOSTICS / RECOVERY",
			"INPUT" or "BEVITEL" or "EINGABE" or "WEJŚCIE" => "INPUT / 42Q",
			_ => ""
		};
		const int cardHeight = 170;
		const int columnGap = 16;
		const int rowStep = 184;
		int contentWidth = GetTweakContentWidth();
		int columns = contentWidth >= 1320 ? 4 : contentWidth >= 980 ? 3 : 2;
		int cardWidth = Math.Max(230, (contentWidth - columnGap * (columns - 1)) / columns);
		LayoutTweakChrome(contentWidth);
		_tweakScrollPanel?.BeginLayout();
		int y = 0;
		foreach (string categoryName in _tweakCards.Select(item => item.Category).Distinct(StringComparer.OrdinalIgnoreCase))
		{
			List<RoundedPanel> cards = _tweakCards
				.Where(item => string.Equals(item.Category, categoryName, StringComparison.OrdinalIgnoreCase)
					&& (category.Length == 0 || string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase)))
				.Select(item => item.Card)
				.ToList();
			if (cards.Count == 0)
			{
				continue;
			}
			for (int i = 0; i < cards.Count; i++)
			{
				RoundedPanel card = cards[i];
				card.Visible = true;
				card.Size = new Size(cardWidth, cardHeight);
				card.Location = new Point((i % columns) * (cardWidth + columnGap), y + (i / columns) * rowStep);
				Label[] labels = card.Controls.OfType<Label>().ToArray();
				if (labels.Length >= 4)
				{
					labels[0].Size = new Size(Math.Max(80, cardWidth - 128), 28);
					labels[1].Location = new Point(Math.Max(20, cardWidth - 104), 18);
					labels[2].Size = new Size(Math.Max(80, cardWidth - 40), 70);
					labels[3].Location = new Point(20, cardHeight - 31);
				}
				RoundedButton? action = card.Controls.OfType<RoundedButton>().FirstOrDefault();
				if (action != null)
				{
					action.Location = new Point(Math.Max(20, cardWidth - 122), cardHeight - 42);
				}
			}
			y += ((cards.Count + columns - 1) / columns) * rowStep + 18;
		}
		foreach ((RoundedPanel Card, string Category) item in _tweakCards)
		{
			if (category.Length > 0 && !string.Equals(item.Category, category, StringComparison.OrdinalIgnoreCase))
			{
				item.Card.Visible = false;
			}
		}
		_tweakScrollPanel?.CaptureLayout(y + 16);
	}

	private void ApplyTweakFilter(string filter)
	{
		_tweakFilterKey = filter;
		UpdateTweakFilterButtonState();
		LayoutTweakCards(filter);
	}

	private string[] GetTweakFilterLabels()
	{
		if (_language == "Deutsch") return new[] { "ALLE TWEAKS", "FPS & LATENZ", "NETZWERK & PING", "LEBENSQUALITÄT", "DATENSCHUTZ & SICHERHEIT", "EINGABE" };
		if (_language == "Polski") return new[] { "WSZYSTKIE TWEAKI", "FPS I OPÓŹNIENIA", "SIEĆ I PING", "JAKOŚĆ ŻYCIA", "PRYWATNOŚĆ I BEZPIECZEŃSTWO", "WEJŚCIE" };
		return new[] { "ALL TWEAKS", "FPS & LATENCY", "NETWORK & PING", "QUALITY OF LIFE", "PRIVACY & SECURITY", "INPUT" };
	}

	private static string GetTweakFilterKey(int index) => index switch
	{
		1 => "FPS & LATENCY",
		2 => "NETWORK & PING",
		3 => "QUALITY OF LIFE",
		4 => "PRIVACY & SECURITY",
		5 => "INPUT",
		_ => "ALL TWEAKS"
	};

	private async Task ApplyTweakCardAsync(string tweakId, RoundedButton action, Label status)
	{
		if (tweakId.StartsWith("INFO:", StringComparison.Ordinal))
		{
			MessageBox.Show(this,
				tweakId.Substring(5) + "\n\nThis BAT entry is shown for transparency. It is informational in the macro UI; no driver, Defender, boot, service, game-file or network policy is changed automatically.",
				"Tweak information", MessageBoxButtons.OK, MessageBoxIcon.Information);
			status.Text = "Information only";
			return;
		}
		if (tweakId != "CLEAN_APP" && tweakId != "DEVICE_INFO" && tweakId != "SAFE_BASELINE" && !_restorePointCreatedForSession && !await AskRestorePointOnToolsOpenAsync()) return;
		if (tweakId == "RESTORE_POINT") { await AskRestorePointOnToolsOpenAsync(); return; }
		if (tweakId == "DEVICE_INFO")
		{
			MessageBox.Show(this, "Keyboard: " + InputDeviceCatalog.GetKeyboardSummary() + "\nMouse: " + InputDeviceCatalog.GetMouseSummary(), "Input devices", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}
		if (tweakId == "SAFE_BASELINE")
		{
			MessageBox.Show(this, _appliedTweakIds.Count == 0 ? "No Szendo tweak has been applied in this session." : "Applied in this session: " + string.Join(", ", _appliedTweakIds), "Tweak status", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}
		if (tweakId == "CLEAN_APP")
		{
			CleanSzendoFiles();
			_appliedTweakIds.Add(tweakId);
			status.Text = "Completed";
			return;
		}

		action.Enabled = false;
		action.Text = "WORKING...";
		try
		{
			await Task.Run(() =>
			{
				string backupDirectory = Path.Combine(AppBuild.DataDirectory, "tweak-backups", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
				Directory.CreateDirectory(backupDirectory);
				ExportRegistry("HKCU\\Control Panel\\Mouse", Path.Combine(backupDirectory, "mouse.reg"));
				ExportRegistry("HKCU\\Control Panel\\Keyboard", Path.Combine(backupDirectory, "keyboard.reg"));
				ExportRegistry("HKCU\\Control Panel\\Desktop", Path.Combine(backupDirectory, "desktop.reg"));
				if (tweakId == "INPUT_LATENCY")
				{
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Mouse\" /v MouseSpeed /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Mouse\" /v MouseThreshold1 /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Mouse\" /v MouseThreshold2 /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Mouse\" /v MouseHoverTime /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Keyboard\" /v KeyboardDelay /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Keyboard\" /v KeyboardSpeed /t REG_SZ /d 31 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\Control Panel\\Desktop\" /v MenuShowDelay /t REG_SZ /d 0 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\System\\GameConfigStore\" /v GameDVR_Enabled /t REG_DWORD /d 0 /f");
				}
				else if (tweakId == "GAME_MODE")
				{
					RunHiddenCommand("reg.exe", "add \"HKCU\\Software\\Microsoft\\GameBar\" /v AutoGameModeEnabled /t REG_DWORD /d 1 /f");
					RunHiddenCommand("reg.exe", "add \"HKCU\\System\\GameConfigStore\" /v GameDVR_Enabled /t REG_DWORD /d 0 /f");
				}
				else
				{
					TweakActions.Apply(tweakId, backupDirectory);
				}
			});
			_appliedTweakIds.Add(tweakId);
			status.Text = "Applied in background";
			action.Text = "APPLIED";
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Applying tweak " + tweakId);
			status.Text = exception is Win32Exception ? "Admin required" : exception is TimeoutException ? "Timed out" : "Failed — see crash reports";
			action.Text = "RETRY";
		}
		finally { action.Enabled = true; }
	}

	private static void RunHiddenCommand(string fileName, string arguments)
	{
		try
		{
			using Process? process = Process.Start(new ProcessStartInfo(fileName, arguments) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden });
			if (process != null && !process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
		{
			Program.RecordRecoverableException(exception, "Running helper command");
		}
	}

	private void AddScriptOpenButton(Control parent, string fileName, int x, int y)
	{
		RoundedButton button = new RoundedButton { Location = new Point(x, y), Size = new Size(218, 38), Text = "OPEN " + fileName, FillColor = Palette.CardAlt, HoverColor = Palette.GreenHover, TextColor = Palette.White, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold) };
		button.Click += delegate
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", fileName);
			if (!File.Exists(path))
			{
				MessageBox.Show(this, "The file was not found in Downloads:\n" + path, "Script not found", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}
			try
			{
				Process.Start(new ProcessStartInfo("notepad.exe", "\"" + path + "\"") { UseShellExecute = true });
			}
			catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
			{
				MessageBox.Show(this, "The script could not be opened.\n\n" + ex.Message, "Could not open script", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			}
		};
		parent.Controls.Add(button);
	}

	private async Task ApplySafeTweakProfileAsync()
	{
		if (!_restorePointCreatedForSession && !await AskRestorePointOnToolsOpenAsync())
		{
			return;
		}
		if (_restorePointCreatedForSession)
		{
			// The restore point was created when the Tools tab was opened.
		}
		string backupDirectory = Path.Combine(AppBuild.DataDirectory, "tweak-backups", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
		try
		{
			Directory.CreateDirectory(backupDirectory);
			await Task.Run(() =>
			{
				ExportRegistry("HKCU\\Control Panel\\Mouse", Path.Combine(backupDirectory, "mouse.reg"));
				ExportRegistry("HKCU\\Control Panel\\Keyboard", Path.Combine(backupDirectory, "keyboard.reg"));
				ExportRegistry("HKCU\\Control Panel\\Desktop", Path.Combine(backupDirectory, "desktop.reg"));
				using RegistryKey mouse = Registry.CurrentUser.CreateSubKey("Control Panel\\Mouse") ?? throw new InvalidOperationException("The mouse settings registry key could not be opened.");
				mouse.SetValue("MouseSpeed", "0"); mouse.SetValue("MouseThreshold1", "0"); mouse.SetValue("MouseThreshold2", "0"); mouse.SetValue("MouseHoverTime", "0");
				using RegistryKey keyboard = Registry.CurrentUser.CreateSubKey("Control Panel\\Keyboard") ?? throw new InvalidOperationException("The keyboard settings registry key could not be opened.");
				keyboard.SetValue("KeyboardDelay", "0"); keyboard.SetValue("KeyboardSpeed", "31");
				using RegistryKey desktop = Registry.CurrentUser.CreateSubKey("Control Panel\\Desktop") ?? throw new InvalidOperationException("The desktop settings registry key could not be opened.");
				desktop.SetValue("MenuShowDelay", "0");
				using RegistryKey gameBar = Registry.CurrentUser.CreateSubKey("System\\GameConfigStore") ?? throw new InvalidOperationException("The game settings registry key could not be opened.");
				gameBar.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
			});
			MessageBox.Show(this, "Safe tweaks applied. Your original user settings were exported to:\n" + backupDirectory, "Tweaks complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Applying safe tweak profile");
			MessageBox.Show(this, "Safe tweaks could not be applied.\n\n" + exception.Message, "Tweaks failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
	}

	private async Task<bool> AskRestorePointOnToolsOpenAsync()
	{
		if (_restorePointCreatedForSession) return true;
		if (_restorePointPromptShown) return false;
		_restorePointPromptShown = true;
		SavePreferences();
		if (MessageBox.Show(this, "Create an official Windows restore point before using the tweak tools?", "Windows restore point", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
		return await CreateRestorePointAsync();
	}

	private async Task<bool> CreateRestorePointAsync()
	{
		if (_restorePointCreatedForSession) return true;
		try
		{
			using Process restore = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"Checkpoint-Computer -Description 'Szendo Macro Safe Tweaks' -RestorePointType MODIFY_SETTINGS\"") { UseShellExecute = true, Verb = "runas", CreateNoWindow = false })!;
			await restore.WaitForExitAsync();
			if (restore.ExitCode != 0) { MessageBox.Show(this, "Windows could not create the restore point. The tweak tools remain unused.", "Restore point failed", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
			_restorePointCreatedForSession = true;
			return true;
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, "Restore point failed. The tweak tools remain unused.\n\n" + exception.Message, "Restore point failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
			return false;
		}
	}

	private static void ExportRegistry(string key, string destination)
	{
		try
		{
			using Process? process = Process.Start(new ProcessStartInfo("reg.exe", "export \"" + key + "\" \"" + destination + "\" /y") { UseShellExecute = false, CreateNoWindow = true });
			if (process != null && !process.WaitForExit(10000))
			{
				try
				{
					process.Kill();
				}
				catch
				{
				}
			}
		}
		catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
		{
			Program.RecordRecoverableException(exception, "Exporting registry backup");
		}
	}

	private void CleanSzendoFiles()
	{
		if (MessageBox.Show(this, "Remove only Szendo Macro temporary files and crash reports older than 30 days?", "Clean up", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
		int removed = 0;
		DateTime cutoff = DateTime.Now.AddDays(-30);
		try
		{
			foreach (string directory in new[] { Path.Combine(AppBuild.DataDirectory, "tmp"), Path.Combine(AppBuild.DataDirectory, "crash-reports") })
			{
				if (!Directory.Exists(directory)) continue;
				foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
				{
					try { if (File.GetLastWriteTime(file) < cutoff) { File.Delete(file); removed++; } } catch { }
				}
			}
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
		{
			Program.RecordRecoverableException(exception, "Cleaning old app files");
		}
		MessageBox.Show(this, "Removed " + removed + " old app file(s). Windows and game files were not touched.", "Clean up complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private RoundedButton AddDashboardKeycap(Control parent, Keys keyCode, string caption, Point location, Size size)
	{
		RoundedButton key = new RoundedButton
		{
			Location = location,
			Size = size,
			Text = caption,
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold),
			CornerRadius = 4,
			Cursor = Cursors.Default,
			TabStop = false,
			AccessibleName = caption + " key"
		};
		_keyboardKeycaps[keyCode] = key;
		if (keyCode == Keys.LShiftKey || keyCode == Keys.RShiftKey)
		{
			_keyboardKeycaps[Keys.ShiftKey] = key;
		}
		parent.Controls.Add(key);
		return key;
	}

	private RoundedButton AddDashboardMouseKeycap(Control parent, Keys keyCode, string caption, Point location, Size size)
	{
		RoundedButton key = new RoundedButton
		{
			Location = location,
			Size = size,
			Text = caption,
			FillColor = Palette.Card,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 6f, FontStyle.Bold),
			CornerRadius = 8,
			Cursor = Cursors.Default,
			TabStop = false,
			AccessibleName = caption + " mouse button"
		};
		_mouseKeycaps[keyCode] = key;
		parent.Controls.Add(key);
		return key;
	}

	private void AddDashboardModuleCard(Panel page, MacroMode mode, string title, string detail, int x, int y, int width, int height)
	{
		RoundedPanel card = MakeCard(x, y, width, height, Palette.Card);
		card.Controls.Add(new Label { AutoSize = false, Location = new Point(16, 10), Size = new Size(width - 32, 19), Text = title, ForeColor = Palette.White, Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold), BackColor = Color.Transparent });
		card.Controls.Add(new Label { AutoSize = false, Location = new Point(16, 30), Size = new Size(width - 32, 16), Text = detail, ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 6.8f), BackColor = Color.Transparent });
		Label bind = new Label { AutoSize = false, Location = new Point(16, 49), Size = new Size(width - 32, 16), Text = "BIND · " + GetDashboardBindSummary(mode), ForeColor = Palette.Teal, Font = new Font(Palette.FontFamily, 6.8f, FontStyle.Bold), BackColor = Color.Transparent, AutoEllipsis = true, AccessibleName = title + " assigned bind" };
		card.Controls.Add(bind);
		_dashboardBindLabels[mode] = bind;
		WatchDashboardBindSources(mode);
		SettingsCheckBox selectForToggle = new SettingsCheckBox
		{
			// Keep the selector in a fixed, visible spot at the right of the title.
			// The previous text-width based position could place it under/behind the title
			// on narrow cards, making Toggle All selection look unavailable.
			Location = new Point(width - 28, 7),
			Size = new Size(20, 20),
			AutoSize = false,
			Text = string.Empty,
			Checked = _selectedModes.Contains(mode),
			ForeColor = Palette.Muted,
			BackColor = Palette.Card,
			Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold),
			Circular = true,
			AccessibleName = "Include " + title + " in Toggle All",
			AccessibleDescription = "Check this box to include this macro when Toggle All is pressed."
		};
		_toolTip.SetToolTip(selectForToggle, "Include in Toggle All");
		bool selectable = mode != MacroMode.DoubleEdit || HasDoubleEditAccess;
		selectable = selectable && (mode != MacroMode.ResetBuilding || HasResetBuildingAccess);
		selectForToggle.Enabled = selectable;
		selectForToggle.CheckedChanged += delegate
		{
			if (selectForToggle.Checked) _selectedModes.Add(mode);
			else _selectedModes.Remove(mode);
			if (_navButtons.TryGetValue(mode, out RoundedButton? navButton)) navButton.MacroSelected = selectForToggle.Checked;
			if (!_applyingSettings) SaveSettings();
		};
		card.Controls.Add(selectForToggle);
		selectForToggle.BringToFront();
		_dashboardSelections[mode] = selectForToggle;
		RoundedButton toggle = new RoundedButton { Location = new Point(14, height - 34), Size = new Size(width - 100, 26), Text = "START", FillColor = Palette.Green, HoverColor = Palette.GreenHover, TextColor = Color.FromArgb(5, 20, 8), Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), CornerRadius = 6 };
		toggle.Click += delegate { ToggleMacro(mode); };
		RoundedButton configure = new RoundedButton { Location = new Point(width - 78, height - 34), Size = new Size(64, 26), Text = "SETUP", FillColor = Palette.CardAlt, HoverColor = Palette.GreenHover, TextColor = Palette.White, Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold), CornerRadius = 6 };
		configure.Click += delegate { ShowPage(mode); };
		card.Controls.Add(toggle);
		card.Controls.Add(configure);
		page.Controls.Add(card);
		_dashboardToggles[mode] = toggle;
	}

	private string GetDashboardBindSummary(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag => _dragTrigger.DisplayName,
			MacroMode.Pickup => _pickupTrigger?.DisplayName ?? "Not set",
			MacroMode.PickaxeEdit => _pickaxeEditTrigger.DisplayName,
			MacroMode.ShotgunEdit => _shotgunEditTrigger.DisplayName,
			MacroMode.SprintEdit => _sprintEditTrigger.DisplayName,
			MacroMode.AutoPlace => string.Join(" / ", _buildingKeys.Where(key => key.HasValue).Select(key => key!.Value.DisplayName)),
			MacroMode.DoubleEdit => _doubleEditTrigger.DisplayName,
			MacroMode.ResetBuilding => _resetBuildingTrigger.DisplayName,
			_ => "Not set"
		};
	}

	private void WatchDashboardBindSources(MacroMode mode)
	{
		void Watch(Control? control)
		{
			if (control != null)
			{
				control.TextChanged += delegate
				{
					RefreshDashboardBindLabel(mode);
					UpdateDashboardMacroBadges();
				};
			}
		}

		switch (mode)
		{
			case MacroMode.Drag: Watch(_dragTriggerButton); Watch(_dragActionButton); break;
			case MacroMode.Pickup: Watch(_pickupTriggerButton); Watch(_pickupActionButton); break;
			case MacroMode.PickaxeEdit: Watch(_pickaxeEditTriggerButton); Watch(_pickaxeButton); break;
			case MacroMode.ShotgunEdit: Watch(_shotgunEditTriggerButton); Watch(_shotgunButton); break;
			case MacroMode.SprintEdit: Watch(_sprintEditTriggerButton); Watch(_sprintButton); break;
			case MacroMode.AutoPlace:
				foreach (RoundedButton button in _buildingButtons) Watch(button);
				Watch(_placeBindButton);
				break;
			case MacroMode.DoubleEdit: Watch(_doubleEditTriggerButton); Watch(_doubleEditKey1Button); Watch(_doubleEditKey2Button); break;
			case MacroMode.ResetBuilding: Watch(_resetBuildingTriggerButton); Watch(_resetBuildingEditButton); Watch(_resetBuildingBindButton); break;
		}
	}

	private void RefreshDashboardBindLabel(MacroMode mode)
	{
		if (_dashboardBindLabels.TryGetValue(mode, out Label? label) && !label.IsDisposed)
		{
			label.Text = "BIND · " + GetDashboardBindSummary(mode);
		}
	}

	private void UpdateDashboardMacroBadges()
	{
		if (_keyboardKeycaps.Count == 0 && _mouseKeycaps.Count == 0)
		{
			return;
		}

		Dictionary<Keys, SortedSet<int>> assignments = new Dictionary<Keys, SortedSet<int>>();
		void AddKey(Keys key, int macroNumber)
		{
			key = NormalizeDashboardKey(key);
			if (key == Keys.None)
			{
				return;
			}
			if (!assignments.TryGetValue(key, out SortedSet<int>? numbers))
			{
				numbers = new SortedSet<int>();
				assignments[key] = numbers;
			}
			numbers.Add(macroNumber);
		}
		void AddTrigger(int macroNumber, TriggerBind? trigger)
		{
			if (!trigger.HasValue)
			{
				return;
			}
			TriggerBind bind = trigger.Value;
			if (bind.Kind == TriggerKind.Keyboard) AddKey(bind.Key, macroNumber);
			else if (bind.Kind is TriggerKind.MouseWheelUp or TriggerKind.MouseWheelDown) AddKey(Keys.MButton, macroNumber);
		}
		void AddOutput(int macroNumber, OutputBind? output)
		{
			if (!output.HasValue) return;
			OutputBind bind = output.Value;
			Keys key = bind.Kind switch
			{
				OutputKind.Keyboard => bind.Key,
				OutputKind.MouseLeft => Keys.LButton,
				OutputKind.MouseRight => Keys.RButton,
				OutputKind.MouseMiddle or OutputKind.MouseWheelUp or OutputKind.MouseWheelDown => Keys.MButton,
				OutputKind.MouseX1 => Keys.XButton1,
				OutputKind.MouseX2 => Keys.XButton2,
				_ => Keys.None
			};
			AddKey(key, macroNumber);
		}

		AddTrigger(1, _dragTrigger); AddOutput(1, _dragAction);
		AddTrigger(2, _pickupTrigger); AddOutput(2, _pickupAction);
		AddTrigger(3, _pickaxeEditTrigger); AddOutput(3, _pickaxeAction);
		AddTrigger(4, _shotgunEditTrigger); AddOutput(4, _shotgunAction);
		AddTrigger(5, _sprintEditTrigger); AddOutput(5, _sprintAction);
		foreach (TriggerBind? trigger in _buildingKeys) AddTrigger(6, trigger);
		AddOutput(6, _placeBind);
		AddTrigger(7, _doubleEditTrigger); AddOutput(7, _doubleEditKey1); AddOutput(7, _doubleEditKey2);
		AddTrigger(8, _resetBuildingTrigger); AddOutput(8, _resetBuildingEditBind); AddOutput(8, _resetBuildingBind);

		void UpdateKeycap(Keys keyCode, RoundedButton keycap)
		{
			keyCode = NormalizeDashboardKey(keyCode);
			string[] names = assignments.TryGetValue(keyCode, out SortedSet<int>? numbers)
				? numbers.Select(number => number.ToString()).ToArray()
				: Array.Empty<string>();
			keycap.BadgeText = string.Join("/", names);
			string description = names.Length == 0
				? "No macro is assigned to " + keyNamesDisplay(keyCode) + "."
				: "Macro " + string.Join(", macro ", numbers!.Select(number => number + " · " + GetDashboardMacroName(number))) + " is assigned to " + keyNamesDisplay(keyCode) + ".";
			keycap.AccessibleDescription = description;
			_toolTip.SetToolTip(keycap, description);
			keycap.Invalidate();
		}
		foreach (KeyValuePair<Keys, RoundedButton> pair in _keyboardKeycaps) UpdateKeycap(pair.Key, pair.Value);
		foreach (KeyValuePair<Keys, RoundedButton> pair in _mouseKeycaps) UpdateKeycap(pair.Key, pair.Value);
	}

	private static string keyNamesDisplay(Keys key) => KeyNames.Display(key);

	private static Keys NormalizeDashboardKey(Keys key) => key is Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey ? Keys.ShiftKey : key;

	private static string GetDashboardMacroName(int macroNumber) => macroNumber switch
	{
		1 => "Drag Macro", 2 => "Pick Up", 3 => "Pickaxe Pullout", 4 => "Shotgun Pullout",
		5 => "Sprint Edit", 6 => "Auto Place", 7 => "Double Edit", 8 => "Reset Building", _ => "Macro"
	};

	private static Label AddDashboardStatusLine(Control parent, string name, string value, int y)
	{
		parent.Controls.Add(new Label { Location = new Point(18, y), Size = new Size(110, 22), Text = name, ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, BackColor = Color.Transparent });
		Label valueLabel = new Label { Location = new Point(134, y), Size = new Size(Math.Max(120, parent.ClientSize.Width - 156), 22), Text = value, ForeColor = Palette.White, Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight, BackColor = Color.Transparent, AutoEllipsis = true };
		parent.Controls.Add(valueLabel);
		return valueLabel;
	}

	private Panel BuildDragPage()
	{
		Panel panel = CreatePage("Drag Macro", "Hold a keyboard or controller trigger to hold your Select Edit bind.");
		AddStatusCard(panel, MacroMode.Drag, "Starts when you press the trigger key.");
		int num = 462;
		_dragTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "TRIGGER", "Hold a keyboard key, mouse button, or gamepad button to start the action.", _dragTrigger.DisplayName, delegate
		{
			CaptureTrigger("Trigger", delegate(TriggerBind bind)
			{
				_dragTrigger = bind;
				SetButtonText(_dragTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_dragTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_dragTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_dragActionButton = AddKeyCard(panel, num + 16, 190, num, 166, "SELECT EDIT BIND", "The in-game Select / Edit input the macro holds for you (for example your left mouse button). It is released when you let go of TRIGGER.", _dragAction.DisplayName, delegate
		{
			CaptureOutput("Select edit bind", delegate(OutputBind bind)
			{
				_dragAction = bind;
				SetButtonText(_dragActionButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_dragAction = OutputBind.Keyboard(Keys.None);
				SetButtonText(_dragActionButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.Drag);
		AddInfoCard(panel, 0, 376, 940, 112, "HOW IT WORKS", "1. Set TRIGGER to the key you hold. 2. Set SELECT EDIT BIND to the in-game input to hold. 3. Start the macro and hold TRIGGER: after the delay it holds SELECT EDIT BIND. Release TRIGGER to let go. Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildPickupPage()
	{
		Panel panel = CreatePage("Pickup Macro", "Hold the trigger to repeatedly press your pickup or interact bind.");
		AddStatusCard(panel, MacroMode.Pickup, "Hold TRIGGER to repeat PICKUP BIND every DELAY ms. Release to stop.");
		int num = 462;
		_pickupTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "TRIGGER", "Hold this key or button to start repeating pickup. Use a key that is not your pickup bind.", _pickupTrigger?.DisplayName ?? "SET BIND", delegate
		{
			CaptureTrigger("Pickup trigger", delegate(TriggerBind bind)
			{
				_pickupTrigger = bind;
				SetButtonText(_pickupTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_pickupTrigger = null;
				SetButtonText(_pickupTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_pickupActionButton = AddKeyCard(panel, num + 16, 190, num, 166, "PICKUP BIND", "The in-game key or button that picks up / interacts (use your Fortnite Pickup / Interact bind).", _pickupAction?.DisplayName ?? "SET BIND", delegate
		{
			CaptureOutput("Pickup bind", delegate(OutputBind bind)
			{
				_pickupAction = bind;
				SetButtonText(_pickupActionButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_pickupAction = null;
				SetButtonText(_pickupActionButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.Pickup);
		AddInfoCard(panel, 0, 376, 940, 112, "HOW IT WORKS", "1. Set TRIGGER to the key you hold. 2. Set PICKUP BIND to your in-game pickup / interact key. 3. Start the macro, then hold TRIGGER to repeat PICKUP BIND every DELAY ms; let go to stop. Default delay: 1 ms (0 ms is fastest). Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildPickaxePage()
	{
		Panel panel = CreatePage("Pickaxe Edit", "Send your pickaxe bind after you release the edit key.");
		AddStatusCard(panel, MacroMode.PickaxeEdit, "Sends the pickaxe bind after the edit key is released.");
		int num = 462;
		_pickaxeEditTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "EDIT BIND (IN-GAME)", "The exact key or button you press in Fortnite to edit a build. Use the same key as your in-game Edit bind.", _pickaxeEditTrigger.DisplayName, delegate
		{
			CaptureTrigger("Edit trigger", delegate(TriggerBind bind)
			{
				_pickaxeEditTrigger = bind;
				SetButtonText(_pickaxeEditTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_pickaxeEditTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_pickaxeEditTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_pickaxeButton = AddKeyCard(panel, num + 16, 190, num, 166, "PICKAXE BIND", "The in-game key or button that pulls out your pickaxe / harvesting tool.", _pickaxeAction.DisplayName, delegate
		{
			CaptureOutput("Pickaxe bind", delegate(OutputBind bind)
			{
				_pickaxeAction = bind;
				SetButtonText(_pickaxeButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_pickaxeAction = OutputBind.Keyboard(Keys.None);
				SetButtonText(_pickaxeButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.PickaxeEdit);
		AddInfoCard(panel, 0, 376, 940, 112, "HOW IT WORKS", "1. Set EDIT BIND to your in-game Edit key. 2. Set PICKAXE BIND to your pickaxe key. 3. Start the macro, then release your Edit key in-game: the macro taps PICKAXE BIND once. Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildShotgunPage()
	{
		Panel panel = CreatePage("Shotgun Edit", "Send your shotgun bind after you release the edit key.");
		AddStatusCard(panel, MacroMode.ShotgunEdit, "Sends the shotgun bind after the edit key is released.");
		int num = 462;
		_shotgunEditTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "EDIT BIND (IN-GAME)", "The exact key or button you press in Fortnite to edit a build. Use the same key as your in-game Edit bind.", _shotgunEditTrigger.DisplayName, delegate
		{
			CaptureTrigger("Edit trigger", delegate(TriggerBind bind)
			{
				_shotgunEditTrigger = bind;
				SetButtonText(_shotgunEditTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_shotgunEditTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_shotgunEditTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_shotgunButton = AddKeyCard(panel, num + 16, 190, num, 166, "SHOTGUN BIND", "The in-game key or button that equips your shotgun (your weapon slot key).", _shotgunAction.DisplayName, delegate
		{
			CaptureOutput("Shotgun bind", delegate(OutputBind bind)
			{
				_shotgunAction = bind;
				SetButtonText(_shotgunButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_shotgunAction = OutputBind.Keyboard(Keys.None);
				SetButtonText(_shotgunButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.ShotgunEdit);
		AddInfoCard(panel, 0, 376, 940, 112, "HOW IT WORKS", "1. Set EDIT BIND to your in-game Edit key. 2. Set SHOTGUN BIND to your shotgun / weapon slot key. 3. Start the macro, then release your Edit key in-game: the macro taps SHOTGUN BIND once. Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildSprintPage()
	{
		Panel panel = CreatePage("Sprint Edit", "Send your sprint bind after you release the edit key.");
		AddStatusCard(panel, MacroMode.SprintEdit, "Sends the sprint bind after the edit key is released.");
		int num = 462;
		_sprintEditTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "EDIT BIND (IN-GAME)", "The exact key or button you press in Fortnite to edit a build. Use the same key as your in-game Edit bind.", _sprintEditTrigger.DisplayName, delegate
		{
			CaptureTrigger("Edit trigger", delegate(TriggerBind bind)
			{
				_sprintEditTrigger = bind;
				SetButtonText(_sprintEditTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_sprintEditTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_sprintEditTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_sprintButton = AddKeyCard(panel, num + 16, 190, num, 166, "SPRINT BIND", "The in-game key or button you use for sprinting (for example Left Shift).", _sprintAction.DisplayName, delegate
		{
			CaptureOutput("Sprint bind", delegate(OutputBind bind)
			{
				_sprintAction = bind;
				SetButtonText(_sprintButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_sprintAction = OutputBind.Keyboard(Keys.None);
				SetButtonText(_sprintButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.SprintEdit);
		AddInfoCard(panel, 0, 376, 940, 112, "HOW IT WORKS", "1. Set EDIT BIND to your in-game Edit key. 2. Set SPRINT BIND to your sprint key. 3. Start the macro, then release your Edit key in-game: the macro taps SPRINT BIND once. Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildAutoPlacePage()
	{
		Panel panel = CreatePage("Auto Place", "Set keyboard or controller building triggers and the Place bind.");
		AddStatusCard(panel, MacroMode.AutoPlace, "Hold a building key you set below to keep placing. Release to stop.");
		int num = 462;
		for (int i = 0; i < _buildingNames.Length; i++)
		{
			int num2 = i % 2;
			int num3 = i / 2;
			int x = ((num2 != 0) ? (num + 16) : 0);
			int y = 190 + num3 * 124;
			int index = i;
			_buildingButtons[i] = AddKeyCard(panel, x, y, num, 110, _buildingNames[i], "Press the same key or mouse button you use in Fortnite to start this piece. Hold it in-game to keep placing.", _buildingKeys[i]?.DisplayName ?? "SET BIND", delegate
			{
				CaptureTrigger(_buildingNames[index] + " trigger", delegate(TriggerBind bind)
				{
					SetBuildingKey(index, bind);
				}, delegate
				{
					ClearBuildingKey(index);
				});
			});
		}
		_placeBindButton = AddKeyCard(panel, 0, 450, 940, 90, "PLACE BIND", "The in-game Place input the macro presses for you. Usually MOUSE 1 (left click); click to change it.", _placeBind.DisplayName, CapturePlaceBind, MacroMode.AutoPlace);
		return panel;
	}

	private Panel BuildDoubleEditPage()
	{
		Panel panel = CreatePage("Double Edit", "Hold the trigger to tap your Edit bind, then your Select bind, over and over.");
		AddStatusCard(panel, MacroMode.DoubleEdit, "Hold TRIGGER to tap EDIT BIND, then SELECT BIND. Release to stop.");
		_doubleEditTriggerButton = AddKeyCard(panel, 0, 190, 940, 110, "TRIGGER", "Hold this key to run the sequence. Use a key that is NOT your in-game Edit or Select key (for example a side mouse button).", _doubleEditTrigger.DisplayName, delegate
		{
			CaptureTrigger("Double Edit trigger", delegate(TriggerBind bind)
			{
				_doubleEditTrigger = bind;
				SetButtonText(_doubleEditTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_doubleEditTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_doubleEditTriggerButton, "NOT SET");
				SaveSettings();
			});
		}, MacroMode.DoubleEdit);
		int num = 462;
		_doubleEditKey1Button = AddKeyCard(panel, 0, 326, num, 166, "EDIT BIND", "The in-game Edit key pressed first in each cycle. Use the same Edit key as in Fortnite (for example G).", _doubleEditKey1.DisplayName, delegate
		{
			CaptureOutput("Double Edit edit bind", delegate(OutputBind bind)
			{
				_doubleEditKey1 = bind;
				SetButtonText(_doubleEditKey1Button, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_doubleEditKey1 = OutputBind.Keyboard(Keys.None);
				SetButtonText(_doubleEditKey1Button, "NOT SET");
				SaveSettings();
			});
		});
		_doubleEditKey2Button = AddKeyCard(panel, num + 16, 326, num, 166, "SELECT BIND", "The in-game Select / Confirm input pressed right after EDIT BIND (for example MOUSE 1 / left click).", _doubleEditKey2.DisplayName, delegate
		{
			CaptureOutput("Double Edit select bind", delegate(OutputBind bind)
			{
				_doubleEditKey2 = bind;
				SetButtonText(_doubleEditKey2Button, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_doubleEditKey2 = OutputBind.Keyboard(Keys.None);
				SetButtonText(_doubleEditKey2Button, "NOT SET");
				SaveSettings();
			});
		});
		AddInfoCard(panel, 0, 512, 940, 112, "HOW IT WORKS", "1. Set TRIGGER to the key you hold. 2. Set EDIT BIND to your in-game Edit key. 3. Set SELECT BIND to your select / confirm input. 4. Start the macro and hold TRIGGER: it taps EDIT BIND, then SELECT BIND, and repeats. Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildResetBuildingPage()
	{
		Panel panel = CreatePage("Reset Building", "One trigger runs your Edit bind, then your Reset bind.", "OG FN · BUILD RESET");
		AddStatusCard(panel, MacroMode.ResetBuilding, "Trigger → Edit tap → Reset tap.");
		int num = 302;
		_resetBuildingTriggerButton = AddKeyCard(panel, 0, 190, num, 166, "TRIGGER", "A key that Fortnite does not use (for example F6). Pressing it runs the whole sequence once.", _resetBuildingTrigger.DisplayName, delegate
		{
			CaptureTrigger("Reset Building trigger", delegate(TriggerBind bind)
			{
				_resetBuildingTrigger = bind;
				SetButtonText(_resetBuildingTriggerButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_resetBuildingTrigger = TriggerBind.Keyboard(Keys.None);
				SetButtonText(_resetBuildingTriggerButton, "NOT SET");
				SaveSettings();
			});
		});
		_resetBuildingEditButton = AddKeyCard(panel, num + 16, 190, num, 166, "EDIT BIND", "Your in-game Edit key (the key that opens the edit grid). Default: Q.", _resetBuildingEditBind.DisplayName, delegate
		{
			CaptureOutput("Reset Building edit bind", delegate(OutputBind bind)
			{
				_resetBuildingEditBind = bind;
				SetButtonText(_resetBuildingEditButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_resetBuildingEditBind = OutputBind.Keyboard(Keys.None);
				SetButtonText(_resetBuildingEditButton, "NOT SET");
				SaveSettings();
			});
		});
		_resetBuildingBindButton = AddKeyCard(panel, (num + 16) * 2, 190, num, 166, "RESET BIND", "Your in-game Reset Building Piece key. Default: Wheel Down.", _resetBuildingBind.DisplayName, delegate
		{
			CaptureOutput("Reset Building reset bind", delegate(OutputBind bind)
			{
				_resetBuildingBind = bind;
				SetButtonText(_resetBuildingBindButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_resetBuildingBind = OutputBind.Keyboard(Keys.None);
				SetButtonText(_resetBuildingBindButton, "NOT SET");
				SaveSettings();
			});
		});
		RoundedPanel roundedPanel = MakeCard(0, 376, 940, 72, Palette.Card);
		roundedPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 14),
			Text = "EDIT → RESET DELAY",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 39),
			Text = "Pause between the Edit tap and the Reset tap. Default: 1 ms.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8f),
			BackColor = Color.Transparent
		});
		AddDelayControl(roundedPanel, MacroMode.ResetBuilding, new Point(798, 12), new Point(794, 32), 104);
		panel.Controls.Add(roundedPanel);
		AddInfoCard(panel, 0, 468, 940, 106, "HOW IT WORKS", "1. Set TRIGGER to a key Fortnite does not use. 2. Set EDIT BIND to your in-game Edit key (default Q). 3. Set RESET BIND to your Reset key (default Wheel Down). 4. Start the macro and press TRIGGER once: it taps Edit, waits, then taps Reset (no Confirm). Default delay: 1 ms. Click ⓘ for the full guide.");
		return panel;
	}

	private Panel BuildAboutPage()
	{
		Panel panel = CreatePage("About Us", "The people and community behind SZENDO.", "ABOUT SZENDO");
		RoundedPanel roundedPanel = MakeCard(0, 94, 940, 166, Palette.Card);
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 22),
			Text = "SZENDO TWEAKS",
			ForeColor = Palette.Green,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 52),
			Text = "Made by: mr_szendwics (Szendo)",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 93),
			Text = "Discord: 523nd0",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 10f),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(24, 125),
			Text = "If you run into any issues, please let us know.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 9f),
			BackColor = Color.Transparent
		});
		panel.Controls.Add(roundedPanel);
		AddAboutLinkCard(panel, 0, 284, 302, "DISCORD COMMUNITY", "discord.gg/szendotweaks", "https://discord.gg/szendotweaks");
		AddAboutLinkCard(panel, 318, 284, 302, "WEBSITE", "szendotweaks.lovable.app", "https://szendotweaks.lovable.app/");
		AddAboutLinkCard(panel, 636, 284, 302, "TIKTOK", "tiktok.com/@mr_szendwics", "https://www.tiktok.com/@mr_szendwics");
		RoundedPanel roundedPanel2 = MakeCard(0, 430, 940, 94, Palette.CardAlt);
		roundedPanel2.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel2.Controls.Add(new RoundedPanel
		{
			Location = new Point(17, 19),
			Size = new Size(3, 56),
			FillColor = Palette.Green,
			BorderColor = Palette.Green,
			Radius = 2
		});
		RankGradientLabel freeRankLabel = new RankGradientLabel
		{
			AutoSize = true,
			Location = new Point(34, 17),
			Text = "100% FREE",
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		freeRankLabel.SetTier(LicenseTier.None);
		freeRankLabel.Text = "100% FREE";
		roundedPanel2.Controls.Add(freeRankLabel);
		roundedPanel2.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(34, 39),
			Text = "Designed to help improve FPS and reduce input delay.",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 10f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel2.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(34, 65),
			Text = "Free to use. Explore the website and share it with your friends.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8f),
			BackColor = Color.Transparent
		});
		RoundedButton roundedButton = new RoundedButton
		{
			Anchor = (AnchorStyles.Top | AnchorStyles.Right),
			Location = new Point(766, 25),
			Size = new Size(150, 42),
			Text = "VISIT WEBSITE",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold)
		};
		roundedButton.Click += delegate
		{
			OpenAboutLink("https://szendotweaks.lovable.app/");
		};
		roundedPanel2.Controls.Add(roundedButton);
		panel.Controls.Add(roundedPanel2);
		panel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(4, 552),
			Text = "VERSION " + AppVersion,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		RoundedButton roundedButton2 = new RoundedButton
		{
			Anchor = (AnchorStyles.Top | AnchorStyles.Right),
			Location = new Point(796, 542),
			Size = new Size(140, 34),
			Text = "CHANGELOG",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 7
		};
		roundedButton2.Click += delegate
		{
			ShowChangeLog();
		};
		panel.Controls.Add(roundedButton2);
		return panel;
	}

	private Panel BuildSettingsPage()
	{
		Panel panel = CreatePage("Settings", AppBuild.IsDeveloperBuild ? "DEV BUILD · All modules and configuration unlocked." : "Discord roles sync automatically: VIP unlocks Reset Building; Booster, Owner, and Dev unlock Settings.", AppBuild.IsDeveloperBuild ? "DEVELOPER ACCESS" : "RANK ACCESS");
		panel.BackColor = Palette.Background;
		panel.AutoScroll = true;
		panel.AutoScrollMinSize = new Size(0, 686);
		RoundedPanel roundedPanel = MakeCard(0, 84, 940, 110, Palette.Card);
		roundedPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 18),
			Text = "UI SCALE",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 42),
			Text = "Adjust the size of the app interface.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8f),
			BackColor = Color.Transparent
		});
		_uiScaleCombo = new ComboBox
		{
			Location = new Point(22, 68),
			Size = new Size(132, 28),
			DropDownStyle = ComboBoxStyle.DropDownList,
			FlatStyle = FlatStyle.Flat,
			DrawMode = DrawMode.OwnerDrawFixed,
			ItemHeight = 20,
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold),
			IntegralHeight = false
		};
		_uiScaleCombo.DrawItem += DrawProfileComboItem;
		_uiScaleCombo.Items.AddRange(new object[11] { "80%", "85%", "90%", "95%", "100%", "105%", "110%", "115%", "120%", "125%", "130%" });
		_uiScaleCombo.SelectedItem = _uiScalePercent + "%";
		_uiScaleCombo.SelectedIndexChanged += delegate
		{
			if (_uiScaleCombo.SelectedItem is string text && int.TryParse(text.TrimEnd('%'), out var result) && result != _uiScalePercent)
			{
				_uiScalePercent = result;
				SavePreferences();
				ApplyUiScale(result);
			}
		};
		roundedPanel.Controls.Add(_uiScaleCombo);
		AddDarkComboArrow(_uiScaleCombo, roundedPanel);
		_licensedSettingsControls.Add(_uiScaleCombo);
		roundedPanel.Controls.Add(new Label { AutoSize = true, Location = new Point(400, 18), Text = "LANGUAGE", ForeColor = Palette.Muted, Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold), BackColor = Color.Transparent });
		_languageCombo = new ComboBox { Location = new Point(400, 68), Size = new Size(160, 28), DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 20, BackColor = Palette.CardSolid, ForeColor = Palette.White, Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold), IntegralHeight = false };
		_languageCombo.DrawItem += DrawProfileComboItem;
		_languageCombo.Items.AddRange(new object[] { "English", "Deutsch", "Polski" });
		_languageCombo.SelectedItem = _language;
		_languageCombo.SelectedIndexChanged += delegate { if (_languageCombo.SelectedItem is string language) { _language = language; ApplyLanguageUi(); SavePreferences(); } };
		roundedPanel.Controls.Add(_languageCombo);
		AddDarkComboArrow(_languageCombo, roundedPanel);
		_licensedSettingsControls.Add(_languageCombo);
		var customizeThemeButton = new RoundedButton
		{
			Location = new Point(178, 66),
			Size = new Size(190, 32),
			Text = "CUSTOMIZE APPEARANCE",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7.2f, FontStyle.Bold),
			CornerRadius = 8
		};
		customizeThemeButton.Click += delegate
		{
			CustomizeAppearance();
		};
		roundedPanel.Controls.Add(customizeThemeButton);
		_licensedSettingsControls.Add(customizeThemeButton);
		panel.Controls.Add(roundedPanel);
		_ownerSettingsSections.Add(roundedPanel);
		RoundedPanel roundedPanel2 = MakeCard(0, 202, 940, 156, Palette.Card);
		roundedPanel2.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel2.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 18),
			Text = "WINDOW BEHAVIOR",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_closeToTrayCheck = new SettingsCheckBox
		{
			AutoSize = true,
			Location = new Point(22, 47),
			Text = "Minimize to tray when I close the window",
			ForeColor = Palette.White,
			BackColor = Palette.Card,
			Checked = _minimizeToTrayOnClose,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold)
		};
		_closeToTrayCheck.CheckedChanged += delegate
		{
			_minimizeToTrayOnClose = _closeToTrayCheck.Checked;
			SavePreferences();
		};
		roundedPanel2.Controls.Add(_closeToTrayCheck);
		_licensedSettingsControls.Add(_closeToTrayCheck);
		roundedPanel2.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(45, 72),
			Text = "Turn this off to fully exit the app with the window close button.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8f),
			BackColor = Color.Transparent
		});
		_startWithWindowsCheck = new SettingsCheckBox
		{
			AutoSize = true,
			Location = new Point(22, 119),
			Text = "Start with Windows",
			ForeColor = Palette.White,
			BackColor = Palette.Card,
			Checked = _startWithWindows,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold)
		};
		_startWithWindowsCheck.CheckedChanged += delegate
		{
			UpdateStartupOptions();
		};
		roundedPanel2.Controls.Add(_startWithWindowsCheck);
		_licensedSettingsControls.Add(_startWithWindowsCheck);
		_startMinimizedCheck = new SettingsCheckBox
		{
			AutoSize = true,
			Location = new Point(260, 119),
			Text = "Start minimized in tray",
			ForeColor = Palette.White,
			BackColor = Palette.Card,
			Checked = _startMinimizedToTray,
			Enabled = _startWithWindows,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold)
		};
		_startMinimizedCheck.CheckedChanged += delegate
		{
			UpdateStartupOptions();
		};
		roundedPanel2.Controls.Add(_startMinimizedCheck);
		_licensedSettingsControls.Add(_startMinimizedCheck);
		_discordRichPresenceCheck = new SettingsCheckBox
		{
			AutoSize = true,
			Location = new Point(500, 119),
			Text = "Show “Using Szendo Macro” on Discord",
			ForeColor = Palette.White,
			BackColor = Palette.Card,
			Checked = _discordRichPresenceEnabled,
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold)
		};
		_discordRichPresenceCheck.CheckedChanged += delegate
		{
			_discordRichPresenceEnabled = _discordRichPresenceCheck.Checked;
			DiscordRichPresence.SetEnabled(_discordRichPresenceEnabled);
			SavePreferences();
		};
		roundedPanel2.Controls.Add(_discordRichPresenceCheck);
		_licensedSettingsControls.Add(_discordRichPresenceCheck);
		panel.Controls.Add(roundedPanel2);
		_ownerSettingsSections.Add(roundedPanel2);
		RoundedPanel roundedPanel3 = MakeCard(0, 366, 940, 92, Palette.Card);
		roundedPanel3.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel3.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 18),
			Text = "PROFILE BACKUP",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel3.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 43),
			Text = "The previous profile collection is saved automatically before changes.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8f),
			BackColor = Color.Transparent
		});
		_restoreBackupButton = new RoundedButton
		{
			Anchor = (AnchorStyles.Top | AnchorStyles.Right),
			Location = new Point(730, 25),
			Size = new Size(190, 42),
			Text = "RESTORE BACKUP",
			FillColor = Palette.CardAlt,
			HoverColor = Palette.GreenHover,
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 8,
			Enabled = File.Exists(_profilesBackupPath)
		};
		_restoreBackupButton.Click += delegate
		{
			RestoreProfileBackup();
		};
		roundedPanel3.Controls.Add(_restoreBackupButton);
		panel.Controls.Add(roundedPanel3);
		_ownerSettingsSections.Add(roundedPanel3);
		RoundedPanel updatePanel = MakeCard(0, 582, 940, 86, Palette.Card);
		_updatePanel = updatePanel;
		updatePanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		updatePanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 12),
			Text = "APPLICATION UPDATE",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		updatePanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 33),
			Text = "Installed version: v" + AppVersion,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.2f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_updateStatusLabel = new Label
		{
			AutoSize = false,
			Location = new Point(22, 55),
			Size = new Size(670, 22),
			Text = AppBuild.IsDeveloperBuild || AppBuild.IsControllerBuild ? "Automatic updates are disabled in this build type." : "Check GitHub for the latest Szendo Macro release and install it without downloading the setup manually.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f),
			BackColor = Color.Transparent,
			AutoEllipsis = true
		};
		updatePanel.Controls.Add(_updateStatusLabel);
		_updateButton = new RoundedButton
		{
			Anchor = AnchorStyles.Top | AnchorStyles.Right,
			Location = new Point(712, 22),
			Size = new Size(206, 42),
			Text = "CHECK FOR UPDATES",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 8,
			Enabled = !AppBuild.IsDeveloperBuild && !AppBuild.IsControllerBuild
		};
		_updateButton.Click += delegate
		{
			_ = RunUiActionAsync(HandleUpdateButtonClickAsync, "Update button");
		};
		updatePanel.Controls.Add(_updateButton);
		panel.Controls.Add(updatePanel);
		RoundedPanel licensePanel = MakeCard(0, 466, 940, 108, Palette.Card);
		_licensePanel = licensePanel;
		licensePanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		licensePanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 14),
			Text = "DISCORD LOGIN & RANK",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_licenseStatusLabel = new Label
		{
			AutoSize = false,
			Location = new Point(22, 34),
			Size = new Size(850, 22),
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		licensePanel.Controls.Add(_licenseStatusLabel);
		_activateLicenseButton = new RoundedButton
		{
			Anchor = AnchorStyles.Top | AnchorStyles.Right,
			Location = new Point(704, 56),
			Size = new Size(212, 34),
			Text = "SIGN IN / REFRESH RANK",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 8
		};
		_activateLicenseButton.Click += delegate
		{
			_ = RunUiActionAsync(RefreshDiscordRankAsync, "Manual Discord rank refresh");
		};
		licensePanel.Controls.Add(_activateLicenseButton);
		licensePanel.Controls.Add(new Label
		{
			AutoSize = false,
			AutoEllipsis = true,
			Location = new Point(22, 64),
			Size = new Size(660, 34),
			Text = AppBuild.IsDeveloperBuild
				? "Developer build: all features are unlocked locally; no sign-in or license key is needed."
				: "Discord sign-in is the rank login. The encrypted session is reused locally; role changes sync automatically every 10 minutes.",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7.5f),
			BackColor = Color.Transparent
		});
		licensePanel.Visible = !AppBuild.IsDeveloperBuild;
		panel.Controls.Add(licensePanel);
		RefreshLicenseControls();
		_resetDefaultsButton = new RoundedButton
		{
			Anchor = (AnchorStyles.Top | AnchorStyles.Right),
			Location = new Point(552, 25),
			Size = new Size(166, 42),
			Text = "RESET DEFAULTS",
			FillColor = Palette.CardAlt,
			HoverColor = Color.FromArgb(128, 51, 48),
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			CornerRadius = 8
		};
		_resetDefaultsButton.Click += delegate
		{
			ResetCurrentProfileDefaults();
		};
		roundedPanel3.Controls.Add(_resetDefaultsButton);
		_settingsLockedNotice = MakeCard(0, 94, 940, 88, Palette.CardAlt);
		_settingsLockedNotice.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		_settingsLockedNotice.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(22, 16),
			Text = "SETTINGS LOCKED",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		_settingsLockedMessage = new Label
		{
			AutoSize = false,
			Location = new Point(22, 39),
			Size = new Size(890, 34),
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 9f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		_settingsLockedNotice.Controls.Add(_settingsLockedMessage);
		panel.Controls.Add(_settingsLockedNotice);
		UpdateSettingsLockState();
		return panel;
	}

	private void SaveBotTokenFromSettings()
	{
		if (_botTokenInput == null || string.IsNullOrWhiteSpace(_botTokenInput.Text))
		{
			MessageBox.Show(this, "Paste the Discord bot token first.", "Bot token required", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}

		try
		{
			BotTokenStore.Save(_botTokenInput.Text);
			_botTokenInput.Clear();
			RefreshBotTokenStatus();
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, "The token could not be saved securely.\n\n" + exception.Message, "Token save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void LaunchBotSetup()
	{
		string setupPath = Path.Combine(AppContext.BaseDirectory, "SzendoTweaks Bot Setup.exe");
		if (!File.Exists(setupPath))
		{
			MessageBox.Show(this, "Bot Setup is not next to this Dev build. Keep the Dev macro, Bot Setup, and bot EXE together in the same folder.", "Bot Setup not found", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(setupPath) { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory });
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, "Bot Setup could not be opened.\n\n" + exception.Message, "Could not open Bot Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void LaunchBot()
	{
		try
		{
			if (!BotTokenStore.TryRead(out _))
			{
				MessageBox.Show(this, "Save the bot token first, then start the bot.", "Bot token required", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			string botPath = Path.Combine(AppContext.BaseDirectory, "SzendoTweaks Bot 1.3.4.exe");
			if (!File.Exists(botPath))
			{
				MessageBox.Show(this, "The bot EXE is not next to this Dev build. Keep the Dev macro, Bot Setup, and bot EXE together in the same folder.", "Bot file not found", MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			Process.Start(new ProcessStartInfo(botPath) { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory });
		}
		catch (Exception exception)
		{
			MessageBox.Show(this, "The bot could not be started.\n\n" + exception.Message, "Bot launch failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
		}
	}

	private void RefreshBotTokenStatus()
	{
		if (_botTokenStatus == null)
		{
			return;
		}

		try
		{
			bool saved = BotTokenStore.TryRead(out _);
			_botTokenStatus.Text = saved
				? "Token saved in Windows Credential Manager for this Windows account."
				: "No token saved yet. The token is never written into the EXE or a plain text file.";
			_botTokenStatus.ForeColor = saved ? Palette.Green : Palette.Muted;
		}
		catch (Exception exception)
		{
			_botTokenStatus.Text = "Secure token storage is unavailable: " + exception.Message;
			_botTokenStatus.ForeColor = Color.FromArgb(255, 119, 106);
		}
	}

	private void UpdateSettingsLockState()
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		bool settingsUnlocked = HasSettingsAccess;
		foreach (Control section in _ownerSettingsSections)
		{
			section.Visible = settingsUnlocked;
		}
		if (_settingsLockedNotice != null)
		{
			_settingsLockedNotice.Visible = !settingsUnlocked;
		}
		if (_settingsLockedMessage != null)
		{
			_settingsLockedMessage.Text = _licenseTier == LicenseTier.Vip
				? "VIP includes Reset Building. Free macro binds remain configurable. Booster, Owner, or Dev is required to open Settings."
				: "Free macro binds and delays remain configurable. A Discord Booster, Owner, or Dev role unlocks Settings.";
		}
		bool licensePanelVisible = !AppBuild.IsDeveloperBuild;
		if (_licensePanel != null)
		{
			_licensePanel.Location = new Point(0, settingsUnlocked ? 466 : 190);
		}
		if (_updatePanel != null)
		{
			_updatePanel.Location = new Point(0, licensePanelVisible ? (settingsUnlocked ? 582 : 314) : 466);
		}
		if (_resetDefaultsButton != null)
		{
			_resetDefaultsButton.Visible = settingsUnlocked;
		}
	}

	private void RefreshLicenseControls()
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		if (_licenseStatusLabel != null && !_licenseStatusLabel.IsDisposed)
		{
			_licenseStatusLabel.Text = _licenseStatusMessage;
			_licenseStatusLabel.ForeColor = _licenseTier != LicenseTier.None ? GetTierColor(_licenseTier) : Palette.Muted;
		}
		if (_activateLicenseButton != null && !_activateLicenseButton.IsDisposed)
		{
			_activateLicenseButton.Enabled = !AppBuild.IsDeveloperBuild && !_licenseRequestInProgress;
		}
	}

	private void SetUpdateUi(string? buttonText, bool enabled, string statusText, Color statusColor)
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		if (_updateButton != null && !_updateButton.IsDisposed)
		{
			if (buttonText != null)
			{
				_updateButton.Text = buttonText;
			}
			_updateButton.Enabled = enabled;
		}
		if (_updateStatusLabel != null && !_updateStatusLabel.IsDisposed)
		{
			_updateStatusLabel.Text = statusText;
			_updateStatusLabel.ForeColor = statusColor;
		}
	}

	private async Task HandleUpdateButtonClickAsync()
	{
		if (AppBuild.IsDeveloperBuild || AppBuild.IsControllerBuild || _updateOperationInProgress)
		{
			return;
		}
		if (_pendingUpdate != null)
		{
			await InstallPendingUpdateFromSettingsAsync(_pendingUpdate);
			return;
		}

		_updateOperationInProgress = true;
		SetUpdateUi("CHECKING...", false, "Checking GitHub for the latest Szendo Macro release...", Palette.Muted);
		try
		{
			UpdateCheckResult check = await UpdateService.CheckForUpdatesAsync();
			if (IsDisposed || Disposing)
			{
				return;
			}
			if (!check.Success)
			{
				_pendingUpdate = null;
				SetUpdateUi("CHECK FOR UPDATES", true, check.Message, Color.FromArgb(255, 120, 105));
				return;
			}
			if (!check.UpdateAvailable || check.Release == null)
			{
				_pendingUpdate = null;
				SetUpdateUi("CHECK FOR UPDATES", true, check.Message, Palette.Green);
				return;
			}
			_pendingUpdate = check.Release;
			string sizeText = check.Release.Size > 0 ? " (" + Math.Round(check.Release.Size / 1048576.0) + " MB)" : "";
			SetUpdateUi("DOWNLOAD & INSTALL", true, check.Message + " Click again to download and install" + sizeText + ".", Palette.Teal);
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Manual update check");
			_pendingUpdate = null;
			SetUpdateUi("CHECK FOR UPDATES", true, "Could not check for updates right now. Please try again later.", Color.FromArgb(255, 120, 105));
		}
		finally
		{
			_updateOperationInProgress = false;
		}
	}

	private async Task InstallPendingUpdateFromSettingsAsync(UpdateRelease release)
	{
		_updateOperationInProgress = true;
		SetUpdateUi("DOWNLOADING... 0%", false, "Downloading update v" + release.Version.ToString(3) + "...", Palette.Teal);
		try
		{
			Progress<UpdateProgress> progress = new Progress<UpdateProgress>(update =>
			{
				if (IsDisposed || Disposing || _updateButton == null || _updateButton.IsDisposed || _updateStatusLabel == null || _updateStatusLabel.IsDisposed)
				{
					return;
				}
				long receivedMb = update.BytesReceived / 1048576;
				if (update.Percent.HasValue)
				{
					_updateButton.Text = "DOWNLOADING... " + ((int)Math.Round(update.Percent.Value)) + "%";
					string totalText = update.TotalBytes.HasValue ? " / " + (update.TotalBytes.Value / 1048576) + " MB" : "";
					_updateStatusLabel.Text = "Downloading update v" + release.Version.ToString(3) + ": " + receivedMb + " MB" + totalText;
				}
				else
				{
					_updateButton.Text = "DOWNLOADING...";
					_updateStatusLabel.Text = "Downloading update v" + release.Version.ToString(3) + ": " + receivedMb + " MB";
				}
			});
			UpdateInstallResult result = await UpdateService.InstallUpdateAsync(release, progress);
			if (IsDisposed || Disposing)
			{
				return;
			}
			if (!result.Success)
			{
				SetUpdateUi("DOWNLOAD & INSTALL", true, result.Message, Color.FromArgb(255, 120, 105));
				return;
			}
			SetUpdateUi("INSTALLING...", false, result.Message, Palette.Green);
			await Task.Delay(900);
			if (IsDisposed || Disposing)
			{
				return;
			}
			_exitRequested = true;
			Application.Exit();
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Manual update installation");
			SetUpdateUi("DOWNLOAD & INSTALL", true, "The update could not be installed right now. Please try again later.", Color.FromArgb(255, 120, 105));
		}
		finally
		{
			_updateOperationInProgress = false;
		}
	}

	private async Task<bool> TryRestoreMembershipAsync(bool alreadyCheckedNotMember)
	{
		bool checkedNotMember = alreadyCheckedNotMember;
		for (int attempt = 0; attempt < 12; attempt++)
		{
			if (!checkedNotMember && await DiscordMembershipGate.CheckMembershipAsync(force: true))
			{
				return true;
			}
			checkedNotMember = false;
			if (DiscordMembershipGate.ShowJoinPrompt(this, allowRetry: true) != DiscordMembershipGate.JoinPromptResult.Retry)
			{
				return false;
			}
		}
		return false;
	}

	private async Task RefreshDiscordRankAsync()
	{
		if (AppBuild.IsDeveloperBuild || _licenseRequestInProgress)
		{
			return;
		}
		_licenseRequestInProgress = true;
		_licenseStatusMessage = "Checking your Discord server membership and roles...";
		RefreshLicenseControls();
		try
		{
			bool stillMember = await DiscordMembershipGate.CheckMembershipAsync(force: true);
			if (IsDisposed || Disposing)
			{
				return;
			}
			if (!stillMember)
			{
				StopMacro();
				stillMember = await TryRestoreMembershipAsync(alreadyCheckedNotMember: true);
				if (IsDisposed || Disposing)
				{
					return;
				}
			}
			if (!stillMember)
			{
				Application.Exit();
				return;
			}
			_membershipCheckFailures = 0;
			LicenseTier tier = DiscordMembershipGate.CurrentRank;
			ApplyLicenseAccess(tier, GetDiscordRankStatus(tier));
		}
		catch (Exception exception)
		{
			Program.RecordRecoverableException(exception, "Manual Discord rank refresh");
			_licenseStatusMessage = "Discord could not be reached. Your last confirmed access stays in effect while automatic checks retry.";
			if (!IsDisposed && !Disposing)
			{
				RefreshLicenseControls();
			}
		}
		finally
		{
			_licenseRequestInProgress = false;
			if (!IsDisposed && !Disposing)
			{
				RefreshLicenseControls();
			}
		}
	}

	private void ApplyLicenseAccess(LicenseTier tier, string statusMessage)
	{
		if (AppBuild.IsDeveloperBuild)
		{
			tier = LicenseTier.Dev;
			statusMessage = "DEV BUILD: all modules and configuration are unlocked.";
		}
		else
		{
			tier = DiscordMembershipGate.CurrentRank;
			statusMessage = GetDiscordRankStatus(tier);
		}
		_licenseTier = tier;
		_licenseStatusMessage = statusMessage;
		if (!HasResetBuildingAccess && _activeModes.Contains(MacroMode.ResetBuilding))
		{
			StopMode(MacroMode.ResetBuilding);
		}
		if (!HasResetBuildingAccess && _navButtons.TryGetValue(MacroMode.ResetBuilding, out RoundedButton? resetNav) && resetNav.Selected)
		{
			ShowPage(MacroMode.Drag);
		}
		SetStatus();
	}

	private static string GetDiscordRankStatus(LicenseTier tier)
	{
		return tier switch
		{
			LicenseTier.Dev => "Dev Discord role verified. All modules and configuration are unlocked.",
			LicenseTier.Owner => "Owner Discord role verified. Full settings and all modules are unlocked.",
			LicenseTier.Booster => "Booster Discord role verified. Full settings and all modules are unlocked.",
			LicenseTier.Vip => "VIP Discord role verified. Reset Building is unlocked.",
			_ => "No Discord rank is active."
		};
	}

	private bool EnsureLicenseForSettings()
	{
		if (HasSettingsAccess)
		{
			return true;
		}
		_licenseStatusMessage = _licenseTier == LicenseTier.Vip
			? "VIP unlocks Reset Building only. Booster, Owner, or Dev is required to edit Settings."
			: "A Discord Booster, Owner, or Dev rank is required to edit Settings. Macros remain free to use.";
		RefreshLicenseControls();
		ShowPage(MacroMode.Settings);
		return false;
	}

	private static Color GetTierColor(LicenseTier tier)
	{
		return tier switch
		{
			LicenseTier.Dev => Color.FromArgb(65, 220, 193),
			LicenseTier.Owner => Color.FromArgb(78, 229, 117),
			LicenseTier.Booster => Color.FromArgb(183, 132, 255),
			LicenseTier.Vip => Color.FromArgb(236, 190, 83),
			_ => Palette.Muted
		};
	}

	private static bool IsWithinControl(Control control, Control parent)
	{
		for (Control? current = control; current != null; current = current.Parent)
		{
			if (current == parent)
			{
				return true;
			}
		}
		return false;
	}

	private void ShowRankRequired()
	{
		MessageBox.Show(this,
			"Reset Building is a ranked module. Ask a server admin to grant you VIP, Booster, Owner, or Dev in Discord to unlock it.",
			"Rank required", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private void ShowTweaksRankRequired()
	{
		MessageBox.Show(this,
			"Tweaks are locked. An active Booster, Owner, or Dev Discord role is required to use Windows tweaks.",
			"Rank required", MessageBoxButtons.OK, MessageBoxIcon.Information);
	}

	private void ShowQuickStart(MacroMode? requestedMode = null)
	{
		bool isMacroGuide = requestedMode.HasValue;
		string macroGuideName = (requestedMode.HasValue ? TranslateModeTitle(requestedMode.Value) : string.Empty);
		string dialogTitleText = _language == "Deutsch"
			? (isMacroGuide ? "Szendo Macro - " + macroGuideName + " einrichten" : "Szendo Macro - Anleitung")
			: _language == "Polski"
				? (isMacroGuide ? "Szendo Macro - " + macroGuideName + " konfiguracja" : "Szendo Macro - Instrukcja")
				: (isMacroGuide ? "Szendo Macro - " + macroGuideName + " setup" : "Szendo Macro - Quick Guide");
		string headerText = _language == "Deutsch" ? "SZENDO MACRO  /  ANLEITUNG" : _language == "Polski" ? "SZENDO MACRO  /  INSTRUKCJA" : "SZENDO MACRO  /  QUICK GUIDE";
		string eyebrowText = _language == "Deutsch" ? "BIND-EINRICHTUNG  /  ALLE MAKROS" : _language == "Polski" ? "KONFIGURACJA BINDÓW  /  WSZYSTKIE MAKRA" : "BIND SETUP  /  ALL MACROS";
		string headingText = _language == "Deutsch" ? "Alle Makros einrichten" : _language == "Polski" ? "Skonfiguruj każde makro" : "Set up every macro";
		if (isMacroGuide)
		{
			headerText = "SZENDO MACRO  /  " + macroGuideName.ToUpperInvariant() + (_language == "Deutsch" ? " EINRICHTEN" : _language == "Polski" ? " KONFIGURACJA" : " SETUP");
			eyebrowText = (_language == "Deutsch" ? "BIND-EINRICHTUNG  /  " : _language == "Polski" ? "KONFIGURACJA BINDÓW  /  " : "BIND SETUP  /  ") + macroGuideName.ToUpperInvariant();
			headingText = _language == "Deutsch" ? macroGuideName + " einrichten" : _language == "Polski" ? "Skonfiguruj: " + macroGuideName : macroGuideName + " setup";
		}
		using Form dialog = new Form
		{
			Text = dialogTitleText,
			StartPosition = FormStartPosition.CenterParent,
			FormBorderStyle = FormBorderStyle.None,
			MaximizeBox = false,
			MinimizeBox = false,
			ShowInTaskbar = false,
			ClientSize = new Size(700, 540),
			BackColor = Palette.Background,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 9f)
		};
		dialog.SizeChanged += delegate { RoundedGeometry.UpdateRegion(dialog, 14); };
		dialog.Shown += delegate { RoundedGeometry.UpdateRegion(dialog, 14); };
		RoundedPanel frame = MakeCard(8, 8, 684, 524, Palette.Card);
		frame.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
		PremiumHeaderPanel titleBar = new PremiumHeaderPanel
		{
			Location = new Point(12, 12),
			Size = new Size(676, 42),
			BackColor = Palette.Header
		};
		Label dialogTitle = new Label
		{
			AutoSize = true,
			Location = new Point(16, 13),
			Text = headerText,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		titleBar.Controls.Add(dialogTitle);
		RoundedButton titleCloseButton = new RoundedButton
		{
			Location = new Point(640, 7),
			Size = new Size(28, 28),
			Text = "×",
			FillColor = Palette.Card,
			HoverColor = Color.FromArgb(168, 57, 57),
			GlowColor = Color.FromArgb(255, 95, 88),
			TextColor = Palette.White,
			Font = new Font(Palette.FontFamily, 13f),
			CornerRadius = 8
		};
		titleCloseButton.Click += delegate { dialog.Close(); };
		titleBar.Controls.Add(titleCloseButton);
		void BeginDialogDrag(object? _, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				Native.ReleaseCapture();
				Native.SendMessage(dialog.Handle, 161, new IntPtr(2), IntPtr.Zero);
			}
		}
		titleBar.MouseDown += BeginDialogDrag;
		dialogTitle.MouseDown += BeginDialogDrag;
		frame.Controls.Add(titleBar);
		RoundedPanel card = MakeCard(22, 64, 656, 452, Palette.Card);
		card.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
		Label eyebrow = new Label
		{
			AutoSize = true,
			Location = new Point(22, 18),
			Text = eyebrowText,
			ForeColor = Palette.Teal,
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		card.Controls.Add(eyebrow);
		Label heading = new Label
		{
			AutoSize = true,
			Location = new Point(20, 39),
			Text = headingText,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 19f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		card.Controls.Add(heading);
		RichTextBox guideText = new RichTextBox
		{
			Location = new Point(22, 84),
			Size = new Size(612, 286),
			Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
			ReadOnly = true,
			ScrollBars = RichTextBoxScrollBars.Vertical,
			BorderStyle = BorderStyle.None,
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f),
			WordWrap = true,
			DetectUrls = false,
			HideSelection = false,
			Text = GetQuickGuideText(requestedMode).Replace("\r\n", "\n").Replace("\n", "\r\n")
		};
		card.Controls.Add(guideText);
		RoundedButton closeButton = new RoundedButton
		{
			Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
			Location = new Point(500, 398),
			Size = new Size(130, 34),
			Text = _language == "Deutsch" ? "FERTIG" : _language == "Polski" ? "GOTOWE" : "DONE",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
			CornerRadius = 8
		};
		closeButton.Click += delegate { dialog.Close(); };
		card.Controls.Add(closeButton);
		frame.Controls.Add(card);
		dialog.Controls.Add(frame);
		dialog.AcceptButton = closeButton;
		dialog.ShowDialog(this);
	}

	private string GetQuickGuideText(MacroMode? mode)
	{
		if (_language == "Deutsch")
		{
			return mode.HasValue ? GetGermanMacroGuide(mode.Value) : GetGermanOverviewGuide();
		}
		if (_language == "Polski")
		{
			return mode.HasValue ? GetPolishMacroGuide(mode.Value) : GetPolishOverviewGuide();
		}
		return mode.HasValue ? GetEnglishMacroGuide(mode.Value) : GetEnglishOverviewGuide();
	}

	private string GetEnglishOverviewGuide()
	{
		return "SZENDO MACRO  ·  QUICK GUIDE\n\n"
			+ "Pick a macro on the left, or click the circled ⓘ on a macro page to open that macro's own step-by-step bind guide.\n\n"
			+ "HOW TO SET ANY BIND\n"
			+ "1. Click the green bind button on the macro page (TRIGGER, EDIT BIND, SELECT EDIT BIND ...).\n"
			+ "2. When the capture window says WAITING FOR INPUT, press the key, mouse button or controller button you use in the game.\n"
			+ "3. The bind saves automatically. SAVE BINDS at the top right saves everything again; if saving fails, the status shows SAVE FAILED.\n"
			+ "4. CLEAR BIND removes a bind. ESC cancels without changing anything. If the capture window ignores your input, click its window once so it has focus.\n\n"
			+ "WHAT TO PUT ON EACH CARD\n"
			+ "TRIGGER = the key the macro listens for. You hold or tap it in-game.\n"
			+ "Output bind (SELECT EDIT, PICKUP, PICKAXE, SHOTGUN, SPRINT, EDIT, SELECT, RESET, PLACE) = the key the macro presses for you. Put the SAME key here that you use in Fortnite for that action.\n"
			+ "EDIT BIND in Pickaxe / Shotgun / Sprint Edit and in Double Edit = your real in-game Edit key.\n"
			+ "Use a separate trigger for each macro you want to run separately.\n\n"
			+ "GOOD TO KNOW\n"
			+ "- Every macro starts with a 1 ms delay. If the game misses inputs, raise it by 5–10 ms.\n"
			+ "- The Start / Stop bind (F8 by default) stops every running macro and beats macro triggers.\n"
			+ "- Free macros work without a rank. Double Edit and Reset Building need an eligible Discord role.\n\n"
			+ "MACROS AT A GLANCE\n"
			+ "1 · Drag Macro - Hold TRIGGER to hold SELECT EDIT BIND. Let go to release it.\n"
			+ "2 · Pickup Macro - Hold TRIGGER to repeat PICKUP BIND every DELAY ms. Let go to stop.\n"
			+ "3 · Pickaxe Edit - Set EDIT BIND to your in-game Edit key. When you let go of Edit, it taps PICKAXE BIND once.\n"
			+ "4 · Shotgun Edit - Set EDIT BIND to your in-game Edit key. When you let go of Edit, it taps SHOTGUN BIND once.\n"
			+ "5 · Sprint Edit - Set EDIT BIND to your in-game Edit key. When you let go of Edit, it taps SPRINT BIND once.\n"
			+ "6 · Auto Place - Set WALL, FLOOR, STAIRS and ROOF to your building keys and PLACE BIND to your in-game Place input (usually MOUSE 1). Hold a building key in-game to keep placing. Binds save automatically.\n"
			+ "7 · Double Edit (rank) - Hold TRIGGER: it taps EDIT BIND, then SELECT BIND, and repeats. Let go to stop.\n"
			+ "8 · Reset Building (rank) - Press TRIGGER once: it taps EDIT BIND, waits DELAY ms, then taps RESET BIND.";
	}

	private string GetEnglishMacroGuide(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag => "DRAG MACRO  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nWhile you hold TRIGGER, the macro holds SELECT EDIT BIND for you.\n\n"
				+ "SETUP\n"
				+ "1. TRIGGER - click it and press the key or mouse button you want to hold to start dragging (for example a side mouse button).\n"
				+ "2. SELECT EDIT BIND - click it and press the in-game input that should stay held while you drag (for example MOUSE 1 / left click).\n"
				+ "3. DELAY (MS) - how long it waits before holding SELECT EDIT BIND. Default: 1 ms. Raise it only if the game reacts too early.\n\n"
				+ "START\nPress START MACRO (or START ALL on the dashboard), then hold TRIGGER in-game. Let go of TRIGGER to release SELECT EDIT BIND.\n\n"
				+ "NOTE\nChoose a trigger that is not your normal fire / aim button, so the macro does not mix with your in-game action. Binds save automatically; SAVE BINDS saves again.",
			MacroMode.Pickup => "PICKUP MACRO  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nWhile you hold TRIGGER, the macro presses PICKUP BIND again and again until you let go.\n\n"
				+ "SETUP\n"
				+ "1. TRIGGER - the key or mouse button you hold to repeat pickup (for example F or a side mouse button).\n"
				+ "2. PICKUP BIND - the in-game key that picks up / interacts. Put your Fortnite Pickup / Interact / Use key here (default E or F).\n"
				+ "3. DELAY (MS) - pause between repeated presses. Default: 1 ms; 0 ms is the fastest. Raise it by 5–10 ms if the game skips a pickup.\n\n"
				+ "START\nPress START MACRO, then hold TRIGGER in-game. Release TRIGGER to stop.\n\n"
				+ "NOTE\nDo not use the same key for TRIGGER and PICKUP BIND. Binds save automatically; SAVE BINDS saves again.",
			MacroMode.PickaxeEdit => "PICKAXE EDIT  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nAfter you let go of your Edit key, the macro taps PICKAXE BIND once.\n\n"
				+ "SETUP\n"
				+ "1. EDIT BIND (IN-GAME) - the exact key or button you press in Fortnite to edit a build. Set it to the SAME key as your in-game Edit bind.\n"
				+ "2. PICKAXE BIND - the key that pulls out your pickaxe / harvesting tool in Fortnite.\n"
				+ "3. DELAY (MS) - how long after pressing Edit the macro waits before it can fire. Default: 1 ms. Raise it if the pickaxe does not come out.\n\n"
				+ "START\nPress START MACRO, then use your Edit key in-game. When you release Edit, the macro taps PICKAXE BIND once.\n\n"
				+ "NOTE\nBinds save automatically; SAVE BINDS saves again.",
			MacroMode.ShotgunEdit => "SHOTGUN EDIT  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nAfter you let go of your Edit key, the macro taps SHOTGUN BIND once.\n\n"
				+ "SETUP\n"
				+ "1. EDIT BIND (IN-GAME) - the exact key or button you press in Fortnite to edit a build. Set it to the SAME key as your in-game Edit bind.\n"
				+ "2. SHOTGUN BIND - the weapon slot key that equips your shotgun in Fortnite (for example 2).\n"
				+ "3. DELAY (MS) - how long after pressing Edit the macro waits before it can fire. Default: 1 ms. Raise it if the shotgun does not come out.\n\n"
				+ "START\nPress START MACRO, then use your Edit key in-game. When you release Edit, the macro taps SHOTGUN BIND once.\n\n"
				+ "NOTE\nBinds save automatically; SAVE BINDS saves again.",
			MacroMode.SprintEdit => "SPRINT EDIT  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nAfter you let go of your Edit key, the macro taps SPRINT BIND once.\n\n"
				+ "SETUP\n"
				+ "1. EDIT BIND (IN-GAME) - the exact key or button you press in Fortnite to edit a build. Set it to the SAME key as your in-game Edit bind.\n"
				+ "2. SPRINT BIND - the in-game key you use for sprinting (for example Left Shift).\n"
				+ "3. DELAY (MS) - how long after pressing Edit the macro waits before it can fire. Default: 1 ms. Raise it if sprint does not start.\n\n"
				+ "START\nPress START MACRO, then use your Edit key in-game. When you release Edit, the macro taps SPRINT BIND once.\n\n"
				+ "NOTE\nBinds save automatically; SAVE BINDS saves again.",
			MacroMode.AutoPlace => "AUTO PLACE  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nWhile you hold one of your building keys, the macro taps PLACE BIND for you, so you place piece after piece without clicking Place yourself.\n\n"
				+ "SETUP\n"
				+ "1. WALL, FLOOR, STAIRS, ROOF - click each card and press the SAME key or mouse button you use in Fortnite to start that piece (for example R, F, B, V or side mouse buttons). These are your triggers: the game builds the piece, the macro only places it. Set at least one.\n"
				+ "2. PLACE BIND - click it and press your in-game Place input (usually MOUSE 1 / left click). This is what the macro presses for you.\n"
				+ "3. DELAY (MS) - time between Place presses while you hold a building key. Default: 1 ms; the repeat has a safe minimum interval of about 25 ms. Raise it if the game cannot keep up.\n\n"
				+ "START\nPress START MACRO (mark Auto Place in the sidebar or on the dashboard for START ALL), then hold a building key in-game. Let go of the key to stop placing.\n\n"
				+ "GOOD TO KNOW\n- Each piece needs a different key, and at least one piece key must be set, otherwise the macro will not start.\n- Binds save automatically. If the cards show your keys, they are saved; SAVE BINDS saves them again.",
			MacroMode.DoubleEdit => "DOUBLE EDIT  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nWhile you hold TRIGGER, the macro taps EDIT BIND, then SELECT BIND, and repeats the sequence. Release TRIGGER to stop.\n\n"
				+ "SETUP\n"
				+ "1. TRIGGER - click it and press the key you want to hold to run the sequence. Pick a key that is NOT your in-game Edit or Select key (for example a side mouse button).\n"
				+ "2. EDIT BIND - click it and press your in-game Edit key, the key that enters edit mode (for example G, or your custom Edit key).\n"
				+ "3. SELECT BIND - click it and press the input that selects / confirms the edit after Edit (for example MOUSE 1 / left click or your confirm key).\n"
				+ "4. DELAY (MS) - controls how long each tap is held and the pause between cycles. Default: 1 ms. Raise it (for example 10–25 ms) if the game misses a tap.\n\n"
				+ "START\nPress START MACRO, hold TRIGGER in-game to run the sequence, and release TRIGGER to stop.\n\n"
				+ "NOTE\nAll three binds are required. Binds save automatically; SAVE BINDS saves again. This module needs an eligible Discord role.",
			MacroMode.ResetBuilding => "RESET BUILDING  ·  SETUP GUIDE\n\n"
				+ "WHAT IT DOES\nEach press of TRIGGER taps EDIT BIND, waits, then taps RESET BIND once. It does not press Confirm.\n\n"
				+ "SETUP\n"
				+ "1. TRIGGER - a separate key that Fortnite does not use (for example F6). Pressing it runs the whole sequence once.\n"
				+ "2. EDIT BIND - your in-game Edit key, the key that opens the edit grid (the app starts with Q; the Fortnite default is G - set whichever you use).\n"
				+ "3. RESET BIND - your in-game Reset Building Piece key (the app starts with Wheel Down).\n"
				+ "4. EDIT → RESET DELAY (MS) - pause between the Edit tap and the Reset tap. Default: 1 ms. Raise it (for example 20–50 ms) if Reset happens before the edit menu opens.\n\n"
				+ "START\nPress START MACRO, then press TRIGGER once while looking at a build you want to reset.\n\n"
				+ "NOTE\nAll three binds are required. Binds save automatically; SAVE BINDS saves again. This module needs an eligible Discord role.",
			_ => "Open a macro page and click its circled ⓘ button to see its setup guide."
		};
	}

	private string GetGermanOverviewGuide()
	{
		return "SZENDO MACRO  ·  KURZANLEITUNG\n\n"
			+ "Wähle links ein Makro, oder klicke auf einer Makro-Seite auf das ⓘ, um die Schritt-für-Schritt-Anleitung genau für dieses Makro zu öffnen.\n\n"
			+ "SO RICHTEST DU EINEN BIND EIN\n"
			+ "1. Klicke auf der Makro-Seite auf die grüne Bind-Taste (TRIGGER, EDIT BIND, SELECT EDIT BIND ...).\n"
			+ "2. Wenn das Fenster WAITING FOR INPUT zeigt, drücke die Taste, Maustaste oder Controller-Taste, die du im Spiel benutzt.\n"
			+ "3. Der Bind wird automatisch gespeichert. SAVE BINDS oben rechts speichert noch einmal alles; schlägt das Speichern fehl, steht dort SAVE FAILED.\n"
			+ "4. CLEAR BIND löscht einen Bind. ESC bricht ab, ohne etwas zu ändern. Reagiert das Aufnahmefenster nicht, klicke es einmal an, damit es den Fokus hat.\n\n"
			+ "WAS GEHÖRT AUF DIE KARTEN?\n"
			+ "TRIGGER = die Taste, auf die das Makro hört. Du hältst oder drückst sie im Spiel.\n"
			+ "Ausgabe-Bind (SELECT EDIT, PICKUP, PICKAXE, SHOTGUN, SPRINT, EDIT, SELECT, RESET, PLACE) = die Taste, die das Makro für dich drückt. Trage hier dieselbe Taste ein, die du in Fortnite für diese Aktion benutzt.\n"
			+ "EDIT BIND bei Pickaxe / Shotgun / Sprint Edit und bei Double Edit = deine echte Edit-Taste im Spiel.\n"
			+ "Nutze für jedes Makro, das du einzeln starten willst, einen eigenen Trigger.\n\n"
			+ "GUT ZU WISSEN\n"
			+ "- Jedes Makro startet mit 1 ms Verzögerung. Wenn das Spiel Eingaben verpasst, erhöhe sie um 5–10 ms.\n"
			+ "- Der Start/Stop-Bind (standardmäßig F8) stoppt alle laufenden Makros und hat Vorrang vor Makro-Triggern.\n"
			+ "- Freie Makros brauchen keinen Rang. Double Edit und Reset Building brauchen eine passende Discord-Rolle.\n\n"
			+ "DIE MAKROS AUF EINEN BLICK\n"
			+ "1 · Drag Macro - TRIGGER halten, dann wird SELECT EDIT BIND gehalten. Loslassen gibt SELECT EDIT BIND frei.\n"
			+ "2 · Pickup Macro - TRIGGER halten, dann wiederholt es PICKUP BIND alle DELAY ms. Loslassen stoppt.\n"
			+ "3 · Pickaxe Edit - EDIT BIND auf deine Edit-Taste setzen. Beim Loslassen von Edit wird PICKAXE BIND einmal gedrückt.\n"
			+ "4 · Shotgun Edit - EDIT BIND auf deine Edit-Taste setzen. Beim Loslassen von Edit wird SHOTGUN BIND einmal gedrückt.\n"
			+ "5 · Sprint Edit - EDIT BIND auf deine Edit-Taste setzen. Beim Loslassen von Edit wird SPRINT BIND einmal gedrückt.\n"
			+ "6 · Auto Place - WALL, FLOOR, STAIRS und ROOF auf deine Bau-Tasten setzen und PLACE BIND auf deine Platzieren-Taste (meist MOUSE 1). Baustaste im Spiel halten, um weiter zu platzieren. Binds werden automatisch gespeichert.\n"
			+ "7 · Double Edit (Rang) - TRIGGER halten: drückt EDIT BIND, dann SELECT BIND, und wiederholt. Loslassen stoppt.\n"
			+ "8 · Reset Building (Rang) - TRIGGER einmal drücken: drückt EDIT BIND, wartet DELAY ms, dann RESET BIND.";
	}

	private string GetGermanMacroGuide(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag => "DRAG MACRO  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nSolange du TRIGGER hältst, hält das Makro SELECT EDIT BIND für dich.\n\n"
				+ "EINRICHTEN\n"
				+ "1. TRIGGER - anklicken und die Taste oder Maustaste drücken, die du zum Ziehen hältst (z. B. eine Seitentaste der Maus).\n"
				+ "2. SELECT EDIT BIND - anklicken und die Eingabe drücken, die beim Ziehen gehalten bleiben soll (z. B. MOUSE 1 / Linksklick).\n"
				+ "3. DELAY (MS) - Wartezeit, bevor SELECT EDIT BIND gehalten wird. Standard: 1 ms. Erhöhe sie nur, wenn das Spiel zu früh reagiert.\n\n"
				+ "START\nSTART MACRO (oder START ALL im Dashboard) drücken, dann TRIGGER im Spiel halten. TRIGGER loslassen gibt SELECT EDIT BIND wieder frei.\n\n"
				+ "HINWEIS\nNimm als Trigger nicht deine normale Feuer-/Zieltaste, damit sich das Makro nicht mit deiner Aktion im Spiel mischt. Binds werden automatisch gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.Pickup => "PICKUP MACRO  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nSolange du TRIGGER hältst, drückt das Makro PICKUP BIND immer wieder, bis du loslässt.\n\n"
				+ "EINRICHTEN\n"
				+ "1. TRIGGER - die Taste oder Maustaste, die du zum Wiederholen hältst (z. B. F oder eine Maustaste).\n"
				+ "2. PICKUP BIND - die Taste zum Aufheben / Benutzen im Spiel. Trage deine Fortnite-Taste für Aufheben / Interagieren ein (Standard E oder F).\n"
				+ "3. DELAY (MS) - Pause zwischen den Wiederholungen. Standard: 1 ms; 0 ms ist am schnellsten. Erhöhe sie um 5–10 ms, wenn das Spiel ein Aufheben verpasst.\n\n"
				+ "START\nSTART MACRO drücken, dann TRIGGER im Spiel halten. TRIGGER loslassen stoppt.\n\n"
				+ "HINWEIS\nNutze nicht dieselbe Taste für TRIGGER und PICKUP BIND. Binds werden automatisch gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.PickaxeEdit => "PICKAXE EDIT  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nNachdem du deine Edit-Taste losgelassen hast, drückt das Makro PICKAXE BIND einmal.\n\n"
				+ "EINRICHTEN\n"
				+ "1. EDIT BIND (IN-GAME) - genau die Taste oder Maustaste, mit der du in Fortnite einen Bau editierst. Setze sie auf dieselbe Taste wie deinen Edit-Bind im Spiel.\n"
				+ "2. PICKAXE BIND - die Taste, mit der du in Fortnite deine Spitzhacke hervorholst.\n"
				+ "3. DELAY (MS) - wie lange das Makro nach dem Edit-Druck wartet, bevor es auslösen kann. Standard: 1 ms. Erhöhe sie, wenn die Spitzhacke nicht kommt.\n\n"
				+ "START\nSTART MACRO drücken, dann im Spiel deine Edit-Taste benutzen. Beim Loslassen von Edit drückt das Makro PICKAXE BIND einmal.\n\n"
				+ "HINWEIS\nBinds werden automatisch gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.ShotgunEdit => "SHOTGUN EDIT  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nNachdem du deine Edit-Taste losgelassen hast, drückt das Makro SHOTGUN BIND einmal.\n\n"
				+ "EINRICHTEN\n"
				+ "1. EDIT BIND (IN-GAME) - genau die Taste oder Maustaste, mit der du in Fortnite einen Bau editierst. Setze sie auf dieselbe Taste wie deinen Edit-Bind im Spiel.\n"
				+ "2. SHOTGUN BIND - die Waffenplatz-Taste, die deine Schrotflinte auswählt (z. B. 2).\n"
				+ "3. DELAY (MS) - wie lange das Makro nach dem Edit-Druck wartet, bevor es auslösen kann. Standard: 1 ms. Erhöhe sie, wenn die Schrotflinte nicht kommt.\n\n"
				+ "START\nSTART MACRO drücken, dann im Spiel deine Edit-Taste benutzen. Beim Loslassen von Edit drückt das Makro SHOTGUN BIND einmal.\n\n"
				+ "HINWEIS\nBinds werden automatisch gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.SprintEdit => "SPRINT EDIT  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nNachdem du deine Edit-Taste losgelassen hast, drückt das Makro SPRINT BIND einmal.\n\n"
				+ "EINRICHTEN\n"
				+ "1. EDIT BIND (IN-GAME) - genau die Taste oder Maustaste, mit der du in Fortnite einen Bau editierst. Setze sie auf dieselbe Taste wie deinen Edit-Bind im Spiel.\n"
				+ "2. SPRINT BIND - deine Sprint-Taste im Spiel (z. B. Left Shift).\n"
				+ "3. DELAY (MS) - wie lange das Makro nach dem Edit-Druck wartet, bevor es auslösen kann. Standard: 1 ms. Erhöhe sie, wenn Sprint nicht startet.\n\n"
				+ "START\nSTART MACRO drücken, dann im Spiel deine Edit-Taste benutzen. Beim Loslassen von Edit drückt das Makro SPRINT BIND einmal.\n\n"
				+ "HINWEIS\nBinds werden automatisch gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.AutoPlace => "AUTO PLACE  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nSolange du eine deiner Bau-Tasten hältst, drückt das Makro PLACE BIND für dich, sodass du Bauteil für Bauteil platzieren kannst, ohne selbst auf Platzieren zu klicken.\n\n"
				+ "EINRICHTEN\n"
				+ "1. WALL, FLOOR, STAIRS, ROOF - auf jede Karte klicken und dieselbe Taste oder Maustaste drücken, mit der du in Fortnite dieses Bauteil startest (z. B. R, F, B, V oder Maustasten). Das sind deine Trigger: Das Spiel baut das Teil, das Makro platziert es nur. Mindestens eines muss gesetzt sein.\n"
				+ "2. PLACE BIND - anklicken und deine Platzieren-Eingabe im Spiel drücken (meist MOUSE 1 / Linksklick). Das drückt das Makro für dich.\n"
				+ "3. DELAY (MS) - Zeit zwischen den Platzier-Drücken, während du eine Bau-Taste hältst. Standard: 1 ms; der Wiederholabstand hat ein sicheres Minimum von etwa 25 ms. Erhöhe sie, wenn das Spiel nicht hinterherkommt.\n\n"
				+ "START\nSTART MACRO drücken (oder Auto Place links/im Dashboard für START ALL markieren), dann im Spiel eine Bau-Taste halten. Taste loslassen stoppt das Platzieren.\n\n"
				+ "GUT ZU WISSEN\n- Jedes Bauteil braucht eine andere Taste und mindestens eine Bauteil-Taste muss gesetzt sein, sonst startet das Makro nicht.\n- Binds werden automatisch gespeichert. Wenn auf den Karten deine Tasten stehen, sind sie gespeichert; SAVE BINDS speichert noch einmal.",
			MacroMode.DoubleEdit => "DOUBLE EDIT  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nSolange du TRIGGER hältst, drückt das Makro EDIT BIND, dann SELECT BIND, und wiederholt die Folge. TRIGGER loslassen stoppt.\n\n"
				+ "EINRICHTEN\n"
				+ "1. TRIGGER - anklicken und die Taste drücken, die du zum Ausführen hältst. Nimm eine Taste, die NICHT deine Edit- oder Select-Taste im Spiel ist (z. B. eine Seitentaste der Maus).\n"
				+ "2. EDIT BIND - anklicken und deine Edit-Taste im Spiel drücken, die den Editiermodus öffnet (z. B. G oder deine eigene Edit-Taste).\n"
				+ "3. SELECT BIND - anklicken und die Eingabe drücken, die den Edit danach auswählt / bestätigt (z. B. MOUSE 1 / Linksklick oder deine Bestätigen-Taste).\n"
				+ "4. DELAY (MS) - steuert die Dauer jedes Drucks und die Pause zwischen den Durchläufen. Standard: 1 ms. Erhöhe sie (z. B. 10–25 ms), wenn das Spiel einen Druck verpasst.\n\n"
				+ "START\nSTART MACRO drücken, TRIGGER im Spiel halten, um die Folge auszuführen, und TRIGGER loslassen zum Stoppen.\n\n"
				+ "HINWEIS\nAlle drei Binds sind Pflicht. Binds werden automatisch gespeichert; SAVE BINDS speichert noch einmal. Dieses Modul braucht eine passende Discord-Rolle.",
			MacroMode.ResetBuilding => "RESET BUILDING  ·  EINRICHTEN\n\n"
				+ "WAS ES MACHT\nJeder Druck auf TRIGGER drückt EDIT BIND, wartet, dann drückt es einmal RESET BIND. Es drückt kein Confirm.\n\n"
				+ "EINRICHTEN\n"
				+ "1. TRIGGER - eine eigene Taste, die Fortnite nicht benutzt (z. B. F6). Ein Druck führt die ganze Folge einmal aus.\n"
				+ "2. EDIT BIND - deine Edit-Taste im Spiel, die das Editier-Raster öffnet (die App startet mit Q; Fortnite-Standard ist G - nimm die, die du benutzt).\n"
				+ "3. RESET BIND - deine Taste für Bauteil zurücksetzen im Spiel (die App startet mit Wheel Down).\n"
				+ "4. EDIT → RESET DELAY (MS) - Pause zwischen Edit-Druck und Reset-Druck. Standard: 1 ms. Erhöhe sie (z. B. 20–50 ms), wenn Reset kommt, bevor das Edit-Menü offen ist.\n\n"
				+ "START\nSTART MACRO drücken, dann TRIGGER einmal drücken, während du ein Bauteil ansiehst, das du zurücksetzen willst.\n\n"
				+ "HINWEIS\nAlle drei Binds sind Pflicht. Binds werden automatisch gespeichert; SAVE BINDS speichert noch einmal. Dieses Modul braucht eine passende Discord-Rolle.",
			_ => "Öffne eine Makro-Seite und klicke auf das ⓘ, um die Anleitung zu sehen."
		};
	}

	private string GetPolishOverviewGuide()
	{
		return "SZENDO MACRO  ·  SZYBKI PRZEWODNIK\n\n"
			+ "Wybierz makro po lewej albo kliknij ⓘ na stronie makra, aby otworzyć instrukcję krok po kroku dla tego makra.\n\n"
			+ "JAK USTAWIĆ BIND\n"
			+ "1. Kliknij zielony przycisk bindu na stronie makra (TRIGGER, EDIT BIND, SELECT EDIT BIND ...).\n"
			+ "2. Gdy okno pokaże WAITING FOR INPUT, naciśnij klawisz, przycisk myszy lub przycisk pada, którego używasz w grze.\n"
			+ "3. Bind zapisuje się automatycznie. SAVE BINDS w prawym górnym rogu zapisze wszystko ponownie; jeśli zapis się nie uda, pojawi się SAVE FAILED.\n"
			+ "4. CLEAR BIND usuwa bind. ESC anuluje bez zmian. Jeśli okno przechwytywania nie reaguje, kliknij je raz, żeby miało fokus.\n\n"
			+ "CO WPISAĆ W KARTY\n"
			+ "TRIGGER = klawisz, którego słucha makro. Przytrzymujesz go lub naciskasz w grze.\n"
			+ "Bind wyjściowy (SELECT EDIT, PICKUP, PICKAXE, SHOTGUN, SPRINT, EDIT, SELECT, RESET, PLACE) = klawisz, który makro naciska za Ciebie. Wpisz tu ten sam klawisz, którego używasz w Fortnite do tej czynności.\n"
			+ "EDIT BIND w Pickaxe / Shotgun / Sprint Edit oraz w Double Edit = Twój prawdziwy klawisz Edit w grze.\n"
			+ "Dla każdego makra, które chcesz uruchamiać osobno, użyj osobnego triggera.\n\n"
			+ "WARTO WIEDZIEĆ\n"
			+ "- Każde makro startuje z opóźnieniem 1 ms. Jeśli gra gubi wejścia, zwiększ je o 5–10 ms.\n"
			+ "- Bind Start / Stop (domyślnie F8) zatrzymuje wszystkie działające makra i ma pierwszeństwo przed triggerami.\n"
			+ "- Darmowe makra nie wymagają rangi. Double Edit i Reset Building wymagają odpowiedniej roli Discord.\n\n"
			+ "MAKRA W SKRÓCIE\n"
			+ "1 · Drag Macro - przytrzymaj TRIGGER, makro przytrzyma SELECT EDIT BIND. Puść, aby zwolnić.\n"
			+ "2 · Pickup Macro - przytrzymaj TRIGGER, makro powtarza PICKUP BIND co DELAY ms. Puść, aby zatrzymać.\n"
			+ "3 · Pickaxe Edit - ustaw EDIT BIND na swój klawisz Edit. Po puszczeniu Edit makro naciska raz PICKAXE BIND.\n"
			+ "4 · Shotgun Edit - ustaw EDIT BIND na swój klawisz Edit. Po puszczeniu Edit makro naciska raz SHOTGUN BIND.\n"
			+ "5 · Sprint Edit - ustaw EDIT BIND na swój klawisz Edit. Po puszczeniu Edit makro naciska raz SPRINT BIND.\n"
			+ "6 · Auto Place - ustaw WALL, FLOOR, STAIRS i ROOF na swoje klawisze budowania, a PLACE BIND na swój klawisz Place (zwykle MOUSE 1). Przytrzymaj klawisz budowania w grze, aby stawiać kolejne elementy. Bindy zapisują się automatycznie.\n"
			+ "7 · Double Edit (ranga) - przytrzymaj TRIGGER: makro naciska EDIT BIND, potem SELECT BIND, i powtarza. Puść, aby zatrzymać.\n"
			+ "8 · Reset Building (ranga) - naciśnij raz TRIGGER: makro naciska EDIT BIND, czeka DELAY ms, potem RESET BIND.";
	}

	private string GetPolishMacroGuide(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag => "DRAG MACRO  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nGdy trzymasz TRIGGER, makro przytrzymuje za Ciebie SELECT EDIT BIND.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. TRIGGER - kliknij i naciśnij klawisz lub przycisk myszy, który chcesz trzymać, aby zacząć przeciąganie (np. boczny przycisk myszy).\n"
				+ "2. SELECT EDIT BIND - kliknij i naciśnij wejście w grze, które ma być trzymane podczas przeciągania (np. MOUSE 1 / lewy przycisk).\n"
				+ "3. DELAY (MS) - ile makro czeka, zanim zacznie trzymać SELECT EDIT BIND. Domyślnie: 1 ms. Zwiększ tylko, jeśli gra reaguje za wcześnie.\n\n"
				+ "START\nNaciśnij START MACRO (lub START ALL na panelu), potem przytrzymaj TRIGGER w grze. Puść TRIGGER, aby zwolnić SELECT EDIT BIND.\n\n"
				+ "WSKAZÓWKA\nNie ustawiaj jako triggera swojego zwykłego klawisza strzału / celowania, żeby makro nie mieszało się z akcją w grze. Bindy zapisują się automatycznie; SAVE BINDS zapisze ponownie.",
			MacroMode.Pickup => "PICKUP MACRO  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nGdy trzymasz TRIGGER, makro naciska PICKUP BIND raz za razem, aż puścisz.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. TRIGGER - klawisz lub przycisk myszy, który trzymasz, aby powtarzać podnoszenie (np. F lub boczny przycisk myszy).\n"
				+ "2. PICKUP BIND - klawisz w grze, który podnosi / używa przedmiotów. Wpisz swój klawisz Pickup / Interact z Fortnite (domyślnie E lub F).\n"
				+ "3. DELAY (MS) - przerwa między powtórzeniami. Domyślnie: 1 ms; 0 ms jest najszybsze. Zwiększ o 5–10 ms, jeśli gra pomija podnoszenie.\n\n"
				+ "START\nNaciśnij START MACRO, potem przytrzymaj TRIGGER w grze. Puść TRIGGER, aby zatrzymać.\n\n"
				+ "WSKAZÓWKA\nNie używaj tego samego klawisza dla TRIGGER i PICKUP BIND. Bindy zapisują się automatycznie; SAVE BINDS zapisze ponownie.",
			MacroMode.PickaxeEdit => "PICKAXE EDIT  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nPo puszczeniu klawisza Edit makro naciska raz PICKAXE BIND.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. EDIT BIND (IN-GAME) - dokładnie ten klawisz lub przycisk, którego używasz w Fortnite do edycji budowli. Ustaw go tak samo jak swój klawisz Edit w grze.\n"
				+ "2. PICKAXE BIND - klawisz, który wyciąga w Fortnite kilof / narzędzie do zbierania.\n"
				+ "3. DELAY (MS) - ile makro czeka po naciśnięciu Edit, zanim może zadziałać. Domyślnie: 1 ms. Zwiększ, jeśli kilof się nie pojawia.\n\n"
				+ "START\nNaciśnij START MACRO, potem użyj klawisza Edit w grze. Po puszczeniu Edit makro naciska raz PICKAXE BIND.\n\n"
				+ "WSKAZÓWKA\nBindy zapisują się automatycznie; SAVE BINDS zapisze ponownie.",
			MacroMode.ShotgunEdit => "SHOTGUN EDIT  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nPo puszczeniu klawisza Edit makro naciska raz SHOTGUN BIND.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. EDIT BIND (IN-GAME) - dokładnie ten klawisz lub przycisk, którego używasz w Fortnite do edycji budowli. Ustaw go tak samo jak swój klawisz Edit w grze.\n"
				+ "2. SHOTGUN BIND - klawisz slota broni, który wybiera w Fortnite strzelbę (np. 2).\n"
				+ "3. DELAY (MS) - ile makro czeka po naciśnięciu Edit, zanim może zadziałać. Domyślnie: 1 ms. Zwiększ, jeśli strzelba się nie pojawia.\n\n"
				+ "START\nNaciśnij START MACRO, potem użyj klawisza Edit w grze. Po puszczeniu Edit makro naciska raz SHOTGUN BIND.\n\n"
				+ "WSKAZÓWKA\nBindy zapisują się automatycznie; SAVE BINDS zapisze ponownie.",
			MacroMode.SprintEdit => "SPRINT EDIT  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nPo puszczeniu klawisza Edit makro naciska raz SPRINT BIND.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. EDIT BIND (IN-GAME) - dokładnie ten klawisz lub przycisk, którego używasz w Fortnite do edycji budowli. Ustaw go tak samo jak swój klawisz Edit w grze.\n"
				+ "2. SPRINT BIND - Twój klawisz sprintu w grze (np. Left Shift).\n"
				+ "3. DELAY (MS) - ile makro czeka po naciśnięciu Edit, zanim może zadziałać. Domyślnie: 1 ms. Zwiększ, jeśli sprint nie startuje.\n\n"
				+ "START\nNaciśnij START MACRO, potem użyj klawisza Edit w grze. Po puszczeniu Edit makro naciska raz SPRINT BIND.\n\n"
				+ "WSKAZÓWKA\nBindy zapisują się automatycznie; SAVE BINDS zapisze ponownie.",
			MacroMode.AutoPlace => "AUTO PLACE  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nGdy trzymasz jeden z klawiszy budowania, makro naciska za Ciebie PLACE BIND, żebyś mógł stawiać element po elemencie bez klikania Place.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. WALL, FLOOR, STAIRS, ROOF - kliknij każdą kartę i naciśnij ten sam klawisz lub przycisk myszy, którego używasz w Fortnite do rozpoczęcia danego elementu (np. R, F, B, V lub boczne przyciski myszy). To są Twoje triggery: gra buduje element, makro tylko go stawia. Musisz ustawić co najmniej jeden.\n"
				+ "2. PLACE BIND - kliknij i naciśnij swój klawisz Place w grze (zwykle MOUSE 1 / lewy przycisk). To makro naciska za Ciebie.\n"
				+ "3. DELAY (MS) - czas między naciśnięciami Place, gdy trzymasz klawisz budowania. Domyślnie: 1 ms; powtarzanie ma bezpieczne minimum około 25 ms. Zwiększ, jeśli gra nie nadąża.\n\n"
				+ "START\nNaciśnij START MACRO (zaznacz Auto Place po lewej lub na panelu dla START ALL), potem przytrzymaj klawisz budowania w grze. Puść klawisz, aby przestać stawiać.\n\n"
				+ "WARTO WIEDZIEĆ\n- Każdy element musi mieć inny klawisz i co najmniej jeden klawisz elementu musi być ustawiony, inaczej makro nie wystartuje.\n- Bindy zapisują się automatycznie. Jeśli na kartach widać Twoje klawisze, są zapisane; SAVE BINDS zapisze ponownie.",
			MacroMode.DoubleEdit => "DOUBLE EDIT  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nGdy trzymasz TRIGGER, makro naciska EDIT BIND, potem SELECT BIND, i powtarza sekwencję. Puść TRIGGER, aby zatrzymać.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. TRIGGER - kliknij i naciśnij klawisz, który chcesz trzymać, aby uruchomić sekwencję. Wybierz klawisz, który NIE jest Twoim klawiszem Edit ani Select w grze (np. boczny przycisk myszy).\n"
				+ "2. EDIT BIND - kliknij i naciśnij swój klawisz Edit w grze, który włącza tryb edycji (np. G lub własny klawisz Edit).\n"
				+ "3. SELECT BIND - kliknij i naciśnij wejście, które wybiera / zatwierdza edycję po Edit (np. MOUSE 1 / lewy przycisk lub Twój klawisz zatwierdzania).\n"
				+ "4. DELAY (MS) - steruje czasem każdego naciśnięcia i przerwą między cyklami. Domyślnie: 1 ms. Zwiększ (np. 10–25 ms), jeśli gra gubi naciśnięcie.\n\n"
				+ "START\nNaciśnij START MACRO, przytrzymaj TRIGGER w grze, aby uruchomić sekwencję, i puść TRIGGER, aby zatrzymać.\n\n"
				+ "WSKAZÓWKA\nWszystkie trzy bindy są wymagane. Bindy zapisują się automatycznie; SAVE BINDS zapisze ponownie. Ten moduł wymaga odpowiedniej roli Discord.",
			MacroMode.ResetBuilding => "RESET BUILDING  ·  KONFIGURACJA\n\n"
				+ "CO ROBI\nKażde naciśnięcie TRIGGER naciska EDIT BIND, czeka, a potem raz naciska RESET BIND. Nie naciska Confirm.\n\n"
				+ "KONFIGURACJA\n"
				+ "1. TRIGGER - osobny klawisz, którego Fortnite nie używa (np. F6). Naciśnięcie go uruchamia całą sekwencję raz.\n"
				+ "2. EDIT BIND - Twój klawisz Edit w grze, który otwiera siatkę edycji (aplikacja startuje z Q; domyślny w Fortnite to G - ustaw ten, którego używasz).\n"
				+ "3. RESET BIND - Twój klawisz Reset Building Piece w grze (aplikacja startuje z Wheel Down).\n"
				+ "4. EDIT → RESET DELAY (MS) - przerwa między naciśnięciem Edit i Reset. Domyślnie: 1 ms. Zwiększ (np. 20–50 ms), jeśli Reset działa, zanim otworzy się menu edycji.\n\n"
				+ "START\nNaciśnij START MACRO, potem naciśnij raz TRIGGER, patrząc na budowlę, którą chcesz zresetować.\n\n"
				+ "WSKAZÓWKA\nWszystkie trzy bindy są wymagane. Bindy zapisują się automatycznie; SAVE BINDS zapisze ponownie. Ten moduł wymaga odpowiedniej roli Discord.",
			_ => "Otwórz stronę makra i kliknij ⓘ, aby zobaczyć instrukcję."
		};
	}

	private void CustomizeAppearance()
	{
		if (!EnsureLicenseForSettings())
		{
			return;
		}
		if (_isActive)
		{
			MessageBox.Show(this, "Stop all active macros before changing the appearance.", "Stop macros first", MessageBoxButtons.OK, MessageBoxIcon.Information);
			return;
		}

		using var dialog = new AppearanceDialog();
		if (dialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}

		Palette.ApplyTheme(dialog.AccentColor, dialog.BackgroundColor, dialog.CardColor, dialog.TextColor, dialog.MutedColor);
		Palette.SetFontFamily(dialog.SelectedFontFamily);
		Palette.ApplyAppearanceOptions(
			dialog.SelectedBackgroundEffect,
			dialog.BackgroundEffectIntensityPercent,
			dialog.AnimationsEnabled,
			dialog.ButtonHoverGlowEnabled,
			dialog.AnimationSpeedPercent,
				dialog.CornerScalePercent,
				dialog.SelectedButtonSurface,
				dialog.BorderContrastPercent);
		SavePreferences();
		Application.Restart();
	}

	private void ShowChangeLog()
	{
		MessageBox.Show(this, "Szendo Macro " + AppVersion + "\n\n• Use Discord sign-in and server roles as the only rank source; the macro no longer polls Keygen.\n• Refresh your role immediately when restoring the app from the system tray; automatic checks continue once per minute.\n• Move XInput polling off the interface thread and ignore repeated keyboard auto-repeat events.\n• Add a safe minimum repeat interval to reduce input bursts that can make games lag.\n• Keep the appearance preset focused on the SZENDO green theme.\n• Keep the last confirmed rank during temporary network failures and save recoverable error reports.\n• Keep free macro binds available and use Discord roles for ranked features.\n• Preserve profiles and settings across app updates, and keep the close-to-tray exit controls.\n\nNew v2.0.0 automatic updater: check, download and install updates from Settings or on startup without update loops.", "Changelog", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private void ResetCurrentProfileDefaults()
	{
		if (EnsureLicenseForSettings() && !_isActive && MessageBox.Show(this, "Reset binds and delays in the profile \"" + _activeProfile + "\" to defaults?", "Reset profile", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
		{
			MacroSettingsFile settings = new MacroSettingsFile();
			ApplySettings(settings);
			SaveSettings();
			SetStatus();
		}
	}

	private void AddAboutLinkCard(Panel page, int x, int y, int width, string title, string displayUrl, string url)
	{
		RoundedPanel roundedPanel = MakeCard(x, y, width, 122, Palette.Card);
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(20, 20),
			Text = title,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		LinkLabel linkLabel = new LinkLabel
		{
			AutoSize = true,
			Location = new Point(20, 52),
			Text = displayUrl,
			LinkColor = Palette.Green,
			ActiveLinkColor = Palette.GreenHover,
			VisitedLinkColor = Palette.Green,
			Font = new Font(Palette.FontFamily, 10f, FontStyle.Bold),
			BackColor = Color.Transparent,
			Cursor = Cursors.Hand
		};
		linkLabel.LinkClicked += delegate
		{
			OpenAboutLink(url);
		};
		roundedPanel.Controls.Add(linkLabel);
		page.Controls.Add(roundedPanel);
	}

	private void OpenAboutLink(string url)
	{
		try
		{
			Process.Start(new ProcessStartInfo(url)
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "The link could not be opened.\n\n" + ex.Message, "Could not open link", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}

	private Panel CreatePage(string title, string subtitle, string badge = "MACRO MODULE")
	{
		return new PremiumPagePanel
		{
			Dock = DockStyle.Fill,
			BackColor = Palette.Background,
			Controls = 
			{
				(Control?)new Label
				{
					AutoSize = true,
					Location = new Point(2, 0),
					Text = string.Equals(title, "Tweaks", StringComparison.OrdinalIgnoreCase) ? "SZENDO TWEAKS" : "SZENDO MACRO",
					ForeColor = Palette.Teal,
					Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
					BackColor = Color.Transparent
				},
				(Control?)new Label
				{
					AutoSize = true,
					Location = new Point(0, 17),
					Text = title,
					ForeColor = Palette.White,
					Font = new Font(Palette.FontFamily, 26f, FontStyle.Bold),
					BackColor = Color.Transparent
				},
				(Control?)new Label
				{
					AutoSize = false,
					Location = new Point(690, 22),
					Size = new Size(230, 28),
					Text = badge,
					TextAlign = ContentAlignment.MiddleRight,
					ForeColor = Palette.Teal,
					Font = new Font(Palette.FontFamily, 7.5f, FontStyle.Bold),
					BackColor = Color.Transparent
				}
			}
		};
	}

	private void AddStatusCard(Panel page, MacroMode mode, string description)
	{
		RoundedPanel roundedPanel = MakeCard(0, 94, 940, 78, Palette.Card);
		roundedPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel.Controls.Add(new StatusDot
		{
			Location = new Point(22, 42),
			Size = new Size(9, 9),
			DotColor = Palette.Green
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(42, 16),
			Text = "MACRO STATUS",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		Label value = new Label
		{
			AutoSize = true,
			Location = new Point(42, 37),
			Text = "Ready",
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 10f, FontStyle.Bold),
			BackColor = Color.Transparent
		};
		roundedPanel.Controls.Add(value);
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = false,
			Location = new Point(160, 28),
			Size = new Size(420, 26),
			Text = description,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 9f),
			BackColor = Color.Transparent
		});
		RoundedButton info = new RoundedButton
		{
			Location = new Point(666, 18), Size = new Size(34, 34), Text = "ⓘ",
			FillColor = Palette.CardAlt, HoverColor = Palette.GreenHover, TextColor = Palette.Teal,
			Font = new Font("Segoe UI Symbol", 12f, FontStyle.Bold), CornerRadius = 17,
			AccessibleName = "Macro bind guide"
		};
		info.Click += delegate { ShowQuickStart(mode); };
		_toolTip.SetToolTip(info, GetMacroSetupHint(mode));
		roundedPanel.Controls.Add(info);
		RoundedButton roundedButton = new RoundedButton
		{
			Anchor = (AnchorStyles.Top | AnchorStyles.Right),
			Location = new Point(760, 111),
			Size = new Size(160, 44),
			Text = "START MACRO",
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, 8f, FontStyle.Bold)
		};
		roundedButton.Click += delegate
		{
			ToggleMacro(mode);
		};
		page.Controls.Add(roundedPanel);
		page.Controls.Add(roundedButton);
		roundedButton.BringToFront();
		_startButtons[mode] = roundedButton;
		_pageStatuses[mode] = value;
	}

	private string GetMacroSetupHint(MacroMode mode)
	{
		// Keep the tooltip short: it is shown directly under the circled info button.
		if (_language == "Deutsch")
		{
			return mode switch
			{
				MacroMode.Drag => "Bind-Hilfe: Trigger gedrückt halten und Select-Edit-Bind im Spiel festlegen.",
				MacroMode.Pickup => "Bind-Hilfe: Trigger und Aufheben/Interagieren festlegen; Verzögerung anpassen.",
				MacroMode.PickaxeEdit => "Bind-Hilfe: Edit-Trigger und Spitzhacken-Taste festlegen.",
				MacroMode.ShotgunEdit => "Bind-Hilfe: Edit-Trigger und Waffen-/Schrotflinten-Taste festlegen.",
				MacroMode.SprintEdit => "Bind-Hilfe: Edit-Trigger und Sprint-Taste festlegen.",
				MacroMode.AutoPlace => "Bind-Hilfe: Wall, Floor, Stairs, Roof und Place einzeln binden.",
				MacroMode.DoubleEdit => "Bind-Hilfe: Trigger, EDIT BIND (Edit-Taste) und SELECT BIND (Auswahl/Bestätigen) festlegen. Klicken für die Anleitung.",
				MacroMode.ResetBuilding => "Bind-Hilfe: Trigger, Edit, Reset und die Sequenz-Verzögerung festlegen.",
				_ => "Öffne die Anleitung, um die Binds einzurichten."
			};
		}
		if (_language == "Polski")
		{
			return mode switch
			{
				MacroMode.Drag => "Pomoc bindów: przytrzymaj Trigger i ustaw Select Edit Bind w grze.",
				MacroMode.Pickup => "Pomoc bindów: ustaw Trigger i klawisz podnoszenia; zmień opóźnienie.",
				MacroMode.PickaxeEdit => "Pomoc bindów: ustaw Trigger edycji i klawisz kilofa.",
				MacroMode.ShotgunEdit => "Pomoc bindów: ustaw Trigger edycji i klawisz broni/strzelby.",
				MacroMode.SprintEdit => "Pomoc bindów: ustaw Trigger edycji i klawisz sprintu.",
				MacroMode.AutoPlace => "Pomoc bindów: ustaw osobno Wall, Floor, Stairs, Roof i Place.",
				MacroMode.DoubleEdit => "Pomoc bindów: ustaw Trigger, EDIT BIND (klawisz Edit) i SELECT BIND (wybór/zatwierdzenie). Kliknij, aby otworzyć instrukcję.",
				MacroMode.ResetBuilding => "Pomoc bindów: ustaw Trigger, Edit, Reset i opóźnienie sekwencji.",
				_ => "Otwórz instrukcję, aby skonfigurować bindy."
			};
		}
		return mode switch
		{
			MacroMode.Drag => "Bind guide: set a trigger to hold, then the Select Edit bind to hold in-game.",
			MacroMode.Pickup => "Bind guide: set the held trigger and the pickup/interact output; adjust delay.",
			MacroMode.PickaxeEdit => "Bind guide: set the edit trigger and the pickaxe output.",
			MacroMode.ShotgunEdit => "Bind guide: set the edit trigger and the shotgun/weapon output.",
			MacroMode.SprintEdit => "Bind guide: set the edit trigger and the sprint output.",
			MacroMode.AutoPlace => "Bind guide: set Wall, Floor, Stairs, Roof and Place binds.",
			MacroMode.DoubleEdit => "Bind guide: set TRIGGER, EDIT BIND (your in-game Edit key) and SELECT BIND (select/confirm). Click for the full guide.",
			MacroMode.ResetBuilding => "Bind guide: set a trigger, Edit, Reset and the sequence delay.",
			_ => "Open the Quick Guide to learn how to set binds."
		};
	}

	private void ApplyLanguageUi()
	{
		bool german = _language == "Deutsch";
		bool polish = _language == "Polski";
		if (_dashboardTab != null) _dashboardTab.Text = german ? "MAKRO" : polish ? "MAKRO" : "MACRO";
		if (_editTab != null) _editTab.Text = german ? "EDIT-MAKROS" : polish ? "EDYCJA" : "EDIT MACROS";
		if (_buildTab != null) _buildTab.Text = german ? "BAU-MAKROS" : polish ? "BUDOWANIE" : "BUILD MACROS";
		if (_toolsTab != null) _toolsTab.Text = german ? "TWEAKS" : polish ? "TWEAKI" : "TWEAKS";
		if (_settingsTab != null) _settingsTab.Text = german ? "EINSTELLUNGEN" : polish ? "USTAWIENIA" : "SETTINGS";
		if (_aboutTab != null) _aboutTab.Text = german ? "ÜBER UNS" : polish ? "O NAS" : "ABOUT";
		if (_tweakTelemetryHeading != null) _tweakTelemetryHeading.Text = german ? "LIVE-SYSTEMAUSLASTUNG" : polish ? "UŻYCIE SYSTEMU NA ŻYWO" : "LIVE SYSTEM USAGE";
		if (_tweakRestoreDescription != null) _tweakRestoreDescription.Text = german ? "Erstelle vor einem Tweak einen offiziellen Windows-Wiederherstellungspunkt. Windows kann eine Administratorbestätigung verlangen." : polish ? "Utwórz oficjalny punkt przywracania Windows przed zastosowaniem tweaku. Windows może poprosić o uprawnienia administratora." : "Create an official Windows restore point before applying a tweak. Windows may request administrator permission.";
		if (_tweakFilterCaption != null) _tweakFilterCaption.Text = german ? "FILTER" : polish ? "FILTR" : "FILTER";
		if (_tweakFilterButtons != null)
		{
			RebuildTweakFilterButtons();
			ApplyTweakFilter(_tweakFilterKey);
		}
		foreach (KeyValuePair<MacroMode, RoundedButton> item in _navButtons)
		{
			item.Value.Text = TranslateModeTitle(item.Key);
		}
	}

	private string TranslateModeTitle(MacroMode mode)
	{
		if (_language == "Deutsch")
		{
			return mode switch { MacroMode.Drag => "Drag-Makro", MacroMode.Pickup => "Aufheben", MacroMode.PickaxeEdit => "Spitzhacke", MacroMode.ShotgunEdit => "Schrotflinte", MacroMode.SprintEdit => "Sprint-Edit", MacroMode.AutoPlace => "Auto-Platzieren", MacroMode.DoubleEdit => "Doppel-Edit", MacroMode.ResetBuilding => "Bauen zurücksetzen", MacroMode.AboutUs => "Über uns", MacroMode.Settings => "Einstellungen", MacroMode.Tools => "Tools", _ => itemTitle(mode) };
		}
		if (_language == "Polski")
		{
			return mode switch { MacroMode.Drag => "Drag Makro", MacroMode.Pickup => "Podnoszenie", MacroMode.PickaxeEdit => "Kilof", MacroMode.ShotgunEdit => "Strzelba", MacroMode.SprintEdit => "Sprint Edit", MacroMode.AutoPlace => "Auto budowanie", MacroMode.DoubleEdit => "Podwójny Edit", MacroMode.ResetBuilding => "Reset budowania", MacroMode.AboutUs => "O programie", MacroMode.Settings => "Ustawienia", MacroMode.Tools => "Narzędzia", _ => itemTitle(mode) };
		}
		return itemTitle(mode);
	}

	private static string itemTitle(MacroMode mode) => ModeTitle(mode);

	private RoundedButton AddKeyCard(Panel page, int x, int y, int width, int height, string title, string description, string bindText, Action onCapture, MacroMode? delayMode = null)
	{
		RoundedPanel roundedPanel = MakeCard(x, y, width, height, Palette.Card);
		if (width > 500)
		{
			roundedPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		}
		bool flag = height <= 120;
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(21, flag ? 14 : 19),
			Text = title,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 8.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = false,
			Location = new Point(21, flag ? 39 : 51),
			Size = new Size(Math.Max(115, width - ((!flag) ? 42 : ((delayMode.HasValue && width > 500) ? 385 : 176))), flag ? 48 : 38),
			Text = description,
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 8.5f),
			BackColor = Color.Transparent
		});
		RoundedButton roundedButton = new RoundedButton
		{
			Location = (flag ? new Point(width - 155, (height - 42) / 2) : new Point(delayMode.HasValue ? 118 : 21, height - 60)),
			Size = new Size(138, 42),
			Text = bindText,
			FillColor = Palette.Green,
			HoverColor = Palette.GreenHover,
			TextColor = Color.FromArgb(5, 20, 8),
			Font = new Font(Palette.FontFamily, (bindText.Length > 8) ? 7.5f : 9.5f, FontStyle.Bold)
		};
		if (delayMode.HasValue)
		{
			int num = ((flag && width > 500) ? (width - 290) : 21);
			int y2 = (flag ? 12 : (height - 69));
			int y3 = (flag ? 39 : (height - 53));
			AddDelayControl(roundedPanel, delayMode.Value, new Point(num, y2), new Point(num - 4, y3), flag ? 84 : 82);
		}
		roundedButton.Click += delegate
		{
			onCapture();
		};
		roundedPanel.Controls.Add(roundedButton);
		if (!flag)
		{
			roundedPanel.Controls.Add(new Label
			{
				AutoSize = true,
				Location = new Point(delayMode.HasValue ? 270 : 174, height - 46),
				Text = "CLICK TO CAPTURE",
				ForeColor = Color.FromArgb(117, 135, 122),
				Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
				BackColor = Color.Transparent
			});
		}
		_bindingControls.Add(roundedButton);
		page.Controls.Add(roundedPanel);
		return roundedButton;
	}

	private void AddDelayControl(Control parent, MacroMode mode, Point labelLocation, Point inputLocation, int width)
	{
		parent.Controls.Add(new Label
		{
			AutoSize = true,
			Location = labelLocation,
			Text = "DELAY (MS)",
			ForeColor = Palette.Muted,
			Font = new Font(Palette.FontFamily, 6.5f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		NumericUpDown input = new NumericUpDown
		{
			Location = inputLocation,
			Size = new Size(width, 29),
			Minimum = 0m,
			Maximum = 1000m,
			Value = Math.Clamp(_modeDelays[mode], 0, 1000),
			Increment = 1m,
			BackColor = Palette.CardSolid,
			ForeColor = Palette.White,
			BorderStyle = BorderStyle.FixedSingle,
			TextAlign = HorizontalAlignment.Center,
			Font = new Font(Palette.FontFamily, 9f, FontStyle.Bold),
			AccessibleName = ModeTitle(mode) + " delay in milliseconds"
		};
		input.ValueChanged += delegate
		{
			if (!_applyingSettings)
			{
				_modeDelays[mode] = (int)input.Value;
				SaveSettings();
			}
		};
		parent.Controls.Add(input);
		AddDarkNumericArrow(input, parent);
		_delayInputs[mode] = input;
	}

	private void AddInfoCard(Panel page, int x, int y, int width, int height, string title, string message)
	{
		RoundedPanel roundedPanel = MakeCard(x, y, width, height, Palette.CardAlt);
		roundedPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
		roundedPanel.Controls.Add(new RoundedPanel
		{
			Location = new Point(17, 20),
			Size = new Size(3, height - 40),
			FillColor = Palette.Green,
			BorderColor = Palette.Green,
			Radius = 2
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = true,
			Location = new Point(34, 19),
			Text = title,
			ForeColor = Palette.Green,
			Font = new Font(Palette.FontFamily, 7f, FontStyle.Bold),
			BackColor = Color.Transparent
		});
		roundedPanel.Controls.Add(new Label
		{
			AutoSize = false,
			Location = new Point(34, 43),
			Size = new Size(width - 58, height - 55),
			Text = message,
			ForeColor = Palette.White,
			Font = new Font(Palette.FontFamily, 9.5f),
			BackColor = Color.Transparent
		});
		page.Controls.Add(roundedPanel);
	}

	private RoundedPanel MakeCard(int x, int y, int width, int height, Color fill)
	{
		return new RoundedPanel
		{
			Location = new Point(x, y),
			Size = new Size(width, height),
			FillColor = fill,
			BorderColor = Palette.Border,
			Radius = 16
		};
	}

	private void CaptureTrigger(string title, Action<TriggerBind> onCaptured, Action? onCleared = null)
	{
		if (_isActive)
		{
			return;
		}
		_isCapturingBind = true;
		try
		{
			using KeyCaptureForm keyCaptureForm = new KeyCaptureForm(title, allowGamepad: AppBuild.IsControllerBuild);
			if (keyCaptureForm.ShowDialog(this) == DialogResult.OK)
			{
				if (keyCaptureForm.ClearRequested)
				{
					onCleared?.Invoke();
				}
				else
				{
					onCaptured(keyCaptureForm.CapturedTrigger);
				}
			}
		}
		finally
		{
			_isCapturingBind = false;
		}
	}

	private void CaptureOutput(string title, Action<OutputBind> onCaptured, Action? onCleared = null, bool allowMouseWheel = true, bool allowMouseButtons = true)
	{
		if (_isActive)
		{
			return;
		}
		_isCapturingBind = true;
		try
		{
			using KeyCaptureForm keyCaptureForm = new KeyCaptureForm(title, allowGamepad: false, allowMouseWheel, allowMouseButtons);
			if (keyCaptureForm.ShowDialog(this) == DialogResult.OK)
			{
				if (keyCaptureForm.ClearRequested)
				{
					onCleared?.Invoke();
				}
				else
				{
					onCaptured(keyCaptureForm.CapturedBind);
				}
			}
		}
		finally
		{
			_isCapturingBind = false;
		}
	}

	private static TriggerBind ToTriggerBind(OutputBind bind)
	{
		return bind.Kind switch
		{
			OutputKind.MouseWheelUp => TriggerBind.MouseWheelUp, 
			OutputKind.MouseWheelDown => TriggerBind.MouseWheelDown, 
			_ => TriggerBind.Keyboard(bind.Kind switch
			{
				OutputKind.Keyboard => bind.Key, 
				OutputKind.MouseLeft => Keys.LButton, 
				OutputKind.MouseRight => Keys.RButton, 
				OutputKind.MouseMiddle => Keys.MButton, 
				OutputKind.MouseX1 => Keys.XButton1, 
				OutputKind.MouseX2 => Keys.XButton2, 
				_ => Keys.None, 
			}), 
		};
	}

	private void CapturePlaceBind()
	{
		if (!_isActive)
		{
			CaptureOutput("Place bind", delegate(OutputBind bind)
			{
				_placeBind = bind;
				SetButtonText(_placeBindButton, bind.DisplayName);
				SaveSettings();
			}, delegate
			{
				_placeBind = OutputBind.Keyboard(Keys.None);
				SetButtonText(_placeBindButton, "NOT SET");
				SaveSettings();
			});
		}
	}

	private void SetBuildingKey(int index, TriggerBind trigger)
	{
		_buildingKeys[index] = trigger;
		SetButtonText(_buildingButtons[index], trigger.DisplayName);
		SaveSettings();
	}

	private void ClearBuildingKey(int index)
	{
		_buildingKeys[index] = null;
		SetButtonText(_buildingButtons[index], "SET BIND");
		SaveSettings();
	}

	private void LoadSettings()
	{
		MacroSettingsFile macroSettingsFile = null;
		try
		{
			if (File.Exists(_settingsPath))
			{
				macroSettingsFile = JsonSerializer.Deserialize<MacroSettingsFile>(File.ReadAllText(_settingsPath));
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		try
		{
			if (File.Exists(_profilesPath))
			{
				ProfileCollectionFile profileCollectionFile = JsonSerializer.Deserialize<ProfileCollectionFile>(File.ReadAllText(_profilesPath));
				if (profileCollectionFile?.Profiles != null)
				{
					foreach (KeyValuePair<string, MacroSettingsFile> profile in profileCollectionFile.Profiles)
					{
						if (!string.IsNullOrWhiteSpace(profile.Key) && profile.Value != null)
						{
							_profiles[profile.Key.Trim()] = profile.Value;
						}
					}
				}
				if (!string.IsNullOrWhiteSpace(profileCollectionFile?.ActiveProfile))
				{
					_activeProfile = profileCollectionFile.ActiveProfile.Trim();
				}
			}
		}
		catch (Exception ex2) when (ex2 is IOException or UnauthorizedAccessException or SecurityException or JsonException)
		{
			_profiles.Clear();
		}
		if (_profiles.Count == 0)
		{
			_activeProfile = "Default";
			_profiles[_activeProfile] = macroSettingsFile ?? new MacroSettingsFile();
		}
		else if (!_profiles.ContainsKey(_activeProfile))
		{
			_activeProfile = _profiles.Keys.First();
		}
		// Older builds allowed binding the Start / Stop (Toggle All) hotkey to a mouse
		// button. Mouse buttons are no longer accepted for this hotkey, so clear any
		// legacy mouse bind left in saved profiles and restore the safe F8 default.
		_legacyMouseToggleCleared = false;
		foreach (MacroSettingsFile profile in _profiles.Values)
		{
			if (ClearLegacyMouseQuickStop(profile))
			{
				_legacyMouseToggleCleared = true;
			}
		}
		ApplySettings(_profiles[_activeProfile]);
	}

	private void LoadPreferences()
	{
		AppPreferencesFile appPreferencesFile = null;
		try
		{
			if (File.Exists(_preferencesPath))
			{
				appPreferencesFile = JsonSerializer.Deserialize<AppPreferencesFile>(File.ReadAllText(_preferencesPath));
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
		}
		Palette.ApplyThemeFromHex(
			appPreferencesFile?.AccentColorHex,
			appPreferencesFile?.BackgroundColorHex,
			appPreferencesFile?.CardColorHex,
			appPreferencesFile?.TextColorHex,
			appPreferencesFile?.MutedColorHex);
		Palette.SetFontFamily(appPreferencesFile?.FontFamily);
		int? storedEffectMode = appPreferencesFile?.BackgroundEffectMode;
		BackgroundEffectMode effectMode = storedEffectMode.HasValue && Enum.IsDefined(typeof(BackgroundEffectMode), storedEffectMode.Value)
			? (BackgroundEffectMode)storedEffectMode.Value
			: (appPreferencesFile?.AmbientLightingEnabled == false ? BackgroundEffectMode.None : BackgroundEffectMode.MovingGlow);
		int? storedButtonSurfaceMode = appPreferencesFile?.ButtonSurfaceMode;
		ButtonSurfaceMode buttonSurfaceMode = storedButtonSurfaceMode.HasValue && Enum.IsDefined(typeof(ButtonSurfaceMode), storedButtonSurfaceMode.Value)
			? (ButtonSurfaceMode)storedButtonSurfaceMode.Value
			: ButtonSurfaceMode.Solid;
		Palette.ApplyAppearanceOptions(
			effectMode,
			appPreferencesFile?.BackgroundEffectIntensityPercent ?? 100,
			appPreferencesFile?.AnimationsEnabled ?? true,
			appPreferencesFile?.ButtonHoverGlowEnabled ?? true,
			appPreferencesFile?.AnimationSpeedPercent ?? 100,
			appPreferencesFile?.CornerScalePercent ?? 100,
			buttonSurfaceMode,
			appPreferencesFile?.BorderContrastPercent ?? 100);
		_discordRichPresenceEnabled = appPreferencesFile?.DiscordRichPresenceEnabled ?? true;
		_language = appPreferencesFile?.Language is "Deutsch" or "Polski" ? appPreferencesFile.Language : "English";
		_temperatureUnit = appPreferencesFile?.TemperatureUnit == "Fahrenheit" ? "Fahrenheit" : "Celsius";
		_restorePointPromptShown = appPreferencesFile?.TweakRestorePromptShown ?? false;
		int savedScalePercent = appPreferencesFile?.UiScalePercent ?? 100;
		_uiScalePercent = savedScalePercent is >= 80 and <= 130 && savedScalePercent % 5 == 0
			? savedScalePercent
			: 100;
		_startMinimizedToTray = appPreferencesFile?.StartMinimizedToTray ?? false;
		_minimizeToTrayOnClose = appPreferencesFile?.MinimizeToTrayOnClose ?? true;
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: false);
			_startWithWindows = registryKey?.GetValue(StartupValueName) is string || (!AppBuild.IsDeveloperBuild && registryKey?.GetValue(LegacyStartupValueName) is string);
		}
		catch (Exception ex2) when (ex2 is IOException or UnauthorizedAccessException or SecurityException or InvalidOperationException)
		{
			_startWithWindows = false;
		}
	}

	private void SavePreferences()
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_preferencesPath));
			File.WriteAllText(_preferencesPath, JsonSerializer.Serialize(new AppPreferencesFile
			{
				UiScalePercent = _uiScalePercent,
				AccentColorHex = Palette.AccentHex,
				BackgroundColorHex = Palette.BackgroundHex,
				CardColorHex = Palette.CardHex,
				TextColorHex = Palette.TextHex,
				MutedColorHex = Palette.MutedHex,
				FontFamily = Palette.FontFamily,
				AmbientLightingEnabled = Palette.AmbientLightingEnabled,
				BackgroundEffectMode = (int)Palette.BackgroundEffect,
				BackgroundEffectIntensityPercent = Palette.BackgroundEffectIntensityPercent,
				AnimationsEnabled = Palette.AnimationsEnabled,
				ButtonHoverGlowEnabled = Palette.ButtonHoverGlowEnabled,
				ButtonSurfaceMode = (int)Palette.ButtonSurface,
				BorderContrastPercent = Palette.BorderContrastPercent,
				AnimationSpeedPercent = Palette.AnimationSpeedPercent,
				CornerScalePercent = Palette.CornerScalePercent,
				DiscordRichPresenceEnabled = _discordRichPresenceEnabled,
				Language = _language,
				TemperatureUnit = _temperatureUnit,
				StartMinimizedToTray = _startMinimizedToTray,
				MinimizeToTrayOnClose = _minimizeToTrayOnClose,
				TweakRestorePromptShown = _restorePointPromptShown
			}, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or JsonException)
		{
			MessageBox.Show(this, "App preferences could not be saved.\n\n" + ex.Message, "Preference save failed", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}
	}

	private void UpdateStartupOptions()
	{
		if (_updatingStartupOptions || _startWithWindowsCheck == null || _startMinimizedCheck == null)
		{
			return;
		}
		_updatingStartupOptions = true;
		try
		{
			bool flag = _startWithWindowsCheck.Checked;
			bool flag2 = _startMinimizedCheck.Checked;
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
			if (registryKey == null)
			{
				throw new InvalidOperationException("The Windows startup setting could not be opened.");
			}
			if (flag)
			{
				string text = (flag2 ? " --tray" : string.Empty);
				registryKey.SetValue(StartupValueName, "\"" + Application.ExecutablePath + "\"" + text);
			}
			else
			{
				registryKey.DeleteValue(StartupValueName, throwOnMissingValue: false);
			}
			if (!AppBuild.IsDeveloperBuild)
			{
				registryKey.DeleteValue(LegacyStartupValueName, throwOnMissingValue: false);
			}
			_startWithWindows = flag;
			_startMinimizedToTray = flag2;
			_startMinimizedCheck.Enabled = flag;
			SavePreferences();
		}
		catch (Exception ex) when (((ex is UnauthorizedAccessException || ex is SecurityException || ex is IOException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			_startWithWindowsCheck.Checked = _startWithWindows;
			_startMinimizedCheck.Checked = _startMinimizedToTray;
			_startMinimizedCheck.Enabled = _startWithWindows;
			MessageBox.Show(this, "Windows startup options could not be updated.\n\n" + ex.Message, "Startup setting failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		finally
		{
			_updatingStartupOptions = false;
		}
	}

	private void ApplyUiScale(int scalePercent)
	{
		bool flag = scalePercent is >= 80 and <= 130 && scalePercent % 5 == 0;
		if (flag && scalePercent != _appliedUiScalePercent)
		{
			float num = (float)scalePercent / (float)_appliedUiScalePercent;
			Scale(new SizeF(num, num));
			_appliedUiScalePercent = scalePercent;
			// Scale from the dashboard's actual design size. The previous 1240x820
			// base shrank the window without shrinking the newly widened 3-column layout,
			// clipping the right-side modules and header controls on launch.
			base.ClientSize = GetFittedWindowSize(scalePercent);
			PerformLayout();
			RoundedGeometry.UpdateRegion(this, Palette.ScaleCornerRadius(12));
		}
	}

	private void SaveSettings(bool manual = false)
	{
		try
		{
			MacroSettingsFile value = CaptureSettings();
			_profiles[_activeProfile] = value;
			Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath));
			if (File.Exists(_profilesPath))
			{
				try
				{
					File.Copy(_profilesPath, _profilesBackupPath, overwrite: true);
				}
				catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
			File.WriteAllText(_settingsPath, JsonSerializer.Serialize(value, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			File.WriteAllText(_profilesPath, JsonSerializer.Serialize(new ProfileCollectionFile
			{
				ActiveProfile = _activeProfile,
				Profiles = _profiles
			}, new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			_saveIndicator.Text = (manual ? "●  BINDS SAVED" : "●  AUTO-SAVED");
			_saveIndicator.ForeColor = Palette.Green;
			if (_restoreBackupButton != null)
			{
				_restoreBackupButton.Enabled = !_isActive && File.Exists(_profilesBackupPath);
			}
		}
		catch (Exception ex2) when (ex2 is IOException or UnauthorizedAccessException or SecurityException or JsonException)
		{
			_saveIndicator.Text = "●  SAVE FAILED";
			_saveIndicator.ForeColor = Color.FromArgb(255, 120, 105);
		}
	}

	private MacroSettingsFile CaptureSettings()
	{
		MacroSettingsFile obj = new MacroSettingsFile
		{
			DelayMs = _modeDelays[MacroMode.Drag],
			DragDelayMs = _modeDelays[MacroMode.Drag],
			PickupDelayMs = _modeDelays[MacroMode.Pickup],
			PickaxeDelayMs = _modeDelays[MacroMode.PickaxeEdit],
			ShotgunDelayMs = _modeDelays[MacroMode.ShotgunEdit],
			SprintDelayMs = _modeDelays[MacroMode.SprintEdit],
			AutoPlaceDelayMs = _modeDelays[MacroMode.AutoPlace],
			DoubleEditDelayMs = _modeDelays[MacroMode.DoubleEdit],
			ResetBuildingDelayMs = _modeDelays[MacroMode.ResetBuilding],
			SelectedMacros = (from mode in _selectedModes.Where(delegate(MacroMode mode)
				{
					bool flag = (uint)(mode - 6) <= 1u;
					return !flag;
				})
				select (int)mode).ToArray(),
			DragTrigger = (int)_dragTrigger.Key,
			DragTriggerKind = (int)_dragTrigger.Kind,
			DragTriggerGamepadButton = ((_dragTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_dragTrigger.Button) : ((int?)null)),
			DragTriggerGamepadIndex = ((_dragTrigger.Kind == TriggerKind.Gamepad) ? new int?(_dragTrigger.GamepadIndex) : ((int?)null)),
			DragAction = (int)_dragAction.Key,
			DragActionKind = (int)_dragAction.Kind,
			PickupTrigger = (int?)_pickupTrigger?.Key,
			PickupTriggerKind = (int?)_pickupTrigger?.Kind
		};
		TriggerBind? pickupTrigger = _pickupTrigger;
		int? pickupTriggerGamepadButton;
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault.Kind == TriggerKind.Gamepad)
			{
				pickupTriggerGamepadButton = (int)valueOrDefault.Button;
				goto IL_0280;
			}
		}
		pickupTriggerGamepadButton = null;
		goto IL_0280;
		IL_0280:
		obj.PickupTriggerGamepadButton = pickupTriggerGamepadButton;
		pickupTrigger = _pickupTrigger;
		int? pickupTriggerGamepadIndex;
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault2 = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault2.Kind == TriggerKind.Gamepad)
			{
				pickupTriggerGamepadIndex = valueOrDefault2.GamepadIndex;
				goto IL_02c1;
			}
		}
		pickupTriggerGamepadIndex = null;
		goto IL_02c1;
		IL_0622:
		int? stairsKey;
		obj.StairsKey = (int?)stairsKey;
		pickupTrigger = _buildingKeys[3];
		int? roofKey;
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault3 = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault3.Kind == TriggerKind.Keyboard)
			{
				roofKey = (int)valueOrDefault3.Key;
				goto IL_0669;
			}
		}
		roofKey = null;
		goto IL_0669;
		IL_0669:
		obj.RoofKey = roofKey;
		obj.BuildingGamepadButtons = _buildingKeys.Select(delegate(TriggerBind? trigger)
		{
			if (trigger.HasValue)
			{
				TriggerBind valueOrDefault7 = trigger.GetValueOrDefault();
				if (valueOrDefault7.Kind == TriggerKind.Gamepad)
				{
					return (int)valueOrDefault7.Button;
				}
			}
			return (int?)null;
		}).ToArray();
		obj.BuildingGamepadIndices = _buildingKeys.Select(delegate(TriggerBind? trigger)
		{
			if (trigger.HasValue)
			{
				TriggerBind valueOrDefault7 = trigger.GetValueOrDefault();
				if (valueOrDefault7.Kind == TriggerKind.Gamepad)
				{
					return valueOrDefault7.GamepadIndex;
				}
			}
			return (int?)null;
		}).ToArray();
		obj.BuildingTriggerKinds = _buildingKeys.Select((TriggerBind? trigger) => (!trigger.HasValue) ? ((int?)null) : new int?((int)trigger.Value.Kind)).ToArray();
		obj.PlaceKind = (int)_placeBind.Kind;
		obj.PlaceKey = (int)_placeBind.Key;
		obj.DoubleEditTrigger = (int)_doubleEditTrigger.Key;
		obj.DoubleEditTriggerKind = (int)_doubleEditTrigger.Kind;
		obj.DoubleEditTriggerGamepadButton = ((_doubleEditTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_doubleEditTrigger.Button) : ((int?)null));
		obj.DoubleEditTriggerGamepadIndex = ((_doubleEditTrigger.Kind == TriggerKind.Gamepad) ? new int?(_doubleEditTrigger.GamepadIndex) : ((int?)null));
		obj.DoubleEditKey1Kind = (int)_doubleEditKey1.Kind;
		obj.DoubleEditKey1 = (int)_doubleEditKey1.Key;
		obj.DoubleEditKey2Kind = (int)_doubleEditKey2.Kind;
		obj.DoubleEditKey2 = (int)_doubleEditKey2.Key;
		obj.ResetBuildingTrigger = (int)_resetBuildingEditBind.Key;
		obj.ResetBuildingTriggerGamepadButton = null;
		obj.ResetBuildingTriggerGamepadIndex = null;
		obj.ResetBuildingActivationTrigger = (int)_resetBuildingTrigger.Key;
		obj.ResetBuildingActivationTriggerKind = (int)_resetBuildingTrigger.Kind;
		obj.ResetBuildingActivationTriggerGamepadButton = ((_resetBuildingTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_resetBuildingTrigger.Button) : ((int?)null));
		obj.ResetBuildingActivationTriggerGamepadIndex = ((_resetBuildingTrigger.Kind == TriggerKind.Gamepad) ? new int?(_resetBuildingTrigger.GamepadIndex) : ((int?)null));
		obj.ResetBuildingEditBindKind = (int)_resetBuildingEditBind.Kind;
		obj.ResetBuildingEditBindKey = (int)_resetBuildingEditBind.Key;
		obj.ResetBuildingBindKind = (int)_resetBuildingBind.Kind;
		obj.ResetBuildingBindKey = (int)_resetBuildingBind.Key;
		obj.QuickStopKind = (int)_quickStopBind.Kind;
		obj.QuickStopKey = (int)_quickStopBind.Key;
		return obj;
		IL_05db:
		int? floorKey;
		obj.FloorKey = (int?)floorKey;
		pickupTrigger = _buildingKeys[2];
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault4 = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault4.Kind == TriggerKind.Keyboard)
			{
				stairsKey = (int)valueOrDefault4.Key;
				goto IL_0622;
			}
		}
		stairsKey = null;
		goto IL_0622;
		IL_02c1:
		obj.PickupTriggerGamepadIndex = pickupTriggerGamepadIndex;
		obj.PickupAction = (int?)_pickupAction?.Key;
		obj.PickupActionKind = (int?)_pickupAction?.Kind;
		obj.PickaxeEditTrigger = (int)_pickaxeEditTrigger.Key;
		obj.PickaxeEditTriggerKind = (int)_pickaxeEditTrigger.Kind;
		obj.PickaxeEditTriggerGamepadButton = ((_pickaxeEditTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_pickaxeEditTrigger.Button) : ((int?)null));
		obj.PickaxeEditTriggerGamepadIndex = ((_pickaxeEditTrigger.Kind == TriggerKind.Gamepad) ? new int?(_pickaxeEditTrigger.GamepadIndex) : ((int?)null));
		obj.PickaxeAction = (int)_pickaxeAction.Key;
		obj.PickaxeActionKind = (int)_pickaxeAction.Kind;
		obj.ShotgunEditTrigger = (int)_shotgunEditTrigger.Key;
		obj.ShotgunEditTriggerKind = (int)_shotgunEditTrigger.Kind;
		obj.ShotgunEditTriggerGamepadButton = ((_shotgunEditTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_shotgunEditTrigger.Button) : ((int?)null));
		obj.ShotgunEditTriggerGamepadIndex = ((_shotgunEditTrigger.Kind == TriggerKind.Gamepad) ? new int?(_shotgunEditTrigger.GamepadIndex) : ((int?)null));
		obj.ShotgunAction = (int)_shotgunAction.Key;
		obj.ShotgunActionKind = (int)_shotgunAction.Kind;
		obj.SprintEditTrigger = (int)_sprintEditTrigger.Key;
		obj.SprintEditTriggerKind = (int)_sprintEditTrigger.Kind;
		obj.SprintEditTriggerGamepadButton = ((_sprintEditTrigger.Kind == TriggerKind.Gamepad) ? new int?((int)_sprintEditTrigger.Button) : ((int?)null));
		obj.SprintEditTriggerGamepadIndex = ((_sprintEditTrigger.Kind == TriggerKind.Gamepad) ? new int?(_sprintEditTrigger.GamepadIndex) : ((int?)null));
		obj.SprintAction = (int)_sprintAction.Key;
		obj.SprintActionKind = (int)_sprintAction.Kind;
		pickupTrigger = _buildingKeys[0];
		int? wallKey;
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault5 = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault5.Kind == TriggerKind.Keyboard)
			{
				wallKey = (int)valueOrDefault5.Key;
				goto IL_0594;
			}
		}
		wallKey = null;
		goto IL_0594;
		IL_0594:
		obj.WallKey = wallKey;
		pickupTrigger = _buildingKeys[1];
		if (pickupTrigger.HasValue)
		{
			TriggerBind valueOrDefault6 = pickupTrigger.GetValueOrDefault();
			if (valueOrDefault6.Kind == TriggerKind.Keyboard)
			{
				floorKey = (int)valueOrDefault6.Key;
				goto IL_05db;
			}
		}
		floorKey = null;
		goto IL_05db;
	}

	private void ApplySettings(MacroSettingsFile settings)
	{
		_applyingSettings = true;
		try
		{
			_selectedModes.Clear();
			int[] array = settings.SelectedMacros ?? Array.Empty<int>();
			foreach (int num in array)
			{
				bool flag = Enum.IsDefined(typeof(MacroMode), num);
				if (flag)
				{
					MacroMode macroMode = (MacroMode)num;
					bool flag2 = (uint)(macroMode - 6) <= 1u;
					flag = !flag2;
				}
				if (flag)
				{
					_selectedModes.Add((MacroMode)num);
				}
			}
			int fallback = ReadDelay(settings.DelayMs, DefaultMacroDelayMs);
			_modeDelays[MacroMode.Drag] = ReadDelay(settings.DragDelayMs, fallback);
			_modeDelays[MacroMode.Pickup] = ReadDelay(settings.PickupDelayMs, DefaultMacroDelayMs);
			_modeDelays[MacroMode.PickaxeEdit] = ReadDelay(settings.PickaxeDelayMs, fallback);
			_modeDelays[MacroMode.ShotgunEdit] = ReadDelay(settings.ShotgunDelayMs, fallback);
			_modeDelays[MacroMode.SprintEdit] = ReadDelay(settings.SprintDelayMs, fallback);
			_modeDelays[MacroMode.AutoPlace] = ReadDelay(settings.AutoPlaceDelayMs, fallback);
			_modeDelays[MacroMode.DoubleEdit] = ReadDelay(settings.DoubleEditDelayMs, DefaultMacroDelayMs);
			_modeDelays[MacroMode.ResetBuilding] = ReadDelay(settings.ResetBuildingDelayMs, DefaultMacroDelayMs);
			_dragTrigger = ReadConfiguredTrigger(settings.DragTriggerKind, settings.DragTrigger, settings.DragTriggerGamepadButton, settings.DragTriggerGamepadIndex, TriggerBind.Keyboard(Keys.Q));
			_dragAction = ReadOutputBind(settings.DragActionKind, settings.DragAction, new OutputBind(OutputKind.Keyboard, Keys.D9));
			_pickupTrigger = ReadConfiguredOptionalTrigger(settings.PickupTriggerKind, settings.PickupTrigger, settings.PickupTriggerGamepadButton, settings.PickupTriggerGamepadIndex);
			_pickupAction = (settings.PickupAction.HasValue ? new OutputBind?(ReadOutputBind(settings.PickupActionKind.GetValueOrDefault(), settings.PickupAction.Value, OutputBind.Keyboard(Keys.E))) : ((OutputBind?)null));
			_pickaxeEditTrigger = ReadConfiguredTrigger(settings.PickaxeEditTriggerKind, settings.PickaxeEditTrigger, settings.PickaxeEditTriggerGamepadButton, settings.PickaxeEditTriggerGamepadIndex, TriggerBind.Keyboard(Keys.F));
			_pickaxeAction = ReadOutputBind(settings.PickaxeActionKind, settings.PickaxeAction, new OutputBind(OutputKind.Keyboard, Keys.D1));
			_shotgunEditTrigger = ReadConfiguredTrigger(settings.ShotgunEditTriggerKind, settings.ShotgunEditTrigger, settings.ShotgunEditTriggerGamepadButton, settings.ShotgunEditTriggerGamepadIndex, TriggerBind.Keyboard(Keys.F));
			_shotgunAction = ReadOutputBind(settings.ShotgunActionKind, settings.ShotgunAction, new OutputBind(OutputKind.Keyboard, Keys.D2));
			_sprintEditTrigger = ReadConfiguredTrigger(settings.SprintEditTriggerKind, settings.SprintEditTrigger, settings.SprintEditTriggerGamepadButton, settings.SprintEditTriggerGamepadIndex, TriggerBind.Keyboard(Keys.F));
			_sprintAction = ReadOutputBind(settings.SprintActionKind, settings.SprintAction, new OutputBind(OutputKind.Keyboard, Keys.ShiftKey));
			int?[] array2 = new int?[4] { settings.WallKey, settings.FloorKey, settings.StairsKey, settings.RoofKey };
			for (int j = 0; j < _buildingKeys.Length; j++)
			{
				_buildingKeys[j] = ReadConfiguredOptionalTrigger(ReadArrayValue(settings.BuildingTriggerKinds, j), array2[j], ReadArrayValue(settings.BuildingGamepadButtons, j), ReadArrayValue(settings.BuildingGamepadIndices, j));
			}
			_placeBind = ReadOutputBind(settings.PlaceKind, settings.PlaceKey, OutputBind.LeftMouse);
			_doubleEditTrigger = ReadConfiguredTrigger(settings.DoubleEditTriggerKind, settings.DoubleEditTrigger, settings.DoubleEditTriggerGamepadButton, settings.DoubleEditTriggerGamepadIndex, TriggerBind.Keyboard(Keys.Q));
			_doubleEditKey1 = ReadOutputBind(settings.DoubleEditKey1Kind, settings.DoubleEditKey1, OutputBind.Keyboard(Keys.W));
			_doubleEditKey2 = ReadOutputBind(settings.DoubleEditKey2Kind, settings.DoubleEditKey2, OutputBind.Keyboard(Keys.E));
			_resetBuildingTrigger = (settings.ResetBuildingActivationTrigger.HasValue ? ReadConfiguredTrigger(settings.ResetBuildingActivationTriggerKind, settings.ResetBuildingActivationTrigger.Value, settings.ResetBuildingActivationTriggerGamepadButton, settings.ResetBuildingActivationTriggerGamepadIndex, TriggerBind.Keyboard(Keys.F6)) : TriggerBind.Keyboard(Keys.F6));
			_resetBuildingEditBind = ((settings.ResetBuildingEditBindKind.HasValue && settings.ResetBuildingEditBindKey.HasValue) ? ReadOutputBind(settings.ResetBuildingEditBindKind.Value, settings.ResetBuildingEditBindKey.Value, OutputBind.Keyboard(Keys.Q)) : OutputBind.Keyboard(ReadLegacyResetEditKey(settings.ResetBuildingTrigger)));
			_resetBuildingBind = ReadOutputBind(settings.ResetBuildingBindKind, settings.ResetBuildingBindKey, new OutputBind(OutputKind.MouseWheelDown));
			_quickStopBind = SanitizeQuickStopBind(ReadOutputBind(settings.QuickStopKind, settings.QuickStopKey, DefaultQuickStopBind));
			foreach (KeyValuePair<MacroMode, RoundedButton> navButton in _navButtons)
			{
				navButton.Value.MacroSelected = _selectedModes.Contains(navButton.Key);
				if (_dashboardSelections.TryGetValue(navButton.Key, out SettingsCheckBox? dashboardSelection))
				{
					dashboardSelection.Checked = navButton.Value.MacroSelected;
				}
			}
			SetButtonText(_dragTriggerButton, _dragTrigger.DisplayName);
			SetButtonText(_dragActionButton, _dragAction.DisplayName);
			SetButtonText(_pickupTriggerButton, _pickupTrigger?.DisplayName ?? "NOT SET");
			SetButtonText(_pickupActionButton, _pickupAction?.DisplayName ?? "NOT SET");
			SetButtonText(_pickaxeEditTriggerButton, _pickaxeEditTrigger.DisplayName);
			SetButtonText(_pickaxeButton, _pickaxeAction.DisplayName);
			SetButtonText(_shotgunEditTriggerButton, _shotgunEditTrigger.DisplayName);
			SetButtonText(_shotgunButton, _shotgunAction.DisplayName);
			SetButtonText(_sprintEditTriggerButton, _sprintEditTrigger.DisplayName);
			SetButtonText(_sprintButton, _sprintAction.DisplayName);
			SetButtonText(_placeBindButton, _placeBind.DisplayName);
			SetButtonText(_doubleEditTriggerButton, _doubleEditTrigger.DisplayName);
			SetButtonText(_doubleEditKey1Button, _doubleEditKey1.DisplayName);
			SetButtonText(_doubleEditKey2Button, _doubleEditKey2.DisplayName);
			SetButtonText(_resetBuildingTriggerButton, _resetBuildingTrigger.DisplayName);
			SetButtonText(_resetBuildingEditButton, _resetBuildingEditBind.DisplayName);
			SetButtonText(_resetBuildingBindButton, _resetBuildingBind.DisplayName);
			for (int k = 0; k < _buildingButtons.Length; k++)
			{
				if (_buildingButtons[k] != null)
				{
					SetButtonText(_buildingButtons[k], _buildingKeys[k]?.DisplayName ?? "SET BIND");
				}
			}
			foreach (KeyValuePair<MacroMode, NumericUpDown> delayInput in _delayInputs)
			{
				delayInput.Value.Value = Math.Clamp(_modeDelays[delayInput.Key], (int)delayInput.Value.Minimum, (int)delayInput.Value.Maximum);
			}
			UpdateQuickStopCaption();
		}
		finally
		{
			_applyingSettings = false;
		}
	}

	private void RefreshProfileCombo()
	{
		if (_profileCombo == null)
		{
			return;
		}
		_updatingProfileCombo = true;
		try
		{
			_profileCombo.Items.Clear();
			foreach (string item in _profiles.Keys.OrderBy<string, string>((string name) => name, StringComparer.OrdinalIgnoreCase))
			{
				_profileCombo.Items.Add(item);
			}
			if (_profileCombo.Items.Count > 0)
			{
				string text = _profiles.Keys.FirstOrDefault((string name) => string.Equals(name, _activeProfile, StringComparison.OrdinalIgnoreCase));
				if (text != null)
				{
					_profileCombo.SelectedItem = text;
				}
				else
				{
					_profileCombo.SelectedIndex = 0;
				}
			}
		}
		finally
		{
			_updatingProfileCombo = false;
		}
	}

	private void ChangeProfileFromCombo()
	{
		if (!_updatingProfileCombo && _profileCombo?.SelectedItem is string text && !string.Equals(text, _activeProfile, StringComparison.OrdinalIgnoreCase) && !_isActive)
		{
			SaveSettings();
			_activeProfile = text;
			ApplySettings(_profiles[text]);
			SaveSettings();
			SetStatus();
		}
	}

	private void ExportCurrentProfile()
	{
		if (_isActive)
		{
			return;
		}
		SaveSettings();
		using SaveFileDialog saveFileDialog = new SaveFileDialog
		{
			Title = "Export profile",
			Filter = "SZENDO profile (*.json)|*.json",
			FileName = SafeFileName(_activeProfile) + ".json",
			AddExtension = true,
			DefaultExt = "json"
		};
		if (saveFileDialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		try
		{
			File.WriteAllText(saveFileDialog.FileName, JsonSerializer.Serialize(_profiles[_activeProfile], new JsonSerializerOptions
			{
				WriteIndented = true
			}));
			MessageBox.Show(this, "Profile exported successfully.", "Export complete", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			MessageBox.Show(this, "The profile could not be exported.\n\n" + ex.Message, "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}

	private void ImportProfile()
	{
		if (_isActive)
		{
			return;
		}
		using OpenFileDialog openFileDialog = new OpenFileDialog
		{
			Title = "Import profile",
			Filter = "SZENDO profile (*.json)|*.json|All files (*.*)|*.*",
			CheckFileExists = true,
			Multiselect = false
		};
		if (openFileDialog.ShowDialog(this) != DialogResult.OK)
		{
			return;
		}
		MacroSettingsFile macroSettingsFile;
		try
		{
			macroSettingsFile = JsonSerializer.Deserialize<MacroSettingsFile>(File.ReadAllText(openFileDialog.FileName));
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			MessageBox.Show(this, "That file is not a valid SZENDO profile.\n\n" + ex.Message, "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return;
		}
		if (macroSettingsFile == null)
		{
			MessageBox.Show(this, "That file does not contain a profile.", "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return;
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(openFileDialog.FileName);
		using ProfileNameDialog profileNameDialog = new ProfileNameDialog("IMPORT PROFILE", "Choose a name for the imported profile.", "IMPORT", fileNameWithoutExtension);
		if (profileNameDialog.ShowDialog(this) == DialogResult.OK)
		{
			string text = profileNameDialog.ProfileName.Trim();
			if (text.Length == 0 || _profiles.ContainsKey(text))
			{
				MessageBox.Show(this, "Enter a new profile name that is not already in use.", "Profile name", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return;
			}
			SaveSettings();
			_profiles[text] = macroSettingsFile;
			_activeProfile = text;
			RefreshProfileCombo();
			ApplySettings(macroSettingsFile);
			SaveSettings();
			SetStatus();
		}
	}

	private void RestoreProfileBackup()
	{
		if (!EnsureLicenseForSettings() || _isActive)
		{
			return;
		}
		if (!File.Exists(_profilesBackupPath))
		{
			MessageBox.Show(this, "No profile backup is available yet. A backup is created automatically after profile settings change.", "No backup found", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		ProfileCollectionFile profileCollectionFile;
		try
		{
			profileCollectionFile = JsonSerializer.Deserialize<ProfileCollectionFile>(File.ReadAllText(_profilesBackupPath));
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			MessageBox.Show(this, "The profile backup could not be read.\n\n" + ex.Message, "Backup restore failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return;
		}
		Dictionary<string, MacroSettingsFile> dictionary = new Dictionary<string, MacroSettingsFile>(StringComparer.OrdinalIgnoreCase);
		if (profileCollectionFile?.Profiles != null)
		{
			foreach (KeyValuePair<string, MacroSettingsFile> profile in profileCollectionFile.Profiles)
			{
				if (!string.IsNullOrWhiteSpace(profile.Key) && profile.Value != null)
				{
					dictionary[profile.Key.Trim()] = profile.Value;
				}
			}
		}
		if (dictionary.Count == 0)
		{
			MessageBox.Show(this, "The backup does not contain any usable profiles.", "Backup restore failed", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
		else
		{
			if (MessageBox.Show(this, "Restore the previous profile collection? Your current profiles will be kept as the next backup.", "Restore profile backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
			{
				return;
			}
			SaveSettings();
			_profiles.Clear();
			foreach (KeyValuePair<string, MacroSettingsFile> item in dictionary)
			{
				_profiles[item.Key] = item.Value;
			}
			_activeProfile = ((!string.IsNullOrWhiteSpace(profileCollectionFile?.ActiveProfile) && _profiles.ContainsKey(profileCollectionFile.ActiveProfile)) ? profileCollectionFile.ActiveProfile : _profiles.Keys.First());
			RefreshProfileCombo();
			ApplySettings(_profiles[_activeProfile]);
			SaveSettings();
			SetStatus();
			MessageBox.Show(this, "The previous profile backup has been restored.", "Backup restored", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
		}
	}

	private static string SafeFileName(string name)
	{
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			name = name.Replace(oldChar, '_');
		}
		if (!string.IsNullOrWhiteSpace(name))
		{
			return name;
		}
		return "SZENDO Profile";
	}

	private void AddProfile()
	{
		if (_isActive)
		{
			return;
		}
		using ProfileNameDialog profileNameDialog = new ProfileNameDialog();
		if (profileNameDialog.ShowDialog(this) == DialogResult.OK)
		{
			string text = profileNameDialog.ProfileName.Trim();
			if (text.Length == 0 || _profiles.ContainsKey(text))
			{
				MessageBox.Show(this, "Enter a new profile name that is not already in use.", "Profile name", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return;
			}
			SaveSettings();
			MacroSettingsFile value = JsonSerializer.Deserialize<MacroSettingsFile>(JsonSerializer.Serialize(CaptureSettings())) ?? new MacroSettingsFile();
			_profiles[text] = value;
			_activeProfile = text;
			RefreshProfileCombo();
			SaveSettings();
			SetStatus();
		}
	}

	private void DuplicateProfile()
	{
		if (_isActive)
		{
			return;
		}
		using ProfileNameDialog profileNameDialog = new ProfileNameDialog("DUPLICATE PROFILE", "Choose a name for the copied profile.", "COPY", _activeProfile + " Copy");
		if (profileNameDialog.ShowDialog(this) == DialogResult.OK)
		{
			string text = profileNameDialog.ProfileName.Trim();
			if (text.Length == 0 || _profiles.ContainsKey(text))
			{
				MessageBox.Show(this, "Enter a new profile name that is not already in use.", "Profile name", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
				return;
			}
			SaveSettings();
			MacroSettingsFile value = JsonSerializer.Deserialize<MacroSettingsFile>(JsonSerializer.Serialize(_profiles[_activeProfile])) ?? new MacroSettingsFile();
			_profiles[text] = value;
			_activeProfile = text;
			RefreshProfileCombo();
			SaveSettings();
			SetStatus();
		}
	}

	private void RenameCurrentProfile()
	{
		if (_isActive)
		{
			return;
		}
		using ProfileNameDialog profileNameDialog = new ProfileNameDialog("RENAME PROFILE", "Enter a new name for this profile.", "RENAME", _activeProfile);
		if (profileNameDialog.ShowDialog(this) == DialogResult.OK)
		{
			string text = profileNameDialog.ProfileName.Trim();
			if (text.Length == 0 || (_profiles.ContainsKey(text) && !string.Equals(text, _activeProfile, StringComparison.OrdinalIgnoreCase)))
			{
				MessageBox.Show(this, "Enter a profile name that is not already in use.", "Profile name", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
			else if (!string.Equals(text, _activeProfile, StringComparison.Ordinal))
			{
				SaveSettings();
				MacroSettingsFile value = _profiles[_activeProfile];
				_profiles.Remove(_activeProfile);
				_profiles[text] = value;
				_activeProfile = text;
				RefreshProfileCombo();
				SaveSettings();
				SetStatus();
			}
		}
	}

	private void DeleteCurrentProfile()
	{
		if (!_isActive)
		{
			if (_profiles.Count <= 1)
			{
				MessageBox.Show(this, "Keep at least one profile. You can add another profile with +.", "Cannot delete profile", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			}
			else if (MessageBox.Show(this, "Delete the profile \"" + _activeProfile + "\"?", "Delete profile", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
			{
				_profiles.Remove(_activeProfile);
				_activeProfile = _profiles.Keys.First();
				RefreshProfileCombo();
				ApplySettings(_profiles[_activeProfile]);
				SaveSettings();
				SetStatus();
			}
		}
	}

	private static bool IsMouseButtonOutput(OutputBind bind)
	{
		return bind.Kind is OutputKind.MouseLeft or OutputKind.MouseRight or OutputKind.MouseMiddle or OutputKind.MouseX1 or OutputKind.MouseX2;
	}

	private static OutputBind SanitizeQuickStopBind(OutputBind bind)
	{
		return IsMouseButtonOutput(bind) ? DefaultQuickStopBind : bind;
	}

	private static bool ClearLegacyMouseQuickStop(MacroSettingsFile settings)
	{
		if (settings.QuickStopKind is (int)OutputKind.MouseLeft or (int)OutputKind.MouseRight or (int)OutputKind.MouseMiddle or (int)OutputKind.MouseX1 or (int)OutputKind.MouseX2)
		{
			settings.QuickStopKind = (int)OutputKind.Keyboard;
			settings.QuickStopKey = (int)Keys.F8;
			return true;
		}
		return false;
	}

	private void UpdateQuickStopCaption()
	{
		if (_quickStopButton != null)
		{
			_quickStopButton.Text = "TOGGLE: " + _quickStopBind.DisplayName;
			_quickStopButton.Invalidate();
		}
		UpdateTrayQuickStopCaption();
	}

	private void UpdateTrayQuickStopCaption()
	{
		if (_trayQuickStopItem != null)
		{
			_trayQuickStopItem.Text = (_isActive ? ("Stop all macros  [" + _quickStopBind.DisplayName + "]") : ("Start selected macros  [" + _quickStopBind.DisplayName + "]"));
			_trayQuickStopItem.AccessibleDescription = (_isActive ? "Stop every running macro" : "Run the macros selected in the sidebar");
			_trayQuickStopItem.ToolTipText = _quickStopBind.DisplayName;
			_trayQuickStopItem.Invalidate();
		}
	}

	private static int ReadDelay(int? value, int fallback)
	{
		return Math.Clamp(value ?? fallback, 0, 1000);
	}

	private static Keys ReadLegacyResetEditKey(int value)
	{
		Keys? keys = ReadOptionalKey(value);
		bool flag = !keys.HasValue;
		if (!flag)
		{
			Keys value2 = keys.Value;
			bool flag2 = ((value2 == Keys.None || value2 == Keys.F) ? true : false);
			flag = flag2;
		}
		if (!flag)
		{
			return keys.Value;
		}
		return Keys.Q;
	}

	private static TriggerBind ReadTrigger(int key, int? gamepadButton, int? gamepadIndex, TriggerBind fallback)
	{
		TriggerBind? triggerBind = ReadOptionalTrigger(key, gamepadButton, gamepadIndex);
		if (triggerBind.HasValue)
		{
			return triggerBind.Value;
		}
		if (key == 0)
		{
			return TriggerBind.Keyboard(Keys.None);
		}
		Keys? keys = ReadOptionalKey(key);
		if (keys.HasValue)
		{
			Keys valueOrDefault = keys.GetValueOrDefault();
			return TriggerBind.Keyboard(valueOrDefault);
		}
		return fallback;
	}

	private static TriggerBind? ReadOptionalTrigger(int? key, int? gamepadButton, int? gamepadIndex)
	{
		if (gamepadButton.HasValue)
		{
			switch (gamepadIndex)
			{
			case 0:
			case 1:
			case 2:
			case 3:
				if (Enum.IsDefined(typeof(GamepadButton), gamepadButton.Value))
				{
					return TriggerBind.Gamepad(gamepadIndex.Value, (GamepadButton)gamepadButton.Value);
				}
				break;
			}
		}
		Keys? keys = ReadOptionalKey(key);
		if (keys.HasValue)
		{
			Keys valueOrDefault = keys.GetValueOrDefault();
			return TriggerBind.Keyboard(valueOrDefault);
		}
		return null;
	}

	private static TriggerBind ReadConfiguredTrigger(int? kind, int key, int? gamepadButton, int? gamepadIndex, TriggerBind fallback)
	{
		TriggerBind? triggerBind = ReadConfiguredOptionalTrigger(kind, key, gamepadButton, gamepadIndex);
		if (triggerBind.HasValue)
		{
			return triggerBind.Value;
		}
		if (kind == 0 && key == 0)
		{
			return TriggerBind.Keyboard(Keys.None);
		}
		return fallback;
	}

	private static TriggerBind? ReadConfiguredOptionalTrigger(int? kind, int? key, int? gamepadButton, int? gamepadIndex)
	{
		if (kind.HasValue && Enum.IsDefined(typeof(TriggerKind), kind.Value))
		{
			switch ((TriggerKind)kind.Value)
			{
			case TriggerKind.MouseWheelUp:
				return TriggerBind.MouseWheelUp;
			case TriggerKind.MouseWheelDown:
				return TriggerBind.MouseWheelDown;
			case TriggerKind.Gamepad:
				return ReadOptionalTrigger(key, gamepadButton, gamepadIndex);
			case TriggerKind.Keyboard:
			{
				Keys? keys = ReadOptionalKey(key);
				if (keys.HasValue)
				{
					Keys valueOrDefault = keys.GetValueOrDefault();
					return TriggerBind.Keyboard(valueOrDefault);
				}
				return null;
			}
			}
		}
		return ReadOptionalTrigger(key, gamepadButton, gamepadIndex);
	}

	private static int? ReadArrayValue(int?[]? values, int index)
	{
		if (values == null || index >= values.Length)
		{
			return null;
		}
		return values[index];
	}

	private static OutputBind ReadOutputBind(int kind, int key, OutputBind fallback)
	{
		if (!Enum.IsDefined(typeof(OutputKind), kind))
		{
			return fallback;
		}
		switch ((OutputKind)kind)
		{
		case OutputKind.Keyboard:
		{
			if (key == 0)
			{
				return OutputBind.Keyboard(Keys.None);
			}
			Keys? keys = ReadOptionalKey(key);
			if (!keys.HasValue)
			{
				return fallback;
			}
			return OutputBind.Keyboard(keys.Value);
		}
		case OutputKind.MouseLeft:
			return OutputBind.LeftMouse;
		case OutputKind.MouseRight:
			return OutputBind.RightMouse;
		case OutputKind.MouseMiddle:
			return OutputBind.MiddleMouse;
		case OutputKind.MouseX1:
			return OutputBind.X1Mouse;
		case OutputKind.MouseX2:
			return OutputBind.X2Mouse;
		case OutputKind.MouseWheelUp:
			return new OutputBind(OutputKind.MouseWheelUp);
		case OutputKind.MouseWheelDown:
			return new OutputBind(OutputKind.MouseWheelDown);
		default:
			return fallback;
		}
	}

	private static Keys? ReadOptionalKey(int? value)
	{
		if (!value.HasValue || !Enum.IsDefined(typeof(Keys), value.Value))
		{
			return null;
		}
		Keys value2 = (Keys)value.Value;
		if (value2 != Keys.None)
		{
			return value2;
		}
		return null;
	}

	private static void SetButtonText(RoundedButton? button, string text)
	{
		if (button != null)
		{
			button.Text = text;
			// Long bind names (gamepad buttons, WHEEL DOWN ...) must stay readable
			// inside the fixed-width bind button, so fit the font to the label.
			float fontSize = 9.5f;
			if (text.Length > 8)
			{
				fontSize = 7.5f;
				int available = Math.Max(40, button.ClientSize.Width - 12);
				while (fontSize > 5.5f)
				{
					bool fits;
					using (Font probe = new Font(Palette.FontFamily, fontSize, FontStyle.Bold))
					{
						fits = TextRenderer.MeasureText(text, probe).Width <= available;
					}
					if (fits)
					{
						break;
					}
					fontSize -= 0.5f;
				}
			}
			button.Font = new Font(Palette.FontFamily, fontSize, FontStyle.Bold);
			button.Invalidate();
		}
	}

	private void ToggleMacro(MacroMode mode)
	{
		if (_activeModes.Contains(mode))
		{
			StopMode(mode);
		}
		else if (mode == MacroMode.ResetBuilding && !HasResetBuildingAccess)
		{
			ShowRankRequired();
		}
		else if (ValidateMacro(mode) && ConfirmBindConflicts(_activeModes.Append(mode)) && EnsureInputHook())
		{
			StartMode(mode);
		}
	}

	private void ToggleSelectedMacros()
	{
		if (_activeModes.Count > 0)
		{
			ActivateQuickStop();
		}
		else
		{
			StartSelectedMacros();
		}
	}

	private void StartSelectedMacros()
	{
		List<MacroMode> list = _selectedModes.Where(_navButtons.ContainsKey)
			.Where(mode => mode != MacroMode.ResetBuilding || HasResetBuildingAccess)
			.Where(mode => mode != MacroMode.DoubleEdit || HasDoubleEditAccess)
			.ToList();
		if (list.Count == 0)
		{
			MessageBox.Show(this, "Select at least one macro on the left before starting.", "No macros selected", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return;
		}
		foreach (MacroMode item in list)
		{
			if (!ValidateMacro(item))
			{
				return;
			}
		}
		if (!EnsureInputHook())
		{
			return;
		}
		foreach (MacroMode item2 in list)
		{
			StartMode(item2);
		}
	}

	private bool ValidateMacro(MacroMode mode)
	{
		if (mode switch
		{
			MacroMode.Drag => !IsTriggerSet(_dragTrigger) || !IsBindSet(_dragAction), 
			MacroMode.Pickup => !_pickupTrigger.HasValue || !_pickupAction.HasValue || !IsBindSet(_pickupAction.Value), 
			MacroMode.PickaxeEdit => !IsTriggerSet(_pickaxeEditTrigger) || !IsBindSet(_pickaxeAction), 
			MacroMode.ShotgunEdit => !IsTriggerSet(_shotgunEditTrigger) || !IsBindSet(_shotgunAction), 
			MacroMode.SprintEdit => !IsTriggerSet(_sprintEditTrigger) || !IsBindSet(_sprintAction), 
			MacroMode.AutoPlace => !IsBindSet(_placeBind), 
			MacroMode.DoubleEdit => !IsTriggerSet(_doubleEditTrigger) || !IsBindSet(_doubleEditKey1) || !IsBindSet(_doubleEditKey2), 
			MacroMode.ResetBuilding => !IsTriggerSet(_resetBuildingTrigger) || !IsBindSet(_resetBuildingEditBind) || !IsBindSet(_resetBuildingBind), 
			_ => false, 
		})
		{
			MessageBox.Show(this, "Set all required binds for this macro before starting it.", "Missing bind", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return false;
		}
		if (mode == MacroMode.AutoPlace && !ValidateBuildingBinds())
		{
			return false;
		}
		return true;
	}

	private static bool IsBindSet(OutputBind bind)
	{
		if (bind.Kind == OutputKind.Keyboard)
		{
			return bind.Key != Keys.None;
		}
		return true;
	}

	private static bool IsTriggerSet(TriggerBind bind)
	{
		TriggerKind kind = bind.Kind;
		if ((uint)(kind - 1) > 2u)
		{
			return bind.Key != Keys.None;
		}
		return true;
	}

	private bool ConfirmBindConflicts(IEnumerable<MacroMode> modes)
	{
		HashSet<MacroMode> hashSet = modes.ToHashSet();
		List<(TriggerBind Bind, MacroMode Mode)> list = new List<(TriggerBind Bind, MacroMode Mode)>();
		if (hashSet.Contains(MacroMode.Drag) && IsTriggerSet(_dragTrigger))
		{
			list.Add((_dragTrigger, MacroMode.Drag));
		}
		if (hashSet.Contains(MacroMode.Pickup))
		{
			TriggerBind? pickupTrigger = _pickupTrigger;
			if (pickupTrigger.HasValue)
			{
				TriggerBind valueOrDefault = pickupTrigger.GetValueOrDefault();
				list.Add((valueOrDefault, MacroMode.Pickup));
			}
		}
		if (hashSet.Contains(MacroMode.PickaxeEdit) && IsTriggerSet(_pickaxeEditTrigger))
		{
			list.Add((_pickaxeEditTrigger, MacroMode.PickaxeEdit));
		}
		if (hashSet.Contains(MacroMode.ShotgunEdit) && IsTriggerSet(_shotgunEditTrigger))
		{
			list.Add((_shotgunEditTrigger, MacroMode.ShotgunEdit));
		}
		if (hashSet.Contains(MacroMode.SprintEdit) && IsTriggerSet(_sprintEditTrigger))
		{
			list.Add((_sprintEditTrigger, MacroMode.SprintEdit));
		}
		if (hashSet.Contains(MacroMode.AutoPlace))
		{
			list.AddRange(from bind in _buildingKeys
				where bind.HasValue
				select (Value: bind.Value, AutoPlace: MacroMode.AutoPlace));
		}
		if (hashSet.Contains(MacroMode.DoubleEdit) && IsTriggerSet(_doubleEditTrigger))
		{
			list.Add((_doubleEditTrigger, MacroMode.DoubleEdit));
		}
		if (hashSet.Contains(MacroMode.ResetBuilding) && IsTriggerSet(_resetBuildingTrigger))
		{
			list.Add((_resetBuildingTrigger, MacroMode.ResetBuilding));
		}
		if (IsBindSet(_quickStopBind) && !IsMouseButtonOutput(_quickStopBind))
		{
			TriggerBind toggleBind = ToTriggerBind(_quickStopBind);
			string[] array = (from item in list
				where item.Bind == toggleBind
				select ModeTitle(item.Mode)).Distinct().ToArray();
			if (array.Length != 0)
			{
				MessageBox.Show(this, "The Start / Stop bind is also assigned to " + string.Join(", ", array) + ". Choose a different bind; Start / Stop takes priority over a macro trigger.", "Start / Stop bind overlap", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
				return false;
			}
		}
		List<(TriggerBind, MacroMode[])> list2 = (from item in list
			group item by item.Bind into @group
			select (Bind: @group.Key, Modes: @group.Select(((TriggerBind Bind, MacroMode Mode) item) => item.Mode).Distinct().ToArray()) into @group
			where @group.Modes.Length > 1
			select @group).ToList();
		if (list2.Count == 0)
		{
			return true;
		}
		string text = string.Join(Environment.NewLine, list2.Select<(TriggerBind, MacroMode[]), string>(((TriggerBind Bind, MacroMode[] Modes) group) => group.Bind.DisplayName + ": " + string.Join(", ", group.Modes.Select(ModeTitle))));
		return MessageBox.Show(this, "These selected macros share activation binds and may respond at the same time:\n\n" + text + "\n\nStart them anyway?", "Bind overlap", MessageBoxButtons.YesNo, MessageBoxIcon.Exclamation) == DialogResult.Yes;
	}

	private bool EnsureInputHook()
	{
		if (!EnsureKeyboardHook())
		{
			return false;
		}
		if (!AppBuild.IsControllerBuild)
		{
			return true;
		}
		if (_gamepadMonitor != null)
		{
			return true;
		}
		try
		{
			_gamepadMonitor = new GamepadMonitor();
			_gamepadMonitor.InputChanged += OnGamepadInputChanged;
			_gamepadMonitor.Failed += OnGamepadMonitorFailure;
#if SZENDO_CONTROLLER_BUILD
			_gamepadMonitor.DevicesChanged += RefreshControllerDeviceLabel;
#endif
			_gamepadMonitor.Start();
			RefreshControllerDeviceLabel();
			return true;
		}
		catch (Exception ex) when (((ex is Win32Exception || ex is DllNotFoundException || ex is EntryPointNotFoundException) ? 1 : 0) != 0)
		{
			ReleaseGamepadMonitor();
			MessageBox.Show(this, "The controller input listener could not start. Check that the controller is supported and try again.\n\n" + ex.Message, "Could not start macro", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return false;
		}
	}

	private void EnsureDashboardGamepadMonitor()
	{
		if (!AppBuild.IsControllerBuild)
		{
			return;
		}
		if (_gamepadMonitor != null)
		{
			return;
		}

		try
		{
			_gamepadMonitor = new GamepadMonitor();
			_gamepadMonitor.InputChanged += OnGamepadInputChanged;
			_gamepadMonitor.Failed += OnGamepadMonitorFailure;
#if SZENDO_CONTROLLER_BUILD
			_gamepadMonitor.DevicesChanged += RefreshControllerDeviceLabel;
#endif
			_gamepadMonitor.Start();
			RefreshControllerDeviceLabel();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Dashboard controller input detection");
			ReleaseGamepadMonitor();
		}
	}

	private bool EnsureKeyboardHook()
	{
		if (_keyboardHook != null)
		{
			return true;
		}
		try
		{
			_keyboardHook = new KeyboardHook();
			_keyboardHook.InputChanged += OnGlobalInputChanged;
			_keyboardHook.Failed += OnKeyboardHookFailure;
			return true;
		}
		catch (Exception ex)
		{
			MessageBox.Show(this, "The keyboard and mouse listener could not start, so keyboard, mouse, and wheel binds are unavailable. You can still use the Start All button.\n\n" + ex.Message, "Input listener unavailable", MessageBoxButtons.OK, MessageBoxIcon.Hand);
			return false;
		}
	}

	private void ReleaseInputListeners()
	{
		ReleaseKeyboardHook();
		ReleaseGamepadMonitor();
	}

	private void RefreshControllerDeviceLabel()
	{
#if SZENDO_CONTROLLER_BUILD
		if (InvokeRequired)
		{
			try { BeginInvoke(new Action(RefreshControllerDeviceLabel)); } catch (InvalidOperationException) { }
			return;
		}
		if (_dashboardKeyboardValue != null && _gamepadMonitor != null)
		{
			_dashboardKeyboardValue.Text = _gamepadMonitor.ConnectedControllerNames;
		}
#endif
	}

	private void ReleaseKeyboardHook()
	{
		if (_keyboardHook != null)
		{
			_keyboardHook.InputChanged -= OnGlobalInputChanged;
			_keyboardHook.Failed -= OnKeyboardHookFailure;
			_keyboardHook.Dispose();
			_keyboardHook = null;
		}
	}

	private void ReleaseGamepadMonitor()
	{
		if (_gamepadMonitor != null)
		{
			_gamepadMonitor.InputChanged -= OnGamepadInputChanged;
			_gamepadMonitor.Failed -= OnGamepadMonitorFailure;
#if SZENDO_CONTROLLER_BUILD
			_gamepadMonitor.DevicesChanged -= RefreshControllerDeviceLabel;
#endif
			_gamepadMonitor.Dispose();
			_gamepadMonitor = null;
		}
	}

	private void OnGamepadMonitorFailure(Exception exception)
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		if (InvokeRequired)
		{
			RunOnUiThread(() => OnGamepadMonitorFailure(exception));
			return;
		}
		try
		{
			Program.RecordRecoverableException(exception, "Controller input polling");
			StopMacro();
			ReleaseGamepadMonitor();
			SetStatus();
			_trayIcon?.ShowBalloonTip(3200, "Szendo Macro", "Controller input stopped safely. Keyboard and mouse macros remain available. Details are saved in crash-reports.", ToolTipIcon.Warning);
		}
		catch (Exception failureHandlingException) when (failureHandlingException is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(failureHandlingException, "Handling controller input failure");
		}
	}

	private void OnKeyboardHookFailure(Exception exception)
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		if (InvokeRequired)
		{
			RunOnUiThread(() => OnKeyboardHookFailure(exception));
			return;
		}
		try
		{
			Program.RecordRecoverableException(exception, "Keyboard/mouse input hook");
			StopMacro();
			ReleaseKeyboardHook();
			SetStatus();
			_trayIcon?.ShowBalloonTip(3200, "Szendo Macro", "Input listener stopped safely. Details are saved in crash-reports.", ToolTipIcon.Warning);
		}
		catch (Exception failureHandlingException) when (failureHandlingException is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(failureHandlingException, "Handling keyboard/mouse hook failure");
		}
	}

	private static bool IsMacroMode(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag or MacroMode.Pickup or MacroMode.PickaxeEdit or MacroMode.ShotgunEdit or MacroMode.SprintEdit or MacroMode.AutoPlace or MacroMode.DoubleEdit or MacroMode.ResetBuilding => true, 
			_ => false, 
		};
	}

	private int ModeDelay(MacroMode mode)
	{
		return _modeDelays.TryGetValue(mode, out int delay) ? Math.Clamp(delay, 0, 1000) : DefaultMacroDelayMs;
	}

	private static void StopRuntimeTimers(MacroRuntimeState state)
	{
		try { state.DelayTimer.Stop(); } catch (ObjectDisposedException) { }
		try { state.PulseTimer.Stop(); } catch (ObjectDisposedException) { }
		try { state.RepeatTimer.Stop(); } catch (ObjectDisposedException) { }
	}

	private static void ReleaseHeldOutput(MacroRuntimeState state)
	{
		OutputBind? heldOutput = state.HeldOutput;
		// Clear the latch first so a failing SendInput can never leave the key
		// stuck down or make the engine retry the release forever.
		state.HeldOutput = null;
		if (!heldOutput.HasValue)
		{
			return;
		}
		try
		{
			SendOutput(heldOutput.Value, keyDown: false);
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Releasing macro output (" + heldOutput.Value.DisplayName + ")");
		}
	}

	private void StartMode(MacroMode mode)
	{
		if (!IsMacroMode(mode) || _activeModes.Contains(mode))
		{
			return;
		}
		if (!AppBuild.IsDeveloperBuild && !DiscordMembershipGate.IsMember)
		{
			return;
		}
		if (mode == MacroMode.ResetBuilding && !HasResetBuildingAccess)
		{
			ShowRankRequired();
			return;
		}
		if (mode == MacroMode.DoubleEdit && !HasDoubleEditAccess)
		{
			ShowRankRequired();
			return;
		}
		ResetMode(mode);
		_activeModes.Add(mode);
		_isActive = true;
		_activeMode = _activeModes.FirstOrDefault();
		try
		{
			SetStatus();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Updating UI after starting " + ModeTitle(mode));
		}
		try
		{
			ShowMacroActiveToast();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Showing active macro overlay");
		}
	}

	private void ShowMacroActiveToast()
	{
		if (_macroActiveToast == null)
		{
			_macroActiveToast = new StatusDot.MacroActiveToast();
		}
		if (_macroActiveToast.Parent != this)
		{
			base.Controls.Add(_macroActiveToast);
			_macroActiveToast.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
		}
		string activeMacros = string.Join("  •  ", _activeModes.OrderBy((MacroMode mode) => mode).Select(ModeTitle));
		_macroActiveToast.ShowActive(activeMacros);
	}

	private bool ValidateBuildingBinds()
	{
		List<TriggerBind> list = (from trigger in _buildingKeys
			where trigger.HasValue
			select trigger.Value).ToList();
		if (list.Count == 0)
		{
			MessageBox.Show(this, "Set at least one input trigger before starting Auto Place.", "Missing bind", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return false;
		}
		if (!IsBindSet(_placeBind))
		{
			MessageBox.Show(this, "Set the Place bind before starting Auto Place.", "Missing bind", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return false;
		}
		if (list.Count != list.Distinct().Count())
		{
			MessageBox.Show(this, "Choose a different input for each building piece.", "Duplicate binds", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
			return false;
		}
		return true;
	}

	private void StopMacro()
	{
		try
		{
			StopWheelReleaseTimers();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Stopping wheel release timers");
		}
		try
		{
			foreach (MacroMode item in _activeModes.ToList())
			{
				try
				{
					ResetMode(item);
				}
				catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
				{
					Program.RecordRecoverableException(exception, "Resetting macro " + ModeTitle(item));
				}
			}
		}
		finally
		{
			// Every runtime is reset even if one of them failed above, so no
			// timer, latched trigger or held key can survive a stop.
			foreach (MacroRuntimeState state in _runtime.Values)
			{
				try
				{
					ResetMode(state.Mode);
				}
				catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
				{
					Program.RecordRecoverableException(exception, "Resetting runtime " + ModeTitle(state.Mode));
				}
			}
			_activeModes.Clear();
			_isActive = false;
			_activeMode = null;
			_heldInputs.Clear();
			try
			{
				ReleaseGamepadMonitor();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Releasing controller listener");
			}
			try
			{
				SetStatus();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Updating UI after stopping macros");
			}
		}
	}

	private void StopMode(MacroMode mode)
	{
		try
		{
			ResetMode(mode);
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Resetting macro " + ModeTitle(mode));
		}
		_activeModes.Remove(mode);
		_isActive = _activeModes.Count > 0;
		_activeMode = (_isActive ? new MacroMode?(_activeModes.First()) : ((MacroMode?)null));
		if (!_isActive)
		{
			try
			{
				StopWheelReleaseTimers();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Stopping wheel release timers");
			}
			_heldInputs.Clear();
			try
			{
				ReleaseGamepadMonitor();
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Releasing controller listener");
			}
		}
		try
		{
			SetStatus();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Updating UI after stopping " + ModeTitle(mode));
		}
	}

	private void ResetMode(MacroMode mode)
	{
		if (!_runtime.TryGetValue(mode, out MacroRuntimeState? macroRuntimeState) || macroRuntimeState == null)
		{
			return;
		}
		try
		{
			StopRuntimeTimers(macroRuntimeState);
			ReleaseHeldOutput(macroRuntimeState);
		}
		finally
		{
			macroRuntimeState.PendingTrigger = null;
			macroRuntimeState.EditReady = false;
			macroRuntimeState.EditReleased = false;
			macroRuntimeState.DoubleEditPhase = DoubleEditStage.Idle;
			macroRuntimeState.ResetStage = ResetBuildingStage.None;
			macroRuntimeState.HeldOutput = null;
		}
	}

	private void OnGlobalInputChanged(TriggerBind bind, bool isDown)
	{
		RunOnUiThread(() =>
		{
			try
			{
				UpdateDashboardInputIndicator(bind, isDown);
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Dashboard input indicator");
			}
			HandleGlobalInputChanged(bind, isDown);
		});
	}

	private void HandleGlobalInputChanged(TriggerBind bind, bool isDown)
	{
		HandleInputChanged(bind, isDown);
		TriggerKind kind = bind.Kind;
		bool flag = (uint)(kind - 2) <= 1u;
		if (!flag || !isDown || !_heldInputs.Contains(bind))
		{
			return;
		}
		int num = (from mode in _activeModes
			where IsTriggerForMode(mode, bind)
			select ModeDelay(mode)).DefaultIfEmpty(0).Max();
		if (!_wheelReleaseTimers.TryGetValue(bind, out Timer? timer) || timer == null)
		{
			timer = new Timer();
			timer.Tick += delegate
			{
				try
				{
					timer.Stop();
					_wheelReleaseTimers.Remove(bind);
					timer.Dispose();
					HandleInputChanged(bind, isDown: false);
				}
				catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
				{
					Program.RecordRecoverableException(exception, "Wheel release timer");
				}
			};
			_wheelReleaseTimers[bind] = timer;
		}
		timer.Stop();
		timer.Interval = Math.Max(50, num + 50);
		timer.Start();
	}

	private void StopWheelReleaseTimers()
	{
		foreach (Timer value in _wheelReleaseTimers.Values)
		{
			value.Stop();
			value.Dispose();
		}
		_wheelReleaseTimers.Clear();
	}

	private void OnGamepadInputChanged(TriggerBind bind, bool isDown)
	{
		RunOnUiThread(() =>
		{
			try
			{
				UpdateDashboardInputIndicator(bind, isDown);
			}
			catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception, "Dashboard input indicator");
			}
			HandleInputChanged(bind, isDown);
		});
	}

	private void UpdateDashboardInputIndicator(TriggerBind bind, bool isDown)
	{
		if (bind.Kind == TriggerKind.Gamepad)
		{
			return;
		}
		if (bind.Kind == TriggerKind.MouseWheelUp || bind.Kind == TriggerKind.MouseWheelDown)
		{
			SetDashboardKeycapState(_mouseWheelKeycap, isDown);
			if (isDown)
			{
				_dashboardWheelTimer.Stop();
				_dashboardWheelTimer.Start();
			}
			return;
		}

		if (_keyboardKeycaps.TryGetValue(bind.Key, out RoundedButton? keyboardKey))
		{
			SetDashboardKeycapState(keyboardKey, isDown);
		}
		if (_mouseKeycaps.ContainsKey(bind.Key)) UpdateDashboardMouseButtonIndicator(bind.Key, isDown);
	}

	private void UpdateDashboardMouseButtonIndicator(Keys mouseButton, bool isDown)
	{
		if (!_mouseKeycaps.TryGetValue(mouseButton, out RoundedButton? keycap))
		{
			return;
		}

		if (isDown)
		{
			_dashboardMouseButtonsDown.Add(mouseButton);
			if (_dashboardMouseReleaseTimers.TryGetValue(mouseButton, out Timer? pending)) pending.Stop();
			SetDashboardKeycapState(keycap, isDown: true);
			return;
		}

		_dashboardMouseButtonsDown.Remove(mouseButton);
		if (!_dashboardMouseReleaseTimers.TryGetValue(mouseButton, out Timer? timer))
		{
			timer = new Timer { Interval = 140 };
			timer.Tick += delegate
			{
				try
				{
					timer.Stop();
					if (!_dashboardMouseButtonsDown.Contains(mouseButton)) SetDashboardKeycapState(keycap, isDown: false);
				}
				catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
				{
					Program.RecordRecoverableException(exception, "Dashboard mouse indicator");
				}
			};
			_dashboardMouseReleaseTimers[mouseButton] = timer;
		}
		timer.Stop();
		timer.Start();
	}

	private void SetDashboardKeycapState(RoundedButton? key, bool isDown)
	{
		if (key == null || key.IsDisposed)
		{
			return;
		}
		bool mouseKey = _mouseKeycaps.Values.Contains(key);
		key.FillColor = isDown ? Palette.Green : mouseKey ? Palette.Card : Palette.CardAlt;
		key.TextColor = isDown ? Color.FromArgb(5, 20, 8) : Palette.Muted;
		key.Invalidate();
	}

	private void RunOnUiThread(Action action)
	{
		try
		{
			if (IsDisposed || Disposing || !IsHandleCreated)
			{
				return;
			}
			// Low-level keyboard/mouse hooks deliver events on the UI thread.
			// Always defer the macro work to the next message-loop turn so the
			// native hook callback returns immediately and can never re-enter
			// itself, block Windows' hook timeout, or open a dialog inside a
			// native callback. BeginInvoke preserves the input event order.
			BeginInvoke(new Action(() => ExecuteUiCallbackSafely(action)));
		}
		catch (Exception exception) when (exception is InvalidOperationException or ObjectDisposedException or InvalidAsynchronousStateException)
		{
			// The form can begin closing while an input event is being queued.
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Queueing input callback on UI thread");
		}
	}

	private static void ExecuteUiCallbackSafely(Action action)
	{
		try
		{
			action();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// An input callback must never take down the UI loop.
			Program.RecordRecoverableException(exception, "Input/UI callback");
		}
	}

	private void HandleInputChanged(TriggerBind bind, bool isDown)
	{
		// Low-level hooks can deliver a press/release while a timer is stopping or
		// while the form is closing. Never let one malformed/racing event terminate
		// the process; record it and leave the affected macro in a safe state.
		try
		{
			HandleInputChangedCore(bind, isDown);
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, "Input event (" + bind.DisplayName + ")");
			try { StopMacro(); }
			catch (Exception stopException) when (stopException is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(stopException, "Emergency macro stop after input error");
			}
		}
	}

	private void HandleInputChangedCore(TriggerBind bind, bool isDown)
	{
		if (isDown)
		{
			if (!_heldInputs.Add(bind) || _isCapturingBind)
			{
				return;
			}
			if (!IsMouseButtonOutput(_quickStopBind) && bind == ToTriggerBind(_quickStopBind))
			{
				ActivateQuickStop();
			}
			else
			{
				if (!_isActive)
				{
					return;
				}
				{
					// Snapshot the active set: a hook/timer callback must never see a
					// collection that changes while the loop is running.
					foreach (MacroMode activeMode in _activeModes.ToList())
					{
						MacroRuntimeState macroRuntimeState = _runtime[activeMode];
						if (!macroRuntimeState.PendingTrigger.HasValue && IsTriggerForMode(activeMode, bind))
						{
							macroRuntimeState.PendingTrigger = bind;
							macroRuntimeState.EditReady = false;
							macroRuntimeState.EditReleased = false;
							if (activeMode == MacroMode.DoubleEdit)
							{
								macroRuntimeState.DoubleEditPhase = DoubleEditStage.Idle;
							}
							if (activeMode == MacroMode.ResetBuilding)
							{
								macroRuntimeState.ResetStage = ResetBuildingStage.EditPulse;
								SendOutput(_resetBuildingEditBind, keyDown: true);
								macroRuntimeState.HeldOutput = _resetBuildingEditBind;
								macroRuntimeState.PulseTimer.Stop();
								macroRuntimeState.PulseTimer.Interval = 18;
								macroRuntimeState.PulseTimer.Start();
							}
							else
							{
								macroRuntimeState.DelayTimer.Interval = Math.Max(1, ModeDelay(activeMode));
								macroRuntimeState.DelayTimer.Start();
							}
						}
					}
					return;
				}
			}
			return;
		}
		_heldInputs.Remove(bind);
		if (_isCapturingBind)
		{
			return;
		}
		foreach (MacroMode item in _activeModes.ToList())
		{
			MacroRuntimeState macroRuntimeState2 = _runtime[item];
			if (!macroRuntimeState2.PendingTrigger.HasValue || macroRuntimeState2.PendingTrigger.Value != bind)
			{
				continue;
			}
			switch (item)
			{
			case MacroMode.Drag:
			case MacroMode.Pickup:
				macroRuntimeState2.DelayTimer.Stop();
				if (item == MacroMode.Pickup)
				{
					macroRuntimeState2.RepeatTimer.Stop();
					macroRuntimeState2.PulseTimer.Stop();
				}
				ReleaseHeldOutput(macroRuntimeState2);
				macroRuntimeState2.PendingTrigger = null;
				break;
			case MacroMode.DoubleEdit:
				macroRuntimeState2.DelayTimer.Stop();
				macroRuntimeState2.RepeatTimer.Stop();
				macroRuntimeState2.PulseTimer.Stop();
				ReleaseHeldOutput(macroRuntimeState2);
				macroRuntimeState2.PendingTrigger = null;
				macroRuntimeState2.DoubleEditPhase = DoubleEditStage.Idle;
				break;
			case MacroMode.AutoPlace:
				// A quick tap shorter than the reaction delay still sends one Place
				// when the delay finishes. Once the held repeat is running, releasing
				// the building key stops the repeat immediately.
				if (macroRuntimeState2.RepeatTimer.Enabled || macroRuntimeState2.PulseTimer.Enabled || macroRuntimeState2.HeldOutput.HasValue)
				{
					macroRuntimeState2.RepeatTimer.Stop();
					macroRuntimeState2.PulseTimer.Stop();
					ReleaseHeldOutput(macroRuntimeState2);
					macroRuntimeState2.PendingTrigger = null;
				}
				break;
			case MacroMode.PickaxeEdit:
			case MacroMode.ShotgunEdit:
			case MacroMode.SprintEdit:
				if (macroRuntimeState2.EditReady)
				{
					macroRuntimeState2.DelayTimer.Stop();
					PulseOutput(item, EditOutput(item));
					macroRuntimeState2.PendingTrigger = null;
				}
				else
				{
					macroRuntimeState2.EditReleased = true;
				}
				break;
			}
		}
	}

	private bool IsTriggerForMode(MacroMode mode, TriggerBind bind)
	{
		return mode switch
		{
			MacroMode.Drag => bind == _dragTrigger, 
			MacroMode.Pickup => _pickupTrigger == bind, 
			MacroMode.PickaxeEdit => bind == _pickaxeEditTrigger, 
			MacroMode.ShotgunEdit => bind == _shotgunEditTrigger, 
			MacroMode.SprintEdit => bind == _sprintEditTrigger, 
			MacroMode.AutoPlace => _buildingKeys.Contains(bind), 
			MacroMode.DoubleEdit => bind == _doubleEditTrigger, 
			MacroMode.ResetBuilding => bind == _resetBuildingTrigger, 
			_ => false, 
		};
	}

	private OutputBind? HoldOutput(MacroMode mode)
	{
		switch (mode)
		{
		case MacroMode.Drag:
			return _dragAction;
		case MacroMode.Pickup:
			if (_pickupAction.HasValue)
			{
				return _pickupAction.Value;
			}
			break;
		}
		return null;
	}

	private OutputBind EditOutput(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.PickaxeEdit => _pickaxeAction, 
			MacroMode.ShotgunEdit => _shotgunAction, 
			MacroMode.SprintEdit => _sprintAction, 
			_ => OutputBind.Keyboard(Keys.None), 
		};
	}

	private void RunTimerTickSafely(MacroMode mode, string timerName, Action tick)
	{
		try
		{
			tick();
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			// A faulty timer tick must stop only its macro, never crash the app.
			Program.RecordRecoverableException(exception, "Macro timer (" + timerName + ", " + ModeTitle(mode) + ")");
			try
			{
				StopMode(mode);
			}
			catch (Exception exception2) when (exception2 is not OutOfMemoryException and not StackOverflowException)
			{
				Program.RecordRecoverableException(exception2, "Stopping macro after timer error");
			}
		}
	}

	private bool IsTriggerHeld(TriggerBind bind)
	{
		if (!_heldInputs.Contains(bind))
		{
			return false;
		}
		if (bind.Kind == TriggerKind.Keyboard && bind.Key != Keys.None && (Native.GetAsyncKeyState((int)bind.Key) & 0x8000) == 0)
		{
			// The release event can be lost when the game or hook swallows it.
			// Drop the stale press so hold-to-repeat cannot run forever.
			_heldInputs.Remove(bind);
			return false;
		}
		return true;
	}

	private void DelayTimerTick(MacroMode mode)
	{
		MacroRuntimeState macroRuntimeState = _runtime[mode];
		macroRuntimeState.DelayTimer.Stop();
		if (!_activeModes.Contains(mode) || !macroRuntimeState.PendingTrigger.HasValue)
		{
			return;
		}
		switch (mode)
		{
		case MacroMode.Drag:
			if (IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				OutputBind? outputBind = HoldOutput(mode);
				if (outputBind.HasValue)
				{
					OutputBind valueOrDefault = outputBind.GetValueOrDefault();
					SendOutput(valueOrDefault, keyDown: true);
					macroRuntimeState.HeldOutput = valueOrDefault;
					break;
				}
			}
			macroRuntimeState.PendingTrigger = null;
			break;
		case MacroMode.Pickup:
			if (IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				OutputBind? outputBind = HoldOutput(mode);
				if (outputBind.HasValue)
				{
					OutputBind valueOrDefault2 = outputBind.GetValueOrDefault();
					SendOutput(valueOrDefault2, keyDown: true);
					macroRuntimeState.HeldOutput = valueOrDefault2;
					macroRuntimeState.PulseTimer.Interval = 18;
					macroRuntimeState.PulseTimer.Start();
					break;
				}
			}
			macroRuntimeState.PendingTrigger = null;
			break;
		case MacroMode.DoubleEdit:
			if (!IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				macroRuntimeState.PendingTrigger = null;
				macroRuntimeState.DoubleEditPhase = DoubleEditStage.Idle;
			}
			else if (macroRuntimeState.DoubleEditPhase == DoubleEditStage.Idle)
			{
				StartDoubleEditPulse(macroRuntimeState, _doubleEditKey1, DoubleEditStage.Key1Pulse);
			}
			else if (macroRuntimeState.DoubleEditPhase == DoubleEditStage.WaitingForKey2)
			{
				StartDoubleEditPulse(macroRuntimeState, _doubleEditKey2, DoubleEditStage.Key2Pulse);
			}
			break;
		case MacroMode.ResetBuilding:
			if (macroRuntimeState.ResetStage == ResetBuildingStage.WaitingForReset)
			{
				SendOutput(_resetBuildingBind, keyDown: true);
				macroRuntimeState.HeldOutput = _resetBuildingBind;
				macroRuntimeState.ResetStage = ResetBuildingStage.ResetPulse;
				macroRuntimeState.PulseTimer.Stop();
				macroRuntimeState.PulseTimer.Interval = 18;
				macroRuntimeState.PulseTimer.Start();
			}
			else
			{
				macroRuntimeState.PendingTrigger = null;
			}
			break;
		case MacroMode.PickaxeEdit:
		case MacroMode.ShotgunEdit:
		case MacroMode.SprintEdit:
			if (macroRuntimeState.EditReleased)
			{
				PulseOutput(mode, EditOutput(mode));
				macroRuntimeState.PendingTrigger = null;
			}
			else
			{
				macroRuntimeState.EditReady = true;
			}
			break;
		case MacroMode.AutoPlace:
			// First Place after the building key goes down. PendingTrigger stays set
			// while the key is held so the pulse tick can chain another Place.
			macroRuntimeState.PulseTimer.Interval = 18;
			PulseOutput(mode, _placeBind);
			break;
		case MacroMode.AboutUs:
		case MacroMode.Settings:
			break;
		}
	}

	private void StartDoubleEditPulse(MacroRuntimeState state, OutputBind output, DoubleEditStage phase)
	{
		// Keep zero-delay taps back-to-back, but hold each input long enough for the game to register it.
		if (!_activeModes.Contains(MacroMode.DoubleEdit) || !state.PendingTrigger.HasValue || !IsTriggerHeld(state.PendingTrigger.Value))
		{
			state.PendingTrigger = null;
			state.DoubleEditPhase = DoubleEditStage.Idle;
			return;
		}
		ReleaseHeldOutput(state);
		state.DoubleEditPhase = phase;
		SendOutput(output, keyDown: true);
		state.HeldOutput = output;
		int delay = ModeDelay(MacroMode.DoubleEdit);
		state.PulseTimer.Interval = Math.Max(DoubleEditMinimumPulseMs, delay);
		state.PulseTimer.Start();
	}

	private void CompleteDoubleEditPulse(MacroRuntimeState state)
	{
		ReleaseHeldOutput(state);
		if (!_activeModes.Contains(MacroMode.DoubleEdit) || !state.PendingTrigger.HasValue || !IsTriggerHeld(state.PendingTrigger.Value))
		{
			state.DelayTimer.Stop();
			state.RepeatTimer.Stop();
			state.DoubleEditPhase = DoubleEditStage.Idle;
			state.PendingTrigger = null;
			return;
		}
		int delay = ModeDelay(MacroMode.DoubleEdit);
		switch (state.DoubleEditPhase)
		{
		case DoubleEditStage.Key1Pulse:
			state.DoubleEditPhase = DoubleEditStage.WaitingForKey2;
			if (delay > 0)
			{
				state.DelayTimer.Interval = delay;
				state.DelayTimer.Start();
			}
			else
			{
				StartDoubleEditPulse(state, _doubleEditKey2, DoubleEditStage.Key2Pulse);
			}
			break;
		case DoubleEditStage.Key2Pulse:
			state.DoubleEditPhase = DoubleEditStage.WaitingForRepeat;
			state.RepeatTimer.Interval = Math.Max(DoubleEditMinimumRepeatMs, delay);
			state.RepeatTimer.Start();
			break;
		}
	}

	private void PulseOutput(MacroMode mode, OutputBind output)
	{
		MacroRuntimeState macroRuntimeState = _runtime[mode];
		ReleaseHeldOutput(macroRuntimeState);
		SendOutput(output, keyDown: true);
		macroRuntimeState.HeldOutput = output;
		macroRuntimeState.PulseTimer.Stop();
		macroRuntimeState.PulseTimer.Start();
	}

	private void PulseTimerTick(MacroMode mode)
	{
		MacroRuntimeState macroRuntimeState = _runtime[mode];
		macroRuntimeState.PulseTimer.Stop();
		ReleaseHeldOutput(macroRuntimeState);
		switch (mode)
		{
		case MacroMode.Pickup:
			if (_activeModes.Contains(mode) && macroRuntimeState.PendingTrigger.HasValue && IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				macroRuntimeState.RepeatTimer.Interval = Math.Max(PickupMinimumRepeatDelayMs, ModeDelay(MacroMode.Pickup) - 18);
				macroRuntimeState.RepeatTimer.Start();
			}
			else
			{
				macroRuntimeState.RepeatTimer.Stop();
				macroRuntimeState.PendingTrigger = null;
			}
			break;
		case MacroMode.ResetBuilding:
			if (_activeModes.Contains(mode) && macroRuntimeState.ResetStage == ResetBuildingStage.EditPulse)
			{
				macroRuntimeState.ResetStage = ResetBuildingStage.WaitingForReset;
				macroRuntimeState.DelayTimer.Interval = Math.Max(1, ModeDelay(MacroMode.ResetBuilding));
				macroRuntimeState.DelayTimer.Start();
			}
			else if (_activeModes.Contains(mode) && macroRuntimeState.ResetStage == ResetBuildingStage.ResetPulse)
			{
				macroRuntimeState.ResetStage = ResetBuildingStage.None;
				macroRuntimeState.PendingTrigger = null;
			}
			else if (!_activeModes.Contains(mode))
			{
				macroRuntimeState.ResetStage = ResetBuildingStage.None;
				macroRuntimeState.PendingTrigger = null;
			}
			break;
		case MacroMode.AutoPlace:
			if (_activeModes.Contains(mode) && macroRuntimeState.PendingTrigger.HasValue && IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				// Building key is still held: keep placing until it is released.
				macroRuntimeState.RepeatTimer.Interval = Math.Max(AutoPlaceMinimumRepeatDelayMs, ModeDelay(MacroMode.AutoPlace) - 18);
				macroRuntimeState.RepeatTimer.Start();
			}
			else
			{
				macroRuntimeState.RepeatTimer.Stop();
				macroRuntimeState.PendingTrigger = null;
			}
			break;
		case MacroMode.DoubleEdit:
			CompleteDoubleEditPulse(macroRuntimeState);
			break;
		}
	}

	private void RepeatTimerTick(MacroMode mode)
	{
		switch (mode)
		{
		case MacroMode.DoubleEdit:
		{
			MacroRuntimeState macroRuntimeState2 = _runtime[mode];
			if (!_activeModes.Contains(mode) || !macroRuntimeState2.PendingTrigger.HasValue || !IsTriggerHeld(macroRuntimeState2.PendingTrigger.Value) || macroRuntimeState2.DoubleEditPhase != DoubleEditStage.WaitingForRepeat)
			{
				macroRuntimeState2.RepeatTimer.Stop();
				macroRuntimeState2.PendingTrigger = null;
				macroRuntimeState2.DoubleEditPhase = DoubleEditStage.Idle;
			}
			else
			{
				macroRuntimeState2.RepeatTimer.Stop();
				macroRuntimeState2.DoubleEditPhase = DoubleEditStage.Idle;
				StartDoubleEditPulse(macroRuntimeState2, _doubleEditKey1, DoubleEditStage.Key1Pulse);
			}
			break;
		}
		case MacroMode.AutoPlace:
		{
			MacroRuntimeState macroRuntimeState = _runtime[mode];
			macroRuntimeState.RepeatTimer.Stop();
			if (_activeModes.Contains(mode) && macroRuntimeState.PendingTrigger.HasValue && IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				macroRuntimeState.PulseTimer.Interval = 18;
				PulseOutput(mode, _placeBind);
			}
			else
			{
				macroRuntimeState.PendingTrigger = null;
			}
			break;
		}
		case MacroMode.Pickup:
		{
			MacroRuntimeState macroRuntimeState = _runtime[mode];
			macroRuntimeState.RepeatTimer.Stop();
			if (_activeModes.Contains(mode) && macroRuntimeState.PendingTrigger.HasValue && IsTriggerHeld(macroRuntimeState.PendingTrigger.Value))
			{
				OutputBind? outputBind = HoldOutput(mode);
				if (outputBind.HasValue)
				{
					OutputBind valueOrDefault = outputBind.GetValueOrDefault();
					ReleaseHeldOutput(macroRuntimeState);
					SendOutput(valueOrDefault, keyDown: true);
					macroRuntimeState.HeldOutput = valueOrDefault;
					macroRuntimeState.PulseTimer.Stop();
					macroRuntimeState.PulseTimer.Interval = 18;
					macroRuntimeState.PulseTimer.Start();
					break;
				}
			}
			macroRuntimeState.PendingTrigger = null;
			break;
		}
		}
	}

	private void SetStatus()
	{
		if (IsDisposed || Disposing)
		{
			return;
		}
		_isActive = _activeModes.Count > 0;
		if (!_isActive && _macroActiveToast != null && _macroActiveToast.Visible)
		{
			_macroActiveToast.HideActive();
		}
		bool canEditSettings = HasSettingsAccess && !_isActive;
		bool canUseResetBuilding = HasResetBuildingAccess;
		bool canUseTweaks = HasTweaksAccess;
		if (!canUseTweaks && _pages.TryGetValue(MacroMode.Tools, out Panel? tweaksPage) && tweaksPage.Visible)
		{
			ShowPage(MacroMode.Dashboard);
		}
		_activeMode = (_isActive ? new MacroMode?(_activeModes.First()) : ((MacroMode?)null));
		_headerStatus.SetTier(_licenseTier);
		_sidebarDot.DotColor = (_isActive ? Palette.Green : GetTierColor(_licenseTier));
		_sidebarDot.Pulse = _isActive;
		_sidebarStatus.Text = (_isActive ? "Active" : "Ready");
		_sidebarDetail.Text = ((_activeModes.Count > 1) ? $"{_activeModes.Count} macros active" : (_activeMode.HasValue ? ModeTitle(_activeMode.Value) : ("Profile: " + _activeProfile)));
		foreach (KeyValuePair<MacroMode, Label> pageStatus in _pageStatuses)
		{
			bool flag = _activeModes.Contains(pageStatus.Key);
			pageStatus.Value.Text = (flag ? "Active" : "Ready");
			pageStatus.Value.ForeColor = (flag ? Palette.Green : Palette.White);
		}
		foreach (KeyValuePair<MacroMode, RoundedButton> startButton in _startButtons)
		{
			bool flag2 = _activeModes.Contains(startButton.Key);
			bool modeAvailable = (startButton.Key != MacroMode.ResetBuilding || canUseResetBuilding)
				&& (startButton.Key != MacroMode.DoubleEdit || HasDoubleEditAccess);
			startButton.Value.Text = (!modeAvailable && !flag2) ? "RANK REQUIRED" : (flag2 ? "STOP MACRO" : "START MACRO");
			startButton.Value.Enabled = modeAvailable || flag2;
			startButton.Value.FillColor = (flag2 ? Palette.GreenHover : Palette.Green);
			startButton.Value.AccessibleDescription = modeAvailable
				? "Start or stop " + ModeTitle(startButton.Key) + "."
				: "Requires an active VIP, Booster, Owner, or Dev rank.";
			startButton.Value.Invalidate();
		}
		foreach (KeyValuePair<MacroMode, RoundedButton> dashboardToggle in _dashboardToggles)
		{
			bool active = _activeModes.Contains(dashboardToggle.Key);
			bool available = (dashboardToggle.Key != MacroMode.ResetBuilding || canUseResetBuilding)
				&& (dashboardToggle.Key != MacroMode.DoubleEdit || HasDoubleEditAccess);
			dashboardToggle.Value.Text = active ? "STOP" : available ? "START" : "LOCKED";
			dashboardToggle.Value.Enabled = active || available;
			dashboardToggle.Value.FillColor = active ? Palette.GreenHover : Palette.Green;
			dashboardToggle.Value.Invalidate();
		}
		if (_startSelectedButton != null)
		{
			_startSelectedButton.Text = (_isActive ? "STOP ALL" : "START ALL");
			_startSelectedButton.Enabled = true;
			_startSelectedButton.FillColor = (_isActive ? Palette.GreenHover : Palette.Green);
			_startSelectedButton.Invalidate();
		}
		foreach (KeyValuePair<MacroMode, RoundedButton> navButton in _navButtons)
		{
			bool modeAvailable = (navButton.Key != MacroMode.ResetBuilding || canUseResetBuilding)
				&& (navButton.Key != MacroMode.DoubleEdit || HasDoubleEditAccess);
			navButton.Value.SelectionEnabled = !_isActive && modeAvailable;
			navButton.Value.Enabled = modeAvailable;
			if (navButton.Key == MacroMode.ResetBuilding)
			{
				navButton.Value.NavigationGlyph = "08";
				navButton.Value.NavigationLocked = !canUseResetBuilding;
				navButton.Value.AccessibleDescription = canUseResetBuilding
					? "Open Reset Building."
					: "Locked. An active VIP, Booster, Owner, or Dev rank is required.";
				_toolTip.SetToolTip(navButton.Value, navButton.Value.AccessibleDescription);
			}
			else if (navButton.Key == MacroMode.DoubleEdit)
			{
				navButton.Value.NavigationLocked = !HasDoubleEditAccess;
				navButton.Value.AccessibleDescription = HasDoubleEditAccess
					? "Open Double Edit."
					: "Double Edit is locked. Booster, Owner, Dev, Beta Tester, Sr Mod, or Admin is required.";
				_toolTip.SetToolTip(navButton.Value, navButton.Value.AccessibleDescription);
			}
			else if (navButton.Key == MacroMode.Settings)
			{
				navButton.Value.NavigationGlyph = "⚙";
				navButton.Value.NavigationLocked = !HasSettingsAccess;
				navButton.Value.AccessibleDescription = HasSettingsAccess
					? "Open Settings."
					: "Settings are locked. Booster, Owner, or Dev unlocks settings; Discord role changes sync automatically.";
				_toolTip.SetToolTip(navButton.Value, navButton.Value.AccessibleDescription);
			}
		}
		if (_toolsTab != null)
		{
			_toolsTab.NavigationLocked = !canUseTweaks;
			_toolsTab.Enabled = canUseTweaks;
			_toolsTab.AccessibleDescription = canUseTweaks
				? "Open Tweaks."
				: "Tweaks are locked. Booster, Owner, or Dev is required.";
			_toolTip.SetToolTip(_toolsTab, _toolsTab.AccessibleDescription);
			_toolsTab.Invalidate();
		}
		foreach (Control bindingControl in _bindingControls)
		{
			bool vipResetControl = _licenseTier == LicenseTier.Vip
				&& _pages.TryGetValue(MacroMode.ResetBuilding, out Panel? resetPage)
				&& IsWithinControl(bindingControl, resetPage);
			bool freeMacroControl = bindingControl == _quickStopButton || _pages.Any(page =>
				page.Key is not MacroMode.ResetBuilding and not MacroMode.Settings and not MacroMode.AboutUs
				&& IsWithinControl(bindingControl, page.Value));
			bindingControl.Enabled = canEditSettings || (!_isActive && (vipResetControl || freeMacroControl));
		}
		foreach (KeyValuePair<MacroMode, NumericUpDown> delayInput in _delayInputs)
		{
			bool freeMacroDelay = delayInput.Key != MacroMode.ResetBuilding;
			delayInput.Value.Enabled = canEditSettings || (!_isActive && (freeMacroDelay || (_licenseTier == LicenseTier.Vip && delayInput.Key == MacroMode.ResetBuilding)));
		}
		foreach (Control settingControl in _licensedSettingsControls)
		{
			settingControl.Enabled = canEditSettings;
		}
		if (_startMinimizedCheck != null)
		{
			_startMinimizedCheck.Enabled = canEditSettings && _startWithWindows;
		}
		if (_profileCombo != null)
		{
			_profileCombo.Enabled = canEditSettings;
		}
		if (_profileActionsButton != null)
		{
			_profileActionsButton.Enabled = canEditSettings;
		}
		foreach (ToolStripMenuItem profileActionItem in _profileActionItems)
		{
			profileActionItem.Enabled = canEditSettings;
		}
		if (_resetDefaultsButton != null)
		{
			_resetDefaultsButton.Enabled = canEditSettings;
		}
		if (_restoreBackupButton != null)
		{
			_restoreBackupButton.Enabled = canEditSettings && File.Exists(_profilesBackupPath);
		}
		if (!canUseResetBuilding && _selectedModes.Remove(MacroMode.ResetBuilding) && _navButtons.TryGetValue(MacroMode.ResetBuilding, out RoundedButton? resetNav))
		{
			resetNav.MacroSelected = false;
		}
		UpdateSettingsLockState();
		RefreshLicenseControls();
		UpdateTrayStatus();
	}

	private static string ModeTitle(MacroMode mode)
	{
		return mode switch
		{
			MacroMode.Drag => "Drag Macro", 
			MacroMode.Pickup => "Pickup Macro", 
			MacroMode.PickaxeEdit => "Pickaxe Edit", 
			MacroMode.ShotgunEdit => "Shotgun Edit", 
			MacroMode.SprintEdit => "Sprint Edit", 
			MacroMode.AutoPlace => "Auto Place", 
			MacroMode.DoubleEdit => "Double Edit", 
			MacroMode.ResetBuilding => "Reset Building", 
			MacroMode.Dashboard => "Macro Dashboard",
			MacroMode.AboutUs => "About Us", 
			MacroMode.Settings => "Settings", 
			MacroMode.Tools => "Tools",
			_ => "Macro", 
		};
	}

	private void ShowPage(MacroMode mode)
	{
		if (mode == MacroMode.Tools && !HasTweaksAccess)
		{
			ShowTweaksRankRequired();
			return;
		}
		if (mode == MacroMode.ResetBuilding && !HasResetBuildingAccess)
		{
			ShowRankRequired();
			return;
		}
		if (mode == MacroMode.DoubleEdit && !HasDoubleEditAccess)
		{
			ShowRankRequired();
			return;
		}
		if (!_pages.TryGetValue(mode, out Panel value))
		{
			return;
		}
		foreach (KeyValuePair<MacroMode, Panel> page in _pages)
		{
			page.Value.Visible = false;
			page.Value.Dock = DockStyle.Fill;
		}
		value.Visible = true;
		value.BringToFront();
		foreach (KeyValuePair<MacroMode, RoundedButton> navButton in _navButtons)
		{
			bool flag = navButton.Key == mode;
			navButton.Value.Selected = flag;
			navButton.Value.FillColor = (flag ? Palette.CardAlt : Palette.Sidebar);
			navButton.Value.HoverColor = (flag ? Palette.GreenHover : Palette.CardAlt);
			navButton.Value.Invalidate();
		}
		SetBottomTabState(_dashboardTab, mode == MacroMode.Dashboard);
		SetBottomTabState(_editTab, mode is MacroMode.DoubleEdit or MacroMode.PickaxeEdit or MacroMode.ShotgunEdit or MacroMode.SprintEdit);
		SetBottomTabState(_buildTab, mode is MacroMode.AutoPlace or MacroMode.ResetBuilding);
		SetBottomTabState(_toolsTab, mode == MacroMode.Tools);
		SetBottomTabState(_settingsTab, mode == MacroMode.Settings);
		SetBottomTabState(_aboutTab, mode == MacroMode.AboutUs);
		if (_telemetryTimer != null)
		{
			if (mode == MacroMode.Tools)
			{
				if (!_telemetryTimer.Enabled)
				{
					_telemetryTimer.Start();
				}
				UpdateTelemetry(null, EventArgs.Empty);
			}
			else if (_telemetryTimer.Enabled)
			{
				_telemetryTimer.Stop();
			}
		}
	}

	private static void SetBottomTabState(RoundedButton? button, bool selected)
	{
		if (button == null) return;
		button.Selected = selected;
		button.FillColor = selected ? Palette.CardAlt : Palette.Sidebar;
		button.HoverColor = selected ? Palette.GreenHover : Palette.CardAlt;
		button.Invalidate();
	}

	private static int _sendInputFailureReported;

	private static void SendNativeInput(ref Native.INPUT input, string source)
	{
		try
		{
			if (Native.SendInput(1u, ref input, Marshal.SizeOf<Native.INPUT>()) == 0)
			{
				if (System.Threading.Interlocked.Exchange(ref _sendInputFailureReported, 1) == 0)
				{
					Program.RecordRecoverableException(
						new InvalidOperationException("Windows rejected a synthetic input event (Win32 error " + Marshal.GetLastWin32Error() + "). If the game runs as administrator, run Szendo Macro as administrator too."),
						source);
				}
			}
		}
		catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
		{
			Program.RecordRecoverableException(exception, source);
		}
	}

	private static void SendOutput(OutputBind output, bool keyDown)
	{
		if (output.Kind == OutputKind.Keyboard)
		{
			SendKeyboard(output.Key, keyDown);
			return;
		}
		OutputKind kind = output.Kind;
		if ((uint)(kind - 6) <= 1u)
		{
			if (keyDown)
			{
				Native.INPUT inputs = new Native.INPUT
				{
					type = 0u,
					U = new Native.InputUnion
					{
						mi = new Native.MOUSEINPUT
						{
							dwFlags = 2048u,
							mouseData = ((output.Kind == OutputKind.MouseWheelUp) ? 120u : 4294967176u),
							dwExtraInfo = Native.InjectedSignature
						}
					}
				};
				SendNativeInput(ref inputs, "Sending mouse wheel output");
			}
			return;
		}
		uint num;
		switch (output.Kind)
		{
		case OutputKind.MouseLeft:
			num = (keyDown ? 2u : 4u);
			break;
		case OutputKind.MouseRight:
			num = (keyDown ? 8u : 16u);
			break;
		case OutputKind.MouseMiddle:
			num = (keyDown ? 32u : 64u);
			break;
		case OutputKind.MouseX1:
		case OutputKind.MouseX2:
			num = (keyDown ? 128u : 256u);
			break;
		default:
			num = 0u;
			break;
		}
		uint dwFlags = num;
		uint mouseData = output.Kind switch
		{
			OutputKind.MouseX1 => 1u, 
			OutputKind.MouseX2 => 2u, 
			_ => 0u, 
		};
		Native.INPUT inputs2 = new Native.INPUT
		{
			type = 0u,
			U = new Native.InputUnion
			{
				mi = new Native.MOUSEINPUT
				{
					dwFlags = dwFlags,
					mouseData = mouseData,
					dwExtraInfo = Native.InjectedSignature
				}
			}
		};
		SendNativeInput(ref inputs2, "Sending mouse output");
	}

	private static void SendKeyboard(Keys key, bool keyDown)
	{
		if (key == Keys.None)
		{
			return;
		}
		uint num = ((!keyDown) ? 2u : 0u);
		bool flag;
		switch (key)
		{
		case Keys.Prior:
		case Keys.Next:
		case Keys.End:
		case Keys.Home:
		case Keys.Left:
		case Keys.Up:
		case Keys.Right:
		case Keys.Down:
		case Keys.Insert:
		case Keys.Delete:
		case Keys.Divide:
		case Keys.NumLock:
		case Keys.RControlKey:
		case Keys.RMenu:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			num |= 1;
		}
		Native.INPUT inputs = new Native.INPUT
		{
			type = 1u,
			U = new Native.InputUnion
			{
				ki = new Native.KEYBDINPUT
				{
					wVk = (ushort)key,
					wScan = 0,
					dwFlags = num,
					time = 0u,
					dwExtraInfo = Native.InjectedSignature
				}
			}
		};
		SendNativeInput(ref inputs, "Sending keyboard output");
	}
}

