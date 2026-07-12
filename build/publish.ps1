param(
    [string] $Configuration = "Release",
    [switch] $SelfContained
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "..\src\Product.Desktop\Product.Desktop.csproj"
$outputRoot = Join-Path $PSScriptRoot "..\artifacts"

dotnet publish $project -c $Configuration -r win-x64 --self-contained $SelfContained.IsPresent -o (Join-Path $outputRoot "win-x64")
dotnet publish $project -c $Configuration -r linux-x64 --self-contained $SelfContained.IsPresent -o (Join-Path $outputRoot "linux-x64")
dotnet publish $project -c $Configuration -r osx-arm64 --self-contained $SelfContained.IsPresent -o (Join-Path $outputRoot "osx-arm64")
