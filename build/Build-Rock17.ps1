param(
    [Parameter(Mandatory)] [string] $RockBin,
    [Parameter(Mandatory)] [string] $RestSharpSource,
    [Parameter(Mandatory)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.CSharp.dll')
$sourceRoot = Split-Path -Parent $PSScriptRoot
$restRoot = (Resolve-Path -LiteralPath $RestSharpSource).Path
$referenceRoot = (Resolve-Path -LiteralPath $RockBin).Path
if (!(Test-Path -LiteralPath (Join-Path $restRoot 'RestClient.cs'))) {
    throw 'Pass the src/RestSharp directory from the RestSharp 106.15.0 source checkout.'
}
foreach ($required in 'Rock.dll','Rock.Common.dll','EntityFramework.dll','NReco.PdfGenerator.dll','Quartz.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $referenceRoot $required))) {
        throw "Missing compile reference: $required"
    }
}
$frameworkRoot = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$parse = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp10
).WithPreprocessorSymbols([string[]]@('TRACE', 'NETFRAMEWORK', 'NET472'))

$syntax = [System.Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$refs = [System.Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
$frameworkFiles = @(
    'mscorlib.dll','System.dll','System.Core.dll','System.Web.dll','System.Net.Http.dll',
    'System.Data.dll','System.Xml.dll','System.Xml.Linq.dll','System.Configuration.dll',
    'System.ComponentModel.Composition.dll','System.ComponentModel.DataAnnotations.dll',
    'System.Runtime.Serialization.dll','System.ServiceModel.dll','System.Data.DataSetExtensions.dll',
    'Microsoft.CSharp.dll','System.Runtime.dll','netstandard.dll'
)
foreach ($name in $frameworkFiles) {
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $frameworkRoot $name)))
}
foreach ($file in Get-ChildItem -LiteralPath $referenceRoot -Filter '*.dll') {
    if ($file.Name -in 'CIAResearch.dll', 'RestSharp.dll', 'RestSharp.Newtonsoft.Json.dll') { continue }
    try {
        $null = [Reflection.AssemblyName]::GetAssemblyName($file.FullName)
    } catch [System.BadImageFormatException] {
        continue
    }
    $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName))
}
$implicitUsings = 'global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq; global using System.Threading; global using System.Threading.Tasks;'
$syntax.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($implicitUsings, $parse))
$frameworkAttribute = '[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")]'
$syntax.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($frameworkAttribute, $parse))
$project = [xml](Get-Content -LiteralPath (Join-Path $sourceRoot 'CIAResearch.csproj') -Raw)
foreach ($item in $project.SelectNodes("//*[local-name()='Compile']")) {
    $file = Join-Path $sourceRoot $item.GetAttribute('Include')
    $source = [IO.File]::ReadAllText($file) -creplace '\bRestSharp\b','CiaPrivateRestSharp'
    $syntax.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($source, $parse, $file))
}
foreach ($file in Get-ChildItem -LiteralPath $restRoot -Recurse -Filter '*.cs') {
    if ($file.Name -eq 'AssemblyInfo.cs') { continue }
    # PublicAPI is an editor annotation with no runtime role in the plugin.
    $source = [IO.File]::ReadAllText($file.FullName) -creplace '\bRestSharp\b','CiaPrivateRestSharp' -creplace '(?m)^[ \t]*(using JetBrains\.Annotations;|\[PublicAPI\])[ \t]*\r?$', ''
    $source = '#nullable enable' + [Environment]::NewLine + $source
    $syntax.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($source, $parse, $file.FullName))
}
$compiler = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$assembly = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('CIAResearch', $syntax, $refs, $compiler)
$issues = @($assembly.GetDiagnostics() | Where-Object Severity -eq Error)
if ($issues.Count) {
    foreach ($issue in $issues) { $issue.ToString() }
    exit 1
}
$build = $OutputDirectory
$null = New-Item -ItemType Directory -Path $build -Force
$stream = [IO.File]::Create((Join-Path $build 'CIAResearch.dll'))
$resources = $assembly.CreateDefaultWin32Resources($true, $true, $null, $null)
try {
    $result = $assembly.Emit($stream, $null, $null, $resources)
    if (!$result.Success) {
        $result.Diagnostics | Where-Object Severity -eq Error | ForEach-Object { $_.ToString() }
        exit 1
    }
} finally {
    $resources.Dispose()
    $stream.Dispose()
}
"Built CIAResearch.dll from $($syntax.Count) source files."
