# Builds dist\Boomerogue-<version>.smile, to import with SmileModManager.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$version = (Get-Content "$root\mod.json" -Raw -Encoding UTF8 | ConvertFrom-Json).version
$project = ([xml](Get-Content "$root\Boomerogue.csproj" -Raw)).SelectSingleNode('//Version').InnerText
if ($version -ne $project) { throw "mod.json says $version, Boomerogue.csproj says $project." }

$stage = "$root\dist\.work"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
& dotnet build "$root\Boomerogue.csproj" -c Release -v q -nologo -p:Deploy=true "-p:ModDeployDir=$stage"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Get-ChildItem $stage -Filter *.pdb | Remove-Item

# SmileModManager shows the screenshots on their own, and whoever reads it there has already installed everything.
$readme = [IO.File]::ReadAllText("$root\README.md")
$readme = $readme -replace '(?m)^!\[.*\r?\n(\r?\n)?', '' -replace '(?s)## Installation.*?(?=## License)', '' -replace '\[Apache 2\.0\]\(LICENSE\)', 'Apache 2.0'
[IO.File]::WriteAllText("$stage\README.md", $readme, (New-Object Text.UTF8Encoding $false))

# Compress-Archive writes backslashes in the names: SmileModManager needs forward slashes.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$package = "$root\dist\Boomerogue-$version.smile"
if (Test-Path $package) { Remove-Item $package }
$zip = [IO.Compression.ZipFile]::Open($package, 'Create')
try {
    foreach ($file in Get-ChildItem $stage -Recurse -File) {
        $entry = $file.FullName.Substring($stage.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry, 'Optimal')
    }
} finally { $zip.Dispose() }
Remove-Item $stage -Recurse -Force
"Ready: $package"
