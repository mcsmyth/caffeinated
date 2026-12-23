$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

function Get-AmphetamineWindow {
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, 'Caffeinated')
    $deadline = (Get-Date).AddSeconds(10)
    do {
        $win = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $cond)
        if ($win) { return $win }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $deadline)
    throw 'Caffeinated window not found'
}

function Find-ByName($parent, [string]$name) {
    $cond = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    $el = $parent.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if (-not $el) { throw "Control not found: $name" }
    return $el
}

function Invoke-Named($parent, [string]$name) {
    $el = Find-ByName $parent $name
    $pattern = $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
}

function Select-Named($parent, [string]$name) {
    $el = Find-ByName $parent $name
    $pattern = $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
}

function Get-LabelText($parent, [string]$partial) {
    $walker = [System.Windows.Automation.TreeWalker]::ControlViewWalker
    $stack = New-Object System.Collections.Stack
    $stack.Push($parent)
    while ($stack.Count -gt 0) {
        $node = $stack.Pop()
        $name = $node.Current.Name
        if ($name -and $name.Contains($partial)) { return $name }
        $child = $walker.GetFirstChild($node)
        while ($child) {
            $stack.Push($child)
            $child = $walker.GetNextSibling($child)
        }
    }
    return $null
}

function Save-Shot([string]$path) {
    $bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bmp = New-Object System.Drawing.Bitmap $bounds.Width, $bounds.Height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

$media = 'C:\cursor\stores\bc-69fcd00d-2674-47c3-a84b-2437409686a3\media'
New-Item -ItemType Directory -Force -Path $media | Out-Null
$results = @()

$win = Get-AmphetamineWindow
$win.SetFocus()

Invoke-Named $win 'Indefinitely'
Start-Sleep -Milliseconds 600
$win = Get-AmphetamineWindow
$status = Get-LabelText $win 'Keeping this PC awake'
$remain = Get-LabelText $win 'Until you end the session'
$results += "INDEFINITE status=$status remain=$remain"
Save-Shot (Join-Path $media 'amphetamine-indefinite.png')

Select-Named $win 'Allow the display to turn off'
Start-Sleep -Milliseconds 400
$win = Get-AmphetamineWindow
$hint = Get-LabelText $win 'display may turn off'
$results += "DISPLAY_MAY_SLEEP hint=$hint"
Save-Shot (Join-Path $media 'amphetamine-display-may-sleep.png')

Select-Named $win 'Keep the display on'
Start-Sleep -Milliseconds 400
$win = Get-AmphetamineWindow
$hint = Get-LabelText $win 'display stays on'
$results += "DISPLAY_ON hint=$hint"

Invoke-Named $win 'End session'
Start-Sleep -Milliseconds 500
$win = Get-AmphetamineWindow
$idle = Get-LabelText $win 'No session running'
$results += "STOP_INDEFINITE idle=$idle"
Save-Shot (Join-Path $media 'amphetamine-stopped.png')

Invoke-Named $win '15 minutes'
Start-Sleep -Milliseconds 600
$win = Get-AmphetamineWindow
$status = Get-LabelText $win 'Keeping this PC awake'
$remain = Get-LabelText $win 'remaining'
$results += "TIMED status=$status remain=$remain"
Save-Shot (Join-Path $media 'amphetamine-timed.png')

Invoke-Named $win 'End session'
Start-Sleep -Milliseconds 500
$win = Get-AmphetamineWindow
$idle = Get-LabelText $win 'No session running'
$results += "STOP_TIMED idle=$idle"

$results | ForEach-Object { Write-Host $_ }
$results | Set-Content (Join-Path $env:TEMP 'Amphetamine\ui-exercise.log')
