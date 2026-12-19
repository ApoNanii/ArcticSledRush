import os
import math
import wave
import struct
import random

OUT_MUSIC = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Unity\Assets\Audio\Music"
OUT_SFX = r"C:\Users\Metin\.gemini\antigravity\scratch\ArcticSledRush\Unity\Assets\Audio\SFX"
SR = 22050  # Clean, lightweight for WebGL (half size vs 44.1k, crisp for arcade cartoon audio)


def save_wav(path, samples):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(SR)
        clamped = [max(-32767, min(32767, int(s * 32767.0))) for s in samples]
        wf.writeframes(struct.pack("<" + "h" * len(clamped), *clamped))
    print(f"[AUDIO] {os.path.basename(path)} ({len(samples)/SR:.2f}s)")


def midi_to_hz(note):
    return 440.0 * (2.0 ** ((note - 69) / 12.0))


def synth_loop(name, bpm, melody, bass, timbre="bell"):
    beat_s = 60.0 / bpm
    step_s = beat_s * 0.5  # eighth notes
    total_steps = len(melody)
    total_samples = int(total_steps * step_s * SR)
    buf = [0.0] * total_samples

    for i in range(total_steps):
        start = int(i * step_s * SR)
        length = int(step_s * SR)
        m_note = melody[i]
        b_note = bass[i % len(bass)]

        for k in range(length):
            idx = start + k
            if idx >= total_samples:
                break
            t = k / float(SR)
            env = math.exp(-t * 6.5) * min(1.0, t * 120.0)
            s = 0.0
            if m_note > 0:
                f = midi_to_hz(m_note)
                if timbre == "bell":
                    s += 0.30 * env * (math.sin(2 * math.pi * f * t) + 0.45 * math.sin(4 * math.pi * f * t) + 0.2 * math.sin(6 * math.pi * f * t))
                elif timbre == "lead":
                    s += 0.26 * env * (math.sin(2 * math.pi * f * t) + 0.35 * math.sin(6 * math.pi * f * t))
                else:
                    s += 0.28 * env * (math.sin(2 * math.pi * f * t) + 0.5 * math.sin(3 * math.pi * f * t))
            if b_note > 0:
                fb = midi_to_hz(b_note)
                b_env = math.exp(-t * 4.0) * min(1.0, t * 80.0)
                s += 0.25 * b_env * math.sin(2 * math.pi * fb * t)
            # Light sleigh-bell hi-hat on offbeats
            if i % 2 == 1 and t < 0.04:
                s += 0.07 * math.exp(-t * 90.0) * (random.random() * 2.0 - 1.0)
            buf[idx] += s

    # Gentle fade at loop boundaries for zero click
    fade = min(200, total_samples // 10)
    for i in range(fade):
        w = i / float(fade)
        buf[i] *= w
        buf[total_samples - 1 - i] *= w

    save_wav(os.path.join(OUT_MUSIC, f"{name}.wav"), buf)


def gen_all_music():
    # Festive upbeat winter melodies (16-step seamless loops)
    synth_loop("music_menu", 122,
               [72, 76, 79, 84, 81, 79, 76, 0, 74, 77, 81, 86, 84, 79, 76, 72],
               [48, 0, 55, 0, 53, 0, 55, 0, 50, 0, 55, 0, 48, 0, 55, 0], "bell")
    synth_loop("music_city", 136,
               [72, 0, 76, 79, 84, 79, 76, 74, 76, 0, 79, 81, 84, 86, 84, 79],
               [48, 48, 55, 55, 53, 53, 55, 55], "lead")
    synth_loop("music_forest", 132,
               [76, 76, 76, 0, 76, 76, 76, 0, 76, 79, 72, 74, 76, 0, 79, 84],
               [48, 0, 55, 0, 53, 0, 55, 0], "bell")
    synth_loop("music_mountain", 140,
               [74, 78, 81, 86, 83, 81, 78, 74, 76, 79, 83, 88, 86, 83, 81, 78],
               [50, 50, 57, 57, 55, 55, 57, 57], "lead")
    synth_loop("music_village", 128,
               [79, 84, 83, 81, 79, 76, 74, 72, 74, 79, 77, 76, 74, 72, 76, 79],
               [48, 55, 53, 55, 50, 55, 48, 55], "bell")
    synth_loop("music_ice", 144,
               [81, 84, 88, 84, 83, 86, 91, 86, 79, 83, 86, 83, 81, 84, 88, 93],
               [45, 52, 47, 55, 43, 50, 45, 52], "crystal")


def gen_sfx():
    random.seed(42)

    def make(dur, fn):
        n = int(dur * SR)
        return [fn(i / float(SR), dur) for i in range(n)]

    # 1. Snow glide loop (filtered pink-ish snow hiss)
    prev = 0.0
    glide = []
    for i in range(int(2.0 * SR)):
        r = random.random() * 2.0 - 1.0
        prev = 0.82 * prev + 0.18 * r
        glide.append(prev * 0.35)
    save_wav(os.path.join(OUT_SFX, "sfx_glide_loop.wav"), glide)

    # 2. Turn whoosh
    save_wav(os.path.join(OUT_SFX, "sfx_turn.wav"),
             make(0.18, lambda t, d: 0.35 * math.sin(math.pi * t / d) * math.sin(2 * math.pi * (260 + 480 * t / d) * t)))

    # 3. Coin pickup (bright chime; pitch shifted in Unity with combo!)
    save_wav(os.path.join(OUT_SFX, "sfx_coin.wav"),
             make(0.18, lambda t, d: 0.45 * math.exp(-t * 18) * (math.sin(2 * math.pi * (988 if t < 0.06 else 1318) * t) + 0.3 * math.sin(4 * math.pi * 1318 * t))))

    # 4. Jump boing
    save_wav(os.path.join(OUT_SFX, "sfx_jump.wav"),
             make(0.26, lambda t, d: 0.45 * math.exp(-t * 7) * math.sin(2 * math.pi * (220 + 620 * (t / d)) * t)))

    # 5. Landing snow thump
    save_wav(os.path.join(OUT_SFX, "sfx_land.wav"),
             make(0.20, lambda t, d: 0.55 * math.exp(-t * 16) * (math.sin(2 * math.pi * (140 - 80 * t / d) * t) + 0.35 * (random.random() * 2 - 1))))

    # 6. Crash / Collision
    save_wav(os.path.join(OUT_SFX, "sfx_crash.wav"),
             make(0.38, lambda t, d: 0.65 * math.exp(-t * 9) * (0.6 * (random.random() * 2 - 1) + 0.4 * math.sin(2 * math.pi * (110 - 60 * t / d) * t))))

    # 7. Shield block/activate
    save_wav(os.path.join(OUT_SFX, "sfx_shield.wav"),
             make(0.32, lambda t, d: 0.42 * math.exp(-t * 7) * (math.sin(2 * math.pi * (440 + 440 * t / d) * t) + 0.4 * math.sin(2 * math.pi * 880 * t))))

    # 8. Power-up collected (rising arpeggio)
    def pow_fn(t, d):
        notes = [523, 659, 784, 1046]
        f = notes[min(3, int(t / d * 4))]
        return 0.45 * math.exp(-t * 4) * (math.sin(2 * math.pi * f * t) + 0.3 * math.sin(4 * math.pi * f * t))
    save_wav(os.path.join(OUT_SFX, "sfx_powerup.wav"), make(0.36, pow_fn))

    # 9. Turbo rocket ignition
    save_wav(os.path.join(OUT_SFX, "sfx_turbo.wav"),
             make(0.55, lambda t, d: 0.5 * math.exp(-t * 3.5) * (0.5 * (random.random() * 2 - 1) + 0.5 * math.sin(2 * math.pi * (180 + 700 * t / d) * t))))

    # 10. Trick complete sparkle
    save_wav(os.path.join(OUT_SFX, "sfx_trick.wav"),
             make(0.30, lambda t, d: 0.45 * math.exp(-t * 8) * (math.sin(2 * math.pi * (784 + 600 * t / d) * t) + 0.35 * math.sin(2 * math.pi * 1568 * t))))

    # 11. Near-miss whoosh + ping
    save_wav(os.path.join(OUT_SFX, "sfx_nearmiss.wav"),
             make(0.22, lambda t, d: 0.42 * math.sin(math.pi * t / d) * (0.4 * math.sin(2 * math.pi * 1174 * t) + 0.4 * (random.random() * 2 - 1))))

    # 12. Victory fanfare
    def vic_fn(t, d):
        notes = [523, 659, 784, 1046, 1046]
        f = notes[min(4, int(t / d * 5))]
        return 0.48 * math.exp(-t * 2.5) * (math.sin(2 * math.pi * f * t) + 0.35 * math.sin(4 * math.pi * f * t))
    save_wav(os.path.join(OUT_SFX, "sfx_victory.wav"), make(0.65, vic_fn))

    # 13. Defeat / Game over
    def def_fn(t, d):
        notes = [392, 349, 311, 261]
        f = notes[min(3, int(t / d * 4))]
        return 0.42 * math.exp(-t * 2.5) * math.sin(2 * math.pi * f * t)
    save_wav(os.path.join(OUT_SFX, "sfx_defeat.wav"), make(0.60, def_fn))

    # 14. UI Click pop
    save_wav(os.path.join(OUT_SFX, "sfx_ui_click.wav"),
             make(0.07, lambda t, d: 0.45 * math.exp(-t * 55) * math.sin(2 * math.pi * 720 * t)))

    # 15. Chest / Gift open
    save_wav(os.path.join(OUT_SFX, "sfx_chest.wav"),
             make(0.45, lambda t, d: 0.45 * math.exp(-t * 4) * (math.sin(2 * math.pi * (440 + 880 * t / d) * t) + 0.3 * math.sin(2 * math.pi * 1320 * t))))

    # 16. Shop purchase ka-ching
    save_wav(os.path.join(OUT_SFX, "sfx_purchase.wav"),
             make(0.32, lambda t, d: 0.48 * math.exp(-t * 9) * math.sin(2 * math.pi * (1046 if t < 0.1 else 1568) * t)))


if __name__ == "__main__":
    gen_all_music()
    gen_sfx()
    print("=== All 6 music loops + 16 SFX generated ===")
