param([string]$OutputPath = (Join-Path $PSScriptRoot '角色桌宠.exe'), [string[]]$CharacterProjects = @(), [switch]$CharacterModule)

$ErrorActionPreference = 'Stop'

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}

$compiler = Join-Path $framework 'csc.exe'
$output = [IO.Path]::GetFullPath($OutputPath)
$target = if ($CharacterModule) { '/target:library' } else { '/target:winexe' }
$arguments = @('/nologo', $target, '/optimize+', '/codepage:65001', "/out:$output")
if (!$CharacterModule) { $arguments += '/win32manifest:' + (Join-Path $PSScriptRoot 'app.manifest') }

foreach ($library in @('WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsBase.dll', 'System.Xaml.dll', 'System.Net.Http.dll', 'System.Web.Extensions.dll', 'System.Xml.Linq.dll')) {
    $reference = Join-Path $framework $library
    if (!(Test-Path -LiteralPath $reference)) {
        $reference = Join-Path $framework (Split-Path -Leaf $library)
    }
    $arguments += "/reference:$reference"
}

foreach ($asset in @('character.png', 'blink.png', 'talk.png', 'mouse-hand.png', 'sleeve.png', 'key-w.wav', 'key-a.wav', 'key-s.wav', 'key-d.wav')) {
    $file = Join-Path $PSScriptRoot "assets\$asset"
    if (Test-Path -LiteralPath $file) { $arguments += "/resource:$file,CharacterDesktopPet.$asset" }
}

$arguments += (Join-Path $PSScriptRoot 'PetTheme.cs')
$arguments += (Join-Path $PSScriptRoot 'DesktopPet.cs')
$arguments += (Join-Path $PSScriptRoot 'PetSounds.cs')
$arguments += (Join-Path $PSScriptRoot 'PetInputs.cs')
$arguments += (Join-Path $PSScriptRoot 'PetScene.cs')
$arguments += (Join-Path $PSScriptRoot 'PetPreferences.cs')
$arguments += (Join-Path $PSScriptRoot 'PetUi.cs')
$arguments += (Join-Path $PSScriptRoot 'PetSettingsPopup.cs')
$arguments += (Join-Path $PSScriptRoot 'PetWeather.cs')

$arguments += (Join-Path $PSScriptRoot 'PetRoster.cs')
$arguments += (Join-Path $PSScriptRoot 'PetHands.cs')

$buildFolder = $null
$modules = @()
try {
    if ($CharacterProjects.Count -gt 0) {
        if ($CharacterModule) { throw 'A character module cannot contain other character modules.' }
        $buildFolder = Join-Path $PSScriptRoot ('.character-build-' + [Guid]::NewGuid().ToString('N'))
        $null = [IO.Directory]::CreateDirectory($buildFolder)
        $seen = @{}
        $seen[$PSScriptRoot] = $true
        foreach ($project in $CharacterProjects) {
            $directory = (Resolve-Path -LiteralPath $project).ProviderPath
            if ($seen.ContainsKey($directory)) { throw "Character project was included twice: $directory" }
            $seen[$directory] = $true
            $roleName = 'DeskPetRole' + ($modules.Count + 1)
            $module = Join-Path $buildFolder ($roleName + '.dll')
            $modules += $module
            & (Join-Path $directory 'Build.ps1') -OutputPath $module -CharacterModule | Out-Null
            if (!(Test-Path -LiteralPath $module -PathType Leaf)) { throw "Missing module for $directory." }
            $arguments += "/resource:$module,DesktopPet.Character.$roleName"
        }
    }

    & $compiler @arguments
    if ($LASTEXITCODE -ne 0) { throw "Desktop pet build failed with exit code $LASTEXITCODE." }
    Get-Item -LiteralPath $output
}
finally {
    foreach ($module in $modules) {
        if (Test-Path -LiteralPath $module) { Remove-Item -LiteralPath $module }
    }
    if ($buildFolder -and !(Get-ChildItem -LiteralPath $buildFolder -Force | Select-Object -First 1)) {
        Remove-Item -LiteralPath $buildFolder
    }
}
