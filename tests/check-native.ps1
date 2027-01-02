[CmdletBinding()]
param([Parameter(Mandatory)][string]$GameDir)
$ErrorActionPreference = 'Stop'
$loader = Join-Path $GameDir 'BepInEx'
Add-Type -Path (Join-Path $loader 'core/Mono.Cecil.dll')
$native = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $loader 'plugins/OC2DIYLevel/OC2DIYLevel.dll'))
function Get-NativeType([string]$name) {
    $types = @($native.MainModule.Types | Where-Object Name -EQ $name)
    if ($types.Count -ne 1) { throw "Missing or ambiguous type $name" }
    return $types[0]
}
function Test-NativeCall($type, [string]$method, [string]$call) {
    $body = ($type.Methods | Where-Object Name -EQ $method).Body
    $matchesFound = @($body.Instructions | Where-Object { [string]$_.Operand -eq $call })
    if ($matchesFound.Count -ne 1) { throw "Unexpected call count in $method for $call" }
}
try {
    $manager = Get-NativeType 'DIYLevelAssetBundleManager'
    $catalog = Get-NativeType 'LevelSetCatalog'
    Test-NativeCall $manager 'Initialize' 'System.IO.FileInfo[] System.IO.DirectoryInfo::GetFiles(System.String)'
    Test-NativeCall $catalog 'Scan' 'System.String[] System.IO.Directory::GetDirectories(System.String)'
    $iterator = $catalog.NestedTypes | Where-Object Name -Like '<Generate>*'
    Test-NativeCall $iterator 'MoveNext' 'T17DialogBox T17DialogBoxManager::GetDialog(System.Boolean)'
    $contract = @{
        DIYLevelAssetBundleManager = 'Initialize','FinishProfile','get_IsInitialized','get_levelSetInfos','ReleaseSession','LoadWorldMapClientPatch'
        LevelSetCatalog = 'Scan','Generate'
        LevelSetLoader = 'Begin','Release'
        InfoBundle = 'Load','LoadResident','Dispose','set_Error'
        DIYLevelEntryUI = 'OnLevelSetSelected','AddUI'
        DIYLevelCommunication = 'BeginLevelSetCheck'
        LevelConfigSetup = 'Populate'
    }
    foreach ($name in $contract.Keys) {
        $type = Get-NativeType $name
        foreach ($method in $contract[$name]) {
            if (@($type.Methods | Where-Object Name -EQ $method).Count -ne 1) { throw "Missing or ambiguous $name.$method" }
        }
    }
    foreach ($field in 'DIYLevelAssetBundleManager.catalog','InfoBundle.residentBundles','LevelSetLoader.source','DIYLevelEntryUI.levelSetSelectionMenu') {
        $owner,$member = $field.Split('.')
        if ((Get-NativeType $owner).Fields.Name -notcontains $member) { throw "Missing field $field" }
    }
    Write-Host 'PASS native hooks, field names and three IL call sites'
} finally { $native.Dispose() }
