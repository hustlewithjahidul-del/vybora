#!/usr/bin/env python3
"""
Generates original procedural PBR albedo textures, custom 512x512 Android launcher icon,
16 synthesized WAV audio clips, and valid binary glTF 2.0 (GLB) fallback meshes
for the VYBORA Unity 6 project.
"""

import json
import math
import os
import random
import struct
import wave
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
TEX_RES = ROOT / "Assets" / "Resources" / "Textures"
TEX_ART = ROOT / "Assets" / "Art" / "Textures"
AUD_RES = ROOT / "Assets" / "Resources" / "Audio"
AUD_VEH = ROOT / "Assets" / "Audio" / "Vehicles"
AUD_ENV = ROOT / "Assets" / "Audio" / "Environment"
AUD_UI = ROOT / "Assets" / "Audio" / "UI"
AUD_MUS = ROOT / "Assets" / "Audio" / "Music"
CHAR_ART = ROOT / "Assets" / "Art" / "Characters"
VEH_ART = ROOT / "Assets" / "Art" / "Vehicles"

SAMPLE_RATE = 22050


def ensure_dirs():
    for d in [TEX_RES, TEX_ART, AUD_RES, AUD_VEH, AUD_ENV, AUD_UI, AUD_MUS, CHAR_ART, VEH_ART]:
        d.mkdir(parents=True, exist_ok=True)


def clamp_byte(v):
    return max(0, min(255, int(v)))


def make_noise_texture(size, base_rgb, spread, path):
    rng = random.Random(hash(path.name) & 0xFFFF)
    img = Image.new("RGB", (size, size))
    px = img.load()
    for y in range(size):
        for x in range(size):
            n = rng.randint(-spread, spread)
            px[x, y] = (
                clamp_byte(base_rgb[0] + n),
                clamp_byte(base_rgb[1] + n),
                clamp_byte(base_rgb[2] + n),
            )
    img = img.filter(ImageFilter.GaussianBlur(radius=0.5))
    img.save(path)


def generate_textures():
    print("Generating PNG textures & custom app icon...")
    make_noise_texture(512, (48, 50, 54), 16, TEX_RES / "asphalt_albedo.png")
    make_noise_texture(512, (42, 44, 48), 14, TEX_RES / "road_albedo.png")
    make_noise_texture(512, (58, 102, 50), 18, TEX_RES / "grass_albedo.png")

    # Sidewalk paving slabs
    sw = Image.new("RGB", (512, 512), (168, 170, 174))
    draw = ImageDraw.Draw(sw)
    for g in range(0, 512, 64):
        draw.line([(g, 0), (g, 512)], fill=(122, 124, 128), width=3)
        draw.line([(0, g), (512, g)], fill=(122, 124, 128), width=3)
    sw.save(TEX_RES / "sidewalk_albedo.png")

    # Modern glass tower curtain wall
    rng = random.Random(42)
    gt = Image.new("RGB", (512, 512), (34, 52, 72))
    gd = ImageDraw.Draw(gt)
    for row in range(0, 512, 32):
        for col in range(0, 512, 48):
            lit = rng.random() > 0.68
            c = (155, 192, 224) if lit else (56, 86, 114)
            gd.rectangle([col + 3, row + 3, col + 44, row + 28], fill=c)
        gd.rectangle([0, row, 512, row + 3], fill=(24, 34, 46))
    gt.save(TEX_RES / "building_glass.png")

    # Residential facade
    res = Image.new("RGB", (512, 512), (204, 196, 184))
    rd = ImageDraw.Draw(res)
    for row in range(16, 512, 64):
        for col in range(20, 512, 64):
            rd.rectangle([col, row, col + 36, row + 38], fill=(64, 82, 98), outline=(145, 138, 128), width=2)
            rd.rectangle([col - 4, row + 38, col + 40, row + 44], fill=(165, 158, 148))
    res.save(TEX_RES / "building_residential.png")

    # Commercial facade
    com = Image.new("RGB", (512, 512), (126, 98, 86))
    cd = ImageDraw.Draw(com)
    for row in range(0, 512, 48):
        for col in range(12, 512, 64):
            cd.rectangle([col, row + 8, col + 48, row + 36], fill=(82, 110, 132), outline=(62, 52, 46), width=2)
    com.save(TEX_RES / "building_commercial.png")

    # Mirror copy to Art/Textures for direct Unity inspector browsing
    for p in TEX_RES.glob("*.png"):
        (TEX_ART / p.name).write_bytes(p.read_bytes())

    # Custom VYBORA 512x512 Android Launcher Icon (dark navy + glowing cyan V highway emblem)
    icon = Image.new("RGB", (512, 512), (11, 20, 36))
    idraw = ImageDraw.Draw(icon)
    for y in range(512):
        t = y / 511.0
        r = int(10 + 18 * (1 - t))
        g = int(20 + 48 * (1 - t))
        b = int(38 + 82 * (1 - t))
        idraw.line([(0, y), (512, y)], fill=(r, g, b))
    # Horizon glow circle
    idraw.ellipse([106, 136, 406, 436], outline=(38, 198, 245), width=12)
    # Stylized geometric "V" road mark
    idraw.polygon([(126, 152), (192, 152), (256, 336), (320, 152), (386, 152), (282, 404), (230, 404)], fill=(238, 246, 255))
    idraw.polygon([(248, 360), (264, 360), (272, 404), (240, 404)], fill=(38, 198, 245))
    icon.save(TEX_ART / "vybora_icon_512.png")
    icon.save(TEX_RES / "vybora_icon_512.png")


def write_wav(path, samples, sample_rate=SAMPLE_RATE):
    with wave.open(str(path), "w") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(sample_rate)
        packed = struct.pack(f"<{len(samples)}h", *[max(-32767, min(32767, int(s * 32767))) for s in samples])
        wf.writeframes(packed)


def generate_audio():
    print("Synthesizing WAV audio assets...")
    rng = random.Random(101)

    def save_both(name, samples, mirror_dir):
        write_wav(AUD_RES / name, samples)
        write_wav(mirror_dir / name, samples)

    # Engine idle loop (2.0s warm multi-harmonic purr)
    n = int(SAMPLE_RATE * 2.0)
    idle = []
    for i in range(n):
        t = i / SAMPLE_RATE
        f = 54.0 + 1.5 * math.sin(2 * math.pi * 6.0 * t)
        s = (0.45 * math.sin(2 * math.pi * f * t)
             + 0.25 * math.sin(2 * math.pi * f * 2.0 * t)
             + 0.14 * math.sin(2 * math.pi * f * 3.0 * t)
             + 0.06 * (rng.random() * 2 - 1))
        idle.append(s * 0.65)
    save_both("engine_idle.wav", idle, AUD_VEH)

    # Engine start (1.1s crank -> flare -> settle)
    n = int(SAMPLE_RATE * 1.1)
    start = []
    for i in range(n):
        t = i / SAMPLE_RATE
        env = min(1.0, t / 0.12) * math.exp(-max(0.0, t - 0.35) * 1.9)
        freq = 42.0 + 95.0 * min(1.0, t / 0.45) - 35.0 * max(0.0, (t - 0.45) / 0.65)
        s = (0.5 * math.sin(2 * math.pi * freq * t) + 0.3 * math.sin(2 * math.pi * freq * 2.0 * t)) * env
        start.append(s * 0.72)
    save_both("engine_start.wav", start, AUD_VEH)

    # Tyre skid (1.5s filtered squeal)
    n = int(SAMPLE_RATE * 1.5)
    skid = [
        (0.32 * math.sin(2 * math.pi * 1180 * (i / SAMPLE_RATE))
         + 0.22 * math.sin(2 * math.pi * 1420 * (i / SAMPLE_RATE))
         + 0.25 * (rng.random() * 2 - 1)) * 0.55
        for i in range(n)
    ]
    save_both("tyre_skid.wav", skid, AUD_VEH)

    # Car horn (0.6s dual-tone chord)
    n = int(SAMPLE_RATE * 0.6)
    horn = [
        (0.45 * math.sin(2 * math.pi * 415 * (i / SAMPLE_RATE))
         + 0.45 * math.sin(2 * math.pi * 522 * (i / SAMPLE_RATE))) * 0.62
        for i in range(n)
    ]
    save_both("car_horn.wav", horn, AUD_VEH)

    # Door open / close thuds
    door_open = [(rng.random() * 2 - 1) * math.exp(-18 * (i / SAMPLE_RATE)) * 0.5 for i in range(int(SAMPLE_RATE * 0.22))]
    door_close = [
        (0.65 * math.sin(2 * math.pi * 92 * (i / SAMPLE_RATE)) + 0.25 * (rng.random() * 2 - 1))
        * math.exp(-14 * (i / SAMPLE_RATE))
        for i in range(int(SAMPLE_RATE * 0.28))
    ]
    save_both("door_open.wav", door_open, AUD_VEH)
    save_both("door_close.wav", door_close, AUD_VEH)

    # Footstep on asphalt
    step = [
        (0.4 * (rng.random() * 2 - 1) + 0.35 * math.sin(2 * math.pi * 130 * (i / SAMPLE_RATE)))
        * math.exp(-28 * (i / SAMPLE_RATE))
        for i in range(int(SAMPLE_RATE * 0.14))
    ]
    save_both("footstep_asphalt.wav", step, AUD_ENV)

    # City ambience (3.0s gentle low-pass urban breeze)
    n = int(SAMPLE_RATE * 3.0)
    prev = 0.0
    amb = []
    for i in range(n):
        t = i / SAMPLE_RATE
        white = rng.random() * 2 - 1
        prev = 0.94 * prev + 0.06 * white
        chirp = 0.08 * math.sin(2 * math.pi * (2400 + 600 * math.sin(2 * math.pi * 9 * t)) * t) if 1.1 < t < 1.32 else 0.0
        amb.append(prev * 0.55 + chirp)
    save_both("city_ambience.wav", amb, AUD_ENV)

    # Chill ambient music pad loop (4.0s major-7th chord)
    n = int(SAMPLE_RATE * 4.0)
    freqs = [196.0, 246.94, 293.66, 369.99]
    music = []
    for i in range(n):
        t = i / SAMPLE_RATE
        fade = min(1.0, t / 0.25, (4.0 - t) / 0.25)
        s = sum(math.sin(2 * math.pi * f * t) for f in freqs) / len(freqs)
        music.append(s * fade * 0.28)
    save_both("vybora_ambient_music.wav", music, AUD_MUS)

    # Fuel pump & UI cues
    def beep(freq, dur, vol=0.45):
        m = int(SAMPLE_RATE * dur)
        return [math.sin(2 * math.pi * freq * (i / SAMPLE_RATE)) * math.exp(-7 * (i / SAMPLE_RATE)) * vol for i in range(m)]

    save_both("ui_click.wav", beep(660, 0.07, 0.35), AUD_UI)
    save_both("ui_confirm.wav", beep(523, 0.09, 0.38) + beep(784, 0.14, 0.42), AUD_UI)
    save_both("ui_error.wav", beep(240, 0.14, 0.45) + beep(180, 0.18, 0.42), AUD_UI)
    save_both("low_fuel_warning.wav", beep(880, 0.14, 0.5) + [0.0] * 1800 + beep(880, 0.18, 0.5), AUD_UI)
    save_both("pump_activate.wav", beep(440, 0.12, 0.38) + beep(660, 0.15, 0.35), AUD_ENV)
    save_both("pump_confirm.wav", beep(587, 0.10, 0.40) + beep(880, 0.18, 0.42), AUD_ENV)

    # Refuel liquid flow (1.2s gentle filtered noise)
    n = int(SAMPLE_RATE * 1.2)
    prev = 0.0
    flow = []
    for i in range(n):
        t = i / SAMPLE_RATE
        w = rng.random() * 2 - 1
        prev = 0.85 * prev + 0.15 * w
        mod = 0.6 + 0.4 * math.sin(2 * math.pi * 8.0 * t)
        flow.append(prev * mod * 0.42)
    save_both("refuel_flow.wav", flow, AUD_ENV)


def add_box(verts, normals, indices, cx, cy, cz, sx, sy, sz):
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    faces = [
        ((0, 0, 1), [(-hx, -hy, hz), (hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz)]),
        ((0, 0, -1), [(hx, -hy, -hz), (-hx, -hy, -hz), (-hx, hy, -hz), (hx, hy, -hz)]),
        ((1, 0, 0), [(hx, -hy, hz), (hx, -hy, -hz), (hx, hy, -hz), (hx, hy, hz)]),
        ((-1, 0, 0), [(-hx, -hy, -hz), (-hx, -hy, hz), (-hx, hy, hz), (-hx, hy, -hz)]),
        ((0, 1, 0), [(-hx, hy, hz), (hx, hy, hz), (hx, hy, -hz), (-hx, hy, -hz)]),
        ((0, -1, 0), [(-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz), (-hx, -hy, hz)]),
    ]
    for norm, quad in faces:
        base = len(verts)
        for vx, vy, vz in quad:
            verts.append((cx + vx, cy + vy, cz + vz))
            normals.append(norm)
        indices.extend([base, base + 1, base + 2, base, base + 2, base + 3])


def export_glb(path, boxes, rgba):
    verts, normals, indices = [], [], []
    for box in boxes:
        add_box(verts, normals, indices, *box)

    pos_bin = b"".join(struct.pack("<3f", *v) for v in verts)
    nrm_bin = b"".join(struct.pack("<3f", *n) for n in normals)
    idx_bin = b"".join(struct.pack("<H", idx) for idx in indices)
    while len(idx_bin) % 4 != 0:
        idx_bin += b"\x00"

    raw_bin = pos_bin + nrm_bin + idx_bin
    xs = [v[0] for v in verts]
    ys = [v[1] for v in verts]
    zs = [v[2] for v in verts]

    gltf = {
        "asset": {"version": "2.0", "generator": "VYBORA Asset Pipeline"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"mesh": 0, "name": path.stem}],
        "materials": [{
            "name": f"{path.stem}_mat",
            "pbrMetallicRoughness": {
                "baseColorFactor": list(rgba),
                "metallicFactor": 0.2,
                "roughnessFactor": 0.55,
            },
        }],
        "meshes": [{
            "name": path.stem,
            "primitives": [{
                "attributes": {"POSITION": 0, "NORMAL": 1},
                "indices": 2,
                "material": 0,
            }],
        }],
        "accessors": [
            {
                "bufferView": 0,
                "componentType": 5126,
                "count": len(verts),
                "type": "VEC3",
                "min": [min(xs), min(ys), min(zs)],
                "max": [max(xs), max(ys), max(zs)],
            },
            {"bufferView": 1, "componentType": 5126, "count": len(normals), "type": "VEC3"},
            {"bufferView": 2, "componentType": 5123, "count": len(indices), "type": "SCALAR"},
        ],
        "bufferViews": [
            {"buffer": 0, "byteOffset": 0, "byteLength": len(pos_bin), "target": 34962},
            {"buffer": 0, "byteOffset": len(pos_bin), "byteLength": len(nrm_bin), "target": 34962},
            {"buffer": 0, "byteOffset": len(pos_bin) + len(nrm_bin), "byteLength": len(idx_bin), "target": 34963},
        ],
        "buffers": [{"byteLength": len(raw_bin)}],
    }

    json_bytes = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    while len(json_bytes) % 4 != 0:
        json_bytes += b" "

    total_len = 12 + 8 + len(json_bytes) + 8 + len(raw_bin)
    glb = (
        struct.pack("<III", 0x46546C67, 2, total_len)
        + struct.pack("<II", len(json_bytes), 0x4E4F534A)
        + json_bytes
        + struct.pack("<II", len(raw_bin), 0x004E4942)
        + raw_bin
    )
    path.write_bytes(glb)


def generate_models():
    print("Generating valid binary GLB v2 fallback meshes...")
    # Articulated humanoid proportions (1.78m tall, feet at Y=0)
    avatar_boxes = [
        (-0.11, 0.42, 0.0, 0.14, 0.84, 0.16),   # left leg
        (0.11, 0.42, 0.0, 0.14, 0.84, 0.16),    # right leg
        (0.0, 1.12, 0.0, 0.42, 0.58, 0.24),     # torso
        (-0.29, 1.12, 0.0, 0.12, 0.54, 0.14),   # left arm
        (0.29, 1.12, 0.0, 0.12, 0.54, 0.14),    # right arm
        (0.0, 1.62, 0.0, 0.24, 0.30, 0.24),     # head
    ]
    export_glb(CHAR_ART / "vybora_fallback_avatar.glb", avatar_boxes, (0.14, 0.32, 0.54, 1.0))

    # Sedan silhouette (4.4m long, 1.88m wide)
    sedan_boxes = [
        (0.0, 0.55, 0.0, 1.88, 0.62, 4.40),     # chassis
        (0.0, 1.14, -0.25, 1.56, 0.58, 2.20),   # cabin
        (-0.90, 0.34, 1.38, 0.26, 0.68, 0.68),  # FL wheel
        (0.90, 0.34, 1.38, 0.26, 0.68, 0.68),   # FR wheel
        (-0.90, 0.34, -1.38, 0.26, 0.68, 0.68), # RL wheel
        (0.90, 0.34, -1.38, 0.26, 0.68, 0.68),  # RR wheel
    ]
    export_glb(VEH_ART / "vybora_sedan.glb", sedan_boxes, (0.10, 0.42, 0.78, 1.0))


def main():
    ensure_dirs()
    generate_textures()
    generate_audio()
    generate_models()
    print("Asset generation complete.")


if __name__ == "__main__":
    main()
