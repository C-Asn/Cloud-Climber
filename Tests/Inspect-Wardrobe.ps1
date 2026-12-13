param([int]$GameProcessId, [switch]$PreviewCrown, [switch]$SurvivalGuide)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CloudMenuProbe {
    [StructLayout(LayoutKind.Sequential)] public struct Bounds { public int left, top, right, bottom; }
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr window, uint message, IntPtr key, IntPtr point);
}
'@
$previousDpi = [CloudMenuProbe]::SetThreadDpiAwarenessContext([IntPtr](-4))
$gameHandle = (Get-Process -Id $GameProcessId).MainWindowHandle
if ($gameHandle -eq [IntPtr]::Zero) { throw 'Game window is not ready.' }
$bounds = New-Object CloudMenuProbe+Bounds
$null = [CloudMenuProbe]::GetClientRect($gameHandle,[ref]$bounds)
$canvasScale = [Math]::Min($bounds.right/540.0,$bounds.bottom/960.0)
function Click-GameMenu([double]$CanvasX,[double]$CanvasY) {
    $clientX = [int](($bounds.right-540*$canvasScale)/2+$CanvasX*$canvasScale)
    $clientY = [int](($bounds.bottom-960*$canvasScale)/2+$CanvasY*$canvasScale)
    $point = [IntPtr](($clientY -shl 16) -bor $clientX)
    $null = [CloudMenuProbe]::PostMessage($gameHandle,0x200,[IntPtr]::Zero,$point)
    $null = [CloudMenuProbe]::PostMessage($gameHandle,0x201,[IntPtr]1,$point)
    Start-Sleep -Milliseconds 100
    $null = [CloudMenuProbe]::PostMessage($gameHandle,0x202,[IntPtr]::Zero,$point)
    Start-Sleep -Milliseconds 400
}
# Navigate menus only. No gameplay, purchases, or resets.
if ($SurvivalGuide) {
    Click-GameMenu 363 822
    Click-GameMenu 270 934
} else {
    Click-GameMenu 177 691
    Click-GameMenu 141 356
    if ($PreviewCrown) { Click-GameMenu 430 441 }
}
$null = [CloudMenuProbe]::SetThreadDpiAwarenessContext($previousDpi)
& (Join-Path $PSScriptRoot 'Capture-Game.ps1') -GameProcessId $GameProcessId -OutputPath (Join-Path $PSScriptRoot 'WindowsPreview.png')
