using System.Windows.Forms;

namespace SzendoMacroUI;

internal enum DoubleEditStage
{
	Idle,
	Key1Pulse,
	WaitingForKey2,
	Key2Pulse,
	WaitingForRepeat
}

internal sealed class MacroRuntimeState
{
	public MacroMode Mode { get; }

	public Timer DelayTimer { get; } = new Timer();

	public Timer PulseTimer { get; } = new Timer
	{
		Interval = 18
	};

	public Timer RepeatTimer { get; } = new Timer();

	public TriggerBind? PendingTrigger { get; set; }

	public bool EditReady { get; set; }

	public bool EditReleased { get; set; }

	public DoubleEditStage DoubleEditPhase { get; set; }

	public ResetBuildingStage ResetStage { get; set; }

	public OutputBind? HeldOutput { get; set; }

	public MacroRuntimeState(MacroMode mode)
	{
		Mode = mode;
	}

	public void Reset()
	{
		DelayTimer.Stop();
		PulseTimer.Stop();
		RepeatTimer.Stop();
		PendingTrigger = null;
		EditReady = false;
		EditReleased = false;
		DoubleEditPhase = DoubleEditStage.Idle;
		ResetStage = ResetBuildingStage.None;
		HeldOutput = null;
	}
}
