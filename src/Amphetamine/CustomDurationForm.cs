namespace Amphetamine;

internal sealed class CustomDurationForm : Form
{
    private readonly NumericUpDown _hours;
    private readonly NumericUpDown _minutes;

    public TimeSpan Duration { get; private set; }

    public CustomDurationForm()
    {
        Text = "Custom duration";
        FormBorderStyle = FormBorderStyle.FixedToolWindow;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(220, 92);
        Font = new Font("Segoe UI", 8.25f);
        BackColor = Color.White;

        var hoursLabel = new Label { Text = "Hours", Left = 8, Top = 8, AutoSize = true };
        var minutesLabel = new Label { Text = "Minutes", Left = 114, Top = 8, AutoSize = true };

        _hours = new NumericUpDown
        {
            Left = 8,
            Top = 26,
            Width = 96,
            Minimum = 0,
            Maximum = 72,
            Value = 0
        };
        _minutes = new NumericUpDown
        {
            Left = 114,
            Top = 26,
            Width = 96,
            Minimum = 0,
            Maximum = 59,
            Value = 30
        };

        var start = new Button
        {
            Text = "Start",
            Left = 54,
            Top = 58,
            Width = 76,
            Height = 24,
            DialogResult = DialogResult.None
        };
        var cancel = new Button
        {
            Text = "Cancel",
            Left = 134,
            Top = 58,
            Width = 76,
            Height = 24,
            DialogResult = DialogResult.Cancel
        };

        start.Click += (_, _) =>
        {
            var duration = TimeSpan.FromHours((double)_hours.Value) + TimeSpan.FromMinutes((double)_minutes.Value);
            if (duration <= TimeSpan.Zero)
            {
                MessageBox.Show(this, "Choose a duration of at least 1 minute.", "Amphetamine",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Duration = duration;
            DialogResult = DialogResult.OK;
            Close();
        };

        AcceptButton = start;
        CancelButton = cancel;
        Controls.AddRange([hoursLabel, minutesLabel, _hours, _minutes, start, cancel]);
    }
}
