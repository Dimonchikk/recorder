# RPA-рекордер для Windows.
# При старті показує вікно з кнопкою "Почати запис" (або закрити хрестиком).
# Пише ТІЛЬКИ кліки, прокрутку, назву активного вікна і скрін на кожен клік.
# Клавіші НЕ пишуться. Поки запис іде - іконка в треї.
# Зупинка: правий клік по іконці -> "Зупинити запис", подвійний клік, або Ctrl+Alt+Q.

Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

try {

Add-Type @"
using System;
using System.Runtime.InteropServices;
using System.Text;
public class Win {
  [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  public struct POINT { public int X; public int Y; }
}
"@

$script:here = Split-Path -Parent $MyInvocation.MyCommand.Path
$script:mouse = @{ 0x01 = "left"; 0x02 = "right"; 0x04 = "middle" }
$script:prev  = @{}

function Get-ActiveWindow {
  $h = [Win]::GetForegroundWindow()
  $sb = New-Object System.Text.StringBuilder 512
  [void][Win]::GetWindowText($h, $sb, 512)
  return $sb.ToString()
}

function Save-Shot($path) {
  $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
  $bmp = New-Object System.Drawing.Bitmap($b.Width, $b.Height)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($b.X, $b.Y, 0, 0, $bmp.Size)
  $bmp.Save($path)
  $g.Dispose(); $bmp.Dispose()
}

function Write-Event($obj) {
  $obj["t"] = (Get-Date -Format "o")
  $obj["window"] = Get-ActiveWindow
  ($obj | ConvertTo-Json -Compress) | Add-Content -Path $script:log -Encoding UTF8
}

function Is-Down($vk) { return (([Win]::GetAsyncKeyState($vk)) -band 0x8000) -ne 0 }

function Stop-Rec {
  if ($script:timer)  { $script:timer.Stop() }
  if ($script:log)    { Write-Event @{ type = "session_end" } }
  if ($script:notify) { $script:notify.Visible = $false; $script:notify.Dispose() }
  if ($script:form)   { $script:form.Close() }
}

function Start-Recording {
  if ($script:showTimer) { $script:showTimer.Stop() }
  $session = Get-Date -Format "yyyyMMdd_HHmmss"
  $script:root  = Join-Path $script:here "record_$session"
  $script:shots = Join-Path $script:root "screenshots"
  New-Item -ItemType Directory -Force -Path $script:shots | Out-Null
  $script:log   = Join-Path $script:root "events.jsonl"

  $script:notify = New-Object System.Windows.Forms.NotifyIcon
  $script:notify.Icon = [System.Drawing.SystemIcons]::Application
  $script:notify.Text = "Запис дій іде (кліки + скріни)"
  $script:notify.Visible = $true
  $menu = New-Object System.Windows.Forms.ContextMenuStrip
  $itemStop = $menu.Items.Add("Зупинити запис")
  $itemStop.add_Click({ Stop-Rec })
  $script:notify.ContextMenuStrip = $menu
  $script:notify.add_DoubleClick({ Stop-Rec })

  $script:timer = New-Object System.Windows.Forms.Timer
  $script:timer.Interval = 50
  $script:timer.add_Tick({
    if ((Is-Down 0x11) -and (Is-Down 0x12) -and (Is-Down 0x51)) { Stop-Rec; return }
    foreach ($vk in $script:mouse.Keys) {
      $d = Is-Down $vk
      if ($d -and -not $script:prev[$vk]) {
        $p = New-Object Win+POINT
        [void][Win]::GetCursorPos([ref]$p)
        $name = (Get-Date -Format "HHmmss_fff") + "_click.png"
        try { Save-Shot (Join-Path $script:shots $name) } catch {}
        Write-Event @{ type = "click"; button = $script:mouse[$vk]; x = $p.X; y = $p.Y; shot = $name }
      }
      $script:prev[$vk] = $d
    }
  })
  Write-Event @{ type = "session_start"; session = $session }
  $script:timer.Start()
  $script:form.Hide()
}

# невелика пауза, щоб при вмиканні Windows робочий стіл встиг завантажитись
Start-Sleep -Seconds 3

# ---- стартове вікно ----
$script:form = New-Object System.Windows.Forms.Form
$script:form.Text = "Запис дій"
$script:form.Size = New-Object System.Drawing.Size(440, 230)
$script:form.StartPosition = "CenterScreen"
$script:form.FormBorderStyle = "FixedDialog"
$script:form.MaximizeBox = $false
$script:form.MinimizeBox = $false
$script:form.TopMost = $true
$script:form.ShowInTaskbar = $true
$script:form.add_Shown({ $script:form.Activate() })

$label = New-Object System.Windows.Forms.Label
$label.Text = "Почати запис дій на цьому комп'ютері?" + [Environment]::NewLine + [Environment]::NewLine +
              "Записуються кліки та знімки екрана (для автоматизації)." + [Environment]::NewLine +
              "Клавіатура НЕ записується." + [Environment]::NewLine + [Environment]::NewLine +
              "Не треба - просто закрий це вікно (хрестик угорі справа)."
$label.Size = New-Object System.Drawing.Size(410, 110)
$label.Location = New-Object System.Drawing.Point(15, 12)
$script:form.Controls.Add($label)

$btn = New-Object System.Windows.Forms.Button
$btn.Text = "Почати запис"
$btn.Size = New-Object System.Drawing.Size(180, 40)
$btn.Location = New-Object System.Drawing.Point(125, 135)
$btn.add_Click({ Start-Recording })
$script:form.Controls.Add($btn)
$script:form.AcceptButton = $btn

# примусово виводити вікно наперед кілька разів (для прихованого запуску / старту Windows)
$script:showCount = 0
$script:showTimer = New-Object System.Windows.Forms.Timer
$script:showTimer.Interval = 400
$script:showTimer.add_Tick({
  $script:showCount++
  [void][Win]::ShowWindow($script:form.Handle, 5)   # SW_SHOW
  $script:form.TopMost = $false
  $script:form.TopMost = $true
  [void][Win]::SetForegroundWindow($script:form.Handle)
  $script:form.Activate()
  if ($script:showCount -ge 8) { $script:showTimer.Stop() }
})
$script:showTimer.Start()

[System.Windows.Forms.Application]::EnableVisualStyles()
[System.Windows.Forms.Application]::Run($script:form)

} catch {
  [System.Windows.Forms.MessageBox]::Show(
    "Помилка запуску рекордера:" + [Environment]::NewLine + [Environment]::NewLine +
    $_.Exception.Message + [Environment]::NewLine + [Environment]::NewLine +
    $_.ScriptStackTrace,
    "Рекордер - помилка",
    [System.Windows.Forms.MessageBoxButtons]::OK,
    [System.Windows.Forms.MessageBoxIcon]::Error)
}
