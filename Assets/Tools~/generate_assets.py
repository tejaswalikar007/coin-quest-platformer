"""
Procedural asset generator for the Week 3 platformer.
Every sprite (PNG) and sound (WAV) in Assets/Art and Assets/Audio is produced by
this script, so the project has no third-party art or audio. Re-run it with:
    python3 generate_assets.py        (needs Pillow and numpy)
Unity ignores folders ending in '~', so this file is not imported.
"""
import os, math, wave, struct, random
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SPR = os.path.join(ROOT, "Art", "Sprites")
UI = os.path.join(ROOT, "Art", "UI")
MUS = os.path.join(ROOT, "Audio", "Music")
SFX = os.path.join(ROOT, "Audio", "SFX")
for d in (SPR, UI, MUS, SFX):
    os.makedirs(d, exist_ok=True)
random.seed(7)

# ---------------------------------------------------------------- sprites
def img(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))

def save(im, name, folder=SPR):
    im.save(os.path.join(folder, name + ".png"))

def px(im, pts, c):
    for x, y in pts:
        im.putpixel((x, y), c)

# palette
OUT = (34, 32, 52, 255)
GRASS = (106, 190, 48, 255); GRASS_D = (55, 148, 110, 255)
DIRT = (143, 86, 59, 255); DIRT_D = (102, 57, 49, 255); DIRT_L = (180, 116, 74, 255)
STONE = (132, 126, 135, 255); STONE_D = (89, 86, 82, 255); STONE_L = (155, 173, 183, 255)
WOOD = (217, 160, 102, 255); WOOD_D = (143, 86, 59, 255)
GOLD = (251, 242, 54, 255); GOLD_D = (223, 113, 38, 255); WHITE = (255, 255, 255, 255)
RED = (172, 50, 50, 255); RED_L = (217, 87, 99, 255)
BLUE = (91, 110, 225, 255); BLUE_D = (63, 63, 116, 255); SKIN = (238, 195, 154, 255)
GREEN_S = (153, 229, 80, 255); GREEN_SD = (75, 105, 47, 255)
PURPLE = (118, 66, 138, 255)

def dirt_tile():
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 15, 15], fill=DIRT)
    for _ in range(14):
        x, y = random.randrange(16), random.randrange(16)
        im.putpixel((x, y), random.choice([DIRT_D, DIRT_L]))
    return im

def grass_tile():
    im = dirt_tile(); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 15, 4], fill=GRASS)
    for x in range(16):
        if random.random() < 0.5:
            im.putpixel((x, 5), GRASS_D)
    for x in range(0, 16, 3):
        im.putpixel((x, 0), GRASS_D)
    return im

def stone_tile():
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 15, 15], fill=STONE)
    d.line([0, 7, 15, 7], fill=STONE_D); d.line([0, 15, 15, 15], fill=STONE_D)
    d.line([7, 0, 7, 7], fill=STONE_D); d.line([3, 8, 3, 15], fill=STONE_D); d.line([12, 8, 12, 15], fill=STONE_D)
    d.line([0, 0, 15, 0], fill=STONE_L); d.line([0, 8, 15, 8], fill=STONE_L)
    return im

def platform_tile():
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 15, 5], fill=WOOD)
    d.line([0, 5, 15, 5], fill=WOOD_D); d.line([0, 0, 15, 0], fill=(238, 195, 154, 255))
    d.point([(3, 2), (11, 3)], fill=WOOD_D)
    d.line([2, 6, 2, 9], fill=WOOD_D); d.line([13, 6, 13, 9], fill=WOOD_D)
    return im

def spikes_tile():
    im = img(16, 16); d = ImageDraw.Draw(im)
    for i in range(4):
        x0 = i * 4
        d.polygon([(x0, 15), (x0 + 2, 6), (x0 + 3, 15)], fill=STONE_L, outline=STONE_D)
    d.rectangle([0, 14, 15, 15], fill=STONE_D)
    return im

save(grass_tile(), "tile_grass"); save(dirt_tile(), "tile_dirt")
save(stone_tile(), "tile_stone"); save(platform_tile(), "tile_platform")
save(spikes_tile(), "tile_spikes")

# decor
def cloud():
    im = img(32, 16); d = ImageDraw.Draw(im)
    for cx, cy, r in [(9, 10, 5), (16, 7, 7), (24, 10, 5)]:
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.rectangle([5, 10, 27, 14], fill=WHITE)
    return im

def bush():
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.ellipse([1, 6, 9, 15], fill=GRASS_D); d.ellipse([6, 4, 15, 15], fill=GRASS)
    d.point([(9, 8), (12, 10)], fill=GREEN_S)
    return im

def hill():
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 15, 15], fill=(95, 205, 228, 255))
    return im

save(cloud(), "decor_cloud"); save(bush(), "decor_bush")

# coin: 4 spin frames
for i, w in enumerate([6, 4, 1, 4]):
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.ellipse([8 - w - 1, 2, 8 + w, 13], fill=GOLD_D)
    if w > 1:
        d.ellipse([8 - w, 3, 8 + w - 1, 12], fill=GOLD)
        d.line([8 - w // 2, 5, 8 - w // 2, 9], fill=WHITE)
    save(im, "coin_%d" % i)

# player (16x16): idle x2, run x4, jump x1
def player(frame, kind):
    im = img(16, 16); d = ImageDraw.Draw(im)
    bob = 1 if (kind == "idle" and frame == 1) else 0
    # legs
    if kind == "run":
        offs = [(-2, 2), (0, 0), (2, -2), (0, 0)][frame]
        d.line([6, 12, 6 + offs[0], 15], fill=BLUE_D); d.line([9, 12, 9 + offs[1], 15], fill=BLUE_D)
    elif kind == "jump":
        d.line([5, 12, 4, 14], fill=BLUE_D); d.line([10, 12, 11, 13], fill=BLUE_D)
    else:
        d.line([6, 12, 6, 15], fill=BLUE_D); d.line([9, 12, 9, 15], fill=BLUE_D)
    # body
    d.rectangle([4, 7 + bob, 11, 12], fill=BLUE, outline=OUT)
    # head
    d.rectangle([5, 1 + bob, 11, 7 + bob], fill=SKIN, outline=OUT)
    d.rectangle([5, 1 + bob, 11, 2 + bob], fill=RED)  # cap
    d.line([11, 2 + bob, 13, 2 + bob], fill=RED)      # brim (faces right)
    d.point([(9, 4 + bob)], fill=OUT)                 # eye
    # arm
    if kind == "jump":
        d.line([11, 8, 13, 5], fill=SKIN)
    elif kind == "run":
        d.line([8, 9, 8 + [-2, 0, 2, 0][frame], 11], fill=SKIN)
    return im

for i in range(2): save(player(i, "idle"), "player_idle_%d" % i)
for i in range(4): save(player(i, "run"), "player_run_%d" % i)
save(player(0, "jump"), "player_jump_0")

# patrol enemy: green slime, 2 frames
for i in range(2):
    im = img(16, 16); d = ImageDraw.Draw(im)
    top = 6 if i == 0 else 8
    d.ellipse([1, top, 14, 17], fill=GREEN_S, outline=GREEN_SD)
    d.rectangle([1, 14, 14, 15], fill=GREEN_S)
    d.line([1, 15, 14, 15], fill=GREEN_SD)
    d.point([(9, top + 3), (12, top + 3)], fill=OUT)
    save(im, "enemy_patrol_%d" % i)

# chase enemy: red horned beetle, 2 frames (+ angry tint frame used while chasing)
for i in range(2):
    im = img(16, 16); d = ImageDraw.Draw(im)
    d.ellipse([2, 5, 14, 14], fill=RED, outline=OUT)
    d.polygon([(4, 6), (3, 1), (7, 5)], fill=WHITE)
    d.polygon([(10, 5), (13, 1), (13, 7)], fill=WHITE)
    d.rectangle([9, 8, 11, 9], fill=WHITE); d.point([(11, 8)], fill=OUT)
    lx = [(4, 6), (6, 4)][i]
    d.line([lx[0], 14, lx[0] - 1, 15], fill=OUT); d.line([lx[1] + 6, 14, lx[1] + 7, 15], fill=OUT)
    save(im, "enemy_chase_%d" % i)

# finish flag 16x32
im = img(16, 32); d = ImageDraw.Draw(im)
d.rectangle([2, 2, 3, 31], fill=STONE_L)
d.ellipse([1, 0, 4, 3], fill=GOLD)
d.polygon([(4, 3), (15, 7), (4, 12)], fill=RED_L, outline=RED)
d.rectangle([0, 29, 6, 31], fill=STONE_D)
save(im, "finish_flag")

# particle dot 8x8 (soft)
im = img(8, 8)
for y in range(8):
    for x in range(8):
        r = math.hypot(x - 3.5, y - 3.5) / 4.0
        a = max(0.0, 1.0 - r) ** 1.5
        im.putpixel((x, y), (255, 255, 255, int(255 * a)))
save(im, "particle_dot")

# white 4x4 square (UI / kill zone gizmo helper)
save(Image.new("RGBA", (4, 4), WHITE), "white_square")

# --- UI (higher-res, smooth)
def circle(size, fill, outline=None, width=0):
    big = size * 4
    im = img(big, big); d = ImageDraw.Draw(im)
    d.ellipse([width * 2, width * 2, big - 1 - width * 2, big - 1 - width * 2], fill=fill,
              outline=outline, width=width * 4 if outline else 0)
    return im.resize((size, size), Image.LANCZOS)

save(circle(256, (255, 255, 255, 60), (255, 255, 255, 170), 4), "ui_joystick_base", UI)
save(circle(128, (255, 255, 255, 190)), "ui_joystick_knob", UI)
b = circle(192, (255, 255, 255, 70), (255, 255, 255, 190), 4); d = ImageDraw.Draw(b)
d.polygon([(96, 52), (140, 118), (52, 118)], fill=(255, 255, 255, 220))  # up arrow
save(b, "ui_button_jump", UI)
save(circle(96, (0, 0, 0, 110), (255, 255, 255, 180), 3), "ui_button_round", UI)
p = Image.new("RGBA", (32, 32), (20, 20, 35, 215)); d = ImageDraw.Draw(p)
d.rectangle([0, 0, 31, 31], outline=(255, 255, 255, 200), width=2)
save(p, "ui_panel", UI)

# ---------------------------------------------------------------- audio
SR = 22050

def write_wav(name, data, folder=SFX):
    data = np.clip(data, -1, 1)
    pcm = (data * 32000).astype(np.int16)
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())

def t_axis(dur):
    return np.arange(int(SR * dur)) / SR

def square(freq, t, duty=0.5):
    phase = np.cumsum(np.broadcast_to(freq, t.shape) / SR) % 1.0
    return np.where(phase < duty, 1.0, -1.0)

def triangle(freq, t):
    phase = np.cumsum(np.broadcast_to(freq, t.shape) / SR) % 1.0
    return 4 * np.abs(phase - 0.5) - 1

def env(t, a=0.005, r=0.1):
    dur = t[-1] if len(t) else 0
    e = np.minimum(1, t / a) * np.clip((dur - t) / r, 0, 1)
    return e

# jump: rising square sweep
t = t_axis(0.22)
write_wav("sfx_jump", 0.35 * square(220 + 600 * (t / t[-1]) ** 0.7, t, 0.25) * env(t, 0.003, 0.08))
# coin: two quick notes B5 -> E6
t1, t2 = t_axis(0.07), t_axis(0.25)
coin = np.concatenate([square(988, t1, 0.5) * 0.3, square(1319, t2, 0.5) * 0.3 * np.exp(-t2 * 9)])
write_wav("sfx_coin", coin)
# death: falling tone + noise
t = t_axis(0.7)
noise = np.random.uniform(-1, 1, t.shape)
death = 0.35 * square(440 * np.exp(-t * 3), t, 0.5) * np.exp(-t * 2.5) + 0.15 * noise * np.exp(-t * 6)
write_wav("sfx_death", death)
# win: major arpeggio
notes = [523, 659, 784, 1047]
seg = []
for i, f in enumerate(notes):
    tt = t_axis(0.12 if i < 3 else 0.5)
    seg.append(0.3 * square(f, tt, 0.5) * (np.exp(-tt * 4) if i == 3 else 1.0))
write_wav("sfx_win", np.concatenate(seg))
# stomp: short low thump
t = t_axis(0.15)
write_wav("sfx_stomp", 0.6 * triangle(160 * np.exp(-t * 12), t) * np.exp(-t * 18))

# music: 8 bars, 120 bpm, loopable chiptune (lead + bass + hat)
BPM = 120; beat = 60 / BPM; bars = 8; total = bars * 4 * beat
n = int(SR * total); mix = np.zeros(n)
def midi(m): return 440 * 2 ** ((m - 69) / 12)
def add(start_beat, len_beats, freq, kind, vol):
    s = int(start_beat * beat * SR); L = int(len_beats * beat * SR)
    tt = np.arange(L) / SR
    if kind == "sq": w = square(freq, tt, 0.25)
    elif kind == "tri": w = triangle(freq, tt)
    else: w = np.random.uniform(-1, 1, L)
    e = np.minimum(1, tt / 0.005) * np.clip((tt[-1] - tt) / 0.03, 0, 1)
    if kind == "noise": e = np.exp(-tt * 40)
    mix[s:s + L] += vol * w * e
chords = [(57, [69, 72, 76]), (53, [65, 69, 72]), (48, [67, 72, 76]), (55, [67, 71, 74])] * 2  # Am F C G
melody = [76, 74, 72, 74, 76, 76, 76, None, 74, 74, 74, None, 76, 79, 79, None,
          76, 74, 72, 74, 76, 76, 76, 76, 74, 74, 76, 74, 72, None, None, None]
for bar, (bass, arp) in enumerate(chords):
    for b8 in range(8):  # eighth notes
        add(bar * 4 + b8 * 0.5, 0.5, midi(bass if b8 % 2 == 0 else bass + 12), "tri", 0.28)
        add(bar * 4 + b8 * 0.5, 0.25, midi(arp[b8 % 3] + 12), "sq", 0.05)
        add(bar * 4 + b8 * 0.5, 0.1, 0, "noise", 0.06 if b8 % 2 else 0.03)
for i, m in enumerate(melody):
    if m is not None:
        add(i, 0.9, midi(m), "sq", 0.12)
write_wav("music_level", mix * 0.9, MUS)
print("assets written to", ROOT)
