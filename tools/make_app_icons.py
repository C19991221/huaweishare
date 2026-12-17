"""生成华为分享的应用图标（Android mipmap + 自适应前景 + Windows app.ico）。

单一设计源：蓝青渐变圆角方块 + 白色圆头双向传输箭头。
用法：python tools/make_app_icons.py
"""

from __future__ import annotations

import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = Path(__file__).resolve().parent.parent
ANDROID_RES = REPO / "android" / "app" / "src" / "main" / "res"
WINDOWS_ICO = REPO / "src" / "app.ico"

# ---------------------------------------------------------------- 设计参数（1024 画布）
CANVAS = 1024
SS = 4  # 超采样倍数
SQUARE_BOUNDS = (44, 44, 980, 980)
SQUARE_RADIUS = 228

# 渐变：左上亮蓝 -> 中段宝蓝 -> 右下深蓝
STOPS = [
    (0.00, (62, 165, 255)),
    (0.45, (37, 99, 235)),
    (1.00, (23, 54, 184)),
]

# 双向传输箭头（圆头圆角折线）——坐标是 1024 画布、未超采样
STROKE = 90
ARROWS = [
    # 上箭头（向右）
    [(270, 410), (655, 410)],
    [(612, 302), (752, 410), (612, 518)],
    # 下箭头（向左）
    [(754, 614), (369, 614)],
    [(412, 506), (272, 614), (412, 722)],
]


def _gradient_background(size: int) -> Image.Image:
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    t = (x + y) / (2.0 * (size - 1))
    out = np.zeros((size, size, 3), dtype=np.float32)
    for i in range(len(STOPS) - 1):
        t0, c0 = STOPS[i]
        t1, c1 = STOPS[i + 1]
        mask = (t >= t0) & (t <= t1)
        f = np.clip((t - t0) / (t1 - t0), 0, 1)[..., None]
        seg = np.array(c0, dtype=np.float32) * (1 - f) + np.array(c1, dtype=np.float32) * f
        out[mask] = seg[mask]

    # 左上高光（柔和径向光）
    cx, cy = 0.28 * size, 0.20 * size
    d = np.sqrt((x - cx) ** 2 + (y - cy) ** 2) / (0.78 * size)
    glow = np.clip(1.0 - d, 0, 1) ** 2 * 0.26
    out = out * (1 - glow[..., None]) + 255.0 * glow[..., None]

    # 右下轻微压暗，增加体积感
    vig = np.clip((t - 0.55) / 0.45, 0, 1) ** 1.6 * 0.22
    out = out * (1 - vig[..., None])

    rgb = np.clip(out, 0, 255).astype(np.uint8)
    alpha = np.full((size, size), 255, dtype=np.uint8)
    return Image.fromarray(np.dstack([rgb, alpha]), "RGBA")


def _rounded_mask(size: int, bounds, radius: int) -> Image.Image:
    m = Image.new("L", (size * SS, size * SS), 0)
    d = ImageDraw.Draw(m)
    x0, y0, x1, y1 = [v * SS for v in bounds]
    d.rounded_rectangle((x0, y0, x1, y1), radius=radius * SS, fill=255)
    return m.resize((size, size), Image.LANCZOS)


def _circle_mask(size: int) -> Image.Image:
    m = Image.new("L", (size * SS, size * SS), 0)
    d = ImageDraw.Draw(m)
    d.ellipse((0, 0, size * SS - 1, size * SS - 1), fill=255)
    return m.resize((size, size), Image.LANCZOS)


def _draw_arrow_layer(size: int, color: tuple[int, int, int, int]) -> Image.Image:
    layer = Image.new("RGBA", (size * SS, size * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    w = STROKE * SS
    r = w // 2
    for pts in ARROWS:
        scaled = [(px * SS, py * SS) for px, py in pts]
        d.line(scaled, fill=color, width=w, joint="curve")
        for px, py in scaled:
            d.ellipse((px - r, py - r, px + r, py + r), fill=color)
    return layer.resize((size, size), Image.LANCZOS)


def _compose_base(size: int = CANVAS) -> Image.Image:
    bg = _gradient_background(size)

    # 箭头阴影
    shadow = _draw_arrow_layer(size, (10, 30, 120, 120)).filter(ImageFilter.GaussianBlur(20))
    shadow = Image.fromarray(np.roll(np.array(shadow), 18, axis=0))

    arrows = _draw_arrow_layer(size, (255, 255, 255, 255))

    icon = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    icon.alpha_composite(bg)
    icon.alpha_composite(shadow)
    icon.alpha_composite(arrows)
    return icon


def _compose_square(size: int = CANVAS) -> Image.Image:
    icon = _compose_base(size)

    # 内侧细高光描边
    border = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    bd = ImageDraw.Draw(border)
    x0, y0, x1, y1 = SQUARE_BOUNDS
    bd.rounded_rectangle(
        (x0 + 12, y0 + 12, x1 - 12, y1 - 12),
        radius=SQUARE_RADIUS - 10,
        outline=(255, 255, 255, 70),
        width=7,
    )
    border = border.filter(ImageFilter.GaussianBlur(1.2))
    icon.alpha_composite(border)

    icon.putalpha(_rounded_mask(size, SQUARE_BOUNDS, SQUARE_RADIUS))
    return icon


def _compose_round(size: int = CANVAS) -> Image.Image:
    out = _compose_base(size)
    out.putalpha(_circle_mask(size))
    return out


# ---------------------------------------------------------------- Android 资源
ANDROID_SIZES = {
    "mdpi": 48,
    "hdpi": 72,
    "xhdpi": 96,
    "xxhdpi": 144,
    "xxxhdpi": 192,
}


def write_android(square: Image.Image, round_: Image.Image) -> None:
    for density, px in ANDROID_SIZES.items():
        d = ANDROID_RES / f"mipmap-{density}"
        d.mkdir(parents=True, exist_ok=True)
        square.resize((px, px), Image.LANCZOS).save(d / "ic_launcher.png")
        round_.resize((px, px), Image.LANCZOS).save(d / "ic_launcher_round.png")
    print("已写入 Android mipmap 图标（5 档密度 × 方形/圆形）")


ADAPTIVE_FOREGROUND = """<?xml version="1.0" encoding="utf-8"?>
<!-- 由 tools/make_app_icons.py 生成，别手改。 -->
<vector xmlns:android="http://schemas.android.com/apk/res/android"
    android:width="108dp"
    android:height="108dp"
    android:viewportWidth="108"
    android:viewportHeight="108">
    <path
        android:pathData="M28.48,43.24 L69.08,43.24 M64.55,31.85 L79.31,43.24 L64.55,54.63"
        android:strokeColor="#FFFFFF"
        android:strokeWidth="9.5"
        android:strokeLineCap="round"
        android:strokeLineJoin="round" />
    <path
        android:pathData="M79.52,64.76 L38.92,64.76 M43.45,53.36 L28.69,64.76 L43.45,76.15"
        android:strokeColor="#FFFFFF"
        android:strokeWidth="9.5"
        android:strokeLineCap="round"
        android:strokeLineJoin="round" />
</vector>
"""

ADAPTIVE_BACKGROUND = """<?xml version="1.0" encoding="utf-8"?>
<!-- 由 tools/make_app_icons.py 生成，别手改。 -->
<shape xmlns:android="http://schemas.android.com/apk/res/android"
    android:shape="rectangle">
    <gradient
        android:angle="315"
        android:startColor="#3EA5FF"
        android:centerColor="#2563EB"
        android:endColor="#1736B8"
        android:type="linear" />
</shape>
"""

ADAPTIVE_ICON = """<?xml version="1.0" encoding="utf-8"?>
<adaptive-icon xmlns:android="http://schemas.android.com/apk/res/android">
    <background android:drawable="@drawable/ic_launcher_background" />
    <foreground android:drawable="@drawable/ic_launcher_foreground" />
</adaptive-icon>
"""


def write_android_adaptive() -> None:
    d = ANDROID_RES / "drawable"
    d.mkdir(parents=True, exist_ok=True)
    (d / "ic_launcher_foreground.xml").write_text(ADAPTIVE_FOREGROUND, encoding="utf-8")
    (d / "ic_launcher_background.xml").write_text(ADAPTIVE_BACKGROUND, encoding="utf-8")
    anydpi = ANDROID_RES / "mipmap-anydpi-v26"
    anydpi.mkdir(parents=True, exist_ok=True)
    (anydpi / "ic_launcher.xml").write_text(ADAPTIVE_ICON, encoding="utf-8")
    (anydpi / "ic_launcher_round.xml").write_text(ADAPTIVE_ICON, encoding="utf-8")
    print("已写入 Android 自适应图标（矢量前景 + 渐变背景）")


# ---------------------------------------------------------------- Windows ICO
ICO_SIZES = [(16, 16), (20, 20), (24, 24), (32, 32), (40, 40), (48, 48), (64, 64), (128, 128), (256, 256)]
TRAY_ICO_SIZES = [(16, 16), (20, 20), (24, 24), (32, 32), (48, 48), (64, 64), (256, 256)]
WINDOWS_DARK = (255, 255, 255, 255)
WINDOWS_LIGHT = (17, 24, 39, 255)


def write_windows(square: Image.Image) -> None:
    WINDOWS_ICO.parent.mkdir(parents=True, exist_ok=True)
    square.save(
        WINDOWS_ICO,
        format="ICO",
        sizes=ICO_SIZES,
    )
    print(f"已写入 Windows 图标 {WINDOWS_ICO}")


def _compose_tray(color: tuple[int, int, int, int]) -> Image.Image:
    """托盘/右键菜单用的单色双向箭头（透明底），裁剪到内容以适配小尺寸。"""
    glyph = Image.new("RGBA", (CANVAS * SS, CANVAS * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(glyph)
    w = STROKE * SS * 14 // 10
    r = w // 2
    for pts in ARROWS:
        scaled = [(px * SS, py * SS) for px, py in pts]
        d.line(scaled, fill=color, width=w, joint="curve")
        for px, py in scaled:
            d.ellipse((px - r, py - r, px + r, py + r), fill=color)
    bbox = glyph.getbbox()
    glyph = glyph.crop(bbox)
    side = max(glyph.width, glyph.height)
    out = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    out.alpha_composite(glyph, ((side - glyph.width) // 2, (side - glyph.height) // 2))
    return out.resize((CANVAS, CANVAS), Image.LANCZOS)


def write_windows_assets(dest: Path, square: Image.Image) -> None:
    """写入运行时 Assets 目录（主图标、右键菜单图标、深浅主题托盘图标）。"""
    dest.mkdir(parents=True, exist_ok=True)
    square.save(dest / "HuaweiShare.ico", format="ICO", sizes=ICO_SIZES)
    square.save(dest / "Menu-App.ico", format="ICO", sizes=ICO_SIZES)
    _compose_tray(WINDOWS_DARK).save(dest / "Menu-Dark.ico", format="ICO", sizes=TRAY_ICO_SIZES)
    _compose_tray(WINDOWS_LIGHT).save(dest / "Menu-Light.ico", format="ICO", sizes=TRAY_ICO_SIZES)
    for name, px in (("Square150x150Logo.png", 150), ("Square44x44Logo.png", 44), ("StoreLogo.png", 50)):
        square.resize((px, px), Image.LANCZOS).save(dest / name)
    print(f"已写入 Windows 运行时图标 {dest}")


def write_preview(square: Image.Image, round_: Image.Image) -> None:
    work = REPO.parent / "_work"
    work.mkdir(parents=True, exist_ok=True)
    square.save(work / "icon_new_1024.png")
    round_.save(work / "icon_new_round_1024.png")
    sheet = Image.new("RGBA", (1080, 400), (255, 255, 255, 255))
    x = 30
    for px in (256, 128, 96, 72, 48, 32, 24, 16):
        sheet.alpha_composite(square.resize((px, px), Image.LANCZOS), (x, (400 - px) // 2))
        x += px + 24
    sheet.save(work / "icon_new_sizes.png")
    print("已写入预览图到 _work/")


def main() -> None:
    parser = argparse.ArgumentParser(description="生成华为分享图标")
    parser.add_argument(
        "--windows-assets",
        type=Path,
        default=None,
        help="可选的运行时 Assets 目录（生成 HuaweiShare.ico / Menu-*.ico / Logo png）",
    )
    args = parser.parse_args()
    square = _compose_square()
    round_ = _compose_round()
    write_android(square, round_)
    write_android_adaptive()
    write_windows(square)
    write_preview(square, round_)
    if args.windows_assets:
        write_windows_assets(args.windows_assets, square)


if __name__ == "__main__":
    main()
