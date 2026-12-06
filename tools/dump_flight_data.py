"""Print the prefab values JetSteady's behaviour depends on, read from the installed game.

Lists every prefab with a jetpack component (power, speed, height), every player body (mass, drag,
AtmosphereDampeningScale) and the physics timestep. Run it after a game update and compare the
output with the table in AGENTS.md.

Setup (once, in a throwaway virtual environment outside the repo):
    python -m venv <venv>
    <venv>/Scripts/python -m pip install UnityPy TypeTreeGeneratorAPI

Usage:
    <venv>/Scripts/python -I tools/dump_flight_data.py "<Stationeers dir>"
"""
import os
import sys

import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

JETPACK = ("JetPackPower", "JetPackSpeed", "MaximumHeight", "molesPerEmission")


def load(game_dir):
    data = os.path.join(game_dir, "rocketstation_Data")
    env = UnityPy.load(os.path.join(data, "resources.assets"))
    assets = next(iter(env.files.values()))
    gen = TypeTreeGenerator(assets.unity_version)
    managed = os.path.join(data, "Managed")
    for name in sorted(os.listdir(managed)):
        if name.endswith(".dll"):
            try:
                with open(os.path.join(managed, name), "rb") as fh:
                    gen.load_dll(fh.read())
            except Exception:  # noqa: BLE001 - duplicate identities are harmless
                pass
    env.typetree_generator = gen
    return data, assets.objects


def main():
    if len(sys.argv) != 2:
        print(__doc__, file=sys.stderr)
        return 2
    data, objects = load(sys.argv[1])
    for obj in objects.values():
        if obj.type.name != "GameObject":
            continue
        go = obj.read()
        trees = []
        for comp in go.m_Components:
            ptr = comp.component if hasattr(comp, "component") else comp
            target = objects.get(ptr.path_id)
            if target is None or target.type.name not in ("MonoBehaviour", "Rigidbody"):
                continue
            try:
                trees.append((target.type.name, target.read_typetree()))
            except Exception:  # noqa: BLE001 - components without a readable type tree
                continue
        for _, tree in trees:
            if "JetPackPower" in tree:
                print("jetpack", go.m_Name, {k: tree.get(k) for k in JETPACK})
        if any("SuitSlot" in t or "characterMaxSpeed" in t for _, t in trees):
            body = next((t for n, t in trees if n == "Rigidbody"), {})
            thing = next((t for _, t in trees if "AtmosphereDampeningScale" in t), {})
            print("player", go.m_Name, {k: body.get(k) for k in ("m_Mass", "m_Drag", "m_UseGravity")},
                  {"AtmosphereDampeningScale": thing.get("AtmosphereDampeningScale")})

    for obj in UnityPy.load(os.path.join(data, "globalgamemanagers")).objects:
        if obj.type.name == "TimeManager":
            print("timestep", obj.read_typetree()["Fixed Timestep"])
    return 0


if __name__ == "__main__":
    sys.exit(main())
