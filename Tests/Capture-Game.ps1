param([int]$GameProcessId, [string]$OutputPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
if (-not ('CloudWindowCapture' -as [type])) {
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CloudWindowCapture {
    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [StructLayout(LayoutKind.Sequential)] public struct Bounds { public int left, top, right, bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out Bounds bounds);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);
}
'@
}
$previousDpi = [CloudWindowCapture]::SetThreadDpiAwarenessContext([IntPtr](-4))
$gameWindow = Get-Process -Id $GameProcessId
$gameHandle = $gameWindow.MainWindowHandle
if ($gameHandle -eq [IntPtr]::Zero) { throw 'The game window is not available for capture.' }
$bounds = New-Object CloudWindowCapture+Bounds
if (-not [CloudWindowCapture]::GetWindowRect($gameHandle, [ref]$bounds)) { throw 'Could not read the game window bounds.' }
$bitmap = New-Object System.Drawing.Bitmap ($bounds.right-$bounds.left),($bounds.bottom-$bounds.top)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$device = $graphics.GetHdc()
try { $captured = [CloudWindowCapture]::PrintWindow($gameHandle,$device,2) }
finally { $graphics.ReleaseHdc($device); $graphics.Dispose() }
try {
    if (-not $captured) { throw 'Windows could not capture the game window.' }
    $bitmap.Save($OutputPath,[System.Drawing.Imaging.ImageFormat]::Png)
} finally { $bitmap.Dispose() }
$null = [CloudWindowCapture]::SetThreadDpiAwarenessContext($previousDpi)
Write-Output "Captured only the Cloud Climber window to $OutputPath"
