namespace VRCMetrics.Gui.Theming;

/// <summary>
/// <see cref="ProfessionalColorTable"/> tinted with the live system accent
/// color so the tray context menu matches the current Windows theme instead
/// of the default WinForms blue.
/// </summary>
internal sealed class AccentColorTable : ProfessionalColorTable
{
    private readonly Color _accent;

    internal AccentColorTable(Color accent)
    {
        _accent = accent;
        UseSystemColors = false;
    }

    public override Color MenuItemSelected => _accent;

    public override Color MenuItemSelectedGradientBegin => _accent;

    public override Color MenuItemSelectedGradientEnd => _accent;

    public override Color MenuItemBorder => _accent;

    public override Color MenuBorder => Color.FromArgb(200, 200, 200);

    public override Color ImageMarginGradientBegin => Color.White;

    public override Color ImageMarginGradientMiddle => Color.White;

    public override Color ImageMarginGradientEnd => Color.White;
}
