L=[]; a=L.append
a('del "YachtTable"')
a('@"Casino" @10.1,-22.01,0')
a('  group "YachtTable"')
t='    '
BW,BD=1.5,0.9; FW,FD=BW-0.12,BD-0.12
a(t+f'box "YT_Body" w={BW} d={BD} h=0.06 mat=Tray_BlackLacquer @0,0.70,0')
a(t+f'box "YT_Trim" w={BW+0.03} d={BD+0.03} h=0.014 mat=Tray_Gold @0,0.686,0')
a(t+f'box "YT_Felt" w={FW} d={FD} h=0.02 mat=Casino_FeltBlack @0,0.76,0')
hz=BD/2-0.03; hx=BW/2-0.03
a(t+f'box "YT_RailN" w={BW} d=0.06 h=0.055 mat=Casino_Velvet @0,0.76,{hz}')
a(t+f'box "YT_RailS" w={BW} d=0.06 h=0.055 mat=Casino_Velvet @0,0.76,{-hz}')
a(t+f'box "YT_RailE" w=0.06 d={FD} h=0.055 mat=Casino_Velvet @{hx},0.76,0')
a(t+f'box "YT_RailW" w=0.06 d={FD} h=0.055 mat=Casino_Velvet @{-hx},0.76,0')
cz=hz-0.026; cx=hx-0.026
a(t+f'box "YT_RailCapN" w={BW} d=0.012 h=0.008 mat=Tray_Gold @0,0.815,{cz:.3f}')
a(t+f'box "YT_RailCapS" w={BW} d=0.012 h=0.008 mat=Tray_Gold @0,0.815,{-cz:.3f}')
a(t+f'box "YT_RailCapE" w=0.012 d={FD} h=0.008 mat=Tray_Gold @{cx:.3f},0.815,0')
a(t+f'box "YT_RailCapW" w=0.012 d={FD} h=0.008 mat=Tray_Gold @{-cx:.3f},0.815,0')
# score area inlay on right half
x0,x1,z0=0.02,0.62,0.29
a(t+f'box "YT_InlayN" w={x1-x0} d=0.006 h=0.002 mat=Tray_Gold @{(x0+x1)/2},0.78,{z0}')
a(t+f'box "YT_InlayS" w={x1-x0} d=0.006 h=0.002 mat=Tray_Gold @{(x0+x1)/2},0.78,{-z0}')
a(t+f'box "YT_InlayE" w=0.006 d={2*z0} h=0.002 mat=Tray_Gold @{x1},0.78,0')
a(t+f'box "YT_InlayW" w=0.006 d={2*z0} h=0.002 mat=Tray_Gold @{x0},0.78,0')
for i,x in enumerate([-0.45,0.45]):
    a(t+f'cylinder "YT_Pedestal_{i}" r=0.08 h=0.64 disksegments=24 smooth=1 mat=Tray_BlackLacquer @{x},0.06,0')
    a(t+f'cylinder "YT_Foot_{i}" r=0.28 h=0.06 disksegments=32 smooth=1 mat=Tray_BlackLacquer @{x},0,0')
    a(t+f'torus "YT_FootRing_{i}" r1=0.28 r2=0.012 seg=32 sides=8 smooth=1 mat=Tray_Gold @{x},0.06,0')
    a(t+f'torus "YT_PedRing_{i}" r1=0.082 r2=0.01 seg=24 sides=8 smooth=1 mat=Tray_Gold @{x},0.4,0')
a(t+'box "YT_ScorePad" w=0.16 d=0.225 h=0.006 mat=Casino_ScorePad rot=0,174,0 @0.22,0.78,0.0')
a(t+'cylinder "YT_Pencil" r=0.0045 h=0.17 disksegments=6 mat=Tray_Gold rot=0,25,90 @0.37,0.7845,-0.04')
a(t+'pipe "YT_Cup" r1=0.05 r2=0.044 h=0.11 sides=28 smooth=1 mat=Casino_Leather @0.5,0.78,0.17')
a(t+'cylinder "YT_CupBottom" r=0.05 h=0.008 disksegments=28 smooth=1 mat=Casino_Leather @0.5,0.78,0.17')
a(t+'torus "YT_CupRim" r1=0.047 r2=0.005 seg=28 sides=6 smooth=1 mat=Tray_Gold @0.5,0.89,0.17')
chips=[("Casino_ChipRed",0.47,-0.13,0.036),("Casino_ChipBlack",0.53,-0.08,0.054),("Casino_ChipBlue",0.55,-0.17,0.027),("Casino_ChipWhite",0.47,-0.22,0.045),("Casino_ChipRed",0.56,-0.25,0.018)]
for i,(m,x,z,h) in enumerate(chips):
    a(t+f'cylinder "YT_Chips_{i}" r=0.02 h={h} disksegments=24 smooth=1 mat={m} @{x},0.78,{z}')
a(t+'cylinder "YT_LampCord" r=0.006 h=2.6 disksegments=6 mat=Tray_Gold @0,1.9,0')
a(t+'cone "YT_LampShade" r=0.42 h=0.22 sides=32 smooth=1 mat=Tray_BlackLacquer @0,1.72,0')
a(t+'torus "YT_LampRim" r1=0.42 r2=0.01 seg=40 sides=6 smooth=1 mat=Tray_Gold @0,1.72,0')
a(t+'sphere "YT_LampBulb" r=0.06 seg=16 rings=10 smooth=1 pivot=center mat=Casino_BulbWarm @0,1.74,0')
# opponent (Game Master) armchair on far side
a(t+'group "YT_GMChair" @0,0,0.78 rot=0,180,0')
a(t+'  cylinder "GMChair_Base" r=0.26 h=0.03 disksegments=24 smooth=1 mat=Casino_Chrome')
a(t+'  cylinder "GMChair_Stem" r=0.035 h=0.5 disksegments=12 smooth=1 mat=Casino_Chrome')
a(t+'  box "GMChair_Seat" w=0.52 d=0.5 h=0.1 mat=Casino_Velvet @0,0.5,0')
a(t+'  box "GMChair_SeatTrim" w=0.53 d=0.51 h=0.012 mat=Tray_Gold @0,0.5,0')
a(t+'  box "GMChair_Back" w=0.52 d=0.09 h=0.62 mat=Casino_Velvet @0,0.6,0.22')
a(t+'  box "GMChair_BackCap" w=0.56 d=0.11 h=0.04 mat=Tray_Gold @0,1.22,0.22')
a(t+'  box "GMChair_ArmL" w=0.06 d=0.42 h=0.2 mat=Tray_BlackLacquer @-0.27,0.6,0.02')
a(t+'  box "GMChair_ArmR" w=0.06 d=0.42 h=0.2 mat=Tray_BlackLacquer @0.27,0.6,0.02')
open("table.umx","w").write("\n".join(L)+"\n"); print(len(L))
