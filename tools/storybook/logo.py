# The start screen's logo: froggy green letters over letters carved from logs.
# Lettering: Titan One by Rodrigo Fuenzalida (SIL Open Font License); everything else is drawn here.
import numpy as np, sys
from PIL import Image, ImageFont, ImageDraw, ImageFilter
from scipy.ndimage import distance_transform_edt as edt, gaussian_filter as gf
FONT=sys.argv[1] if len(sys.argv)>1 else 'font/titan.ttf'; W,H=2000,1500
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
C=lambda s:np.array([int(s[i:i+2],16)/255 for i in(0,2,4)],np.float32)
def nz(sy,sx,seed):
    g=np.random.default_rng(seed).random((int(H/sy)+3,int(W/sx)+3)); return np.asarray(Image.fromarray((g*255).astype('u1')).resize((W,H),Image.BICUBIC),np.float32)/255
rgb=np.zeros((H,W,3),np.float32); al=np.zeros((H,W),np.float32); Y,X=np.mgrid[0:H,0:W].astype(np.float32)
def over(c,a):
    global rgb,al
    a=np.clip(a,0,1); na=a+al*(1-a); rgb=np.where(na[...,None]>1e-5,(c*a[...,None]+rgb*(al*(1-a))[...,None])/np.maximum(na,1e-5)[...,None],0); al=na
mix=lambda a,b,t:a*(1-np.asarray(t)[...,None])+b*np.asarray(t)[...,None]
def letter(ch,cx,cy,size,rot):
    f=ImageFont.truetype(FONT,size); m=Image.new('L',(W,H),0); d=ImageDraw.Draw(m); b=d.textbbox((0,0),ch,font=f); d.text((cx-(b[0]+b[2])/2,cy-(b[1]+b[3])/2),ch,font=f,fill=255); m=m.rotate(rot,Image.BICUBIC,center=(cx,cy)); return np.asarray(m,np.float32)/255
def dist(m): return edt(m>.5),edt(m<=.5)
def light(di,w,soft):   # rounded edges lit from the top left
    h=np.sqrt(np.clip(1-(1-np.clip(di/w,0,1))**2,0,1))*w; h=gf(h,soft); gy,gx=np.gradient(h); n=1/np.sqrt(1+gx*gx+gy*gy); return (gx*.45+gy*.75+.62)*n
grain_w=nz(60,260,5)*46+nz(150,150,6)*30
def wood(rotx=0): 
    g=.5+.5*np.sin((Y+grain_w)*.115); f=nz(5,130,8); return .6*g+.4*f
WG=wood(); MN=nz(26,30,11); BN=nz(70,70,12)
ROW1=[('F',362,8,-0),('R',676,4,18),('O',1034,0,0),('G',1400,-4,14),('S',1700,-8,0)]
ROW2=[('L',470,5,0),('O',828,2,-14),('G',1212,-2,10),('S',1564,-6,-6)]
L1=[(c,letter(c,x,395+dy,500,r),x,395+dy) for c,x,r,dy in ROW1]; L2=[(c,letter(c,x,962+dy,560,r),x,962+dy) for c,x,r,dy in ROW2]
allm=np.maximum.reduce([m for _,m,_,_ in L1+L2]); sh=gf(np.roll(np.roll((edt(allm<.5)<34).astype(np.float32),26,0),8,1),14); over(C('160b05'),sh*.55)
def green(ch,m,x,y):
    di,do=dist(m); over(C('23330f'),sm(33,30,do)); over(C('f4f7c9'),sm(17,14.5,do)); over(C('2d5a16'),sm(7,5,do)); t=np.clip((Y-y+190)/380,0,1); c=mix(np.broadcast_to(C('bdf052'),(H,W,3)),C('4c9d24'),t)
    c=mix(c,C('3f8a20'),sm(.60,.68,BN)*sm(12,30,di)*.55); s=light(di,46,5); c=c*(.60+.62*s)[...,None]; gl=sm(16,24,di)*sm(50,36,di)*sm(.86,1.02,s); c=mix(c,C('fbffe0'),gl*.75); over(c,m)
def face(x,y):   # the "O" in FROGS is the frog himself
    ang=np.arctan2(Y-y,X-x); head=np.hypot((X-x)/205,(Y-y-12)/178); blob=np.minimum((head-1)*178,np.minimum(np.hypot(X-x-92,Y-y+128)-86,np.hypot(X-x+92,Y-y+128)-86)); blob=gf(blob,9)
    m=sm(1.5,-1.5,blob); di,do=dist(m); over(C('23330f'),sm(33,30,do)); over(C('f4f7c9'),sm(17,14.5,do)); over(C('2d5a16'),sm(7,5,do)); t=np.clip((Y-y+200)/380,0,1); c=mix(np.broadcast_to(C('c4f45a'),(H,W,3)),C('55a828'),t)
    jaw=sm(-6,10,(Y-y-34)-.0016*0*(X-x)**2+34*((X-x)/170)**2*1.0); mouth_y=y+66-46*((X-x)/170)**2; belly=sm(-2,6,Y-mouth_y); c=mix(c,C('f6f2bb'),belly*sm(6,16,di)); s_=light(di,52,5); c=c*(.62+.58*s_)[...,None]
    ln=np.abs(Y-mouth_y); c=mix(c,C('24420f'),sm(9,5,ln)*sm(172,164,np.abs(X-x))); 
    for s in(-1,1):
        c=mix(c,C('ff9d7c'),sm(40,16,np.hypot(X-x-s*138,(Y-y-22)*1.25))*.85); c=mix(c,C('24420f'),sm(9,6,np.hypot(X-x-s*20,Y-y+8)))
    over(c,m)
    for s in(-1,1):
        ex,ey=x+s*92,y-130; r=np.hypot(X-ex,Y-ey); over(C('2d5a16'),sm(70,67,r)); over(C('fffbe6'),sm(64,62,r)); over(C('f6b626'),sm(54,52,r)); px_,py_=ex-s*8,ey+6; r3=np.hypot(X-px_,Y-py_); over(C('17110d'),sm(38,36,r3)); over(C('ffffff'),sm(14,12,np.hypot(X-px_+12,Y-py_+15))); over(C('ffffff'),sm(7,5.5,np.hypot(X-px_-12,Y-py_-13))*.9)
def timber(ch,m,x,y):
    di,do=dist(m); over(C('23110a'),sm(33,30,do)); over(C('f3d9a4'),sm(17,14.5,do)); over(C('3a1e10'),sm(7,5,do)); g=WG.copy()
    if ch=='O': r=np.hypot((X-x)*1.0,(Y-y)*.92); g=.5+.5*np.sin(r*.20+2.2*BN+.9*np.sin(np.arctan2(Y-y,X-x)*3))
    c=mix(np.broadcast_to(C('8f5529'),(H,W,3)),C('d99a55'),sm(.2,.85,g)); c=mix(c,C('6a3a1b'),sm(26,8,di)*.65); s=light(di,42,5); c=c*(.58+.62*s)[...,None]; gl=sm(16,24,di)*sm(44,32,di)*sm(.90,1.04,s); c=mix(c,C('fff0cf'),gl*.45)
    over(c,m); top=np.zeros_like(m); ins=m>.5; run=np.zeros(W,np.float32); dep=np.zeros_like(m)
    for j in range(H): run=np.where(ins[j],run+1,0); dep[j]=run
    first=np.cumsum(np.diff(ins.astype(np.int8),axis=0,prepend=0)>0,axis=0); mo=(first==1)*ins*sm(-6,6,(24+62*MN+18*np.sin(X*.05))-dep); mo=gf(mo.astype(np.float32),1.6)*m; ml=mix(np.broadcast_to(C('5b942a'),(H,W,3)),C('b5dc55'),sm(.35,.8,nz(9,9,21))*sm(50,6,dep)); over(mix(np.broadcast_to(C('35611b'),(H,W,3)),ml,sm(.55,.75,mo)),sm(.25,.5,mo))
for a in L2: timber(*a)
for a in L1:
    if a[0]!='O': green(*a)
face(1034,405)
# "N" on a lily pad, between the two words
px,py=1010,684; r=np.hypot(X-px,(Y-py)*1.02); a=np.arctan2(Y-py,X-px); cut=np.abs(np.angle(np.exp(1j*(a+.75)))); R=112+4*np.sin(a*9); pad=sm(2,-2,np.maximum(r-R,(.16-cut)*r)); di,do=dist(pad); over(C('23330f'),sm(25,22,do)); over(C('f4f7c9'),sm(12,10,do)); over(C('2d5a16'),sm(5,3,do))
v=sm(.10,.03,np.abs(((a/(2*np.pi)*11+.3)%1)-.5)*(r/60)); c=mix(np.broadcast_to(C('4a9a33'),(H,W,3)),C('86c94c'),sm(20,110,r)); c=mix(c,C('b8e277'),v*sm(20,40,r)*.8); over(c*(.72+.42*light(di,20,4))[...,None],pad)
m=letter('N',px,py-2,150,-6); di,do=dist(m); over(C('3a1e10'),sm(17,14,do)); over(mix(np.broadcast_to(C('fff3c4'),(H,W,3)),C('ffc94a'),np.clip((Y-py+60)/120,0,1)),m)
im=Image.fromarray((np.clip(np.dstack([rgb,al]),0,1)*255+.5).astype('u1'),'RGBA'); b=im.getbbox(); b=(max(0,b[0]-6),max(0,b[1]-6),min(W,b[2]+6),min(H,b[3]+6)); im=im.crop(b); im=im.resize((im.width//2,im.height//2),Image.LANCZOS); im.save('ui/Logo.png'); print(im.size)
bg=Image.new('RGB',im.size,(120,165,70)); bg.paste(im,(0,0),im); bg.save('logo_prev.png')
