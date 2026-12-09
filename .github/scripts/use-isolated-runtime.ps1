param(
	[Parameter(Mandatory = $true)]
	[ValidateSet('8.0.x', '10.0.x')]
	[string] $Runtime
)

$ErrorActionPreference = 'Stop'
$channel = $Runtime.Substring(0, $Runtime.Length - 2)
$runtimeRoot = Join-Path $env:RUNNER_TEMP "isolated-dotnet-$channel"
if (Test-Path $runtimeRoot) { throw "Runtime directory already exists: $runtimeRoot" }

if ($IsWindows) {
	$installer = Join-Path $env:RUNNER_TEMP 'dotnet-install.ps1'
	Invoke-WebRequest 'https://dot.net/v1/dotnet-install.ps1' -OutFile $installer
	& $installer -Runtime dotnet -Channel $channel -InstallDir $runtimeRoot -NoPath
} else {
	$installer = Join-Path $env:RUNNER_TEMP 'dotnet-install.sh'
	Invoke-WebRequest 'https://dot.net/v1/dotnet-install.sh' -OutFile $installer
	& bash $installer --runtime dotnet --channel $channel --install-dir $runtimeRoot --no-path
	if ($LASTEXITCODE -ne 0) { throw 'Runtime installation failed.' }
}

$env:DOTNET_ROOT = $runtimeRoot
$env:DOTNET_ROOT_X64 = $runtimeRoot
$env:DOTNET_MULTILEVEL_LOOKUP = '0'
$env:PATH = "$runtimeRoot$([IO.Path]::PathSeparator)$env:PATH"
$dotnet = Join-Path $runtimeRoot $(if ($IsWindows) { 'dotnet.exe' } else { 'dotnet' })
$sdks = @(& $dotnet --list-sdks)
if ($LASTEXITCODE -ne 0 -or $sdks.Count -ne 0) { throw 'Isolated installation must contain no SDKs.' }
$runtimes = @(& $dotnet --list-runtimes)
if ($LASTEXITCODE -ne 0 -or $runtimes.Count -ne 1 -or $runtimes[0] -notmatch "^Microsoft\.NETCore\.App $([regex]::Escape($channel))\.") {
	throw "Unexpected isolated runtimes: $($runtimes -join ', ')"
}
Write-Host "Isolated runtime: $($runtimes[0])"
