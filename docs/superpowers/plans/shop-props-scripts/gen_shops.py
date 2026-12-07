"""UModelerX DSL generator for the three tabletop shop props.

Usage: python gen_shops.py [root|gacha|sharpener|printer|all] > shops.umx
Run the result with .superpowers/sdd/2026-12-03-dealer-null-character/tools/umx.py in the DiceWorkshop scene.
- `root`    creates the empty container "Shops (UModelerX source)" @0,0,20 (run once, a re-run would add a second container).
- every shop block starts with `del "<Shop>"`, so it can be re-run without overlapping.
- bake_shops.cs leaves the source root inactive: SetActive(true) on "Shops (UModelerX source)" before running the DSL.
- `all` = gacha + sharpener + printer (not `root`).
- Layout contract (bake_shops.cs): Shops (UModelerX source)/<Shop>/<Part>[/<SubPart>...]. Only groups are parts, shapes are
  leaves; a group's mesh is built from its DIRECT shape children only. Group name = prefab child name.
"""
import random
import sys

ROOT = "Shops (UModelerX source)"
L = []
a = L.append


def shop_header(name, x=0.0):
    a(f'del "{name}"')
    a(f'@"{ROOT}"')
    a(f'  group "{name}" @{x},0,0')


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
    # Outlet: static box, top at y 0.040 (handle disc bottom is y 0.040, so no overlap). Lid = child group `Lid`,
    # pivot on the lid's top (hinge) edge so it swings about local X; Lid pivot absolute y = 0.040 - 0.003 = 0.037.
    a(t + 'group "Outlet" @0,0.040,0.08')
    a(t + '  box "GC_OutletBox" w=0.06 d=0.01 h=0.035 mat=Tray_BlackLacquer @0,-0.035,0.005')
    a(t + '  group "Lid" @0,-0.003,0.012')
    a(t + '    box "GC_OutletLid" w=0.056 d=0.004 h=0.03 mat=Tray_Gold @0,-0.03,0')


def sharpener():
    shop_header("Shop_PencilSharpener", 0.4)
    t = "    "
    # ScoreSheet: pivot = sheet floor-centre, thin box (stays a flat box: thinner than the rounding threshold)
    a(t + 'group "ScoreSheet" @-0.02,0.001,-0.03 rot=0,8,0')
    a(t + '  box "PS_Sheet" w=0.16 d=0.225 h=0.002 mat=Casino_ScorePad')
    # Body: pivot = bottom of the base plate (y 0.002 = on top of the sheet thickness)
    a(t + 'group "Body" @0,0.002,0')
    a(t + '  box "PS_BodyBase" w=0.124 d=0.104 h=0.008 mat=Tray_BlackLacquer')
    a(t + '  box "PS_BodyMain" w=0.12 d=0.10 h=0.08 mat=Casino_ChipRed @0,0.008,0')
    a(t + '  box "PS_BodyTop" w=0.124 d=0.104 h=0.012 mat=Tray_Gold @0,0.088,0')
    a(t + '  cylinder "PS_FrontHole" r=0.022 h=0.004 disksegments=24 smooth=1 pivot=center rot=90,0,0 mat=Tray_BlackLacquer @0,0.05,0.052')
    # NOTE: UModelerX clamps every horizontal shape dimension / radius to >= 0.01, so thin parts (r 0.006 pencil, 0.008 arm, torus r2 0.002) are
    # authored at the smallest allowed size instead; the torus bezel becomes a flat gold disc.
    a(t + '  cylinder "PS_TopBezel" r=0.019 h=0.0015 disksegments=24 smooth=1 mat=Tray_Gold @0,0.102,0')
    a(t + '  cylinder "PS_TopHole" r=0.014 h=0.001 disksegments=24 smooth=1 mat=Tray_BlackLacquer @0,0.1035,0')
    # Crank: pivot = axle centre on the +X side face (x 0.062 = body side face)
    a(t + 'group "Crank" @0.062,0.06,0')
    a(t + '  cylinder "PS_Axle" r=0.01 h=0.02 disksegments=16 smooth=1 pivot=center rot=0,0,90 mat=Casino_Chrome')
    a(t + '  box "PS_Arm" w=0.01 d=0.01 h=0.05 mat=Tray_BlackLacquer @0.015,0,0')
    a(t + '  cylinder "PS_Knob" r=0.01 h=0.02 disksegments=16 smooth=1 pivot=center rot=0,0,90 mat=Tray_Gold @0.025,0.05,0')
    # PencilSocket: empty pose marker at the old Pencil pivot (top hole). Rotation 0, local +Y = out of the hole.
    # Inserting a pencil = copying this position/rotation onto the pencil group (then lower it along local -Y, max 0.05).
    a(t + 'group "PencilSocket" @0,0.098,0')
    # Three pencils lying on the table in front of the score sheet (front edge z <= 0.0925), clear of the crank sweep (|z| <= ~0.061).
    # rot=0,0,90 lays local +Y (pencil length) along world -X; pivot y 0.0112 = ferrule radius, so the pencil rests on y = 0.
    # Spans x = pivot-0.154 (eraser) .. pivot+0.021 (lead); z spacing 0.03 (pencil diameter ~0.022).
    pencil("Pencil_Number", "Shop_PencilBlue", 0.050, 0.110)
    pencil("Pencil_Special", "Shop_PencilRed", 0.042, 0.140)
    pencil("Pencil_Face", "Shop_PencilGreen", 0.056, 0.170)


def pencil(name, shaft_mat, x, z):
    # One pencil group: pivot = boundary between the hex shaft and the sharpened end; local +Y = pencil length.
    # Radius 0.0105 is the UModelerX >= 0.01 clamp (planned 0.006); the lead (w 0.005) is clamped to a 0.01 bead.
    t = "    "
    a(t + f'group "{name}" @{x},0.0112,{z} rot=0,0,90')
    a(t + f'  cylinder "PS_Shaft" r=0.0105 h=0.13 disksegments=6 mat={shaft_mat}')
    a(t + '  cylinder "PS_Ferrule" r=0.011 h=0.012 disksegments=16 smooth=1 mat=Casino_Chrome @0,0.13,0')
    a(t + '  cylinder "PS_Eraser" r=0.0105 h=0.012 disksegments=16 smooth=1 mat=Shop_Eraser @0,0.142,0')
    a(t + '  group "Tip" @0,0,0')
    a(t + '    cone "PS_TipWood" r=0.0105 h=0.018 sides=12 smooth=1 rot=180,0,0 mat=Shop_PencilWood')
    a(t + '    superellipsoid "PS_TipLead" w=0.005 d=0.005 h=0.008 e1=1 e2=1 seg=10 rings=8 smooth=1 pivot=center mat=Tray_BlackLacquer @0,-0.0155,0')


def printer():
    shop_header("Shop_StickerPrinter", 0.8)
    t = "    "
    # Body: pivot = floor centre. Slot depth is 0.01 (UModelerX clamps horizontal sizes to >= 0.01), centred z 0.051 -> front face z 0.056.
    a(t + 'group "Body" @0,0,0')
    a(t + '  box "SP_BodyMain" w=0.12 d=0.10 h=0.08 mat=Tray_BlackLacquer')
    a(t + '  box "SP_BodyBand" w=0.122 d=0.102 h=0.008 mat=Tray_Gold @0,0.035,0')
    a(t + '  box "SP_Screen" w=0.06 d=0.03 h=0.004 mat=Casino_FeltGreen @0,0.08,0')
    a(t + '  box "SP_Slot" w=0.07 d=0.01 h=0.012 mat=Casino_ChipRed @0,0.044,0.051')
    # PaperStrip: pivot = slot exit. Chain Seg0 (flat out of the slot) -> Seg1 (folds down 50 deg) -> Seg2 (flat on the table).
    # Seg2 pivot y = 0.05 - 0.065*sin(50deg) = 0.0002 -> touches the table. Seg0 is 0.055 long so that z length > x width (0.05).
    a(t + 'group "PaperStrip" @0,0.05,0.056')
    a(t + '  group "Seg0" @0,0,0')
    a(t + '    box "SP_Seg0" w=0.05 d=0.055 h=0.0015 mat=Casino_Paper @0,0,0.0275')
    a(t + '    group "Sticker_Circle" @0,0.0015,0.028')
    a(t + '      cylinder "SP_StickerCircle" r=0.012 h=0.001 disksegments=24 smooth=1 mat=Tray_Gold')
    a(t + '    group "Seg1" @0,0,0.055 rot=50,0,0')
    a(t + '      box "SP_Seg1" w=0.05 d=0.065 h=0.0015 mat=Casino_Paper @0,0,0.0325')
    # Star: three thin boxes crossed at 60 deg (six-point star), authored at the smallest allowed width (0.01).
    a(t + '      group "Sticker_Star" @0,0.0015,0.032')
    for ang in (0, 60, 120):
        a(t + f'        box "SP_StickerStar{ang}" w=0.026 d=0.01 h=0.001 mat=Shop_Eraser rot=0,{ang},0')
    a(t + '      group "Seg2" @0,0,0.065 rot=-50,0,0')
    a(t + '        box "SP_Seg2" w=0.05 d=0.075 h=0.0015 mat=Casino_Paper @0,0,0.0375')
    # torn serrated end: five 45-degree diamonds centred on the end edge
    for i, x in enumerate((-0.02, -0.01, 0.0, 0.01, 0.02)):
        a(t + f'        box "SP_Tooth{i}" w=0.01 d=0.01 h=0.0015 mat=Casino_Paper rot=0,45,0 @{x},0,0.075')
    a(t + '        group "Sticker_Square" @0,0.0015,0.035')
    a(t + '          box "SP_StickerSquare" w=0.02 d=0.02 h=0.001 mat=Casino_FeltGreen')


def root():
    a(f'group "{ROOT}" @0,0,20')


BLOCKS = {"root": root, "gacha": gacha, "sharpener": sharpener, "printer": printer}

if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    names = ["gacha", "sharpener", "printer"] if which == "all" else [which]
    for n in names:
        if n not in BLOCKS:
            sys.exit(f"shop block '{n}' is not written yet")
        BLOCKS[n]()
    print("\n".join(L))
