"""Builds the reference boards for Docs/ArtStyle/AI_Art_Style_Guide.md.

Writes Docs/ArtStyle/img/StyleGuide_Lineup.png (cast at native pixel size, x2) and
StyleGuide_Palettes.png (measured hex ramps). Needs Pillow and LFS PNGs pulled.
Usage: python3 Tools/ArtGen/style_guide_boards.py
"""
import os
from PIL import Image, ImageDraw, ImageFont
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
A = os.path.join(ROOT, 'Assets', '_Project', 'Art') + os.sep
OUT = os.path.join(ROOT, 'Docs', 'ArtStyle', 'img') + os.sep
def fr(p,w,i=0):
    im=Image.open(A+p).convert('RGBA'); return im.crop((i*w,0,i*w+w,im.size[1]))
def crop(im):
    b=im.getchannel('A').point(lambda a:255 if a>30 else 0).getbbox(); return im.crop((b[0],b[1],b[2],im.size[1]))
chars=[('Ninja (player)',crop(fr('Characters/Player/Redesign/Breath_Sheet.png',128).crop((0,0,128,136)))),
 ('Ashigaru',crop(fr('Characters/Enemies/Yari/Ashigaru/Enemy_Ashigaru_Idle.png',320))),
 ('Kumigashira (elite)',crop(fr('Characters/Enemies/Yari/Kumigashira/Enemy_Kumigashira_Idle.png',320))),
 ('Kagemusha ph.1-2',crop(fr('Characters/Enemies/Katana/Kagemusha/Boss_Kagemusha_ArmoredIdle.png',416).crop((0,0,416,257)))),
 ('Kagemusha ph.3',crop(fr('Characters/Enemies/Katana/Kagemusha/Boss_Kagemusha_UnarmoredIdle.png',416).crop((0,0,416,257))))]
gap=24; W=sum(c.size[0] for _,c in chars)+gap*(len(chars)+1); H=200
bg=Image.new('RGBA',(W,H),(26,21,54,255)); d=ImageDraw.Draw(bg)
ground=170; x=gap
for name,c in chars:
    bg.alpha_composite(c,(x,ground-c.size[1])); d.text((x,ground+8),name,fill=(226,213,182,255)); x+=c.size[0]+gap
d.line((0,ground,W,ground),fill=(78,56,48,255),width=1)
bg.resize((W*2,H*2),Image.NEAREST).save(OUT+'StyleGuide_Lineup.png')
pal={
 'Ninja: outline + charcoal gi':['#130B16','#201721','#2B202B','#312734','#3D2C39','#45404F'],
 'Ninja: wine-red obi/sash/wraps':['#492F36','#663845','#763C4A','#884554','#904956'],
 'Ninja: skin':['#8F5B4A','#B28A6A','#D49375','#E19978','#F5C7AE'],
 'Ninja: white hair (lilac shade)':['#7D7180','#978596','#AE9DA9','#C9BBC3','#E4D7D9','#EEE4E5'],
 'Katana slash FX (cyan-white)':['#537A85','#6494A0','#7CB1BA','#9ECED7','#CAEAEF','#F6FBFC'],
 'Kuji cuts (ninjutsu blue)':['#2B81B2','#56A4CF','#7CBFE2','#ECF6FB','#FFFFFF'],
 'Smoke / dust':['#5F5F6C','#7D7A83','#989298','#AFA7A8','#C9C1BC','#E7DDD9'],
 'Gama toad':['#2A1A1B','#50342C','#724639','#835A3A','#9B7350','#CAA27E'],
 'Ashigaru':['#010001','#181622','#282D4A','#4D4C64','#662320','#7C2E24','#853126','#A8641A','#CA8938','#ECC99E'],
 'Kumigashira':['#1D1F32','#35354D','#56141B','#681B23','#811E27','#9E6C3A','#DB9C39','#F6C440','#EECE91','#B0B6C6'],
 'Kagemusha armored':['#090407','#211D22','#362F39','#3E3C49','#554E59','#642128','#922730','#874C37','#DC952D','#F2BB42','#F5E9B5'],
 'Kagemusha unarmored':['#130E14','#2E2936','#3E384D','#443E55','#585169','#6F2B3C','#AA9983','#F0E9D8'],
 'Lantern fire / hazard':['#C62709','#D93F08','#F57A05','#FC9D0B','#FEE885'],
 'Night sky (top->horizon)':['#0C0A1C','#120F28','#1A1536','#241C46','#322656','#443264','#5A4070','#704E76'],
 'Mountains / Fuji':['#262246','#3A3361','#463E70','#544474','#645280','#B2BADB'],
 'Silhouettes + lit windows':['#18142A','#221E3A','#2E2846','#363054','#E2BE60','#DE6242'],
 'Bamboo':['#10121E','#18242E','#1C2E32','#283C40','#324848'],
 'Courtyard':['#1A162E','#28263A','#3A344E','#423664','#504271','#5C2226','#ECAA5C'],
 'Tiles: earth + moss':['#14111C','#382828','#4E3830','#644A3A','#30513D','#5C844E','#85A664'],
 'Tiles: ishigaki stone':['#22202E','#59586A','#6A6C7E','#7A7887','#8A8C9E','#9F9DAC'],
 'Tiles: kawara roof':['#222434','#383C54','#4F5570','#6C7290','#797F9E'],
 'Wood / torii / chochin':['#7C5E3C','#B89460','#D6B680','#5C1E1C','#8A2C24','#B63E2C','#CE5C34','#F08C48','#FFC678'],
 'UI: ink, washi, lacquer':['#14111C','#2E2838','#1E1214','#46221E','#D6C8A8','#E2D5B6','#ECE2C6','#F4ECD4'],
 'UI: gold, vermilion, matcha':['#C49840','#ECC868','#8C201C','#C43424','#E8603C','#789E40','#ACCA66'],
}
sw=44; rowh=40; lab=210
W=lab+11*sw+10; H=rowh*len(pal)+10
im=Image.new('RGB',(W,H),(236,226,198)); d=ImageDraw.Draw(im)
for r,(name,cols) in enumerate(pal.items()):
    y=5+r*rowh; d.text((6,y+12),name,fill=(20,17,28))
    for i,h in enumerate(cols):
        c=tuple(int(h[k:k+2],16) for k in (1,3,5)); x=lab+i*sw
        d.rectangle((x,y,x+sw-3,y+24),fill=c,outline=(20,17,28))
        d.text((x,y+26),h[1:],fill=(20,17,28))
im.save(OUT+'StyleGuide_Palettes.png'); print(im.size)
