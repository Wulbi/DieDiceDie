L = []
a = L.append
a('group "Casino" @12.9,-22.01,0 sc=28')
a('  group "Room"')
a('    box "Floor" w=16 d=14 h=0.05 mat=Casino_Carpet @0,-0.05,3')
a('    box "Ceiling" w=16 d=14 h=0.1 mat=Casino_Ceiling @0,4.5,3')
walls = [("Back",16,0.2,0,10.1),("Front",16,0.2,0,-4.1),("Left",0.2,14,-8.1,3),("Right",0.2,14,8.1,3)]
for n,w,d,x,z in walls:
    a(f'    box "Wall_{n}" w={w} d={d} h=4.5 mat=Casino_WallDamask @{x},0,{z}')
    # wainscot / rails inset 0.03-0.05 from wall face
    if n in ("Back","Front"):
        s = -1 if n=="Back" else 1
        zi = z + s*0.13; zr = z + s*0.145; zc = z + s*0.16
        a(f'    box "Wainscot_{n}" w=15.8 d=0.06 h=1.1 mat=Casino_WoodDark @0,0,{zi:.3f}')
        a(f'    box "ChairRail_{n}" w=15.8 d=0.09 h=0.05 mat=Tray_Gold @0,1.1,{zr:.3f}')
        a(f'    box "Crown_{n}" w=15.8 d=0.12 h=0.12 mat=Tray_Gold @0,4.38,{zc:.3f}')
    else:
        s = 1 if n=="Left" else -1
        xi = x + s*0.13; xr = x + s*0.145; xc = x + s*0.16
        a(f'    box "Wainscot_{n}" w=0.06 d=13.8 h=1.1 mat=Casino_WoodDark @{xi:.3f},0,3')
        a(f'    box "ChairRail_{n}" w=0.09 d=13.8 h=0.05 mat=Tray_Gold @{xr:.3f},1.1,3')
        a(f'    box "Crown_{n}" w=0.12 d=13.8 h=0.12 mat=Tray_Gold @{xc:.3f},4.38,3')
for i,z in enumerate([-1.5,1.5,4.5,7.5]):
    a(f'    box "Beam_{i}" w=16 d=0.3 h=0.25 mat=Casino_WoodDark @0,4.25,{z}')
for i,(x,z) in enumerate([(-4.5,1.8),(4.5,1.8),(-4.5,6.8),(4.5,6.8)]):
    a(f'    cylinder "Pillar_{i}" r=0.28 h=4.5 disksegments=28 smooth=1 mat=Casino_MarbleBlack @{x},0,{z}')
    a(f'    cylinder "PillarBase_{i}" r=0.38 h=0.18 disksegments=28 smooth=1 mat=Tray_Gold @{x},0,{z}')
    a(f'    cylinder "PillarCap_{i}" r=0.38 h=0.18 disksegments=28 smooth=1 mat=Tray_Gold @{x},4.07,{z}')
    a(f'    torus "PillarRing_{i}" r1=0.29 r2=0.025 seg=28 sides=8 smooth=1 mat=Tray_Gold @{x},1.1,{z}')
a('  group "Chandeliers"')
for i,(x,z) in enumerate([(-3.2,4.6),(3.2,4.6),(0,8.0)]):
    a(f'    cylinder "Chain_{i}" r=0.015 h=0.85 disksegments=8 mat=Tray_Gold @{x},3.65,{z}')
    a(f'    torus "ChRing_{i}" r1=0.55 r2=0.025 seg=40 sides=8 smooth=1 mat=Tray_Gold @{x},3.45,{z}')
    a(f'    torus "ChRing2_{i}" r1=0.33 r2=0.02 seg=32 sides=8 smooth=1 mat=Tray_Gold @{x},3.22,{z}')
    a(f'    sphere "ChBulbs_{i}" r=0.055 seg=12 rings=8 smooth=1 pivot=center mat=Casino_BulbWarm @{x},3.5,{z}')
    a(f'      mod radialarray batchcount=12 angle=360 rotateaxis=Y offset=.55')
    a(f'    sphere "ChBulbs2_{i}" r=0.045 seg=12 rings=8 smooth=1 pivot=center mat=Casino_BulbWarm @{x},3.27,{z}')
    a(f'      mod radialarray batchcount=8 angle=360 rotateaxis=Y offset=.33')
    a(f'    cone "ChBowl_{i}" r=0.22 h=0.35 sides=24 smooth=1 rot=180,0,0 mat=Tray_Gold @{x},3.3,{z}')
open("room.umx","w").write("\n".join(L)+"\n")
print(len(L))
