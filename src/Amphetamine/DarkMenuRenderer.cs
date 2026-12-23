namespace Amphetamine;

internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
{
    public DarkMenuRenderer() : base(new DarkMenuColors())
    {
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Disabled;
        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Theme.Text;
        base.OnRenderArrow(e);
    }
}

internal sealed class DarkMenuColors : ProfessionalColorTable
{
    public override Color MenuBorder => Color.FromArgb(58, 58, 58);
    public override Color MenuItemBorder => Theme.Green;
    public override Color MenuItemSelected => Color.FromArgb(42, 42, 42);
    public override Color MenuItemSelectedGradientBegin => Color.FromArgb(42, 42, 42);
    public override Color MenuItemSelectedGradientEnd => Color.FromArgb(42, 42, 42);
    public override Color MenuItemPressedGradientBegin => Color.FromArgb(42, 42, 42);
    public override Color MenuItemPressedGradientEnd => Color.FromArgb(42, 42, 42);
    public override Color ToolStripDropDownBackground => Theme.Panel;
    public override Color ImageMarginGradientBegin => Theme.Panel;
    public override Color ImageMarginGradientMiddle => Theme.Panel;
    public override Color ImageMarginGradientEnd => Theme.Panel;
    public override Color SeparatorDark => Color.FromArgb(58, 58, 58);
    public override Color SeparatorLight => Color.FromArgb(58, 58, 58);
    public override Color CheckBackground => Color.FromArgb(42, 42, 42);
    public override Color CheckSelectedBackground => Color.FromArgb(42, 42, 42);
    public override Color CheckPressedBackground => Color.FromArgb(42, 42, 42);
}
