"""시작 화면 그림 만들기 (게임 로고 한국어·영어 + 왼쪽 어둡게 하는 그라데이션)

python tools/genlogo.py
→ DungeonEscape/DungeonEscape/Assets/UI/Title/ 에 logo_ko.png, logo_en.png, title_shade.png

로고 모양: 돌 질감 글자(위 밝은 베이지 → 아래 어두운 갈색 + 작은 얼룩)
         + 진한 갈색 테두리 + 바깥 주황 불빛 + 그림자, 글자 아래 불꽃처럼 가늘어지는 주황 선
"""
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

OUT = os.path.join(os.path.dirname(__file__), "..", "DungeonEscape", "DungeonEscape", "Assets", "UI", "Title")
FONTS = "C:/Windows/Fonts/"
W, H = 1400, 600
ORANGE = (255, 150, 50)
BROWN = (40, 20, 8)


def text_mask(lines, size_main, size_tag, font_main, font_tag):
    """글자 모양(흰색 = 글자)과 3D 표시 모양을 따로 만든다. 왼쪽 정렬.
    글꼴마다 위아래 여백이 달라서, 실제로 그려진 크기(getbbox)를 재서 줄 간격·선 위치를 맞춘다."""
    main = Image.new("L", (W, H), 0)
    tag = Image.new("L", (W, H), 0)
    fm = ImageFont.truetype(FONTS + font_main, size_main)
    ft = ImageFont.truetype(FONTS + font_tag, size_tag)
    x0 = 60

    ImageDraw.Draw(tag).text((x0 + 6, 30), "3D", font=ft, fill=255)
    y = tag.getbbox()[3] + 14                       # 3D 바로 아래부터
    d = ImageDraw.Draw(main)
    for line in lines:
        top = fm.getbbox(line)[1]                   # 글꼴 위쪽 빈 공간
        d.text((x0, y - top), line, font=fm, fill=255)
        y = main.getbbox()[3] + int(size_main * 0.12)
    return main, tag, main.getbbox()[3]


def stone_fill(mask):
    """돌 질감: 위에서 아래로 밝은 베이지 → 갈색, 작은 얼룩 점"""
    rnd = random.Random(7)
    box = mask.getbbox()
    top, bottom = box[1], box[3]
    fill = Image.new("RGB", (W, H))
    px = fill.load()
    for yy in range(H):
        t = min(1.0, max(0.0, (yy - top) / max(1, bottom - top)))
        c = (int(238 - 110 * t), int(226 - 120 * t), int(200 - 125 * t))
        for xx in range(W):
            px[xx, yy] = c
    spots = Image.new("L", (W, H), 0)
    sd = ImageDraw.Draw(spots)
    for _ in range(2600):
        x, y, r = rnd.randrange(W), rnd.randrange(H), rnd.choice([1, 1, 2, 3])
        sd.ellipse((x - r, y - r, x + r, y + r), fill=rnd.randrange(40, 110))
    spots = spots.filter(ImageFilter.GaussianBlur(0.8))
    dark = Image.new("RGB", (W, H), (60, 45, 30))
    return Image.composite(dark, fill, spots)


def underline(y):
    """글자 아래 주황 선: 왼쪽은 굵고 오른쪽으로 가늘어지며 사라짐"""
    x0, x1 = 66, 1000
    shape = Image.new("L", (W, H), 0)
    ImageDraw.Draw(shape).polygon([(x0, y - 7), (x1, y - 0.5), (x1, y + 0.5), (x0, y + 7)], fill=255)
    fade = Image.new("L", (W, H), 0)
    fd = ImageDraw.Draw(fade)
    for x in range(x0, x1):
        fd.line((x, 0, x, H), fill=int(255 * (1 - (x - x0) / (x1 - x0)) ** 0.7))
    return ImageChops.multiply(shape, fade)


def make_logo(lines, size_main, font_main, font_tag, path):
    main, tag, bottom = text_mask(lines, size_main, 120, font_main, font_tag)
    under = underline(bottom + 26)

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))

    # 1) 바깥 주황 불빛 (글자 전체를 크게 번지게)
    shapes = ImageChops.lighter(main, tag)
    glow = shapes.filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.GaussianBlur(18))
    glow = glow.point(lambda v: int(v * 0.55))
    img.paste(Image.new("RGBA", (W, H), ORANGE + (255,)), (0, 0), glow)

    # 2) 그림자 (오른쪽 아래로 조금)
    shadow = shapes.filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(4))
    shadow = ImageChops.offset(shadow, 8, 10)
    img.paste(Image.new("RGBA", (W, H), (0, 0, 0, 255)), (0, 0), shadow.point(lambda v: int(v * 0.8)))

    # 3) 진한 갈색 테두리
    border = shapes.filter(ImageFilter.MaxFilter(13))
    img.paste(Image.new("RGBA", (W, H), BROWN + (255,)), (0, 0), border)

    # 4) 글자: 돌 질감 / 3D 표시: 주황
    img.paste(stone_fill(main).convert("RGBA"), (0, 0), main)
    img.paste(Image.new("RGBA", (W, H), ORANGE + (255,)), (0, 0), tag)

    # 5) 주황 선 (빛 + 선)
    img.paste(Image.new("RGBA", (W, H), ORANGE + (255,)), (0, 0), under.filter(ImageFilter.GaussianBlur(6)).point(lambda v: int(v * 0.6)))
    img.paste(Image.new("RGBA", (W, H), (255, 200, 120, 255)), (0, 0), under)

    # 쓸모없는 빈 곳 자르기 (여백 20 남김)
    box = img.getbbox()
    box = (max(0, box[0] - 20), max(0, box[1] - 20), min(W, box[2] + 20), min(H, box[3] + 20))
    img.crop(box).save(path)
    print("saved", path, img.crop(box).size)


def make_shade(path):
    """왼쪽은 어둡고(알파 0.8) 오른쪽으로 갈수록 투명해지는 가로 그라데이션"""
    w, h = 512, 8
    img = Image.new("RGBA", (w, h))
    px = img.load()
    for x in range(w):
        t = x / (w - 1)
        a = int(255 * 0.8 * (1 - t) ** 1.6)
        for y in range(h):
            px[x, y] = (0, 0, 0, a)
    img.save(path)
    print("saved", path)


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    make_logo(["던전 탈출!"], 210, "malgunbd.ttf", "georgiab.ttf", os.path.join(OUT, "logo_ko.png"))
    make_logo(["DUNGEON", "ESCAPE!"], 170, "georgiab.ttf", "georgiab.ttf", os.path.join(OUT, "logo_en.png"))
    make_shade(os.path.join(OUT, "title_shade.png"))
