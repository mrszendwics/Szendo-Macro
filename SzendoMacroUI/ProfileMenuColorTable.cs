using System.Drawing;
using System.Windows.Forms;

namespace SzendoMacroUI;

internal sealed class ProfileMenuColorTable : ProfessionalColorTable
{
	public override Color ToolStripDropDownBackground => Palette.CardSolid;

	public override Color MenuBorder => Palette.Border;

	public override Color MenuItemSelected => Palette.CardAlt;

	public override Color MenuItemSelectedGradientBegin => Palette.CardAlt;

	public override Color MenuItemSelectedGradientEnd => Palette.CardAlt;

	public override Color ImageMarginGradientBegin => Palette.CardSolid;

	public override Color ImageMarginGradientMiddle => Palette.CardSolid;

	public override Color ImageMarginGradientEnd => Palette.CardSolid;

	public override Color SeparatorDark => Palette.Border;

	public override Color SeparatorLight => Palette.CardSolid;
}
