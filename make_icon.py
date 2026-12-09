from PIL import Image, ImageDraw, ImageFilter
import numpy as np
import os

BASE = os.path.dirname(os.path.abspath(__file__))
S = 1024

# ---------- background: blue rounded square with a diagonal gradient ----------
yy, xx = np.mgrid[0:S, 0:S]
t = ((xx / S) * 0.55 + (yy / S) * 0.45).clip(0, 1)
c1 = np.array([0x5B, 0x7C, 0xFF])
c2 = np.array([0x27, 0x43, 0xD8])
rgb = (c1[None, None, :] * (1 - t[..., None]) + c2[None, None, :] * t[..., None]).astype(np.uint8)
grad = Image.fromarray(rgb, "RGB").convert("RGBA")

mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], radius=232, fill=255)
icon = Image.new("RGBA", (S, S), (0, 0, 0, 0))
icon.paste(grad, (0, 0), mask)

# soft light from the top-left
light = Image.new("RGBA", (S, S), (0, 0, 0, 0))
dl = ImageDraw.Draw(light)
dl.ellipse([-160, -260, 760, 520], fill=(255, 255, 255, 90))
light = light.filter(ImageFilter.GaussianBlur(150))
light.putalpha(Image.composite(light.getchannel("A"), Image.new("L", (S, S), 0), mask))
icon = Image.alpha_composite(icon, light)

# ---------- island pill shadow ----------
shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(shadow).rounded_rectangle([170, 372, 854, 700], radius=168, fill=(0, 0, 0, 165))
shadow = shadow.filter(ImageFilter.GaussianBlur(38))
# clip shadow to the rounded-square silhouette
clip = Image.new("L", (S, S), 0)
clip.paste(mask, (0, 0))
shadow.putalpha(Image.composite(shadow.getchannel("A"), Image.new("L", (S, S), 0), clip))
icon = Image.alpha_composite(icon, shadow)

# ---------- the island pill itself ----------
pill_mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(pill_mask).rounded_rectangle([180, 350, 844, 674], radius=162, fill=255)

pill_grad = Image.new("RGB", (S, S))
pp = pill_grad.load()
for y in range(350, 675):
    k = (y - 350) / 324.0
    r = int(0x11 * (1 - k) + 0x03 * k)
    g = int(0x11 * (1 - k) + 0x03 * k)
    b = int(0x1A * (1 - k) + 0x05 * k)
    for x in range(180, 845):
        pp[x, y] = (r, g, b)
pill = Image.new("RGBA", (S, S), (0, 0, 0, 0))
pill.paste(pill_grad, (0, 0), pill_mask)
icon = Image.alpha_composite(icon, pill)

# rim light
rim = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(rim).rounded_rectangle([180, 350, 844, 674], radius=162, outline=(255, 255, 255, 58), width=4)
icon = Image.alpha_composite(icon, rim)

# top inner highlight
hi = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(hi).rounded_rectangle([210, 366, 814, 522], radius=150, fill=(255, 255, 255, 18))
hi = hi.filter(ImageFilter.GaussianBlur(26))
hi.putalpha(Image.composite(hi.getchannel("A"), Image.new("L", (S, S), 0), pill_mask))
icon = Image.alpha_composite(icon, hi)

# ---------- waveform ----------
d = ImageDraw.Draw(icon)
heights = [86, 150, 194, 146, 82]
widths = 30
gap = 25
total = len(heights) * widths + (len(heights) - 1) * gap
start = (S - total) // 2
cy = 512
for i, h in enumerate(heights):
    x0 = start + i * (widths + gap)
    y0 = cy - h // 2
    col = (245, 247, 255, 255) if i % 2 == 0 else (154, 176, 255, 255)
    d.rounded_rectangle([x0, y0, x0 + widths, y0 + h], radius=widths // 2, fill=col)

# small live dot on the right
d.ellipse([752, 480, 796, 524], fill=(0x30, 0xD1, 0x58, 255))
d.ellipse([752, 480, 796, 524], outline=(255, 255, 255, 90), width=3)

icon = icon.resize((512, 512), Image.LANCZOS)
icon.save(os.path.join(BASE, "icon_preview.png"))

sizes = [16, 24, 32, 48, 64, 128, 256]
icon.save(os.path.join(BASE, "lsle.ico"), format="ICO", sizes=[(s, s) for s in sizes])
print("icon written", os.path.join(BASE, "lsle.ico"))
