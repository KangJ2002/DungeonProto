"""받은 소리 팩에서 고른 소리를 게임 이름으로 바꿔 Assets/Audio/Custom 에 넣는다.

python tools/make_custom_sounds.py
- 원본은 downloads/ (git에 안 올림). 고른 목록은 아래 PICKS 표.
- rate < 1 이면 느리고 낮게 (큰 보스 목소리처럼). 모든 소리는 가장 큰 소리를 같은 크기로 맞춤.
- TorchLoop은 끝과 처음을 겹쳐 섞어서 반복할 때 이음매가 안 들리게 함.
"""
import os
import subprocess
import numpy as np
import imageio_ffmpeg

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
DL = os.path.join(ROOT, "downloads")
OUT = os.path.join(ROOT, "DungeonEscape", "DungeonEscape", "Assets", "Audio", "Custom")
FF = imageio_ffmpeg.get_ffmpeg_exe()
SR = 44100

J = "kenney_music-jingles/Audio/Steel jingles/"
C = "creature-sfx/"
UI = "kenney_interface-sounds/Audio/"

# 게임 이름, 원본, 빠르기·높이 배율, 최대 크기
PICKS = [
    ("BossWake",      C + "monster_04.ogg", 0.80, 0.9),
    ("BossRoar",      C + "monster_07.ogg", 0.75, 0.95),
    ("BossSummon",    C + "howl.ogg",       0.80, 0.9),
    ("BossDeath",     C + "roar_02.ogg",    0.65, 0.95),
    ("PlayerDeath",   C + "hurt_03.ogg",    1.00, 0.85),
    ("GameOver",      J + "jingles_STEEL01.ogg", 1.0, 0.8),   # 음이 내려가는 멜로디
    ("Escape",        J + "jingles_STEEL02.ogg", 1.0, 0.8),   # 음이 올라가는 멜로디
    ("BossBlastWarn", UI + "error_006.ogg",  1.0, 0.7),
    ("SpikeWarn",     UI + "scratch_004.ogg", 1.0, 0.6),
    ("TorchLoop",     "opengameart/fire-1.ogg", 1.0, 0.7),
    ("Music_Dungeon", "opengameart/dungeon002.ogg", 1.0, 0.6),
    ("Music_Boss",    "opengameart/heavy_dungeon_bpm160.mp3", 1.0, 0.45),   # 원래 소리가 커서 던전 음악과 비슷하게 줄임
]


def find(rel):
    p = os.path.join(DL, rel)
    if os.path.exists(p):
        return p
    # 압축 안에 폴더가 한 겹 더 있을 수 있음 → 파일 이름으로 찾기
    name = os.path.basename(rel)
    for r, _, fs in os.walk(os.path.join(DL, rel.split("/")[0])):
        if name in fs:
            return os.path.join(r, name)
    raise FileNotFoundError(rel)


def load(path):
    raw = subprocess.run([FF, "-v", "quiet", "-i", path, "-ac", "1", "-ar", str(SR), "-f", "s16le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.int16).astype(np.float32) / 32768


def slow_down(x, rate):
    """rate < 1: 테이프를 느리게 돌린 것처럼 길고 낮아짐"""
    if rate == 1.0:
        return x
    n = int(len(x) / rate)
    return np.interp(np.arange(n) * rate, np.arange(len(x)), x).astype(np.float32)


def seamless_loop(x, seconds=0.4):
    """끝 부분을 처음 부분에 겹쳐 섞어서 이음매 없이 반복되게"""
    n = int(seconds * SR)
    out = x[:-n].copy()
    fade = np.linspace(0, 1, n, dtype=np.float32)
    out[:n] = x[:n] * fade + x[-n:] * (1 - fade)
    return out


def save_ogg(x, path):
    pcm = (np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes()
    subprocess.run([FF, "-v", "quiet", "-y", "-f", "s16le", "-ar", str(SR), "-ac", "1", "-i", "-",
                    "-c:a", "libvorbis", "-q:a", "5", path], input=pcm, check=True)


# ── 내 공격·방패 소리 (2026-12-08 사용자가 미리 듣기에서 고름) ──
# 쏘기 A: 불꽃이 확 붙는 소리 / 맞기 A: 묵직한 퍽 + 불이 타닥 / 방패 B: 쇠에 부딪히는 쨍 소리
SF = "kenney_sci-fi-sounds/Audio/"
IM = "kenney_impact-sounds/Audio/"


def cut(x, sec, fade_in, fade_out):
    """앞에서 sec초만 자르고, 처음·끝을 부드럽게"""
    x = x[:int(sec * SR)].copy()
    a, b = min(int(fade_in * SR), len(x) // 2), min(int(fade_out * SR), len(x) // 2)   # 소리가 짧으면 줄임
    x[:a] *= np.linspace(0, 1, a, dtype=np.float32)
    x[-b:] *= np.linspace(1, 0, b, dtype=np.float32)
    return x


def mix(*xs):
    y = np.zeros(max(len(x) for x in xs), np.float32)
    for x in xs:
        y[:len(x)] += x
    return y


def louder(x, drive=3.0):
    """큰 소리는 살짝 누르고 작은 소리는 키워서, 최대 크기는 같아도 더 크게 들리게"""
    x = x / max(1e-6, np.abs(x).max())
    return np.tanh(x * drive).astype(np.float32)


def attack_sounds():
    """(이름, 소리, 최대 크기) 목록. 같은 종류 여러 개는 게임이 무작위로 골라 틀어서 덜 반복적으로 들림"""
    fire = load(find("opengameart/fire-1.ogg"))
    out = []
    # 쏘기: 같은 불꽃 소리를 높이만 조금씩 다르게 3개
    cast = load(find(SF + "thrusterFire_001.ogg"))
    for i, rate in enumerate([1.0, 0.92, 1.08], 1):
        out.append((f"FireballCast_{i}", cut(slow_down(cast, rate), 0.45, 0.03, 0.2), 0.8))
    # 맞기: 퍽(부드러운 충돌) + 불 타닥 0.35초, 2개
    for i, (impact, start) in enumerate([("impactSoft_heavy_001.ogg", 0.5), ("impactSoft_heavy_002.ogg", 1.5)], 1):
        crackle = cut(fire[int(start * SR):], 0.35, 0.005, 0.2)
        out.append((f"FireballHit_{i}", louder(mix(load(find(IM + impact)) * 0.9, crackle * 0.7)), 0.95))
    # 방패에 막힘: 쇠 쨍 2개
    for i, src in enumerate(["impactMetal_heavy_000.ogg", "impactMetal_heavy_001.ogg"], 1):
        out.append((f"ShieldBlock_{i}", louder(load(find(IM + src)), 2.0), 0.95))
    return out


# ── 새 몬스터·보스·마법서 전용 소리 (2026-12-14, Claude가 고름) ──
RPG = "kenney_rpg-audio/Audio/"


def place(total, *parts):
    """(소리, 시작 초) 들을 total초 길이에 겹쳐 놓기"""
    y = np.zeros(int(total * SR), np.float32)
    for x, t in parts:
        i = int(t * SR)
        n = min(len(x), len(y) - i)
        if n > 0:
            y[i:i + n] += x[:n]
    return y


def new_sounds():
    out = []
    # 저격 해골 조준: 윙 하고 차오르는 소리 1.2초 (점점 커짐)
    aim = cut(load(find(SF + "forceField_000.ogg")), 1.2, 0.05, 0.1)
    aim *= np.linspace(0.3, 1, len(aim), dtype=np.float32)
    out.append(("SniperAim", aim, 0.6))
    # 저격 해골 발사: 굵은 레이저를 조금 낮게
    out.append(("SniperShot", cut(slow_down(load(find(SF + "laserLarge_002.ogg")), 0.85), 0.6, 0.005, 0.2), 0.85))
    # 자폭 해골 불붙음: 똑딱 소리가 점점 빨라짐 (0.9~1초) + 불 타닥
    tick = cut(load(find(UI + "tick_001.ogg")), 0.08, 0.002, 0.03)
    times = [0.0, 0.3, 0.52, 0.68, 0.79, 0.87, 0.93]
    fire = load(find("opengameart/fire-1.ogg"))
    fuse = place(1.0, *[(tick, t) for t in times], (cut(fire[int(2 * SR):], 1.0, 0.05, 0.1) * 0.35, 0.0))
    out.append(("BomberFuse", fuse, 0.8))
    # 자폭 해골 폭발: 우지끈 폭발 + 낮은 쿵
    boom = mix(load(find(SF + "explosionCrunch_000.ogg")), slow_down(load(find(SF + "lowFrequency_explosion_000.ogg")), 0.9) * 0.8)
    out.append(("BomberBoom", boom, 0.7))      # 찌그러짐(louder) 없이, 작게 — 소리가 깨지는 느낌이 나서 (사용자 지적)
    # 강령술사 회복: 부드럽게 웅 하고 퍼지는 소리
    out.append(("NecroHeal", cut(slow_down(load(find(SF + "forceField_002.ogg")), 0.85), 1.0, 0.05, 0.4), 0.7))
    # 연쇄 번개: 지직 (짧고 날카롭게)
    zap = mix(cut(load(find(UI + "glitch_002.ogg")), 0.3, 0.002, 0.1), cut(slow_down(load(find(SF + "laserSmall_001.ogg")), 1.3), 0.25, 0.002, 0.1) * 0.6)
    out.append(("ChainZap", zap, 0.6))
    # 보스 돌진이 벽에 쾅: 돌 깨지는 소리 + 낮은 쿵, 느리고 무겁게
    hit = mix(slow_down(load(find(IM + "impactMining_000.ogg")), 0.7), slow_down(load(find(SF + "lowFrequency_explosion_001.ogg")), 0.8))
    out.append(("BossChargeHit", louder(hit, 2.5), 0.95))
    # 마법서 줍기: 책 펼치는 소리 + 반짝 (확인음)
    out.append(("BookPickup", mix(load(find(RPG + "bookOpen.ogg")), load(find(UI + "confirmation_002.ogg")) * 0.5), 0.8))
    return out


def main_new():
    for name, x, peak in new_sounds():
        x = x / max(1e-6, np.abs(x).max()) * peak
        save_ogg(x, os.path.join(OUT, name + ".ogg"))
        print(f"{name:14s} {len(x) / SR:6.2f}s  (새 전용 소리)")


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, rel, rate, peak in PICKS:
        x = slow_down(load(find(rel)), rate)
        if name == "TorchLoop":
            x = seamless_loop(x)
        elif not name.startswith("Music_"):
            f = min(len(x), int(0.05 * SR))          # 끝 0.05초 살짝 줄여서 뚝 끊기지 않게
            x[-f:] *= np.linspace(1, 0, f, dtype=np.float32)
        x = x / max(1e-6, np.abs(x).max()) * peak
        path = os.path.join(OUT, name + ".ogg")
        save_ogg(x, path)
        print(f"{name:14s} {len(x) / SR:6.2f}s  <- {rel} (x{rate})")

    for name, x, peak in attack_sounds():
        x = x / max(1e-6, np.abs(x).max()) * peak
        save_ogg(x, os.path.join(OUT, name + ".ogg"))
        print(f"{name:14s} {len(x) / SR:6.2f}s  (공격·방패)")


if __name__ == "__main__":
    import sys
    if "new" in sys.argv:      # python tools/make_custom_sounds.py new → 새 전용 소리만 (다른 파일은 다시 안 만듦)
        main_new()
    else:
        main()
        main_new()
