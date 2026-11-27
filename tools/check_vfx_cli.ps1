#requires -Version 7.0
param(
    [Parameter(Mandatory = $true)][string]$UnityReferenceProject,
    [Parameter(Mandatory = $true)][string]$VfxRuntimeAssembly
)

# Source diagnostics only: reuse installed metadata, do not start Unity,
# restore packages, invoke MSBuild, or emit assemblies.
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

$parse = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion(
    [Microsoft.CodeAnalysis.CSharp.LanguageVersion]::CSharp9).WithPreprocessorSymbols([string[]]@('UNITY_EDITOR'))
$compile = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithConcurrentBuild($false)
$cancel = [Threading.CancellationToken]::None
$required = @('netstandard','mscorlib','System.Runtime','UnityEngine.CoreModule','UnityEngine.PhysicsModule',
    'UnityEngine.VFXModule','UnityEngine.IMGUIModule','UnityEngine.JSONSerializeModule','UnityEditor.CoreModule','nunit.framework')
$optional = @('System.Core','UnityEngine.SharedInternalsModule','UnityEngine.TextRenderingModule',
    'UnityEditor.IMGUIModule','UnityEditor.VFXModule')
$refs = @{}
foreach ($item in $project.SelectNodes("//*[local-name()='Reference']")) {
    if ($required -notcontains $item.Include -and $optional -notcontains $item.Include) { continue }
    $path = $item.HintPath
    if (![IO.Path]::IsPathRooted($path)) { $path = Join-Path $projectDirectory $path }
    $refs[$item.Include] = [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile(
        (Resolve-Path -LiteralPath $path).Path)
}
foreach ($name in $required) {
    if (!$refs.ContainsKey($name)) { throw "Required reference missing: $name" }
}
$refs['Unity.VisualEffectGraph.Runtime'] = [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile(
    (Resolve-Path -LiteralPath $VfxRuntimeAssembly).Path)

function Check-Sources([string]$name, [object[]]$files, [Microsoft.CodeAnalysis.MetadataReference[]]$references) {
    [Microsoft.CodeAnalysis.SyntaxTree[]]$trees = @($files | ForEach-Object {
        [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
            [IO.File]::ReadAllText($_.FullName), $parse, $_.FullName, [Text.Encoding]::UTF8, $cancel)
    })
    if (!$trees.Count) { throw "No source files: $name" }
    $analysis = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name, $trees, $references, $compile)
    $errors = @($analysis.GetDiagnostics($cancel) | Where-Object Severity -eq 'Error')
    if ($errors.Count) {
        $errors | Select-Object -First 30 | ForEach-Object { Write-Host $_.ToString() }
        throw "$name : $($errors.Count) diagnostic errors"
    }
    Write-Host "PASS ${name}: $($trees.Count) sources"
    return $analysis
}

$vfx = Join-Path $root 'VFX/VFXController'
$files = @(Get-ChildItem -LiteralPath $vfx -Recurse -File -Filter '*.cs' | Sort-Object FullName)
$runtimeFiles = @($files | Where-Object {$_.FullName -notmatch '[\\/]Editor[\\/]'})
$runtimeRefs = @($refs.GetEnumerator() | Where-Object {$_.Key -notmatch '^UnityEditor\.' -and $_.Key -ne 'nunit.framework'} | ForEach-Object Value)
$runtime = Check-Sources 'VFXController' $runtimeFiles $runtimeRefs
$editorFiles = @($files | Where-Object {$_.FullName -match '[\\/]Editor[\\/]'})
$editorRefs = @($refs.GetEnumerator() | Where-Object Key -ne 'nunit.framework' | ForEach-Object Value)
$null = Check-Sources 'VFXController.Editor' $editorFiles ($editorRefs + $runtime.ToMetadataReference())
$tests = @(Get-ChildItem -LiteralPath (Join-Path $root 'Tests/VFXEditor') -File -Filter '*.cs')
$null = Check-Sources 'VFXController.Tests' $tests ($editorRefs + $refs['nunit.framework'] + $runtime.ToMetadataReference())
Write-Output 'No editor, build, assembly emission or test execution.'
