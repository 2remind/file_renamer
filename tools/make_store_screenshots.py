"""스토어용 화면 사진(1366x768)을 images/store/ 에 만든다.

먼저 시험 프로그램으로 화면을 찍는다:  sh tests/helper/run.sh && dist/test/Tests.exe screen
그다음:  python tools/make_store_screenshots.py  (Pillow 필요)
창 화면은 늘이지 않고 바탕 위에 그대로 올린다.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
SIZE = (1366, 768)
BG = (30, 100, 200)


def main():
    out = ROOT / "images" / "store"
    out.mkdir(parents=True, exist_ok=True)
    for source, name in (("screen.png", "1-main.png"), ("editor.png", "2-org-editor.png")):
        with Image.open(ROOT / "dist" / "test" / source) as shot:
            canvas = Image.new("RGB", SIZE, BG)
            window = shot.convert("RGBA")
            canvas.paste(window, ((SIZE[0] - window.width) // 2, (SIZE[1] - window.height) // 2), window)
            canvas.save(out / name)
        print("wrote", out / name)


if __name__ == "__main__":
    main()
