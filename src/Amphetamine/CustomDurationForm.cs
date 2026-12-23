namespace Amphetamine;

internal sealed class CustomDurationForm : Form
{
    private readonly NumericUpDown _hours;
    private readonly NumericUpDown _minutes;

    public TimeSpan Duration { get; private set; }

    public CustomDurationForm()
    {
        Text = "Custom duration";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(280, 150);
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Color.White;

        var hoursLabel = new Label { Text = "Hours", Left = 20, Top = 22, AutoSize = true };
        var minutesLabel = new Label { Text = "Minutes", Left = 150, Top = 22, AutoSize = true };

        _hours = new NumericUpDown
        {
            Left = 20,
            Top = 46,
            Width = 100,
            Minimum = 0,
            Maximum = 72,
            Value = 0
        };
        _minutes = new NumericUpDown
        {
            Left = 150,
            Top = 46,
            Width = 100,
            Minimum = 0,
            Maximum = 59,
            Value = 30
        };

        var start = new Button
        {
            Text = "Start",
            Left = 84,
            Top = 100,
            Width = 84,
            DialogResult = DialogResult.None
        };
        var cancel = new Button
        {
            Text = "Cancel",
            Left = 176,
            Top = 100,
            Width = 84,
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
