"""file_renamer.ico 생성: 파일 위에 이름표와 화살표를 그린 단순한 아이콘.
사용: python tools/make_icon.py  (Pillow 필요)"""
import os
from PIL import Image, ImageDraw

SIZES = [16, 24, 32, 48, 64, 128, 256]
BASE = 1024  # 크게 그린 뒤 줄여 가장자리를 부드럽게 한다.


def draw_base():
    img = Image.new("RGBA", (BASE, BASE), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # 파란 둥근 바탕: 밝은/어두운 작업 표시줄 모두에서 보인다.
    d.rounded_rectangle([32, 32, 992, 992], radius=200, fill=(30, 100, 200, 255))
    # 흰 문서(오른쪽 위 모서리 접힘)
    fold = 190
    doc = [(230, 150), (794 - fold, 150), (794, 150 + fold), (794, 874), (230, 874)]
    d.polygon(doc, fill=(255, 255, 255, 255))
    d.polygon([(794 - fold, 150), (794, 150 + fold), (794 - fold, 150 + fold)], fill=(190, 212, 240, 255))
    # 문서 안의 글줄
    for y in (330, 440):
        d.rounded_rectangle([300, y, 640, y + 50], radius=25, fill=(150, 175, 210, 255))
    # 주황 이름표(문서 아래쪽에 걸침) + 오른쪽 화살표
    d.rounded_rectangle([150, 560, 700, 790], radius=60, fill=(255, 150, 30, 255))
    d.rounded_rectangle([240, 640, 560, 710], radius=35, fill=(255, 255, 255, 255))
    d.polygon([(700, 590), (900, 675), (700, 760)], fill=(255, 150, 30, 255))
    d.polygon([(700, 590), (900, 675), (700, 760)], outline=(255, 255, 255, 255), width=1)
    return img


def main():
    base = draw_base()
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "file_renamer.ico")
    frames = [base.resize((s, s), Image.LANCZOS) for s in SIZES]
    frames[-1].save(out, format="ICO", sizes=[(s, s) for s in SIZES], append_images=frames[:-1])
    print("wrote", os.path.normpath(out))
    png = os.path.join(os.path.dirname(out), "images", "icon.png")  # 스토어(MSIX) 아이콘의 원본
    base.save(png)
    print("wrote", os.path.normpath(png))


if __name__ == "__main__":
    main()
