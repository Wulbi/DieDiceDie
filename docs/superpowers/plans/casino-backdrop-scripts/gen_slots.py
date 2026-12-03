"""Hold-slot strip for DiceTray_Source (tray-local game units). Option A: outside the north wall."""
L = []
a = L.append
a('del "HoldSlots"')
a('@"DiceTray_Source"')
a('  group "HoldSlots"')
t = '    '
ZC = 6.55          # pocket center z
Z0, Z1 = 5.25, 7.85
TOP = 0.7          # strip top
FLOOR = 0.2        # pocket floor (top of slot base)
P = 1.8            # pocket inner size
XS = [-4.0, -2.0, 0.0, 2.0, 4.0]
a(t + f'box "Slot_Base" w=10.9 d={Z1 - Z0:.2f} h={FLOOR + 0.17:.2f} mat=Tray_BlackLacquer @0,-0.17,{ZC}')
a(t + f'box "Slot_LipFront" w=10.9 d=0.35 h={TOP - FLOOR:.2f} mat=Tray_BlackLacquer @0,{FLOOR},{Z0 + 0.175:.3f}')
a(t + f'box "Slot_LipBack" w=10.9 d=0.35 h={TOP - FLOOR:.2f} mat=Tray_BlackLacquer @0,{FLOOR},{Z1 - 0.175:.3f}')
for i, x in enumerate([-3.0, -1.0, 1.0, 3.0]):
    a(t + f'box "Slot_Divider_{i}" w=0.2 d={P} h={TOP - FLOOR:.2f} mat=Tray_BlackLacquer @{x},{FLOOR},{ZC}')
for i, x in enumerate([-5.175, 5.175]):
    a(t + f'box "Slot_End_{i}" w=0.55 d={P} h={TOP - FLOOR:.2f} mat=Tray_BlackLacquer @{x},{FLOOR},{ZC}')
A, C = P / 2 + 0.05, 0.35
ring = [(-A + C, -A), (A - C, -A), (A, -A + C), (A, A - C), (A - C, A), (-A + C, A), (-A, A - C), (-A, -A + C)]
for i, x in enumerate(XS):
    a(t + f'box "Slot_Felt_{i}" w={P} d={P} h=0.02 mat=Tray_Felt @{x},{FLOOR},{ZC}')
    pts = ";".join(f"{px:.3f},0,{pz:.3f}" for px, pz in ring)
    a(t + f'quadstrip "Slot_Rim_{i}" w=0.14 th=0.05 closed=1 depthsegs=6 smooth=1 pts={pts} mat=Tray_Gold @{x},{TOP},{ZC}')
# gold trim around the strip foot (front edge is covered by the tray base)
a(t + f'box "Slot_TrimBack" w=10.94 d=0.04 h=0.05 mat=Tray_Gold @0,-0.07,{Z1 + 0.02:.2f}')
for i, x in enumerate([-5.47, 5.47]):
    a(t + f'box "Slot_TrimSide_{i}" w=0.04 d={Z1 - 5.47:.2f} h=0.05 mat=Tray_Gold @{x},-0.07,{(Z1 + 5.47) / 2:.3f}')
# back corner posts + finials, smaller than the tray's own corner posts
for i, x in enumerate([-5.25, 5.25]):
    a(t + f'cylinder "Slot_Post_{i}" r=0.2 h={TOP + 0.17 + 0.1:.2f} disksegments=24 smooth=1 mat=Tray_Gold @{x},-0.17,{Z1 - 0.2:.2f}')
    a(t + f'sphere "Slot_Finial_{i}" r=0.12 seg=20 rings=12 smooth=1 pivot=center mat=Tray_Gold @{x},{TOP + 0.2:.2f},{Z1 - 0.2:.2f}')
open("slots.umx", "w").write("\n".join(L) + "\n")
print(len(L))
