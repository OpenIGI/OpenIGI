"""Local PBRify inference for selected unmasked HD materials. Run in texture-forge's venv."""
from pathlib import Path
import csv
import hashlib
import sys
import numpy as np
from PIL import Image

here = Path(__file__).resolve().parent
root = here.parents[1]
sys.path.insert(0, str(here.parent / "texture-forge"))
from texture_forge import models, runner

# The cast joint and fascia lip have a vertical boundary. The gravel tiles meet other
# atlas tiles at their edges. Never wrap unrelated parts of the design into them.
axes = {"402_23_1": (True, True), "400_02_1": (True, False),
        "409_03_1": (True, False), "409_16_1": (True, True),
        "404_08_1": (True, True), "M1.14": (False, False), "M1.15": (False, False),
        "409_11_1": (True, True), "409_19_1": (True, False),
        "508_01_1": (False, False), "409_18_1": (True, True)}
if "--atlas" in sys.argv:
    axes={k:(False,False) for k in ("M1.0","M1.1","M1.2","M7.2","M7.3","M7.4",
                                    "M7.5","M7.6","M7.7","M7.10","M7.11","M8.10")}
out = root / "artifacts/pbr-audit/relief"
out.mkdir(exist_ok=True, parents=True)
with (here/"igi1-hd.csv").open(encoding="utf-8-sig") as file:
    rows = {r["Key"]: r for r in csv.DictReader(file)
            if r["Image"].startswith(("hd/1/","tiles-hd/")) and r["Key"] in axes}
with (root/"artifacts/pbr-audit/current.csv").open(encoding="utf-8-sig") as file:
    live = {(r["Key"],r["Png"]) for r in csv.DictReader(file) if r["State"]=="verified"}
images = []
for key in axes:
    row = rows[key]
    source = root / "artifacts/material-audit" / row["Image"]
    digest = hashlib.sha256(source.read_bytes()).hexdigest().upper()
    if digest != row["Hash"] or (key,digest) not in live:
        raise ValueError(f"Stale HD reference {key}")
    with Image.open(source) as image:
        images.append(np.asarray(image.convert("RGB"),dtype=np.float32)/255)
guides = {}
for kind in ("normal","roughness"):
    spec = models.lookup(kind)
    path = models.cache_root()/spec.filename
    if hashlib.sha256(path.read_bytes()).hexdigest() != spec.sha256:
        raise ValueError(f"Unexpected weights {path}")
    with runner.Runner(path,half=False) as network:
        guides[kind]=network.run(images,wrap=list(axes.values()))
for i,key in enumerate(axes):
    # The model emits DX normals. Convert to +Y here. The runtime packer reverses this once.
    xy = (guides["normal"][i][...,:2]*2-1)*np.array([1,-1],dtype=np.float32)
    rough = guides["roughness"][i].mean(axis=-1)
    np.savez_compressed(out/(key+".npz"), normal=xy, rough=rough, png=rows[key]["Hash"])
    print(key, np.round(xy.std(axis=(0,1)),4), np.round(np.percentile(rough,[5,50,95]),3))
