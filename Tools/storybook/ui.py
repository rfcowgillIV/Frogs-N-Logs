import numpy as np, os
from PIL import Image, ImageFilter, ImageDraw
rng=np.random.default_rng(7); os.makedirs('ui',exist_ok=True)
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def nz(h,w,sy,sx,seed):
    g=np.random.default_rng(seed).random((max(2,int(h/sy)+2),max(2,int(w/sx)+2))); return np.asarray(Image.fromarray((g*255).astype('u1')).resize((w,h),Image.BICUBIC),float)/255
def grain(h,w,seed,sc=1.):
    y=np.arange(h)[:,None]; warp=nz(h,w,26*sc,120*sc,seed)*22*sc+nz(h,w,60*sc,60*sc,seed+1)*10*sc
    g=.5+.5*np.sin((y+warp)*.62/sc); return .55*g+.25*nz(h,w,2.2*sc,46*sc,seed+2)+.20*nz(h,w,1.3,14*sc,seed+3)
def rr(h,w,r,ins=0):
    y,x=np.mgrid[0:h,0:w]+.5; dx=np.abs(x-w/2)-(w/2-ins-r); dy=np.abs(y-h/2)-(h/2-ins-r); return np.hypot(np.maximum(dx,0),np.maximum(dy,0))+np.minimum(np.maximum(dx,dy),0)-r
def out(n,rgb,a): Image.fromarray((np.clip(np.dstack([rgb,a]),0,1)*255+.5).astype('u1'),'RGBA').save(f'ui/{n}.png')
C=lambda s:np.array([int(s[i:i+2],16)/255 for i in(0,2,4)])
def lerp(a,b,t): t=np.asarray(t)[...,None]; return a*(1-t)+b*t
# --- big panel (9-slice, border 72): planks inside a round carved frame with vines at the corners
S=384; d=rr(S,S,46,6); g=grain(S,S,1,1.3); planks=(np.arange(S)//64); base=np.zeros((S,S,3)); tone=np.array([.0,.10,-.05,.06,-.03,.08])[planks][:,None]
base=lerp(np.tile(C('4a2c17'),(S,S,1)),np.tile(C('6b4224'),(S,S,1)),np.clip(g*.75+tone,0,1)); seam=np.minimum(np.arange(S)%64,63-np.arange(S)%64)[:,None]*np.ones((1,S)); base=lerp(base,np.tile(C('24130a'),(S,S,1)),sm(2.2,.2,seam)*.85); base*=1+.10*sm(5,2.5,seam)[...,None]*(np.arange(S)%64<8)[:,None,None]
fr=sm(-27,-25,d); fg=grain(S,S,9,.9); a=np.arctan2(*(np.mgrid[0:S,0:S]-S/2)); bev=np.clip(1-np.abs((d+13)/13),0,1)
frame=lerp(np.tile(C('7d4b25'),(S,S,1)),np.tile(C('c58646'),(S,S,1)),np.clip(.18+.62*np.sqrt(bev)*.9+.35*(fg-.5),0,1)); yy=(np.mgrid[0:S,0:S][0]/S); frame*=(1.10-.22*yy)[...,None]
rgb=lerp(base*(1-.38*sm(-52,-25,d))[...,None],frame,fr); rgb=lerp(rgb,np.tile(C('2a160b'),(S,S,1)),np.maximum(sm(-4,-1.5,d),sm(2.6,.6,np.abs(d+26))))
A=sm(.8,-.8,d); im=Image.fromarray((np.clip(np.dstack([rgb,A]),0,1)*255).astype('u1'),'RGBA')
def leaf(dr,x,y,ang,l,col,ss):
    t=np.linspace(0,np.pi,14); px=np.concatenate([(1-np.cos(t))/2*l,((1-np.cos(t))/2*l)[::-1]]); py=np.concatenate([np.sin(t)*l*.30,-(np.sin(t)*l*.30)[::-1]]); c,s=np.cos(ang),np.sin(ang); pts=[((x+u*c-v*s)*ss,(y+u*s+v*c)*ss) for u,v in zip(px,py)]
    dr.polygon(pts,fill=col,outline=(38,58,20,255),width=int(1.6*ss)); dr.line([(x*ss,y*ss),((x+l*.8*c)*ss,(y+l*.8*s)*ss)],fill=(200,226,120,150),width=int(1.1*ss))
def vines(size,paths,seed,leafl=15):
    ss=3; L=Image.new('RGBA',(size[0]*ss,size[1]*ss)); D=ImageDraw.Draw(L); r=np.random.default_rng(seed); gs=[(108,164,46,255),(136,190,62,255),(84,136,38,255)]
    for P in paths:
        P=np.array(P,float)
        for w,c in((5.6,(38,48,18,255)),(3.6,(94,122,42,255))): D.line([tuple(q*ss) for q in P],fill=c,width=int(w*ss),joint='curve')
        T=np.gradient(P,axis=0)
        for i in range(2,len(P)-1,4):
            an=np.arctan2(T[i][1],T[i][0]); leaf(D,P[i][0],P[i][1],an+r.choice([-1,1])*r.uniform(.6,1.2),leafl*r.uniform(.75,1.15),gs[r.integers(3)],ss)
        leaf(D,P[-1][0],P[-1][1],np.arctan2(T[-1][1],T[-1][0]),leafl,gs[1],ss)
    return L.resize(size,Image.LANCZOS)
def cor(cx,cy,sx,sy,n=26,l=68):
    t=np.linspace(-1,1,n); return [(cx+sx*(19+ (l-19)*max(0,-u)**1.1+4*np.sin(u*9)*(abs(u)>.15)*(u>0)-7*(1-min(1,abs(u)*2.2))*-1),cy+sy*(19+(l-19)*max(0,u)**1.1+4*np.sin(u*9)*(abs(u)>.15)*(u<0)+7*(1-min(1,abs(u)*2.2)))) for u in t]
V=vines((S,S),[cor(0,0,1,1),cor(S,S,-1,-1),cor(S,0,-1,1,18,56)],5); im.alpha_composite(V); im.save('ui/WoodPanel.png')
# --- button (light neutral wood, tinted in code) border 26
h,w=96,192; d=rr(h,w,22,3); g=grain(h,w,31,.95); v=.70+.26*g; y=np.mgrid[0:h,0:w][0]/h; v*=1.10-.22*y; v=v*(1-.34*sm(-9,-3,d)*(y>.5))*(1+.20*sm(-10,-5,d)*(y<.5)); rgb=np.repeat(v[...,None],3,2)*np.array([1.,.985,.95]); rgb=lerp(rgb,np.full((h,w,3),.16),sm(-4.5,-2.5,d)); out('WoodButton',rgb,sm(.8,-.8,d))
# --- soft inset (for boxes inside panels)
d=rr(64,64,14,1); out('Inset',np.ones((64,64,3)),sm(.8,-.8,d)*(1.0-.25*sm(-14,-2,-np.abs(d)-0)*0))
# --- hanging sign for the fly counter
h,w=120,300; d=rr(h-26,w,20,3); d=np.vstack([np.full((26,w),50.),d]); g=grain(h,w,51,1.); rgb=lerp(np.tile(C('7a4a26'),(h,w,1)),np.tile(C('b3773d'),(h,w,1)),g); rgb*=(1.12-.25*np.mgrid[0:h,0:w][0]/h)[...,None]; rgb=lerp(rgb,np.tile(C('2a160b'),(h,w,1)),sm(-4.5,-2.5,d)); rgb*=(1+.16*sm(-11,-6,d)*(np.mgrid[0:h,0:w][0]<60))[...,None]
im=Image.fromarray((np.clip(np.dstack([rgb,sm(.8,-.8,d)]),0,1)*255).astype('u1'),'RGBA'); rope=[[(60+3*np.sin(t*5),t*34) for t in np.linspace(0,1,8)],[(240+3*np.sin(t*4+1),t*34) for t in np.linspace(0,1,8)]]; im.alpha_composite(vines((w,h),rope,3,12)); im.alpha_composite(vines((w,h),[[(12+t*70,108-6*np.sin(t*3)) for t in np.linspace(0,1,14)],[(288-t*46,34+5*np.sin(t*4)) for t in np.linspace(0,1,12)]],8,14)); im.save('ui/WoodSign.png')
# --- mini map frame (rounded square ring) + mask
S=320; d=rr(S,S,86,14); ring=np.abs(d+9)-10; g=grain(S,S,71,.9); bev=np.clip(1-np.abs(d+9)/10,0,1); rgb=lerp(np.tile(C('6e4120'),(S,S,1)),np.tile(C('c98b4b'),(S,S,1)),np.clip(.15+.65*np.sqrt(bev)+.3*(g-.5),0,1)); rgb=lerp(rgb,np.tile(C('2a160b'),(S,S,1)),sm(-3,-1.2,ring)); im=Image.fromarray((np.clip(np.dstack([rgb,sm(.8,-.8,ring)]),0,1)*255).astype('u1'),'RGBA')
def around(a0,a1,n=60):
    o=[]
    for a in np.linspace(a0,a1,n):
        lo,hi=0,230
        for _ in range(24):
            m=(lo+hi)/2; x,y=S/2+m*np.cos(a),S/2+m*np.sin(a); dx=abs(x-S/2)-(S/2-14-86);dy=abs(y-S/2)-(S/2-14-86); q=np.hypot(max(dx,0),max(dy,0))+min(max(dx,dy),0)-86
            if q<-9: lo=m
            else: hi=m
        m+=5*np.sin(a*11); o.append((S/2+m*np.cos(a),S/2+m*np.sin(a)))
    return o
im.alpha_composite(vines((S,S),[around(2.0,4.6),around(-.9,.9)],12,19)); im.save('ui/MapFrame.png'); out('MapMask',np.ones((S,S,3)),sm(.8,-.8,d+12))
# --- fly icon, eagle shadow, title sign
ss=4; I=Image.new('RGBA',(96*ss,96*ss)); D=ImageDraw.Draw(I); E=lambda b,f,o=(30,18,10,255),wd=3: D.ellipse([q*ss for q in b],fill=f,outline=o,width=wd*ss)
E((4,30,44,56),(226,241,250,235));E((52,30,92,56),(226,241,250,235));E((31,32,65,90),(66,70,82,255));D.rectangle([36*ss,60*ss,60*ss,64*ss],fill=(34,36,44,255));D.rectangle([36*ss,72*ss,60*ss,76*ss],fill=(34,36,44,255));E((22,8,49,40),(214,36,42,255));E((47,8,74,40),(214,36,42,255))
for x in(29,54): D.ellipse([x*ss,14*ss,(x+8)*ss,22*ss],fill=(255,255,255,235))
I.resize((96,96),Image.LANCZOS).save('ui/FlyIcon.png')
I=Image.new('L',(256*ss,256*ss));D=ImageDraw.Draw(I); f=lambda P:[(p[0]*ss,p[1]*ss) for p in P]
half=[(128,64),(136,74),(142,92),(168,84),(200,84),(232,98),(250,118),(238,117),(243,130),(228,125),(231,139),(214,131),(214,145),(198,135),(194,147),(178,137),(160,142),(146,144),(142,172),(154,198),(142,196),(136,204),(128,200)]
D.polygon(f(half+[(256-x,y) for x,y in half[::-1]]),fill=255); I=I.resize((256,256),Image.LANCZOS).filter(ImageFilter.GaussianBlur(2.5)); a=np.asarray(I,float)/255; out('EagleShadow',np.ones((256,256,3)),a)
P=Image.open('ui/WoodPanel.png'); sheet=Image.new('RGBA',(1500,820),(116,168,60,255)); 
def nine(im,b,w,h):
    o=Image.new('RGBA',(w,h)); W,Hh=im.size; xs=[(0,b,0,b),(b,W-b,b,w-b),(W-b,W,w-b,w)]; ys=[(0,b,0,b),(b,Hh-b,b,h-b),(Hh-b,Hh,h-b,h)]
    for a in xs:
        for c in ys: o.paste(im.crop((a[0],c[0],a[1],c[1])).resize((max(1,a[3]-a[2]),max(1,c[3]-c[2]))),(a[2],c[2]))
    return o
sheet.alpha_composite(nine(P,72,760,640),(20,20)); B=Image.open('ui/WoodButton.png')
def tint(im,c): a=np.asarray(im,float)/255; a=a.copy(); a[...,:3]*=C(c); return Image.fromarray((a*255).astype('u1'),'RGBA')
for i,(c,wd) in enumerate((('a56a38',220),('f2b13a',220),('7cc242',260),('a56a38',150))): sheet.alpha_composite(tint(nine(B,26,wd,64),c),(70,90+i*90))
sheet.alpha_composite(Image.open('ui/WoodSign.png'),(820,20)); sheet.alpha_composite(Image.open('ui/MapFrame.png'),(820,170)); sheet.alpha_composite(Image.open('ui/FlyIcon.png'),(1160,40)); sheet.alpha_composite(tint(Image.open('ui/EagleShadow.png'),'203010'),(1170,200)); sheet.convert('RGB').save('ui_sheet.jpg',quality=90)
