"""UModelerX DSL generator for the three tabletop shop props.

Usage: python gen_shops.py [root|gacha|sharpener|printer|all] > shops.umx
Run the result with .superpowers/sdd/2026-12-03-dealer-null-character/tools/umx.py in the DiceWorkshop scene.
- `root`    creates the empty container "Shops (UModelerX source)" @0,0,20 (run once, a re-run would add a second container).
- every shop block starts with `del "<Shop>"`, so it can be re-run without overlapping.
- Layout contract (bake_shops.cs): Shops (UModelerX source)/<Shop>/<Part>[/<SubPart>...]. Only groups are parts, shapes are
  leaves; a group's mesh is built from its DIRECT shape children only. Group name = prefab child name.
"""
import random
import sys

ROOT = "Shops (UModelerX source)"
L = []
a = L.append


def shop_header(name):
    a(f'del "{name}"')
    a(f'@"{ROOT}"')
    a(f'  group "{name}" @0,0,0')


def gacha():
    shop_header("Shop_DiceGacha")
    t = "    "
    # Body: pivot = floor centre. Body box 0.16 x 0.16 (w x d) x 0.14 h, front face at z = 0.08.
    a(t + 'group "Body" @0,0,0')
    a(t + '  box "GC_BodyMain" w=0.16 d=0.16 h=0.14 mat=Casino_ChipRed')
    a(t + '  box "GC_BodyBase" w=0.17 d=0.17 h=0.012 mat=Tray_Gold')
    a(t + '  box "GC_BodyBand" w=0.162 d=0.162 h=0.01 mat=Tray_Gold @0,0.10,0')
    a(t + '  cylinder "GC_BodyCollar" r=0.075 h=0.02 disksegments=32 smooth=1 mat=Tray_Gold @0,0.14,0')
    # Dome: pivot = dome centre
    a(t + 'group "Dome" @0,0.235,0')
    a(t + '  sphere "GC_DomeGlass" r=0.09 seg=32 rings=20 smooth=1 pivot=center mat=Shop_DomeGlass')
    a(t + '  sphere "GC_DomeCap" r=0.012 seg=16 rings=10 smooth=1 pivot=center mat=Tray_Gold @0,0.09,0')
    # DiceInside: one child group per die (pivot = die centre), piled in the lower half of the dome.
    # Diameter ~0.022 (workshop.umx D6 scale 0.84 -> 0.022).
    k = 0.022 / 0.84
    rng = random.Random(7)
    a(t + 'group "DiceInside" @0,0.235,0')
    pos = [(0.000, -0.066, 0.000), (0.034, -0.066, 0.000), (-0.034, -0.066, 0.002), (0.002, -0.066, 0.034),
           (-0.001, -0.065, -0.034), (0.018, -0.045, 0.014), (-0.018, -0.046, -0.012)]
    kinds = [("d6", "Dice_D6_Ivory"), ("d8", "Dice_D100_Onyx"), ("d12", "Dice_D12_Amber"), ("d20", "Dice_D100_Onyx"),
             ("d6", "Dice_D100_Onyx"), ("d6", "Dice_D6_Ivory"), ("d8", "Dice_D12_Amber")]
    for i, ((x, y, z), (kind, mat)) in enumerate(zip(pos, kinds)):
        rot = f"{rng.uniform(0, 360):.0f},{rng.uniform(0, 360):.0f},{rng.uniform(0, 360):.0f}"
        a(t + f'  group "Die_{i}" @{x},{y},{z} rot={rot}')
        if kind == "d6":
            a(t + f'    superellipsoid "GC_Die{i}" w={0.84*k:.4f} d={0.84*k:.4f} h={0.84*k:.4f} e1=0.15 e2=0.15 seg=12 rings=12 smooth=1 pivot=center mat={mat}')
        else:
            # regpoly mesh size = (2.0 | 1.87 | 1.70) x r for D8 | D12 | D20 (measured), so r = 0.022 / that
            span, poly = {"d8": (2.0, 2), "d12": (1.87, 3), "d20": (1.70, 4)}[kind]
            a(t + f'    regpoly "GC_Die{i}" r={0.022/span:.4f} poly={poly} pivot=center mat={mat}')
    # Handle: pivot = front-face disc centre (rotation axis = Z)
    a(t + 'group "Handle" @0,0.075,0.08')
    a(t + '  cylinder "GC_HandleDisc" r=0.035 h=0.012 disksegments=32 smooth=1 pivot=center rot=90,0,0 mat=Tray_Gold')
    a(t + '  box "GC_HandleBar" w=0.012 h=0.06 d=0.012 pivot=center mat=Tray_BlackLacquer @0,0,0.012')
    # Outlet: pivot = lid hinge line (top edge of the opening, on the front face)
    a(t + 'group "Outlet" @0,0.045,0.08')
    a(t + '  box "GC_OutletBox" w=0.06 d=0.01 h=0.035 mat=Tray_BlackLacquer @0,-0.035,0.005')
    a(t + '  box "GC_OutletLid" w=0.056 d=0.004 h=0.03 mat=Tray_Gold @0,-0.033,0.012')


def root():
    a(f'group "{ROOT}" @0,0,20')


BLOCKS = {"root": root, "gacha": gacha}

if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    names = ["gacha"] if which == "all" else [which]
    for n in names:
        if n not in BLOCKS:
            sys.exit(f"shop block '{n}' is not written yet")
        BLOCKS[n]()
    print("\n".join(L))
