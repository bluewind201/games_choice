#!/usr/bin/env python3
"""영상(단색 배경 위 제자리 동작) -> 스프라이트 시트.
usage: vid2sheet.py <video> <out.png> [--n 8] [--h 240] [--fps 24] [--tol 70]
1) ffmpeg로 프레임 추출  2) 모서리 색을 배경으로 보고 투명 처리
3) 첫 프레임과 가장 비슷해지는 지점을 찾아 한 바퀴(loop)만 고름
4) n장을 고르게 뽑아 같은 칸 크기로 한 줄에 붙임(발 높이 맞춤)"""
import sys, os, subprocess, tempfile, glob, argparse
import numpy as np
from PIL import Image
ap = argparse.ArgumentParser()
ap.add_argument('video'); ap.add_argument('out')
ap.add_argument('--n', type=int, default=8); ap.add_argument('--h', type=int, default=240)
ap.add_argument('--fps', type=int, default=24); ap.add_argument('--tol', type=int, default=70)
ap.add_argument('--start', type=float, default=0.3, help='앞부분 건너뛸 초')
a = ap.parse_args()
d = tempfile.mkdtemp()
subprocess.run(['ffmpeg', '-v', 'error', '-ss', str(a.start), '-i', a.video, '-vf', f'fps={a.fps}', os.path.join(d, 'f%04d.png')], check=True)
fs = sorted(glob.glob(os.path.join(d, '*.png')))
if len(fs) < 4: sys.exit('프레임이 너무 적습니다')
def cut(p):
    im = np.asarray(Image.open(p).convert('RGB')).astype(np.int16)
    c = np.median(np.concatenate([im[:6, :6].reshape(-1, 3), im[:6, -6:].reshape(-1, 3), im[-6:, :6].reshape(-1, 3), im[-6:, -6:].reshape(-1, 3)]), axis=0)
    dist = np.sqrt(((im - c) ** 2).sum(2))
    al = np.clip((dist - a.tol * .6) / (a.tol * .4), 0, 1)
    rgb = im.copy()
    if c[1] > c[0] + 40 and c[1] > c[2] + 40:  # 초록 번짐 줄이기
        lim = np.maximum(rgb[..., 0], rgb[..., 2]); rgb[..., 1] = np.where(al < 1, np.minimum(rgb[..., 1], lim), rgb[..., 1])
    return np.dstack([rgb, al * 255]).astype(np.uint8)
F = [cut(p) for p in fs]
M = [f[..., 3] > 128 for f in F]
# 한 바퀴 찾기: 첫 프레임과 실루엣이 가장 비슷한 프레임(최소 0.25초 뒤)
def small(m): return np.asarray(Image.fromarray((m * 255).astype(np.uint8)).resize((64, 64))).astype(np.float32)
S0 = [small(m) for m in M]
lo = max(4, int(a.fps * .25)); E = {}
for i in range(lo, len(F)):
    e = float(((S0[i] - S0[0]) ** 2).mean())
    if i + 1 < len(F): e += float(((S0[i + 1] - S0[1]) ** 2).mean())
    E[i] = e
gm = min(E.values()); bi = min(i for i in E if E[i] <= gm * 1.5 + 30); best = E[bi]  # 가장 이른 한 바퀴
print('frames', len(F), 'loop length', bi, 'err', round(best, 1))
idx = [int(round(k * bi / a.n)) % len(F) for k in range(a.n)]
ys, xs = np.where(np.any(np.stack([M[i] for i in idx]), 0))
x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
sc = a.h / (y1 - y0); cw = int(round((x1 - x0) * sc)) + 4
sheet = Image.new('RGBA', (cw * a.n, a.h + 2))
for k, i in enumerate(idx):
    im = Image.fromarray(F[i][y0:y1, x0:x1]).resize((cw - 4, a.h), Image.LANCZOS)
    al = im.split()[3].point(lambda v: 255 if v > 110 else 0); im.putalpha(al)
    sheet.paste(im, (k * cw + 2, 1))
sheet.save(a.out); print('saved', a.out, 'cell', cw, 'x', a.h + 2, 'frames', a.n)
