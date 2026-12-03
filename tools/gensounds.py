# 임시 효과음·배경음악 합성기 (Claude Code 생성, 출처 문제 없음)
# 사용: python gensounds.py <출력 폴더>
# 파일 이름 = Unity SoundId 이름 (변형이 여러 개면 이름_1, 이름_2 ...). 음악은 Music_Dungeon, Music_Boss
# 나중에 Kenney 등 실제 소리로 바꿀 때는 같은 이름으로 덮어쓰면 된다.
import os, sys, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(7)
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)

def t(sec): return np.arange(int(sec * SR)) / SR
def noise(sec): return rng.uniform(-1, 1, int(sec * SR))
def env(sec, attack=0.005, decay=None, curve=4.0):
    """빠르게 올라갔다가 지수로 줄어드는 소리 크기 모양"""
    n = int(sec * SR); x = np.arange(n) / SR
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    d = np.exp(-curve * x / (decay or sec))
    return a * d
def lowpass(x, cutoff):
    """한 번 걸러서 높은 소리를 줄임 (cutoff: Hz, 배열이면 시간에 따라 바뀜)"""
    c = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    alpha = 1 - np.exp(-2 * np.pi * c / SR)
    y = np.empty_like(x); acc = 0.0
    for i in range(len(x)):
        acc += alpha[i] * (x[i] - acc); y[i] = acc
    return y
def highpass(x, cutoff): return x - lowpass(x, cutoff)
def sweep(f0, f1, sec, shape="sine"):
    f = np.geomspace(f0, f1, int(sec * SR)); ph = 2 * np.pi * np.cumsum(f) / SR
    if shape == "square": return np.sign(np.sin(ph))
    if shape == "saw": return 2 * ((ph / (2 * np.pi)) % 1) - 1
    return np.sin(ph)
def tone(f, sec, shape="sine"): return sweep(f, f, sec, shape)
def mix(*parts):
    n = max(len(p) for p in parts); out = np.zeros(n)
    for p in parts: out[:len(p)] += p
    return out
def at(x, sec, total=None):
    pad = np.zeros(int(sec * SR)); y = np.concatenate([pad, x])
    if total: y = np.pad(y, (0, max(0, int(total * SR) - len(y))))[:int(total * SR)]
    return y
def save(name, x, gain=0.8):
    x = np.asarray(x, dtype=float)
    peak = np.max(np.abs(x)) or 1.0
    x = np.clip(x / peak * gain, -1, 1)
    fade = min(len(x), int(0.004 * SR)); x[-fade:] *= np.linspace(1, 0, fade)   # 끝 '딱' 소리 방지
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())
    print(name, f"{len(x)/SR:.2f}s")

# ── 플레이어 ──
for i in range(2):
    d = 0.35
    whoosh = lowpass(noise(d), np.geomspace(800, 3500 + 500 * i, int(d * SR))) * env(d, 0.03, d, 3)
    fire = sweep(300 + 40 * i, 900, d, "saw") * env(d, 0.01, d, 6) * 0.25
    save(f"FireballCast_{i+1}", mix(whoosh, lowpass(fire, 2500)))
for i in range(3):
    d = 0.45
    save(f"FireballHit_{i+1}", mix(lowpass(noise(d), 1800 - 300 * i) * env(d, 0.002, d, 7),
                                   sweep(180, 50, d) * env(d, 0.002, d, 8) * 0.8))
d = 1.2
save("AoeBlast", mix(lowpass(noise(d), np.geomspace(3000, 200, int(d * SR))) * env(d, 0.003, d, 4),
                     sweep(90, 30, d) * env(d, 0.002, d, 3) * 1.2))
d = 0.45
save("Teleport", mix(sweep(400, 2400, d) * env(d, 0.01, d, 3) * 0.5,
                     highpass(noise(d), 2000) * env(d, 0.02, d, 5) * 0.3))
save("Jump", lowpass(noise(0.15), 1200) * env(0.15, 0.01, 0.15, 5) * 0.6)
save("Land", mix(lowpass(noise(0.18), 500) * env(0.18, 0.002, 0.18, 9), sweep(120, 60, 0.18) * env(0.18, 0.002, 0.18, 10)))
for i in range(4):
    d = 0.12
    save(f"Footstep_{i+1}", lowpass(noise(d), 600 + 120 * i) * env(d, 0.002, d, 12), gain=0.5)
for i in range(2):
    d = 0.3
    save(f"PlayerHurt_{i+1}", mix(lowpass(noise(d), 900) * env(d, 0.002, d, 10), sweep(320 - 40 * i, 140, d, "saw") * env(d, 0.005, d, 7) * 0.4))
d = 1.4
save("PlayerDeath", mix(sweep(300, 60, d, "saw") * env(d, 0.01, d, 2.5) * 0.5, lowpass(noise(d), 400) * env(d, 0.01, d, 3)))

# ── 몬스터 ──
for i in range(2):
    d = 0.4
    save(f"EnemyCast_{i+1}", mix(sweep(900 - 100 * i, 250, d, "square") * env(d, 0.01, d, 5) * 0.25,
                                 lowpass(noise(d), 2000) * env(d, 0.02, d, 6) * 0.4))
for i in range(2):
    d = 0.35
    save(f"EnemyOrbHit_{i+1}", mix(sweep(600, 120, d, "square") * env(d, 0.002, d, 9) * 0.3, lowpass(noise(d), 1500) * env(d, 0.002, d, 9)))
save("MeleeWindup", sweep(150, 600, 0.45, "saw") * env(0.45, 0.2, 0.45, 1.5) * 0.3, gain=0.6)
for i in range(3):
    d = 0.3
    save(f"MeleeSwing_{i+1}", highpass(lowpass(noise(d), np.geomspace(1000, 6000, int(d * SR))), 400) * env(d, 0.05, d, 4))
for i in range(2):
    d = 0.5
    ring = sum(np.sin(2 * np.pi * f * t(d)) * a for f, a in [(820 + 60 * i, 1), (1370, 0.6), (2210, 0.4), (3170, 0.25)])
    save(f"ShieldBlock_{i+1}", mix(ring * env(d, 0.001, d, 6), highpass(noise(d), 3000) * env(d, 0.001, 0.05, 6) * 0.8))
for i in range(3):
    d = 0.18
    clack = mix(*[at(lowpass(noise(0.03), 4000) * env(0.03, 0.001, 0.03, 8), k * 0.035) for k in range(2 + i % 2)])
    save(f"EnemyHurt_{i+1}", mix(clack, sweep(500, 300, d) * env(d, 0.002, d, 10) * 0.3))
for i in range(2):
    d = 1.0
    parts = [at(lowpass(noise(0.05), 3000 + rng.uniform(-800, 800)) * env(0.05, 0.001, 0.05, 8) * rng.uniform(0.4, 1), rng.uniform(0, 0.7)) for _ in range(14)]
    save(f"BoneDeath_{i+1}", mix(*parts, lowpass(noise(d), 300) * env(d, 0.002, 0.3, 6) * 0.6))
d = 0.8
save("WispDeath", mix(sweep(1400, 200, d) * env(d, 0.01, d, 3) * 0.5, highpass(noise(d), 3000) * env(d, 0.05, d, 4) * 0.2))

# ── 보스 ──
d = 2.0
save("BossWake", mix(lowpass(noise(d), 250) * env(d, 0.5, d, 2), sweep(55, 40, d, "saw") * env(d, 0.6, d, 2) * 0.4,
                     mix(*[at(lowpass(noise(0.06), 2500) * env(0.06, 0.001, 0.06, 8) * 0.5, x) for x in np.linspace(0.2, 1.6, 10)])))
d = 1.1
save("BossBlastWarn", mix(sweep(80, 160, d, "saw") * env(d, 0.6, d, 0.8) * 0.4, lowpass(noise(d), np.geomspace(200, 1500, int(d * SR))) * env(d, 0.7, d, 0.5) * 0.5))
for i in range(2):
    d = 1.0
    save(f"BossBlastBoom_{i+1}", mix(lowpass(noise(d), np.geomspace(2500, 150, int(d * SR))) * env(d, 0.002, d, 5), sweep(70 - 10 * i, 28, d) * env(d, 0.002, d, 3) * 1.3))
d = 0.6
save("BossFan", mix(sweep(1200, 300, d, "square") * env(d, 0.005, d, 4) * 0.2, lowpass(noise(d), 2500) * env(d, 0.01, d, 5) * 0.6, sweep(220, 110, d) * env(d, 0.005, d, 4) * 0.4))
d = 2.2
save("BossSummon", mix(*[sweep(200 * k, 600 * k, d) * env(d, 0.6, d, 2) * (0.3 / k) for k in (1, 1.5, 2)], highpass(noise(d), 4000) * env(d, 0.8, d, 2) * 0.15))
d = 0.8
save("ShieldUp", mix(sweep(300, 1200, d) * env(d, 0.05, d, 3) * 0.5, sweep(450, 1800, d) * env(d, 0.05, d, 3) * 0.3))
d = 0.35
save("ShieldHit", mix(np.sin(2 * np.pi * 1600 * t(d)) * env(d, 0.001, d, 9) * 0.6, highpass(noise(d), 4000) * env(d, 0.001, 0.05, 6) * 0.5), gain=0.6)
d = 1.3
save("ShieldBreak", mix(*[at(np.sin(2 * np.pi * rng.uniform(1500, 4500) * t(0.4)) * env(0.4, 0.001, 0.4, 8) * 0.3, rng.uniform(0, 0.4)) for _ in range(12)],
                        highpass(noise(d), 2500) * env(d, 0.002, d, 4) * 0.7, sweep(200, 60, d) * env(d, 0.002, d, 4) * 0.5))
d = 0.5
save("WeakHit", mix(np.sin(2 * np.pi * 1320 * t(d)) * env(d, 0.001, d, 6) * 0.5, np.sin(2 * np.pi * 1980 * t(d)) * env(d, 0.001, d, 6) * 0.3, lowpass(noise(d), 2500) * env(d, 0.001, d, 9)))
d = 1.6
grow = sweep(70, 55, d, "saw") * (1 + 0.5 * np.sin(2 * np.pi * 9 * t(d)))
save("BossRoar", mix(lowpass(grow, 900) * env(d, 0.15, d, 1.5), lowpass(noise(d), 700) * env(d, 0.2, d, 1.8) * 0.8))
d = 3.0
save("BossDeath", mix(lowpass(noise(d), np.geomspace(1500, 80, int(d * SR))) * env(d, 0.01, d, 2.5), sweep(90, 25, d, "saw") * env(d, 0.02, d, 2) * 0.4,
                      *[at(lowpass(noise(0.05), 3000) * env(0.05, 0.001, 0.05, 8) * 0.6, x) for x in rng.uniform(0.3, 2.5, 20)]))

# ── 환경·UI ──
d = 1.4
rumble = lowpass(noise(d), 180) * (0.7 + 0.3 * np.sin(2 * np.pi * 11 * t(d)))
save("DoorOpen", mix(rumble * env(d, 0.1, d, 1.2), sweep(140, 180, d, "saw") * env(d, 0.1, d, 2) * 0.1))
d = 0.6
save("DoorClose", mix(lowpass(noise(d), 200) * env(d, 0.002, d, 6), sweep(90, 40, d) * env(d, 0.002, d, 5) * 1.2))
d = 0.6
save("KeyPickup", mix(*[at(np.sin(2 * np.pi * f * t(0.25)) * env(0.25, 0.002, 0.25, 5), k * 0.08) for k, f in enumerate([1320, 1760, 2640])]))
d = 0.6
save("PotionPickup", mix(*[at(np.sin(2 * np.pi * f * t(0.3)) * env(0.3, 0.005, 0.3, 4) * 0.7, k * 0.06) for k, f in enumerate([523, 659, 784, 1046])],
                         lowpass(noise(0.4), 1200) * env(0.4, 0.05, 0.4, 5) * 0.2))
d = 0.5
save("SpikeWarn", mix(*[at(lowpass(noise(0.04), 2500) * env(0.04, 0.001, 0.04, 8), x) for x in (0, 0.12, 0.24)], sweep(400, 500, d) * env(d, 0.02, d, 3) * 0.1), gain=0.5)
d = 0.45
save("SpikeUp", mix(highpass(noise(d), 1500) * env(d, 0.001, d, 9), *[at(np.sin(2 * np.pi * f * t(0.3)) * env(0.3, 0.001, 0.3, 8) * 0.3, 0.01) for f in (2100, 2900, 3700)]))
save("UIClick", mix(np.sin(2 * np.pi * 1800 * t(0.05)) * env(0.05, 0.001, 0.05, 10), lowpass(noise(0.03), 4000) * env(0.03, 0.001, 0.03, 10) * 0.4), gain=0.5)
d = 2.2
save("GameOver", mix(*[at(tone(f, 0.7, "saw") * env(0.7, 0.01, 0.7, 2) * 0.4, k * 0.45) for k, f in enumerate([392, 349, 311, 262])]))
d = 2.0
save("Escape", mix(*[at(lowpass(tone(f, 0.6, "square"), 2500) * env(0.6, 0.01, 0.6, 2.5) * 0.4, k * 0.15) for k, f in enumerate([523, 659, 784, 1046, 1318])]))
# 횃불 타닥거림 (반복 재생용 3초, 앞뒤가 이어지게)
d = 3.0
crack = [at(highpass(noise(0.02), 1500) * env(0.02, 0.0005, 0.02, 10) * rng.uniform(0.2, 1), rng.uniform(0, d - 0.03), d) for _ in range(40)]
base = lowpass(noise(d), 400) * 0.25
save("TorchLoop", mix(base, *crack), gain=0.6)

# ── 배경음악 (반복 재생, 끝과 처음이 자연스럽게 이어지도록 마디 단위 길이) ──
def pad(freqs, sec, cutoff=900):
    x = sum(sweep(f, f, sec, "saw") * 0.3 + np.sin(2 * np.pi * f * 0.5 * t(sec)) * 0.4 for f in freqs)
    return lowpass(x, cutoff)
def loop_xfade(x, sec=1.0):
    """끝부분을 앞부분에 겹쳐서 이음새가 안 들리게"""
    n = int(sec * SR); head, tail = x[:n].copy(), x[-n:]
    w = np.linspace(0, 1, n); x = x[:-n].copy(); x[:n] = head * w + tail * (1 - w); return x

# 던전: 64초, 느린 단조 화음 + 바람 + 물방울
d = 64.0
chords = [[110, 164.8, 220], [98, 146.8, 196], [87.3, 130.8, 174.6], [82.4, 123.5, 164.8]]
music = np.zeros(int(d * SR))
for k in range(8):
    ch = chords[k % 4]; seg = pad(ch, 9.0, 700) * env(9.0, 2.5, 9.0, 1.2)
    music += at(seg, k * 8.0, d)
wind = lowpass(noise(d), 300 + 200 * (1 + np.sin(2 * np.pi * t(d) / 16))) * 0.35
drips = sum(at(np.sin(2 * np.pi * f * t(0.6)) * env(0.6, 0.001, 0.6, 6) * 0.25, s, d)
            for s, f in zip(rng.uniform(0, d - 1, 18), rng.choice([880, 988, 1175, 1319, 1568], 18)))
save("Music_Dungeon", loop_xfade(music + wind + drips), gain=0.7)

# 보스전: 32초 (120bpm 16마디), 북 + 낮은 반복 베이스 + 단조 아르페지오
d = 32.0; beat = 0.5
music = np.zeros(int(d * SR))
kick = sweep(120, 40, 0.3) * env(0.3, 0.001, 0.3, 6)
snare = highpass(noise(0.2), 1200) * env(0.2, 0.001, 0.2, 8) * 0.5
bass_notes = [55, 55, 65.4, 55, 49, 49, 58.3, 49]
arp = [220, 261.6, 329.6, 440, 329.6, 261.6]
for b in range(int(d / beat)):
    s = b * beat
    music += at(kick * 1.2, s, d) if b % 2 == 0 else at(snare, s, d)
    if b % 4 == 3: music += at(kick * 0.7, s + beat / 2, d)
    f = bass_notes[(b // 4) % len(bass_notes)]
    music += at(lowpass(tone(f, beat * 0.9, "saw"), 400) * env(beat * 0.9, 0.005, beat, 2) * 0.6, s, d)
    for k in range(2):
        nf = arp[(b * 2 + k) % len(arp)] * (2 if (b // 16) % 2 else 1)
        music += at(lowpass(tone(nf, beat / 2, "square"), 1800) * env(beat / 2, 0.005, beat / 2, 4) * 0.12, s + k * beat / 2, d)
save("Music_Boss", loop_xfade(music, 0.25), gain=0.75)
