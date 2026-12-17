# Android 版「华为分享」构建脚本
#
# 机器上没有 gradle，所以手工串 aapt2 -> javac -> d8 -> zipalign -> apksigner。
# 用法：pwsh -File build.ps1            （默认出 release 版）
#       pwsh -File build.ps1 -SkipRust  （只重编 Java/资源，省时间）

param(
    [switch]$SkipRust,
    [string]$OutName = "HuaweiShare-android.apk",

    # Android SDK 根目录。留空则依次找 ANDROID_HOME / ANDROID_SDK_ROOT /
    # %LOCALAPPDATA%\Android\Sdk。
    [string]$Sdk,

    # NDK 的 llvm\prebuilt\windows-x86_64\bin 目录。留空则找
    # ANDROID_NDK_HOME / ANDROID_NDK_ROOT，再退回 SDK 下的 ndk\<版本>\...
    [string]$NdkBin,

    [string]$BuildToolsVersion = "36.0.0",
    [string]$PlatformVersion   = "android-37.0"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

# ---- 定位 SDK ----
if (-not $Sdk) {
    foreach ($c in @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT,
                     (Join-Path $env:LOCALAPPDATA "Android\Sdk"))) {
        if ($c -and (Test-Path $c)) { $Sdk = $c; break }
    }
}
if (-not $Sdk -or -not (Test-Path $Sdk)) {
    throw "找不到 Android SDK。用 -Sdk <路径> 指定，或设置 ANDROID_HOME。"
}
$sdk = $Sdk

# ---- 定位 NDK 的 bin ----
if (-not $NdkBin) {
    foreach ($c in @($env:ANDROID_NDK_HOME, $env:ANDROID_NDK_ROOT)) {
        if ($c -and (Test-Path (Join-Path $c "toolchains\llvm\prebuilt\windows-x86_64\bin"))) {
            $NdkBin = Join-Path $c "toolchains\llvm\prebuilt\windows-x86_64\bin"; break
        }
    }
    if (-not $NdkBin) {
        $ndkRoot = Join-Path $sdk "ndk"
        if (Test-Path $ndkRoot) {
            $ver = Get-ChildItem $ndkRoot -Directory | Sort-Object Name -Descending | Select-Object -First 1
            if ($ver) { $NdkBin = Join-Path $ver.FullName "toolchains\llvm\prebuilt\windows-x86_64\bin" }
        }
    }
}
if (-not $SkipRust -and (-not $NdkBin -or -not (Test-Path $NdkBin))) {
    throw "找不到 NDK。用 -NdkBin <路径> 指定，或设置 ANDROID_NDK_HOME；只编 Java 可加 -SkipRust。"
}

$buildTools = Join-Path $sdk "build-tools\$BuildToolsVersion"
$androidJar = Join-Path $sdk "platforms\$PlatformVersion\android.jar"
if (-not (Test-Path $androidJar)) { throw "找不到 $androidJar（请装 platforms;$PlatformVersion）" }

$appMain   = Join-Path $root "app\src\main"
$resDir    = Join-Path $appMain "res"
$assetsDir = Join-Path $appMain "assets"
$manifest  = Join-Path $appMain "AndroidManifest.xml"
$javaDir   = Join-Path $appMain "java"

$work   = Join-Path $root "build"
$genDir = Join-Path $work "gen"
$clsDir = Join-Path $work "classes"
$dexDir = Join-Path $work "dex"
$libDir = Join-Path $appMain "jniLibs\arm64-v8a"

foreach ($d in @($work, $genDir, $clsDir, $dexDir)) {
    if (Test-Path $d) { Remove-Item $d -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $d | Out-Null
}
New-Item -ItemType Directory -Force -Path $libDir | Out-Null
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null

# ---------- 1. Rust ----------
if (-not $SkipRust) {
    Write-Host "==> 交叉编译 Rust 协议层 (arm64-v8a)" -ForegroundColor Cyan
    $env:PATH = "$NdkBin;$env:USERPROFILE\.cargo\bin;$env:PATH"
    $env:CC_aarch64_linux_android  = Join-Path $NdkBin "aarch64-linux-android31-clang.cmd"
    $env:AR_aarch64_linux_android  = Join-Path $NdkBin "llvm-ar.exe"
    Push-Location (Join-Path $root "rust")
    try {
        & cargo build --lib --target aarch64-linux-android --release
        if ($LASTEXITCODE -ne 0) { throw "cargo 构建失败" }
    } finally {
        Pop-Location
    }
}

$so = Join-Path $root "rust\target\aarch64-linux-android\release\libhishare_mobile.so"
if (-not (Test-Path $so)) { throw "找不到 $so，先跑一次不带 -SkipRust 的构建" }
Copy-Item $so (Join-Path $libDir "libhishare_mobile.so") -Force
Write-Host ("    libhishare_mobile.so  {0:N2} MB" -f ((Get-Item $so).Length / 1MB))

# ---------- 2. 资源 ----------
Write-Host "==> aapt2 compile/link" -ForegroundColor Cyan
$flatZip = Join-Path $work "res.zip"
& (Join-Path $buildTools "aapt2.exe") compile --dir $resDir -o $flatZip
if ($LASTEXITCODE -ne 0) { throw "aapt2 compile 失败" }

$unsigned = Join-Path $work "unsigned.apk"
& (Join-Path $buildTools "aapt2.exe") link `
    -o $unsigned `
    -I $androidJar `
    --manifest $manifest `
    -A $assetsDir `
    --java $genDir `
    --min-sdk-version 21 `
    --target-sdk-version 31 `
    --version-code 4 `
    --version-name "0.3.1" `
    $flatZip
if ($LASTEXITCODE -ne 0) { throw "aapt2 link 失败" }

# ---------- 3. Java ----------
Write-Host "==> javac" -ForegroundColor Cyan
$sources = Get-ChildItem $javaDir -Recurse -Filter *.java | ForEach-Object { $_.FullName }
$genSources = @()
if (Test-Path $genDir) {
    $genSources = Get-ChildItem $genDir -Recurse -Filter *.java -ErrorAction SilentlyContinue |
        ForEach-Object { $_.FullName }
}
$allSources = @($sources) + @($genSources)
$argFile = Join-Path $work "javac.args"
$allSources | ForEach-Object { '"' + ($_ -replace '\\', '/') + '"' } |
    Set-Content $argFile -Encoding ascii

# 不能用 -bootclasspath android.jar：那会把 java.lang.invoke.LambdaMetafactory 挡掉，
# lambda 全编不过。改把 android.jar 放 classpath，让 lambda 的元工厂来自 JDK。
# 后续 d8 会把 lambda 脱糖成匿名类，最终产物仍兼容 API 21。
& javac -source 8 -target 8 -encoding UTF-8 `
    -classpath $androidJar `
    -d $clsDir -nowarn "@$argFile" 2>&1 | Where-Object { $_ -notmatch '^Note:|警告|warning' }
if ($LASTEXITCODE -ne 0) { throw "javac 失败" }

# ---------- 4. dex ----------
Write-Host "==> d8" -ForegroundColor Cyan
$classFiles = Get-ChildItem $clsDir -Recurse -Filter *.class | ForEach-Object { $_.FullName }
& (Join-Path $buildTools "d8.bat") --lib $androidJar --min-api 21 `
    --output $dexDir --release @classFiles
if ($LASTEXITCODE -ne 0) { throw "d8 失败" }

# ---------- 5. 打包 ----------
Write-Host "==> 打包" -ForegroundColor Cyan
Add-Type -AssemblyName System.IO.Compression.FileSystem
$packed = Join-Path $work "packed.apk"
Copy-Item $unsigned $packed -Force

$zip = [System.IO.Compression.ZipFile]::Open($packed, 'Update')
try {
    $dexFile = Join-Path $dexDir "classes.dex"
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $zip, $dexFile, "classes.dex", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null

    $libFile = Join-Path $libDir "libhishare_mobile.so"
    [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
        $zip, $libFile, "lib/arm64-v8a/libhishare_mobile.so",
        [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
} finally {
    $zip.Dispose()
}

# ---------- 6. 对齐 + 签名 ----------
Write-Host "==> zipalign + apksigner" -ForegroundColor Cyan
$aligned = Join-Path $work "aligned.apk"
& (Join-Path $buildTools "zipalign.exe") -f -p 4 $packed $aligned
if ($LASTEXITCODE -ne 0) { throw "zipalign 失败" }

$ks = Join-Path $env:USERPROFILE ".android\debug.keystore"
if (-not (Test-Path $ks)) { throw "找不到调试签名库 $ks" }

$outApk = Join-Path $root $OutName
& (Join-Path $buildTools "apksigner.bat") sign `
    --ks $ks --ks-key-alias androiddebugkey `
    --ks-pass pass:android --key-pass pass:android `
    --min-sdk-version 21 `
    --out $outApk $aligned
if ($LASTEXITCODE -ne 0) { throw "apksigner 失败" }

& (Join-Path $buildTools "apksigner.bat") verify --min-sdk-version 21 $outApk
if ($LASTEXITCODE -ne 0) { throw "签名校验失败" }

Write-Host ""
Write-Host ("产物: {0}  ({1:N2} MB)" -f $outApk, ((Get-Item $outApk).Length / 1MB)) -ForegroundColor Green
(Get-FileHash $outApk -Algorithm MD5).Hash

