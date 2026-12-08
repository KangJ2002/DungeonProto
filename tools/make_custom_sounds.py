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


if __name__ == "__main__":
    main()
