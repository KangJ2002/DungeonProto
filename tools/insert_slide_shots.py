# 발표 PDF의 빈 사진 자리(점선 상자)에 게임 사진을 넣는다
# python tools/insert_slide_shots.py <원본 PDF> <결과 PDF>
# 사진: submission/shots/*.png (메뉴 Dungeon/발표 사진 찍기로 찍은 것)
# 각 자리의 가로세로 비율에 맞게 가운데를 잘라(세로 위치는 focus로) 모서리를 둥글게 해서 얹는다
import io
import os
import sys

import pymupdf
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SHOTS = os.path.join(ROOT, "submission", "shots")

# 쪽(1부터) → (사진 이름, 상자 x0, y0, x1, y1 (pt), 세로 위치 0=위·0.5=가운데·1=아래)
SLOTS = {
    1: ("key_2", (55.5, 255.5, 903.5, 456.0), 0.62),
    2: ("cave_orange", (57.0, 333.0, 903.5, 490.5), 0.5),
    4: ("cards", (57.0, 258.5, 904.0, 490.5), 0.39),
    5: ("fight_pick", (57.0, 258.5, 904.0, 490.5), 0.55),
    6: ("boss_4", (57.0, 295.0, 904.0, 490.5), 0.24),
}
RADIUS_PT = 7
BG = (15, 13, 31)


def cover(img, w, h, focus):
    """비율 (w:h)에 맞게 잘라냄: 남는 가로는 가운데, 남는 세로는 focus 위치"""
    iw, ih = img.size
    target = w / h
    if iw / ih > target:
        nw = int(ih * target)
        x = (iw - nw) // 2
        return img.crop((x, 0, x + nw, ih))
    nh = int(iw / target)
    y = int((ih - nh) * focus)
    return img.crop((0, y, iw, y + nh))


def main(src, dst, overrides):
    doc = pymupdf.open(src)
    for page_no, (name, box, focus) in SLOTS.items():
        name = overrides.get(page_no, name)
        path = os.path.join(SHOTS, name + ".png")
        if not os.path.exists(path):
            print("없음:", path)
            continue
        r = pymupdf.Rect(*box)
        scale = 3                                   # 1pt = 3px (화면에 띄워도 선명하게)
        w, h = int(r.width * scale), int(r.height * scale)
        img = cover(Image.open(path).convert("RGB"), w, h, focus).resize((w, h), Image.LANCZOS)
        # 모서리 둥글게 (바깥은 슬라이드 배경색)
        mask = Image.new("L", (w, h), 0)
        ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), RADIUS_PT * scale, fill=255)
        out = Image.new("RGB", (w, h), BG)
        out.paste(img, (0, 0), mask)
        buf = io.BytesIO()
        out.save(buf, "JPEG", quality=90)
        page = doc[page_no - 1]
        # 원래 자리 글씨("[대표 이미지 ...]")가 글자 층에 남아 있으면 지움 (그림 위로 검색·복사되지 않게)
        page.add_redact_annot(r, fill=False)
        page.apply_redactions(images=pymupdf.PDF_REDACT_IMAGE_NONE, graphics=pymupdf.PDF_REDACT_LINE_ART_NONE)
        page.insert_image(r, stream=buf.getvalue())
        print(f"{page_no}쪽 ← {name}.png")
    doc.save(dst, garbage=3, deflate=True)
    print("저장:", dst)


if __name__ == "__main__":
    # 추가 인자 "4=cards" 처럼 쪽마다 다른 사진을 고를 수 있음
    extra = dict((int(a.split("=")[0]), a.split("=")[1]) for a in sys.argv[3:])
    main(sys.argv[1], sys.argv[2], extra)
