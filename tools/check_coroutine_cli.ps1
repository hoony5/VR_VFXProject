#requires -Version 7.0
param(
    [Parameter(Mandatory = $true)]
    [string]$UnityReferenceProject
)

# Reuse existing Unity metadata; never invoke Unity, MSBuild or Emit.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$projectPath = (Resolve-Path -LiteralPath $UnityReferenceProject).Path
$projectDirectory = Split-Path -Parent $projectPath
[xml]$project = [IO.File]::ReadAllText($projectPath)
$dotnet = (Get-Command dotnet -ErrorAction Stop).Source
$sdk = (& $dotnet --version).Trim()
$roslyn = Join-Path (Split-Path -Parent $dotnet) "sdk/$sdk/Roslyn/bincore"
Add-Type -Path (Join-Path $roslyn 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $roslyn 'Microsoft.CodeAnalysis.CSharp.dll')

$options = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp9).WithPreprocessorSymbols([string[]]@('UNITY_EDITOR'))
$compileOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithConcurrentBuild($false)
$cancel = [Threading.CancellationToken]::None
$required = @('netstandard','mscorlib','System.Runtime','System.Threading.Tasks','UnityEngine.CoreModule','nunit.framework')
$references = @{}
foreach ($item in $project.SelectNodes("//*[local-name()='Reference']")) {
    if ($required -notcontains $item.Include -and $item.Include -ne 'UnityEngine.SharedInternalsModule') { continue }
    $path = $item.HintPath
    if (![IO.Path]::IsPathRooted($path)) { $path = Join-Path $projectDirectory $path }
    $references[$item.Include] = [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile(
        (Resolve-Path -LiteralPath $path).Path)
}
foreach ($name in $required) {
    if (!$references.ContainsKey($name)) { throw "Required reference missing: $name" }
}

function Check-Sources([string]$name, [string]$directory, [Microsoft.CodeAnalysis.MetadataReference[]]$refs) {
    $files = @(Get-ChildItem -LiteralPath (Join-Path $root $directory) -Filter '*.cs' -File | Sort-Object Name)
    if ($files.Count -eq 0) { throw "No source files: $directory" }
    [Microsoft.CodeAnalysis.SyntaxTree[]]$trees = @($files | ForEach-Object {
        [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
            [IO.File]::ReadAllText($_.FullName), $options, $_.FullName, [Text.Encoding]::UTF8, $cancel)
    })
    $analysis = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name, $trees, $refs, $compileOptions)
    $errors = @($analysis.GetDiagnostics($cancel) | Where-Object Severity -eq 'Error')
    if ($errors.Count) {
        $errors | Select-Object -First 30 | ForEach-Object { Write-Host $_.ToString() }
        throw "$name : $($errors.Count) diagnostic errors"
    }
    Write-Host "PASS ${name}: $($files.Count) sources (no-emit syntax and semantic diagnostics)"
    return $analysis
}

$runtimeRefs = @($references.GetEnumerator() | Where-Object Key -ne 'nunit.framework' | ForEach-Object Value)
$runtime = Check-Sources 'CustomCoroutine' 'CustomCoroutine' $runtimeRefs
$testRefs = $runtimeRefs + $references['nunit.framework'] + $runtime.ToMetadataReference()
$null = Check-Sources 'CustomCoroutine.Tests' 'Tests/Editor' $testRefs
Write-Output 'No editor, build, assembly emission or test execution.'
