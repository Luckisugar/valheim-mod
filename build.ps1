# Preflight, csc (C# 5), ILRepack, then cmake/ninja. The game's
# netstandard.dll has to be on the csc command line or Unity's modules
# fail with CS0012. Log for this script is valheim-mod.log in the project.
# The injected dll logs next to valheim.exe instead.
#requires -Version 5.1
param(
	[string]$Toolchain = (Join-Path $env:USERPROFILE "Downloads\pienz-build\mingw64"),
	[switch]$ConfigureOnly,
	[switch]$PreflightOnly
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
$Build = Join-Path $Root "build"
$LogPath = Join-Path $Root "valheim-mod.log"
$ErrorPath = Join-Path $Root "last-error.txt"
$Fails = 0
$Warns = 0
$Passes = 0

function Log([string]$Message) {
	$line = "[{0}] {1}" -f (Get-Date -Format "HH:mm:ss"), $Message
	Add-Content -Path $LogPath -Value $line -Encoding utf8
	Write-Host $line
}

function Check([string]$Name, [string]$Level, [string]$Detail) {
	switch ($Level) {
		"Pass" { $script:Passes++ }
		"Warn" { $script:Warns++ }
		"Fail" { $script:Fails++ }
	}
	Log ("Preflight {0,-4} {1}: {2}" -f $Level, $Name, $Detail)
}

function FindExe([string]$Name, [string]$Hint) {
	if ($Hint -and (Test-Path $Hint)) {
		$direct = Join-Path $Hint $Name
		if (Test-Path $direct) { return $direct }
		$found = Get-ChildItem -Path $Hint -Recurse -Filter $Name -ErrorAction SilentlyContinue |
			Select-Object -First 1
		if ($found) { return $found.FullName }
	}
	$cmd = Get-Command $Name -ErrorAction SilentlyContinue
	if ($cmd) { return $cmd.Source }
	return $null
}

function Find-Game {
	$roots = @(
		"C:\Program Files (x86)\Steam\steamapps\common",
		"A:\SteamLibrary\steamapps\common",
		"D:\SteamLibrary\steamapps\common",
		"E:\SteamLibrary\steamapps\common",
		"C:\Program Files\Epic Games",
		"C:\Program Files (x86)\Epic Games"
	)
	foreach ($dir in $roots) {
		if (-not (Test-Path $dir)) { continue }
		$hit = Get-ChildItem $dir -Directory -ErrorAction SilentlyContinue |
			Where-Object { $_.Name -eq "Valheim" } |
			Select-Object -First 1
		if ($hit) { return $hit.FullName }
	}
	return $null
}

if (Test-Path $ErrorPath) { Remove-Item $ErrorPath -Force }
Log "valheim_mod"

$os = [System.Environment]::OSVersion.Version
$osOk = ($os.Major -gt 10) -or ($os.Major -eq 10 -and $os.Build -ge 17763)
Check "OS" $(if ($osOk) { "Pass" } else { "Fail" }) ("Windows {0} build {1}. Need Windows 10 1809 or newer." -f $os, $os.Build)

$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$principal = New-Object Security.Principal.WindowsPrincipal($identity)
$admin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($admin) {
	Check "Admin" "Pass" "This window is elevated. The DLL build does not need admin."
} else {
	Check "Admin" "Warn" "Not elevated. Fine for this build. Do not start this script with Run as administrator unless a later step says so."
}

Check "PowerShell" "Pass" $PSVersionTable.PSVersion.ToString()

$cmake = FindExe "cmake.exe" $Toolchain
$ninja = FindExe "ninja.exe" $Toolchain
$gxx = FindExe "g++.exe" $Toolchain
if ($cmake) { Check "cmake" "Pass" $cmake }
else { Check "cmake" "Fail" "cmake.exe missing. Install CMake, or keep the MinGW zip already used by pienz-build at $Toolchain." }
if ($ninja) { Check "ninja" "Pass" $ninja }
else { Check "ninja" "Fail" "ninja.exe missing. It ships inside the same MinGW folder as g++." }
if ($gxx) { Check "g++" "Pass" $gxx }
else { Check "g++" "Fail" "g++.exe missing. Expected under $Toolchain." }

$dotnet = FindExe "dotnet.exe" $null
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (Test-Path $csc) { Check "csc" "Pass" $csc }
else { Check "csc" "Fail" "Framework csc.exe is missing. The managed mod cannot be compiled." }
if ($dotnet) { Check "dotnet" "Pass" $dotnet }
else { Check "dotnet" "Warn" "dotnet was not found. The managed mod uses csc, so this is only a warning." }

$game = Find-Game
if ($game) { Check "Game" "Pass" $game }
else { Check "Game" "Warn" "Valheim was not found under the usual Steam or Epic folders. The DLL still builds. There is nothing to load it into." }

$canRun = $Fails -eq 0
$summary = "Preflight {0} - {1} Pass, {2} Warn, {3} Fail" -f $(if ($canRun) { "OK" } else { "blocked" }), $Passes, $Warns, $Fails
Log $summary
if (-not $canRun) {
	Set-Content -Path $ErrorPath -Value $summary -Encoding utf8
	throw $summary
}
if ($PreflightOnly) { return }

$harmony = Join-Path $Root "managed\0Harmony.dll"
if (-not (Test-Path $harmony)) {
	Set-Content -Path $ErrorPath -Value "managed\0Harmony.dll missing" -Encoding utf8
	throw "managed\0Harmony.dll missing"
}
$managedOut = Join-Path $Build "valheim_mod_managed.dll"
New-Item -ItemType Directory -Force -Path $Build | Out-Null
Log "Managed"
$unity = "A:\SteamLibrary\steamapps\common\Valheim\valheim_Data\Managed"
$sources = Get-ChildItem (Join-Path $Root "managed\*.cs") | ForEach-Object { $_.FullName }
& $csc /nologo /target:library /langversion:5 /optimize+ "/out:$managedOut" "/reference:$harmony" "/reference:$unity\netstandard.dll" "/reference:$unity\UnityEngine.CoreModule.dll" "/reference:$unity\UnityEngine.IMGUIModule.dll" "/reference:$unity\UnityEngine.UI.dll" "/reference:$unity\UnityEngine.TextRenderingModule.dll" "/reference:$unity\UnityEngine.UIModule.dll" $sources 2>&1 |
	ForEach-Object { Log $_.ToString() }
if ($LASTEXITCODE -ne 0) {
	Set-Content -Path $ErrorPath -Value "managed build failed" -Encoding utf8
	throw "managed build failed"
}
$repack = Join-Path $Root "managed\ILRepack.exe"
if (-not (Test-Path $repack)) {
	Set-Content -Path $ErrorPath -Value "managed\ILRepack.exe missing" -Encoding utf8
	throw "managed\ILRepack.exe missing"
}
$merged = Join-Path $Build "valheim_mod_merged.dll"
Log "Repack"
& $repack /out:$merged $managedOut $harmony 2>&1 | ForEach-Object { Log $_.ToString() }
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $merged)) {
	Set-Content -Path $ErrorPath -Value "ilrepack failed" -Encoding utf8
	throw "ilrepack failed"
}
$bytes = [IO.File]::ReadAllBytes($merged)
$embed = Join-Path $Build "embedded_mod.cpp"
$writer = New-Object IO.StreamWriter($embed, $false, [Text.UTF8Encoding]::new($false))
$writer.WriteLine("extern const unsigned char g_mod_bytes[] = {")
for ($i = 0; $i -lt $bytes.Length; $i++) {
	if (($i % 24) -eq 0) { $writer.Write("`n") }
	$writer.Write(("{0}," -f $bytes[$i]))
}
$writer.WriteLine("")
$writer.WriteLine("};")
$writer.WriteLine(("extern const unsigned int g_mod_size = {0};" -f $bytes.Length))
$writer.Close()
Remove-Item $managedOut -Force
Remove-Item $merged -Force
Log ("Embedded {0} bytes" -f $bytes.Length)

$bin = Split-Path $gxx -Parent
$env:PATH = "$bin;$env:PATH"
New-Item -ItemType Directory -Force -Path $Build | Out-Null
Log "Configure"
& $cmake -S $Root -B $Build -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_CXX_COMPILER="$gxx" 2>&1 |
	ForEach-Object { Log $_.ToString() }
if ($LASTEXITCODE -ne 0) {
	Set-Content -Path $ErrorPath -Value "cmake configure failed" -Encoding utf8
	throw "cmake configure failed"
}
if ($ConfigureOnly) { return }

Log "Build"
& $cmake --build $Build 2>&1 | ForEach-Object { Log $_.ToString() }
if ($LASTEXITCODE -ne 0) {
	Set-Content -Path $ErrorPath -Value "build failed" -Encoding utf8
	throw "build failed"
}

$dll = Join-Path $Build "valheim_mod.dll"
if (Test-Path $dll) { Log "Done $dll" }
else {
	Set-Content -Path $ErrorPath -Value "valheim_mod.dll missing after build" -Encoding utf8
	throw "valheim_mod.dll missing after build"
}
