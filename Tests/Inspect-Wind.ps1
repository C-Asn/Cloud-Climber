param([int]$GameProcessId, [ValidateRange(1,30)][int]$Level=2)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class WindMenuProbe {
    [StructLayout(LayoutKind.Sequential)] public struct Bounds { public int left, top, right, bottom; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr key, IntPtr point);
}
'@
$gameProcess = Get-Process -Id $GameProcessId
$gameHandle = $gameProcess.MainWindowHandle
if ($gameHandle -eq [IntPtr]::Zero) { throw 'Game window is not ready.' }
$previousDpi = [WindMenuProbe]::SetThreadDpiAwarenessContext([IntPtr](-4))
$bounds = New-Object WindMenuProbe+Bounds
$null = [WindMenuProbe]::GetClientRect($gameHandle,[ref]$bounds)
$canvasScale = [Math]::Min($bounds.right/540.0,$bounds.bottom/960.0)
function Click-WindMenu([double]$CanvasX,[double]$CanvasY) {
    $clientX = [int](($bounds.right-540*$canvasScale)/2+$CanvasX*$canvasScale)
    $clientY = [int](($bounds.bottom-960*$canvasScale)/2+$CanvasY*$canvasScale)
    $point = [IntPtr](($clientY -shl 16) -bor $clientX)
    $null = [WindMenuProbe]::PostMessage($gameHandle,0x200,[IntPtr]::Zero,$point)
    $null = [WindMenuProbe]::PostMessage($gameHandle,0x201,[IntPtr]1,$point)
    Start-Sleep -Milliseconds 80
    $null = [WindMenuProbe]::PostMessage($gameHandle,0x202,[IntPtr]::Zero,$point)
    Start-Sleep -Milliseconds 200
}
# Warm up capture before starting a timed run. Never unlock a level or buy an item.
& (Join-Path $PSScriptRoot 'Capture-Game.ps1') -GameProcessId $GameProcessId -OutputPath (Join-Path $PSScriptRoot 'WindowsPreview.png')
Click-WindMenu 270 760
$column=($Level-1)%6
$row=[int][Math]::Floor(($Level-1)/6)
Click-WindMenu (65+$column*82) (227+$row*143) # Ignored by Unity if the requested level is locked.
# Exercise a normal right-direction input to dismiss the existing opening announcement.
$null = [WindMenuProbe]::PostMessage($gameHandle,0x100,[IntPtr]0x44,[IntPtr]1)
Start-Sleep -Milliseconds 80
$null = [WindMenuProbe]::PostMessage($gameHandle,0x101,[IntPtr]0x44,[IntPtr]1)
& (Join-Path $PSScriptRoot 'Capture-Game.ps1') -GameProcessId $GameProcessId -OutputPath (Join-Path $PSScriptRoot 'WindowsPreview.png')
Click-WindMenu 478 56 # Pause if gameplay started.
$null = [WindMenuProbe]::SetThreadDpiAwarenessContext($previousDpi)
$null = $gameProcess.CloseMainWindow()
if (-not $gameProcess.WaitForExit(5000)) { throw 'The visual-check game did not close normally.' }
