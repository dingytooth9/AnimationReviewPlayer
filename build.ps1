# Builds dist\ using the C# compiler that ships with Windows. Nothing to install.
param([string]$Version = (Get-Content (Join-Path $PSScriptRoot 'VERSION')).Trim())
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot; $dist = Join-Path $root 'dist'; $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force $dist | Out-Null
$info = Join-Path $dist 'info.cs'
"[assembly: System.Reflection.AssemblyVersion(`"$Version.0`")]`n[assembly: System.Reflection.AssemblyProduct(`"Animation Review Player`")]`n[assembly: System.Reflection.AssemblyTitle(`"Animation Review Player`")]`n[assembly: System.Runtime.Versioning.TargetFramework(`".NETFramework,Version=v4.6.2`")]" | Set-Content $info -Encoding UTF8
$icon = "$root\assets\icon.ico"; $exe = "$dist\Animation Review Player.exe"; $setup = "$dist\AnimationReviewPlayer-Setup-$Version.exe"
$common = '/nologo', '/target:winexe', '/optimize+', "/win32icon:$icon", '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll'
& $csc $common "/out:$exe" "$root\src\Launcher.cs" $info; if ($LASTEXITCODE) { throw 'The launcher did not compile.' }
& $csc $common '/r:System.Core.dll' '/r:Microsoft.CSharp.dll' "/resource:$exe,Animation Review Player.exe" "/resource:$root\app\index.html,index.html" "/resource:$icon,icon.ico" "/out:$setup" "$root\src\Setup.cs" $info; if ($LASTEXITCODE) { throw 'Setup did not compile.' }
Remove-Item $info
Get-FileHash $setup -Algorithm SHA256 | ForEach-Object { "Built $setup"; "SHA256 $($_.Hash)" }
