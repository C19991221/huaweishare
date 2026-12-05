# 生成设备类型图标（电脑 / 手机 / 平板 / 未知），给 App 的设备列表用。
#
# 为什么不用 emoji：💻 在鸿蒙的字体里是 MacBook 造型、📱 是 iPhone 造型，
# 而 📟 甚至没有对应字形——用户看到的「MAC 图标」「iPhone 图标」就是它们。
# 所以改成自己画的矢量图：彩色圆角底 + 白色简笔轮廓，和系统「华为分享」的
# ic_pc_icon / ic_phone_icon / ic_pad_icon 视觉语言一致（同一套 Material 风格，
# 不复制华为的版权素材）。
#
# 画法约定（改形状时守住这几条，别退回「顶满整个方块」那种挤法）：
#   * 24x24 viewport；底色圆角方块 (1,1)-(23,23)、半径 5 —— 四周留 1 单位外边距。
#   * 白色设备轮廓收在 (5,5)-(19,19) 的安全区里，离方块边缘还有 4 单位呼吸空间。
#   * 屏幕/听筒/home 条用「叠一层底色」挖出来（fill = 'bg'），
#     不用 evenOdd（各版本 VectorDrawable 表现不一致）。
#   * 外框壁厚统一 1.4：太厚会变成一块白板，太薄在 34dp 显示尺寸下会糊。
#   * 只有未知图标的问号用 stroke（API 21 起框架 VectorDrawable 就支持）。
#
# 形状全部用「矩形边界 + 圆角半径」描述，由 New-RoundRect 生成 pathData，
# 这样调参数时看得见具体的 left/top/right/bottom，不用手算 arc 的偏移。
param(
    [string]$OutDir = "$PSScriptRoot\..\app\src\main\res\drawable"
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# 底色沿用 App 现有的蓝/青/紫/灰，跟启动图一致。
$BgPc      = '#1F6FEB'
$BgPhone   = '#0E9F6E'
$BgTablet  = '#7C5CD6'
$BgUnknown = '#8B95A1'

function New-RoundRect {
    param([double]$Left, [double]$Top, [double]$Right, [double]$Bottom, [double]$Radius)
    # 统一按 3 位小数输出：双精度算出来的 8.000000000000002 这类尾巴会让 pathData
    # 又长又难读，虽然不影响渲染。
    $fmt = {
        param([double]$v)
        $s = [Math]::Round($v, 3).ToString([System.Globalization.CultureInfo]::InvariantCulture)
        if ($s -eq '-0') { $s = '0' }
        return $s
    }
    $w = $Right - $Left
    $h = $Bottom - $Top
    $r = [Math]::Min($Radius, [Math]::Min($w, $h) / 2)
    if ($r -le 0) {
        return ("M{0},{1}h{2}v{3}h-{2}z" -f (& $fmt $Left), (& $fmt $Top), (& $fmt $w), (& $fmt $h))
    }
    $x = $Left + $r
    # 起笔点在「上边、左边圆角结束处」，y 就是 top（不是 top+r）。
    $y = $Top
    $iw = $w - 2 * $r
    $ih = $h - 2 * $r
    $r3 = & $fmt $r
    # 从左上角弧的终点起笔：右 -> 右上角 -> 下 -> 右下角 -> 左 -> 左下角 -> 上 -> 左上角。
    return ("M{0},{1}h{2}a{3},{3} 0 0 1 {3},{3}v{4}a{3},{3} 0 0 1 -{3},{3}h-{2}a{3},{3} 0 0 1 -{3},-{3}v-{4}a{3},{3} 0 0 1 {3},-{3}z" -f `
            (& $fmt $x), (& $fmt $y), (& $fmt $iw), $r3, (& $fmt $ih))
}

# fill = 'bg' 表示「用这个图标自己的底色填」，也就是从白色外形里挖空。
$icons = [ordered]@{

    # 电脑：显示器（白框，挖空屏幕）+ 中间支颈 + 底部圆角横条底座。
    #   显示器 6.0..18.0 x 6.0..14.4，屏幕 7.4..16.6 x 7.4..13.0（四边壁厚 1.4）
    #   支颈 13.6..16.3，底座横条 16.3..17.9
    'device_pc' = @{ bg = $BgPc; paths = @(
        @{ d = (New-RoundRect 6.0 6.0 18.0 14.4 1.5) },
        @{ d = (New-RoundRect 7.4 7.4 16.6 13.0 0.6); fill = 'bg' },
        @{ d = (New-RoundRect 11.1 13.6 12.9 16.3 0.0) },
        @{ d = (New-RoundRect 8.9 16.3 15.1 17.9 0.8) }
    ) }

    # 手机：窄机身（白框，挖空屏幕）+ 顶部听筒槽 + 底部 home 条槽。
    #   机身 8.0..16.0 x 5.0..19.0（上下各留 4 单位）
    #   屏幕 9.4..14.6 x 6.7..17.2（左右壁厚 1.4，上方听筒带 1.7，下方 home 带 1.8）
    'device_phone' = @{ bg = $BgPhone; paths = @(
        @{ d = (New-RoundRect 8.0 5.0 16.0 19.0 1.8) },
        @{ d = (New-RoundRect 9.4 6.7 14.6 17.2 0.5); fill = 'bg' },
        @{ d = (New-RoundRect 11.1 5.65 12.9 6.25 0.3); fill = 'bg' },
        @{ d = (New-RoundRect 11.0 17.75 13.0 18.45 0.35); fill = 'bg' }
    ) }

    # 平板：横放的宽机身（白框，挖空屏幕）+ 底部 home 条槽。
    #   机身 5.2..18.8 x 7.4..16.6（13.6 x 9.2，明显比手机宽）
    #   屏幕 6.6..17.4 x 8.8..14.4（左右壁厚 1.4，下方 home 带 2.2）
    'device_tablet' = @{ bg = $BgTablet; paths = @(
        @{ d = (New-RoundRect 5.2 7.4 18.8 16.6 1.9) },
        @{ d = (New-RoundRect 6.6 8.8 17.4 14.4 0.6); fill = 'bg' },
        @{ d = (New-RoundRect 11.0 15.2 13.0 15.9 0.35); fill = 'bg' }
    ) }

    # 未知：白色问号（圆头钩 + 圆点），不带任何品牌暗示。
    'device_unknown' = @{ bg = $BgUnknown; paths = @(
        @{ d = 'M9.4,9.9C9.4,8.5 10.5,7.4 12.0,7.4C13.5,7.4 14.6,8.5 14.6,9.9C14.6,11.2 13.8,11.7 12.9,12.4C12.3,12.9 12.0,13.3 12.0,14.2'; fill = '#00000000'; stroke = '#FFFFFF'; sw = 1.7 },
        @{ d = (New-RoundRect 10.9 15.7 13.1 17.9 1.1) }
    ) }
}

function ConvertTo-PathXml {
    param($Path, [string]$Bg)
    $fill = '#FFFFFF'
    if ($Path.ContainsKey('fill')) { $fill = $Path.fill }
    if ($fill -eq 'bg') { $fill = $Bg }
    $a = @("android:fillColor=""$fill""")
    if ($Path.ContainsKey('stroke')) {
        $a += "android:strokeColor=""$($Path.stroke)"""
        $a += "android:strokeWidth=""$($Path.sw)"""
        $a += 'android:strokeLineCap="round"'
        $a += 'android:strokeLineJoin="round"'
    }
    return "<path $($a -join ' ') android:pathData=""$($Path.d)"" />"
}

# 底色圆角方块：从 (1,1) 到 (23,23)，半径 5 —— 不铺满 24x24，四周留 1 单位。
$bgPath = New-RoundRect 1 1 23 23 5

foreach ($name in $icons.Keys) {
    $spec = $icons[$name]
    $paths = ($spec.paths | ForEach-Object { ConvertTo-PathXml -Path $_ -Bg $spec.bg }) -join "`n    "
    $xml = @"
<?xml version="1.0" encoding="utf-8"?>
<!-- 由 tools/make_icons.ps1 生成，别手改。 -->
<vector xmlns:android="http://schemas.android.com/apk/res/android"
    android:width="40dp"
    android:height="40dp"
    android:viewportWidth="24"
    android:viewportHeight="24">
    <path
        android:fillColor="$($spec.bg)"
        android:pathData="$bgPath" />
    $paths
</vector>
"@
    $path = Join-Path $OutDir "$name.xml"
    Set-Content -Path $path -Value $xml -Encoding UTF8
    Write-Host "  $name.xml"
}
Write-Host "已生成 4 个设备图标到 $OutDir"
