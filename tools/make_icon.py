"""Draws the Hydra Display Launcher icon (a TV with a horned, tentacled creature).

Usage: python tools/make_icon.py
Writes src/HDL/Resources/icon.ico and docs/icon.png. Needs Pillow.
Sizes of 24 px and below use a simplified drawing (no tentacles) that stays readable.
"""
import math
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def render(SMALL):
    S=2048
    def P(x,y): return (x*S, y*S)
    img=Image.new("RGBA",(S,S),(0,0,0,0))
    bg=Image.new("RGBA",(S,S)); d=ImageDraw.Draw(bg)
    top=(36,36,42); bot=(13,13,16)
    for y in range(S):
        t=y/(S-1); d.line([(0,y),(S,y)],fill=tuple(int(top[i]*(1-t)+bot[i]*t) for i in range(3))+(255,))
    mask=Image.new("L",(S,S),0); ImageDraw.Draw(mask).rounded_rectangle([0.02*S,0.02*S,0.98*S,0.98*S],radius=0.22*S,fill=255)
    img.paste(bg,(0,0),mask)
    d=ImageDraw.Draw(img)
    d.rounded_rectangle([0.02*S,0.02*S,0.98*S,0.98*S],radius=0.22*S,outline=(60,60,68,255),width=int(0.005*S))
    W=(244,244,247,255); K=(15,15,18,255)

    SC=1
    def dots(pts,w0,w1,col=W):
        n=len(pts)
        for i,(x,y) in enumerate(pts):
            w=(w0+(w1-w0)*(i/(n-1))**1.1)*S/2*SC
            X,Y=P(x,y)
            d.ellipse([X-w,Y-w,X+w,Y+w],fill=col)

    def tentacle(x0,y0,cx,cy,dirn,turns,rend,w0,w1):
        r0=math.hypot(x0-cx,y0-cy); a0=math.atan2(y0-cy,x0-cx); pts=[]
        N=1200
        for i in range(N):
            t=i/(N-1); th=t*turns*2*math.pi; a=a0+dirn*th; r=r0*math.exp(-th*math.log(1/rend)/(turns*2*math.pi))
            pts.append((cx+r*math.cos(a),cy+r*math.sin(a)))
        dots(pts,w0,w1)

    # legs: two short angled strokes
    lw=0.07 if SMALL else 0.042
    for sg in (-1,1):
        x=0.5+sg*0.24
        d.line([P(x,0.67),P(x+sg*0.06,0.80)],fill=W,width=int(lw*S))
        d.ellipse([*P(x+sg*0.06-lw/2,0.80-lw/2),*P(x+sg*0.06+lw/2,0.80+lw/2)],fill=W)

    # screen frame
    fw=0.07 if SMALL else 0.045
    d.rounded_rectangle([*P(0.13,0.15),*P(0.87,0.69)],radius=0.04*S,fill=W)
    d.rounded_rectangle([*P(0.13+fw,0.15+fw),*P(0.87-fw,0.69-fw)],radius=0.015*S,fill=K)

    cx=0.5
    if SMALL:
        _P=P
        def P(x,y): return (0.5*S+(x-0.5)*1.45*S, 0.42*S+(y-0.385)*1.45*S)
        SC=1.45
    # tentacles (inside the screen), mirrored
    for sg in (() if SMALL else (-1,1)):
        tentacle(cx+sg*0.085,0.385, cx+sg*0.225,0.33, -sg,1.1,0.10,0.042,0.011)  # upper: curls up and outward
        tentacle(cx+sg*0.035,0.475, cx+sg*0.145,0.525, sg,1.1,0.10,0.040,0.010)   # lower: curls down and outward

    # head: shield-like dome with short curved horns
    d.rounded_rectangle([*P(cx-0.10,0.25),*P(cx+0.10,0.36)],radius=0.05*S,fill=W)
    d.polygon([P(cx-0.10,0.31),P(cx+0.10,0.31),P(cx+0.078,0.42),P(cx+0.04,0.475),P(cx-0.04,0.475),P(cx-0.078,0.42)],fill=W)
    d.ellipse([*P(cx-0.048,0.44),*P(cx+0.048,0.495)],fill=W)
    d.ellipse([*P(cx-0.072,0.41),*P(cx+0.072,0.485)],fill=W)
    for sg in (-1,1):   # horns: short, curving outward
        pts=[]
        for i in range(40):
            t=i/39
            pts.append((cx+sg*(0.07+0.07*t), 0.285-0.015*t-0.065*t*t))
        dots(pts,0.034,0.008)
    for sg in (-1,1):   # eyes
        ex=cx+sg*0.043
        d.ellipse([*P(ex-0.016,0.35),*P(ex+0.016,0.382)],fill=K)

    if SMALL: P=_P
    out=Image.new("RGBA",(S,S),(0,0,0,0)); out.paste(img,(0,0),mask)
    return out


def main():
    big, small = render(False), render(True)
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    frames = [(small if s <= 24 else big).resize((s, s), Image.LANCZOS) for s in sizes]
    ico = os.path.join(ROOT, "src", "HDL", "Resources", "icon.ico")
    frames[-1].save(ico, sizes=[(s, s) for s in sizes], append_images=frames[:-1])
    big.resize((512, 512), Image.LANCZOS).save(os.path.join(ROOT, "docs", "icon.png"))
    print("wrote", ico, "and docs/icon.png")


if __name__ == "__main__":
    main()
