import math
L = []
a = L.append
a('@"Casino"')
a('  group "Background"')
t = '    '

def stool(prefix, i, x, z, seat_y=0.62, mat_stem="Casino_Chrome"):
    a(t + f'  cylinder "{prefix}_StoolSeat_{i}" r=0.19 h=0.07 disksegments=20 smooth=1 mat=Casino_Velvet @{x:.2f},{seat_y},{z:.2f}')
    a(t + f'  cylinder "{prefix}_StoolStem_{i}" r=0.025 h={seat_y} disksegments=10 smooth=1 mat={mat_stem} @{x:.2f},0,{z:.2f}')
    a(t + f'  cylinder "{prefix}_StoolBase_{i}" r=0.2 h=0.025 disksegments=20 smooth=1 mat={mat_stem} @{x:.2f},0,{z:.2f}')

# --- Roulette table ---
a(t + 'group "Roulette" @-2.7,0,3.6 rot=0,15,0')
a(t + '  box "RL_Cabinet" w=2.3 d=1.1 h=0.72 mat=Tray_BlackLacquer')
a(t + '  box "RL_Trim" w=2.33 d=1.13 h=0.014 mat=Tray_Gold @0,0.706,0')
a(t + '  box "RL_Felt" w=2.2 d=1.0 h=0.03 mat=Casino_FeltGreen @0,0.72,0')
a(t + '  box "RL_RailN" w=2.3 d=0.06 h=0.06 mat=Casino_Velvet @0,0.72,0.52')
a(t + '  box "RL_RailS" w=2.3 d=0.06 h=0.06 mat=Casino_Velvet @0,0.72,-0.52')
a(t + '  box "RL_RailE" w=0.06 d=1.0 h=0.06 mat=Casino_Velvet @1.12,0.72,0')
a(t + '  box "RL_RailW" w=0.06 d=1.0 h=0.06 mat=Casino_Velvet @-1.12,0.72,0')
for i in range(4):
    a(t + f'  box "RL_GridZ_{i}" w=1.2 d=0.006 h=0.002 mat=Tray_Gold @0.3,0.75,{-0.3 + i * 0.2:.2f}')
for i in range(7):
    a(t + f'  box "RL_GridX_{i}" w=0.006 d=0.6 h=0.002 mat=Tray_Gold @{-0.3 + i * 0.2:.2f},0.75,0')
a(t + '  cylinder "RL_Bowl" r=0.42 h=0.12 disksegments=40 smooth=1 mat=Casino_WoodDark @-0.72,0.75,0')
a(t + '  torus "RL_BowlRim" r1=0.42 r2=0.015 seg=40 sides=8 smooth=1 mat=Tray_Gold @-0.72,0.87,0')
a(t + '  gear "RL_Wheel" r1=0.33 r2=0.30 r=0.06 h=0.03 sides=37 th=0.5 mat=Casino_ChipRed @-0.72,0.85,0')
a(t + '  gear "RL_WheelB" r1=0.33 r2=0.30 r=0.06 h=0.031 sides=37 th=0.5 rotation=4.86 mat=Casino_ChipBlack @-0.72,0.85,0')
a(t + '  cone "RL_Hub" r=0.16 h=0.08 sides=24 smooth=1 mat=Tray_Gold @-0.72,0.88,0')
a(t + '  cylinder "RL_Spindle" r=0.012 h=0.08 disksegments=8 mat=Casino_Chrome @-0.72,0.95,0')
for i, (x, z) in enumerate([(0.0, -0.85), (0.7, -0.85), (-0.2, 0.85)]):
    stool("RL", i, x, z)

# --- Blackjack (half round, curved edge toward camera) ---
R = 1.0
arc = [(R * math.cos(math.radians(d)), R * math.sin(math.radians(d))) for d in range(180, 361, 15)]
pts = ";".join(f"{x:.3f},{z:.3f}" for x, z in arc)
pts_in = ";".join(f"{x * 0.9:.3f},{z * 0.9:.3f}" for x, z in arc)
a(t + 'group "Blackjack" @2.0,0,3.9 rot=0,-12,0')
a(t + f'  ngon "BJ_Cabinet" th=0.72 pts={pts} curve=l mat=Tray_BlackLacquer')
a(t + f'  ngon "BJ_Felt" th=0.03 pts={pts_in} curve=l mat=Casino_FeltGreen @0,0.72,0')
rail = ";".join(f"{x * 0.95:.3f},0.75,{z * 0.95:.3f}" for x, z in arc)
a(t + f'  quadstrip "BJ_Rail" w=0.09 th=0.06 pts={rail} mat=Casino_Velvet')
a(t + '  box "BJ_Back" w=2.0 d=0.08 h=0.1 mat=Tray_BlackLacquer @0,0.72,0.0')
a(t + '  box "BJ_ChipRack" w=0.5 d=0.14 h=0.04 mat=Casino_Chrome @0,0.75,-0.1')
for i in range(4):
    a(t + f'  cylinder "BJ_Spot_{i}" r=0.04 h=0.004 disksegments=16 mat=Tray_Gold @{-0.55 + i * 0.37:.2f},0.75,{-0.62 if i in (1, 2) else -0.45}')
for i, dg in enumerate([215, 250, 290, 325]):
    stool("BJ", i, 1.3 * math.cos(math.radians(dg)), 1.3 * math.sin(math.radians(dg)))

# --- Craps table (visible in the wide view) ---
a(t + 'group "Craps" @4.6,0,7.0 rot=0,-25,0')
a(t + '  box "CR_Cabinet" w=2.8 d=1.3 h=0.72 mat=Casino_WoodDark')
a(t + '  box "CR_Felt" w=2.6 d=1.1 h=0.02 mat=Casino_FeltGreen @0,0.72,0')
a(t + '  box "CR_WallN" w=2.8 d=0.1 h=0.3 mat=Casino_WoodDark @0,0.72,0.6')
a(t + '  box "CR_WallS" w=2.8 d=0.1 h=0.3 mat=Casino_WoodDark @0,0.72,-0.6')
a(t + '  box "CR_WallE" w=0.1 d=1.3 h=0.3 mat=Casino_WoodDark @1.35,0.72,0')
a(t + '  box "CR_WallW" w=0.1 d=1.3 h=0.3 mat=Casino_WoodDark @-1.35,0.72,0')
a(t + '  box "CR_RailN" w=2.9 d=0.14 h=0.04 mat=Tray_Gold @0,1.02,0.6')
a(t + '  box "CR_RailS" w=2.9 d=0.14 h=0.04 mat=Tray_Gold @0,1.02,-0.6')

# --- Slot machine row on the back wall ---
arr = 'mod lineararray batchcount=10 direction=1,0,0 length=0.9 lengthtype=Interval'
a(t + 'group "Slots" @-4.5,0,9.45')
for line in [
    'box "SL_Cabinet" w=0.72 d=0.62 h=1.35 mat=Tray_BlackLacquer',
    'box "SL_Trim" w=0.74 d=0.64 h=0.03 mat=Tray_Gold @0,1.35,0',
    'box "SL_Topper" w=0.66 d=0.5 h=0.36 mat=Casino_NeonRed @0,1.38,0.02',
    'box "SL_TopperCap" w=0.7 d=0.54 h=0.05 mat=Tray_Gold @0,1.74,0.02',
    'box "SL_Panel" w=0.62 d=0.22 h=0.06 mat=Casino_Chrome @0,0.66,-0.38 rot=-20,0,0',
    'cylinder "SL_Lever" r=0.015 h=0.35 disksegments=8 mat=Casino_Chrome @0.39,0.9,-0.05',
    'sphere "SL_LeverKnob" r=0.04 seg=12 rings=8 smooth=1 pivot=center mat=Casino_ChipRed @0.39,1.27,-0.05',
]:
    a(t + '  ' + line)
    a(t + '    ' + arr)
for i, m in enumerate(["Casino_SlotScreenA", "Casino_SlotScreenB", "Casino_SlotScreenC"]):
    cnt = 4 if i == 0 else 3
    a(t + f'  box "SL_Screen_{i}" w=0.52 d=0.02 h=0.42 mat={m} @{0.9 * i:.1f},0.85,-0.32')
    a(t + f'    mod lineararray batchcount={cnt} direction=1,0,0 length=2.7 lengthtype=Interval')
for i in range(10):
    a(t + f'  cylinder "SL_Stool_{i}" r=0.17 h=0.06 disksegments=16 smooth=1 mat=Casino_Velvet @{0.9 * i:.1f},0.6,-0.75')
    a(t + f'  cylinder "SL_StoolStem_{i}" r=0.022 h=0.6 disksegments=8 mat=Casino_Chrome @{0.9 * i:.1f},0,-0.75')

# --- Bar along the left wall ---
a(t + 'group "Bar" @-7.0,0,5.0')
a(t + '  box "BR_Counter" w=0.6 d=5.0 h=1.05 mat=Casino_WoodDark')
a(t + '  box "BR_Top" w=0.72 d=5.1 h=0.05 mat=Casino_MarbleBlack @0,1.05,0')
a(t + '  box "BR_TopTrim" w=0.74 d=5.12 h=0.012 mat=Tray_Gold @0,1.04,0')
a(t + '  box "BR_FootRail" w=0.04 d=5.0 h=0.04 mat=Tray_Gold @0.42,0.18,0')
a(t + '  box "BR_Shelf1" w=0.3 d=4.6 h=0.03 mat=Casino_WoodDark @-0.82,1.35,0')
a(t + '  box "BR_Shelf2" w=0.3 d=4.6 h=0.03 mat=Casino_WoodDark @-0.82,1.8,0')
a(t + '  box "BR_BackGlow" w=0.02 d=4.6 h=0.9 mat=Casino_NeonGold @-0.96,1.2,0')
for s, y in enumerate([1.38, 1.83]):
    for j, m in enumerate(["Casino_GlassGreen", "Casino_GlassAmber"]):
        a(t + f'  bezierrevolve "BR_Bottle_{s}_{j}" seg=12 rings=10 smooth=1 mat={m} profile=0,0;.04,0;.04,.18;.03,.22,bezier;.012,.26;.012,.31;0,.31 @-0.82,{y},{-2.1 + 0.18 * j:.2f}')
        a(t + '    mod lineararray batchcount=12 direction=0,0,1 length=0.36 lengthtype=Interval')
for i in range(5):
    stool("BR", i, 0.75, -2.0 + i * 1.0, seat_y=0.78, mat_stem="Tray_Gold")

# --- Velvet rope stanchions behind the Yacht table ---
posts = [(-1.6, 1.55), (-0.55, 1.75), (0.55, 1.75), (1.6, 1.55)]
a(t + 'group "Stanchions"')
for i, (x, z) in enumerate(posts):
    a(t + f'  cylinder "ST_Post_{i}" r=0.025 h=0.95 disksegments=12 smooth=1 mat=Tray_Gold @{x},0,{z}')
    a(t + f'  cylinder "ST_Base_{i}" r=0.16 h=0.03 disksegments=20 smooth=1 mat=Tray_Gold @{x},0,{z}')
    a(t + f'  sphere "ST_Top_{i}" r=0.04 seg=12 rings=8 smooth=1 pivot=center mat=Tray_Gold @{x},0.97,{z}')
for i in range(3):
    (x0, z0), (x1, z1) = posts[i], posts[i + 1]
    mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
    a(t + f'  quadstrip "ST_Rope_{i}" w=0.035 th=0.035 pts={x0},0.9,{z0};{mx},0.68,{mz};{x1},0.9,{z1} mat=Casino_Velvet')

open("bg.umx", "w").write("\n".join(L) + "\n")
print(len(L))
