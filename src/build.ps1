# HuaweiShare 源码编译脚本
#
# 用法：
#   .\build.ps1 -AppDir "$env:LOCALAPPDATA\Programs\HuaweiShare"
#   .\build.ps1 -AppDir D:\hs\app -Csc D:\roslyn\tools\roslyn\x\tasks\net472\csc.exe -Out .\out\HuaweiShare.dll
#   .\build.ps1 -AppDir D:\hs\app -Roslyn 4.11.0
#
# 原理：XAML 全部预编译在 HuaweiShare.pri 里（二进制），不参与 C# 编译。
# 所以改代码只需要重编一个 HuaweiShare.dll，覆盖到程序目录即可，不用碰 pri。
# 参考程序里那堆 Microsoft.UI.Xaml.dll / WinRT.Runtime.dll 就是编译时的引用来源。

[CmdletBinding()]
param(
    # 已安装的华为分享程序目录（提供运行时依赖，也是引用的来源）
    [Parameter(Mandatory = $true)][string]$AppDir,

    # csc.exe 路径。留空则按 -Roslyn 版本自动找
    [string]$Csc,

    # 输出路径。默认在脚本同级 out 目录
    [string]$Out,

    # 源码根目录。默认脚本所在目录
    [string]$SrcDir = $PSScriptRoot,

    # 找不到 csc 时，用这个 NuGet 版本自动下载 Microsoft.Net.Compilers.Toolset
    [string]$Roslyn = '4.11.0',

    # 生成新的响应文件，而不是复用 build.rsp
    [switch]$RefreshRsp,

    # 只生成响应文件、不编译
    [switch]$RspOnly
)

$ErrorActionPreference = 'Stop'
$sep = [IO.Path]::DirectorySeparatorChar

function Resolve-FullPath([string]$p, [string]$baseDir) {
    if ([string]::IsNullOrWhiteSpace($p)) { return $p }
    if ([IO.Path]::IsPathRooted($p)) { return [IO.Path]::GetFullPath($p) }
    return [IO.Path]::GetFullPath((Join-Path $baseDir $p))
}

$AppDir = Resolve-FullPath $AppDir $PWD
if (-not (Test-Path $AppDir)) { throw "程序目录不存在：$AppDir" }
if (-not (Test-Path (Join-Path $AppDir 'HuaweiShare.exe'))) {
    throw "这看起来不是华为分享的程序目录（缺 HuaweiShare.exe）：$AppDir"
}

$SrcDir = Resolve-FullPath $SrcDir $PWD
if (-not $Out) { $Out = Join-Path (Join-Path $SrcDir 'out') 'HuaweiShare.dll' }
$Out = Resolve-FullPath $Out $PWD
$outDir = Split-Path -Parent $Out
if (-not (Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

# ---- 找 csc ----
function Find-Csc([string]$explicit, [string]$roslynVersion) {
    if ($explicit) {
        $e = Resolve-FullPath $explicit $PWD
        if (-not (Test-Path $e)) { throw "指定的 csc 不存在：$e" }
        return $e
    }

    # 1) .NET Framework 自带的 csc（Windows 一定有，但版本老，langversion 上限 5）
    #    只在源码不需要新语法时可用，实际优先用 Roslyn。
    # 2) 之前下过的 NuGet 包
    $cacheRoot = Join-Path $env:LOCALAPPDATA 'HuaweiShareBuild'
    foreach ($cand in @(
            (Join-Path $cacheRoot "Microsoft.Net.Compilers.Toolset.$roslynVersion\tasks\net472\csc.exe"),
            (Join-Path $cacheRoot "Microsoft.Net.Compilers.Toolset.$roslynVersion\tools\roslyn\x\tasks\net472\csc.exe")
        )) {
        if (Test-Path $cand) { return $cand }
    }

    # 3) 直接从 nuget.org 下 Microsoft.Net.Compilers.Toolset（不需要装 nuget.exe）
    Write-Host "下载 Microsoft.Net.Compilers.Toolset $roslynVersion ..."
    if (-not (Test-Path $cacheRoot)) { New-Item -ItemType Directory -Path $cacheRoot -Force | Out-Null }
    $nupkg = Join-Path $cacheRoot "toolset.$roslynVersion.nupkg"
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $url = "https://www.nuget.org/api/v2/package/Microsoft.Net.Compilers.Toolset/$roslynVersion"
    try {
        Invoke-WebRequest -Uri $url -OutFile $nupkg -UseBasicParsing
    } catch {
        throw "下载 csc 失败：$($_.Exception.Message)`n请用 -Csc 指定 csc.exe 的完整路径。"
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $dest = Join-Path $cacheRoot "Microsoft.Net.Compilers.Toolset.$roslynVersion"
    if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest -Force | Out-Null }
    [System.IO.Compression.ZipFile]::ExtractToDirectory($nupkg, $dest)

    # 4) 解压后按已知布局找
    foreach ($cand in @(
            (Join-Path $dest "tasks\net472\csc.exe"),
            (Join-Path $dest "tools\roslyn\x\tasks\net472\csc.exe"),
            (Join-Path $dest "build\Microsoft.Net.Compilers.Toolset\tasks\net472\csc.exe")
        )) {
        if (Test-Path $cand) { return $cand }
    }
    throw "下载完还是没找到 csc.exe，请用 -Csc 手动指定"
}

$Csc = Find-Csc $Csc $Roslyn
Write-Host "csc     : $Csc"
Write-Host "程序目录: $AppDir"
Write-Host "源码目录: $SrcDir"
Write-Host "输出    : $Out"

# ---- 收集源文件 ----
$srcRoots = @('HuaweiShare', 'HuaweiShare.Services', 'HuaweiShare.Views',
    'HuaweiShare.HuaweiShare_XamlTypeInfo', 'Properties',
    'Microsoft.Windows.ApplicationModel.WindowsAppRuntime.Common',
    'Microsoft.Windows.Foundation.UndockedRegFreeWinRTCS',
    'WinRT.HuaweiShareGenericHelpers', 'WinRT.HuaweiShareVtableClasses')

$files = New-Object System.Collections.Generic.List[string]
foreach ($root in $srcRoots) {
    $dir = Join-Path $SrcDir $root
    if (-not (Test-Path $dir)) { continue }
    Get-ChildItem $dir -Recurse -Filter *.cs -File | ForEach-Object { $files.Add($_.FullName) }
}
if ($files.Count -eq 0) { throw "在 $SrcDir 下没找到 .cs 源文件" }

# ---- 收集引用 ----
# 用程序目录里的 dll。必须排除 HuaweiShare.dll 自身（CS0436 类型冲突），
# 也要排除 native dll（不是托管程序集，csc 会报错）。
$refs = New-Object System.Collections.Generic.List[string]
Get-ChildItem $AppDir -Filter *.dll -File | ForEach-Object {
    if ($_.Name -eq 'HuaweiShare.dll') { return }
    try {
        $asm = [System.Reflection.AssemblyName]::GetAssemblyName($_.FullName)
        if ($asm) { $refs.Add($_.FullName) }
    } catch {
        # 抛异常 = 不是托管程序集（native dll），跳过
    }
}
if ($refs.Count -eq 0) { throw "程序目录里没有可用的托管 dll" }

# ---- 写响应文件 ----
$rsp = Join-Path $SrcDir 'build.rsp'
if ($RefreshRsp -or -not (Test-Path $rsp)) {
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add('-nologo')
    $lines.Add('-target:exe')
    $lines.Add('-langversion:12.0')
    $lines.Add('-unsafe')
    $lines.Add('-nostdlib+')
    $lines.Add('-debug-')
    $lines.Add('-optimize+')
    $lines.Add('-nowarn:1591,0618,0168,0219,0414,0649,8632,0436,1701,1702,8629,0169')
    $lines.Add('-out:"' + $Out + '"')
    foreach ($r in $refs) { $lines.Add('-r:"' + $r + '"') }
    foreach ($f in $files) { $lines.Add('"' + $f + '"') }
    Set-Content -Path $rsp -Value $lines -Encoding UTF8
    Write-Host "已生成响应文件：$rsp（$($refs.Count) 个引用，$($files.Count) 个源文件）"
} else {
    Write-Host "复用响应文件：$rsp（想重新生成加 -RefreshRsp）"
}

if ($RspOnly) { return $rsp }

# ---- 编译 ----
# 注意：所有 -r: 和源文件路径必须带双引号，否则路径里有空格就 CS2005。
$cscDir = Split-Path -Parent $Csc
Push-Location $SrcDir
try {
    & $Csc "@$rsp"
    $code = $LASTEXITCODE
} finally { Pop-Location }

if ($code -ne 0) { throw "编译失败，csc 退出码 $code" }
if (-not (Test-Path $Out)) { throw "csc 说成功了但没产出 $Out" }

$size = (Get-Item $Out).Length
Write-Host ""
Write-Host "编译成功：$Out（$size 字节）"
Write-Host ""
Write-Host "部署：先退出华为分享，再覆盖到程序目录，然后启动。"
Write-Host "  Stop-Process -Name HuaweiShare -Force -ErrorAction SilentlyContinue"
Write-Host "  Copy-Item `"$Out`" `"$(Join-Path $AppDir 'HuaweiShare.dll')`" -Force"
Write-Host "  Start-Process `"$(Join-Path $AppDir 'HuaweiShare.exe')`""
Write-Host ""
Write-Host "如果提示 dll 被占用：把旧 dll 改名再拷（正在退出的进程会拖一会儿才释放句柄）"
Write-Host "  Move-Item `"$(Join-Path $AppDir 'HuaweiShare.dll')`" `"...dll.old`" -Force"
return $Out
