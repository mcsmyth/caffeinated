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
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(236, 104);
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        Theme.ApplyDarkTitleBar(this);

        var hoursLabel = new Label { Text = "Hours", Left = 8, Top = 8, AutoSize = true, ForeColor = Theme.Muted };
        var minutesLabel = new Label { Text = "Minutes", Left = 114, Top = 8, AutoSize = true, ForeColor = Theme.Muted };

        _hours = new NumericUpDown
        {
            Left = 8,
            Top = 26,
            Width = 96,
            Minimum = 0,
            Maximum = 72,
            Value = 0,
            BackColor = Theme.Button,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle
        };
        _minutes = new NumericUpDown
        {
            Left = 114,
            Top = 26,
            Width = 96,
            Minimum = 0,
            Maximum = 59,
            Value = 30,
            BackColor = Theme.Button,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle
        };

        var start = new DarkButton
        {
            Text = "Start",
            Left = 54,
            Top = 58,
            Width = 76,
            Height = 24,
            Selected = true
        };
        var cancel = new DarkButton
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
