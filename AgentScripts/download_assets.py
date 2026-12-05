"""Download CC0 assets from Poly Haven into Assets/ThirdParty/PolyHaven and record credits."""
import json
import os
import sys
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DEST = os.path.join(ROOT, "Assets", "ThirdParty", "PolyHaven")
UA = {"User-Agent": "nyc-penthouse-dev"}

HDRIS = {"belfast_sunset_puresky": "2k"}

TEXTURES = {
    "red_brick_03": "2k",
    "brick_wall_02": "2k",
    "white_sandstone_bricks": "2k",
    "concrete_tile_facade": "2k",
    "asphalt_02": "2k",
    "concrete_pavement": "2k",
    "granite_tile": "1k",
    "marble_01": "2k",
    "herringbone_parquet": "2k",
    "grey_plaster": "1k",
    "fabric_leather_02": "1k",
}
TEXTURE_MAPS = {"Diffuse": "diff", "nor_gl": "nor", "Rough": "rough"}

MODELS = {
    "street_lamp_01": "1k",
    "fire_hydrant": "1k",
    "metal_trash_can": "1k",
    "planter_box_01": "1k",
    "potted_plant_02": "1k",
    "sofa_03": "1k",
    "modern_coffee_table_01": "1k",
    "bar_chair_round_01": "1k",
    "mid_century_lounge_chair": "1k",
    "Sofa_01": "1k",
    "ArmChair_01": "1k",
    "dining_table": "1k",
    "GreenChair_01": "1k",
    "fancy_picture_frame_01": "1k",
    "hanging_picture_frame_01": "1k",
    "hanging_picture_frame_02": "1k",
    "vintage_day_bed": "1k",
    "stone_fire_pit": "1k",
    "side_table_01": "1k",
}


def get_json(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA)) as r:
        return json.load(r)


def download(url, path):
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA)) as r, open(path, "wb") as f:
        f.write(r.read())


def fetch_hdri(asset_id, res):
    files = get_json(f"https://api.polyhaven.com/files/{asset_id}")
    url = files["hdri"][res]["hdr"]["url"]
    download(url, os.path.join(DEST, "HDRI", f"{asset_id}_{res}.hdr"))


def fetch_texture(asset_id, res):
    files = get_json(f"https://api.polyhaven.com/files/{asset_id}")
    for key, suffix in TEXTURE_MAPS.items():
        entry = files.get(key, {}).get(res, {})
        fmt = entry.get("jpg") or entry.get("png")
        if fmt is None:
            continue
        ext = os.path.splitext(fmt["url"])[1]
        download(fmt["url"], os.path.join(DEST, "Textures", asset_id, f"{asset_id}_{suffix}{ext}"))


def fetch_model(asset_id, res):
    files = get_json(f"https://api.polyhaven.com/files/{asset_id}")
    fbx = files["fbx"][res]["fbx"]
    folder = os.path.join(DEST, "Models", asset_id)
    download(fbx["url"], os.path.join(folder, f"{asset_id}.fbx"))
    for rel, info in fbx.get("include", {}).items():
        download(info["url"], os.path.join(folder, rel))


def main():
    credits = []
    jobs = (
        [(fetch_hdri, a, r, "HDRI") for a, r in HDRIS.items()]
        + [(fetch_texture, a, r, "Texture") for a, r in TEXTURES.items()]
        + [(fetch_model, a, r, "Model") for a, r in MODELS.items()]
    )
    failed = []
    for fn, asset_id, res, kind in jobs:
        try:
            fn(asset_id, res)
            credits.append((kind, asset_id, res))
            print(f"OK   {kind:7} {asset_id} ({res})", flush=True)
        except Exception as exc:  # noqa: BLE001 - report and continue with the rest
            failed.append(asset_id)
            print(f"FAIL {kind:7} {asset_id}: {exc}", flush=True)

    credits_dir = os.path.join(ROOT, "Assets", "Credits")
    os.makedirs(credits_dir, exist_ok=True)
    with open(os.path.join(credits_dir, "CREDITS.md"), "w", encoding="utf-8") as f:
        f.write("# Credits\n\n## Poly Haven (CC0 1.0, https://polyhaven.com/license)\n\n")
        f.write("| Type | Asset | Resolution | Source |\n|---|---|---|---|\n")
        for kind, asset_id, res in credits:
            f.write(f"| {kind} | {asset_id} | {res} | https://polyhaven.com/a/{asset_id} |\n")
    if failed:
        print("FAILED:", ", ".join(failed))
        sys.exit(1)


if __name__ == "__main__":
    main()
