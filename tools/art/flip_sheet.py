"""主人公フリップのデザイン案を SVG で書き出す(T-40)。

骨格(関節の角度)からポーズを作り、鉛筆の線のゆらぎを付けて描く。
05_world_and_art の配色・形のルールに沿う。

    python3 tools/art/flip_sheet.py
    → docs/art/flip/flip_A.svg, flip_B.svg, flip_C.svg, index.html
"""
import math
import random
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/art/flip"

# 05_world_and_art「3. 配色」
PAPER, RULE, MARGIN = "#FBF7EE", "#B9D3EE", "#F2A0A0"
INK, PINK, YELLOW, BLUE, ORANGE = "#3A3A44", "#FF8FB1", "#FFE45C", "#6EC6FF", "#FFB347"

S = 100  # 1 unit(ゲーム内の長さ)= 100px

# ---------------------------------------------------------------- デザイン案

VARIANTS = {
    "A": dict(
        name="案A:スタンダード",
        note="細身の棒人間に点の目。長いマフラーが速さを見せる。いちばん「ノートの落書き」らしい",
        head_r=0.21, torso=0.48, neck=0.04, thigh=0.42, shin=0.40, upper=0.30, fore=0.28,
        width=0.062, face="dots", scarf_len=7, extra=None,
    ),
    "B": dict(
        name="案B:でか頭",
        note="頭を大きくして表情を出す。小さい画面でも感情(焦り・喜び)が伝わりやすい",
        head_r=0.31, torso=0.40, neck=0.03, thigh=0.36, shin=0.34, upper=0.26, fore=0.24,
        width=0.085, face="big", scarf_len=6, extra="cheek",
    ),
    "C": dict(
        name="案C:アホ毛+しましまマフラー",
        note="頭のアホ毛と2色のマフラーで、シルエットだけで見分けられる。線は二度描きのラフなタッチ",
        head_r=0.23, torso=0.46, neck=0.04, thigh=0.40, shin=0.38, upper=0.29, fore=0.27,
        width=0.058, face="lines", scarf_len=5, extra="ahoge",
    ),
}

# ---------------------------------------------------------------- ポーズ(角度は度。0 = 真下、プラス = 前(右))
# leg = (太もも, すね(ひざからの相対)), arm = (上腕, 前腕(ひじからの相対)), lean = 体の前傾

POSES = {
    "idle": dict(label="待機", lean=0, legF=(10, -6), legB=(-10, 6), armF=(28, 25), armB=(-26, -15), scarf="hang", air=0),
    "run": dict(label="走る", lean=14, legF=(58, -78), legB=(-38, -55), armF=(-48, 75), armB=(55, 80), scarf="trail", air=0.06),
    "jump": dict(label="ジャンプ", lean=6, legF=(75, -95), legB=(15, -60), armF=(112, 20), armB=(-100, -25), scarf="up", air=0.55),
    "skip": dict(label="スキップ", lean=62, legF=(-72, -12), legB=(-98, -18), armF=(32, 8), armB=(18, 12), scarf="straight", air=0.5),
    "miss": dict(label="ミス", lean=-32, legF=(86, -6), legB=(78, -14), armF=(-8, 20), armB=(-22, 15), scarf="hang", air=0.0),
}


def down(angle):
    a = math.radians(angle)
    return math.sin(a), -math.cos(a)


def up(angle):
    a = math.radians(angle)
    return math.sin(a), math.cos(a)


def add(p, v, k=1.0):
    return p[0] + v[0] * k, p[1] + v[1] * k


# ---------------------------------------------------------------- 鉛筆

class Pencil:
    """座標はゲーム内の単位(y が上)。ox, oy は SVG 上の原点(足元)"""

    def __init__(self, seed, ox, oy, scale=1.0):
        self.rng = random.Random(seed)
        self.ox, self.oy, self.k = ox, oy, S * scale
        self.parts = []
        self.min_x = self.max_x = None

    def px(self, p):
        x = self.ox + p[0] * self.k
        self.min_x = x if self.min_x is None else min(self.min_x, x)
        self.max_x = x if self.max_x is None else max(self.max_x, x)
        return x, self.oy - p[1] * self.k

    def wobble(self, pts, amp):
        out = []
        for i, p in enumerate(pts):
            j = amp * (0.5 if i in (0, len(pts) - 1) else 1.0)
            out.append((p[0] + self.rng.uniform(-j, j), p[1] + self.rng.uniform(-j, j)))
        return out

    def path(self, pts, closed=False):
        """中点を通る二次ベジェでなめらかにつなぐ"""
        q = [self.px(p) for p in pts]
        if len(q) < 3:
            return "M{:.1f},{:.1f} L{:.1f},{:.1f}".format(*q[0], *q[-1])
        d = "M{:.1f},{:.1f}".format(*q[0])
        for i in range(1, len(q) - 1):
            mx, my = (q[i][0] + q[i + 1][0]) / 2, (q[i][1] + q[i + 1][1]) / 2
            d += " Q{:.1f},{:.1f} {:.1f},{:.1f}".format(*q[i], mx, my)
        d += " L{:.1f},{:.1f}".format(*q[-1])
        return d + (" Z" if closed else "")

    def stroke(self, pts, width, color=INK, opacity=1.0, amp=0.012, rough=False):
        w = width * self.k
        self.parts.append(
            f'<path d="{self.path(self.wobble(pts, amp))}" fill="none" stroke="{color}" stroke-width="{w:.2f}" '
            f'stroke-linecap="round" stroke-linejoin="round" opacity="{opacity}"/>')
        # 鉛筆のかすれ:細い線をもう1本、少しずらして重ねる
        self.parts.append(
            f'<path d="{self.path(self.wobble(pts, amp * 1.6))}" fill="none" stroke="{color}" stroke-width="{w * 0.35:.2f}" '
            f'stroke-linecap="round" opacity="{opacity * (0.55 if rough else 0.3)}"/>')

    def segment(self, a, b, width, **kw):
        n = max(3, int(math.dist(a, b) / 0.1) + 2)
        self.stroke([(a[0] + (b[0] - a[0]) * t / (n - 1), a[1] + (b[1] - a[1]) * t / (n - 1)) for t in range(n)], width, **kw)

    def circle(self, c, r, width, fill=None, **kw):
        # 少し行き過ぎて閉じる(手描きの丸)
        start = self.rng.uniform(0, 360)
        pts = [add(c, (math.cos(math.radians(start + a)), math.sin(math.radians(start + a))), r * (1 + self.rng.uniform(-0.03, 0.03)))
               for a in range(0, 385, 25)]
        if fill:
            self.parts.append(f'<path d="{self.path(pts, closed=True)}" fill="{fill}" stroke="none"/>')
        self.stroke(pts, width, **kw)

    def dot(self, c, r, color=INK):
        x, y = self.px(c)
        self.parts.append(f'<ellipse cx="{x:.1f}" cy="{y:.1f}" rx="{r * self.k:.2f}" ry="{r * self.k * 1.25:.2f}" fill="{color}"/>')

    def highlighter(self, pts, width, color, opacity=0.9):
        self.parts.append(
            f'<path d="{self.path(self.wobble(pts, 0.01))}" fill="none" stroke="{color}" stroke-width="{width * self.k:.2f}" '
            f'stroke-linecap="round" stroke-linejoin="round" opacity="{opacity}" style="mix-blend-mode:multiply"/>')

    def svg(self):
        return "\n".join(self.parts)


# ---------------------------------------------------------------- フリップを描く

def draw_flip(pen, v, pose):
    w = v["width"]
    lean = pose["lean"]
    hip = (0.0, 0.0)

    def leg(t):
        knee = add(hip, down(t[0]), v["thigh"])
        return knee, add(knee, down(t[0] + t[1]), v["shin"])

    kneeF, footF = leg(pose["legF"])
    kneeB, footB = leg(pose["legB"])
    # 低いほうの足が地面(y=0)に着くように全体を持ち上げる + 空中の高さ
    lift = -min(footF[1], footB[1]) + pose["air"]

    def L(p):
        return p[0], p[1] + lift

    hip = L(hip)
    kneeF, footF, kneeB, footB = map(L, (kneeF, footF, kneeB, footB))
    neck = add(hip, up(lean), v["torso"])
    shoulder = add(hip, up(lean), v["torso"] - 0.06)
    head = add(neck, up(lean), v["neck"] + v["head_r"])

    def arm(t):
        elbow = add(shoulder, down(t[0] + lean), v["upper"])
        return elbow, add(elbow, down(t[0] + t[1] + lean), v["fore"])

    elbowF, handF = arm(pose["armF"])
    elbowB, handB = arm(pose["armB"])

    # 奥の手足は薄く描いて奥行きを出す
    back = dict(opacity=0.5, rough=v["extra"] == "ahoge")
    front = dict(rough=v["extra"] == "ahoge")
    pen.stroke([hip, kneeB, footB], w, **back)
    pen.stroke([shoulder, elbowB, handB], w * 0.9, **back)

    draw_scarf(pen, v, pose, neck, lean)

    pen.segment(hip, neck, w, **front)
    pen.circle(head, v["head_r"], w * 0.9, fill=PAPER, **front)
    draw_face(pen, v, pose, head, lean)
    pen.stroke([hip, kneeF, footF], w, **front)
    pen.stroke([shoulder, elbowF, handF], w * 0.9, **front)

    if pose is POSES["miss"]:
        # 目を回したぐるぐる(頭の上)
        c = add(head, up(lean), v["head_r"] + 0.22)
        spiral = [add(c, (math.cos(a * 0.5) * 0.02 * a, math.sin(a * 0.5) * 0.012 * a)) for a in range(0, 15)]
        pen.stroke(spiral, 0.025, amp=0.004)
    if pose is POSES["skip"]:
        for i, dy in enumerate((0.3, 0.7, 1.1)):
            x0 = hip[0] - 0.75 - 0.1 * i
            pen.segment((x0, hip[1] + dy - 0.5), (x0 + 0.35 + 0.08 * i, hip[1] + dy - 0.5), 0.03, amp=0.01)


def draw_scarf(pen, v, pose, neck, lean):
    band = [add(neck, up(lean + 90), -0.09), add(neck, up(lean + 90), 0.09)]
    mode = pose["scarf"]
    tails = []
    for k in range(1, v["scarf_len"] + 1):
        t = k / v["scarf_len"]
        if mode == "trail":      # 走る:後ろにたなびく
            p = (neck[0] - 0.17 * k, neck[1] - 0.03 * k + 0.07 * math.sin(k * 1.4))
        elif mode == "straight":  # スキップ:まっすぐ後ろへ
            p = (neck[0] - 0.2 * k, neck[1] + 0.04 * math.sin(k * 2.2))
        elif mode == "up":        # ジャンプ:上になびく
            p = (neck[0] - 0.09 * k, neck[1] + 0.05 - 0.02 * k + 0.05 * math.sin(k * 1.6))
        else:                     # 待機:垂れる
            p = (neck[0] - 0.06 - 0.02 * k, neck[1] - 0.11 * k * (0.9 + 0.1 * t))
        tails.append(p)
    tail = [neck] + tails
    colors = [PINK] if v["extra"] != "ahoge" else [PINK, YELLOW]
    pen.highlighter(band, 0.11, PINK)
    pen.highlighter(tail, 0.1, colors[0])
    if len(colors) > 1:  # しましま:黄色の帯を等間隔に重ねる
        for i in range(1, len(tail) - 1, 2):
            pen.highlighter([tail[i], tail[i + 1]], 0.1, colors[1], opacity=0.95)
    pen.stroke(tail, 0.02, opacity=0.6, amp=0.008)


def draw_face(pen, v, pose, head, lean):
    r = v["head_r"]
    fwd = up(lean + 90)  # 顔の向き(前)
    upv = up(lean)
    eye1 = add(add(head, fwd, 0.25 * r), upv, 0.12 * r)
    eye2 = add(add(head, fwd, 0.62 * r), upv, 0.12 * r)
    if pose is POSES["miss"]:
        for e in (eye1, eye2):
            s = 0.09 * r / 0.21
            pen.segment(add(e, (-s, s)), add(e, (s, -s)), 0.025)
            pen.segment(add(e, (-s, -s)), add(e, (s, s)), 0.025)
        return
    if v["face"] == "dots":
        pen.dot(eye1, 0.03)
        pen.dot(eye2, 0.03)
    elif v["face"] == "big":
        for e in (eye1, eye2):
            pen.dot(e, 0.055)
            pen.dot(add(e, (0.018, 0.025)), 0.016, color=PAPER)
        mouth = [add(add(head, fwd, 0.3 * r), upv, -0.35 * r), add(add(head, fwd, 0.48 * r), upv, -0.45 * r),
                 add(add(head, fwd, 0.66 * r), upv, -0.33 * r)]
        pen.stroke(mouth, 0.022, amp=0.005)
        brow = 0.32 * r
        for e in (eye1, eye2):
            pen.segment(add(add(e, upv, brow), fwd, -0.05), add(add(e, upv, brow + 0.02), fwd, 0.05), 0.02, amp=0.004)
        if v["extra"] == "cheek":
            pen.highlighter([add(add(head, fwd, 0.8 * r), upv, -0.25 * r), add(add(head, fwd, 0.82 * r), upv, -0.27 * r)],
                            0.07, PINK, opacity=0.6)
    else:  # lines
        for e in (eye1, eye2):
            pen.segment(add(e, upv, 0.05), add(e, upv, -0.05), 0.03, amp=0.004)
    if v["extra"] == "ahoge":
        top = add(head, upv, r)
        pen.stroke([top, add(add(top, upv, 0.12), fwd, 0.02), add(add(top, upv, 0.2), fwd, 0.1),
                    add(add(top, upv, 0.16), fwd, 0.16)], 0.03, amp=0.005, rough=True)


# ---------------------------------------------------------------- シート

def paper(x, y, w, h, margin=True):
    rules = "".join(
        f'<line x1="{x}" y1="{yy}" x2="{x + w}" y2="{yy}" stroke="{RULE}" stroke-width="1.5"/>'
        for yy in range(int(y) + 28, int(y + h), 28))
    m = f'<line x1="{x + 26}" y1="{y}" x2="{x + 26}" y2="{y + h}" stroke="{MARGIN}" stroke-width="1.5"/>' if margin else ""
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{PAPER}"/>{rules}{m}'


def centered(seed, center_x, ground_y, v, pose, scale=1.0):
    """一度描いて横幅を測り、同じ乱数で中央に描き直す"""
    dry = Pencil(seed, 0, ground_y, scale)
    draw_flip(dry, v, pose)
    pen = Pencil(seed, center_x - (dry.min_x + dry.max_x) / 2, ground_y, scale)
    draw_flip(pen, v, pose)
    return pen.svg()


def ground(x, y, w):
    pen = Pencil(7, x, y)
    pen.parts.append(f'<line x1="{x}" y1="{y}" x2="{x + w}" y2="{y}" stroke="{INK}" stroke-width="3" stroke-linecap="round" opacity="0.8"/>')
    return pen.svg()


def sheet(key, v):
    W, H = 1240, 470
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" '
           f'font-family="Klee One, Hiragino Maru Gothic ProN, sans-serif">',
           f'<rect width="{W}" height="{H}" fill="#F3EEE2"/>',
           f'<text x="24" y="40" font-size="26" fill="{INK}" font-weight="600">{v["name"]}</text>',
           f'<text x="24" y="70" font-size="16" fill="{INK}" opacity="0.8">{v["note"]}</text>']
    pw, ph, top = 196, 300, 92
    for i, (pk, pose) in enumerate(POSES.items()):
        x = 24 + i * (pw + 10)
        out.append(paper(x, top, pw, ph))
        gy = top + ph - 40
        out.append(ground(x + 8, gy, pw - 16))
        out.append(centered(ord(key) * 100 + i, x + pw / 2, gy, v, pose))
        out.append(f'<text x="{x + pw / 2}" y="{top + ph + 26}" font-size="18" text-anchor="middle" fill="{INK}">{pose["label"]}</text>')
    # 実際のゲームに近い大きさ(縦長スマホで約 60px、さらに小さく 32px)
    x = 24 + 5 * (pw + 10)
    out.append(paper(x, top, 170, ph, margin=False))
    out.append(f'<text x="{x + 85}" y="{top + 24}" font-size="14" text-anchor="middle" fill="{INK}">ゲーム内の大きさ</text>')
    for scale, gy, label in ((0.32, top + 140, "約60px"), (0.17, top + 250, "約32px")):
        out.append(ground(x + 20, gy, 130))
        out.append(centered(99, x + 85, gy, v, POSES["run"], scale))
        out.append(f'<text x="{x + 85}" y="{gy + 22}" font-size="12" text-anchor="middle" fill="{INK}" opacity="0.7">{label}</text>')
    out.append("</svg>")
    return "\n".join(out)


def boil_demo():
    """線のゆらぎ:同じポーズを線だけ変えて 3 枚描き、1 秒に 8 回切り替える"""
    W, H = 3 * 260 + 40, 300
    out = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}">',
           "<style>.f{opacity:0;animation:boil .375s steps(1) infinite}.f1{animation-delay:-.125s}.f2{animation-delay:-.25s}"
           "@keyframes boil{0%{opacity:1}33.3%{opacity:0}}</style>"]
    for i, (key, v) in enumerate(VARIANTS.items()):
        x = 20 + i * 260
        out.append(paper(x, 10, 240, 280))
        gy = 250
        out.append(ground(x + 10, gy, 220))
        for f in range(3):
            out.append(f'<g class="f f{f}">{centered(1000 * f + i, x + 120, gy, v, POSES["run"])}</g>')
        out.append(f'<text x="{x + 120}" y="40" font-size="16" text-anchor="middle" fill="{INK}">案{key}</text>')
    out.append("</svg>")
    return "\n".join(out)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    sheets = {k: sheet(k, v) for k, v in VARIANTS.items()}
    for k, svg in sheets.items():
        (OUT / f"flip_{k}.svg").write_text(svg, encoding="utf-8")
    boil = boil_demo()
    (OUT / "flip_boil.svg").write_text(boil, encoding="utf-8")
    html = ["<!doctype html><html lang='ja'><head><meta charset='utf-8'><title>フリップ デザイン案</title>",
            "<style>body{margin:0;padding:24px;background:#E9E3D5;font-family:'Klee One','Hiragino Maru Gothic ProN',sans-serif;color:#3A3A44}"
            "h1{font-size:28px;margin:0 0 4px}p{margin:0 0 20px}section{margin-bottom:28px}svg{max-width:100%;height:auto;"
            "box-shadow:0 2px 8px rgba(0,0,0,.12);border-radius:6px}</style></head><body>",
            "<h1>主人公フリップ デザイン案(T-40)</h1>",
            "<p>05_world_and_art の草案(鉛筆の棒人間・蛍光ピンクのマフラー・線のゆらぎ)をもとにした3案です。"
            "右端は実際のゲームに近い大きさでの見え方です。</p>"]
    for k, svg in sheets.items():
        html.append(f"<section>{svg}</section>")
    html.append("<section><h2>線のゆらぎ(1秒に8回、線を描き直す)</h2>" + boil + "</section></body></html>")
    (OUT / "index.html").write_text("\n".join(html), encoding="utf-8")
    print("wrote", ", ".join(p.name for p in sorted(OUT.iterdir())))


if __name__ == "__main__":
    main()
