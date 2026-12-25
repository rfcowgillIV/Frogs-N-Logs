# A little picture for everything in the shop that isn't a frog (those are skins.py): hats, buddies,
# upgrades and abilities.  First: hats.py and critters.py, and a server for stick.html (see stickers.py).
# usage: shoppics.py outdir
import json,os,subprocess,sys,cv2
from hats import *
R='/home/claude/repos/fnl-extras/Documents/Coding Projects/Unity Projects/Frogs-N-Logs/Assets/Resources/Storybook/'
shiny=np.array((.4,.6,.69))
def pic(n,ms): save('Pic'+n,[('Body',(0,0,0),merge(ms))])
met=lambda c,hi='ffffff':(lambda v,N:mix(tone(c,2,.08)(v,N),H(hi),smooth(.72,.95,N@shiny)*.75))

# ---- strong legs: a boot with wings
W=lambda s:[petal((s*.10,.40-.05*i,-.16),(s*.55,.75-.42*i,-.75),(s*.8,.2,.5),.40-.07*i,.085,lambda t:H('ffffff')*(1-t)+H('bfe6fa')*t,.18,.15,7) for i in range(3)]
# ---- fly magnet
def mg(p):
    q=p-np.array((0,.30,0)); r=np.hypot(q[...,0],q[...,1]); a=np.hypot(np.maximum(np.abs(r-.20)-.055,0),np.maximum(np.abs(q[...,2])-.055,0))-.022; a=np.where(q[...,1]<0,a,9.)
    b=np.stack([np.maximum(np.abs(np.abs(q[...,0])-.20)-.055,0),np.maximum(np.abs(q[...,1]-.13)-.13,0),np.maximum(np.abs(q[...,2])-.055,0)],-1); return np.minimum(a,L(b)-.022)*.9
pic('Magnet',[xf(clay(mg,(-.32,-.02,-.10),(.32,.62,.10),.0125,lambda v,N:mix(np.where((v[:,1]>.455)[:,None],met('c9d2e2')(v,N),met('e2343c')(v,N)),H('ffffff'),0*v[:,0])),rot('z',-18)@rot('x',0),(0,0,0))]+
    [ball((x,y,.02),.028,tone('ffd84a'),.012) for x,y in((-.02,.80),(.16,.86),(.34,.78))])
# ---- laser eyes
pic('Laser',[rod((s*.235,.79,.50),(s*.235,.60,1.30),.045,lambda v,N:mix(base(v,'ff2030'),H('ffd0d0'),smooth(.2,.9,N[:,1])*.7),9) for s in(-1,1)]+[ball((s*.235,.775,.535),.070,tone('ff4a50',1,0),.02) for s in(-1,1)]+[ball((s*.235,.60,1.31),.085,tone('ffb0b0',1,0),.025) for s in(-1,1)])
# ---- guard zone: a shield with a paw on it
def shd(p):
    x,y=np.abs(p[...,0]),p[...,1]-.36; w=.285*np.clip(1-np.clip(-(y+.02)/.36,0,1)**2.1,0,1)**.8+0*y; d=np.maximum(x-w,np.maximum(y-.27+.10*np.cos(x*9)*0+.05*(x/.28)**2*-1.,-(y+.37))); z=np.abs(p[...,2]+.55*p[...,0]**2-.02)-.030; return np.hypot(np.maximum(d*.8+.02,0),np.maximum(z,0))-.020
def paw(x,y): return np.minimum(np.hypot(x/1.25,(y+.050)/.95)-.066,np.min(np.stack([np.hypot(x-a,(y-b)/1.25)-r for a,b,r in((-.105,.030,.030),(-.040,.085,.034),(.040,.085,.034),(.105,.030,.030))],-1),-1))
def shdc(v,N):
    x,y=np.abs(v[:,0]),v[:,1]-.36; w=.285*np.clip(1-np.clip(-(y+.02)/.36,0,1)**2.1,0,1)**.8; e=np.minimum(w-x,.29-y); c=mix(met('3a8fe0','cfe8ff')(v,N),H('ffcf3a'),smooth(.050,.040,e)); return mix(c,H('fff6e0'),smooth(.006,-.006,paw(v[:,0],y-.01))*(v[:,2]>-.03))
pic('Guard',[clay(shd,(-.36,-.06,-.12),(.36,.70,.10),.0095,shdc)])
# ---- quick dodge: a bolt of lightning
BP=np.array([(.06,.80),(-.20,.36),(-.02,.36),(-.10,.0),(.22,.48),(.04,.48),(.20,.80)])
def pg(x,y,P):
    d=np.full(x.shape,9.); s=np.ones(x.shape)
    for i in range(len(P)):
        a,b=P[i],P[i-1]; e=b-a; wx,wy=x-a[0],y-a[1]; t=np.clip((wx*e[0]+wy*e[1])/(e@e),0,1); d=np.minimum(d,np.hypot(wx-e[0]*t,wy-e[1]*t)); c=np.stack([y>=a[1],y<b[1],e[0]*wy>e[1]*wx]); s=np.where(c.all(0)|(~c).all(0),-s,s)
    return s*d
pic('Dodge',[clay(lambda p:np.hypot(np.maximum(pg(p[...,0],p[...,1],BP)+.004,0),np.maximum(np.abs(p[...,2])-.045,0))-.030,(-.30,-.06,-.12),(.32,.88,.12),.0125,met('ffce1f','fffbd0'))])
# ---- combo keeper: an hourglass
sand=tone('ffcf6a'); wd=tone('9a5a2e',3,.2)
pic('Combo',[lathe([(0,0),(.22,0),(.235,.02),(.235,.055),(.22,.075),(0,.075)],wd,26),lathe([(0,.665),(.22,.665),(.235,.685),(.235,.72),(.22,.74),(0,.74)],wd,26),
    lathe([(.165,.08),(.178,.14),(.165,.22),(.10,.31),(.036,.37),(.10,.43),(.165,.52),(.178,.60),(.165,.66)],lambda v,N:mix(mix(base(v,'bfe9f7'),H('ffc95a'),smooth(.225,.205,v[:,1])+smooth(.395,.41,v[:,1])*smooth(.565,.545,v[:,1])),H('ffffff'),smooth(.86,.95,N@np.array((.5,.35,.79)))*.9),30)]+
    [rod((np.sin(a)*.205,.07,np.cos(a)*.205),(np.sin(a)*.205,.67,np.cos(a)*.205),.017,wd,7) for a in(.9,.9+TAU/3,.9+2*TAU/3)])
# ---- super jump: a spring
t=np.linspace(0,1,120); sp=np.stack([np.sin(t*TAU*4.5)*.19,.09+t*.50,np.cos(t*TAU*4.5)*.19],-1)
pic('Jump',[pipe(sp,.030,met('b9c4d8'),7),lathe([(0,0),(.25,0),(.265,.02),(.26,.05),(.24,.07),(0,.07)],tone('e2343c'),28),lathe([(0,.60),(.25,.60),(.265,.62),(.265,.65),(.24,.675),(0,.68)],tone('62c043'),28)])
# ---- tongues
tg=lambda v,N:mix(mix(base(v,'f2708c'),H('ffb3c2'),smooth(.3,.95,N[:,1])*.7),H('c23a5e'),smooth(.0,-.8,N[:,1])*.6)
t=np.linspace(0,1,70); a=.2+t*TAU*1.55; r=.055+.27*(1-t)**1.15; cu=np.stack([(-.02+np.cos(a)*r),(.52+np.sin(a)*r)*1.,0*t],-1); st0=np.stack([np.linspace(-.48,cu[0,0]-.0,20),.10+.0*np.linspace(0,1,20)+(cu[0,1]-.10)*np.linspace(0,1,20)**2.4,0*np.linspace(0,1,20)],-1)
P=np.concatenate([st0[:-1],cu]); pic('Long',[xf(pipe(P,list(np.linspace(.082,.060,len(P))),tg,10),None,(0,0,0),(1,1,1.5)),ball(tuple(P[-1]),(.085,.085,.10),tg,.018)])
def fl(x,y,z,s): m=[ball((0,0,0),(.075,.070,.10),tone('3a3a4a'),.016),ball((0,.01,.10),.055,tone('3a3a4a'),.014)]+[ball((q*.042,.03,.125),.036,tone('e2343c'),.011) for q in(-1,1)]+[petal((q*.03,.05,-.01),(q*.75,.55,-.45),(0,.8,.6),.19,.060,lambda t:H('eaf8ff')*(1-t*.1),.15,0,7) for q in(-1,1)]; return xf(merge(m),rot('y',30),(x,y,z),s)
t=np.linspace(0,1,40)[:,None]; P=np.array((-.50,.06,0))*(1-t)**2+2*np.array((.12,-.10,0))*t*(1-t)+np.array((.20,.42,0))*t*t
pic('Sticky',[xf(pipe(P,list(np.linspace(.080,.095,40)),tg,10),None,(0,0,0),(1,1,1.4)),ball((.20,.44,0),(.185,.165,.16),lambda v,N:mix(tg(v,N),H('ffe4ea'),smooth(.90,.96,N@shiny)*.8),.016),fl(.07,.60,.10,1.25),fl(.34,.52,.12,1.25)])

# ================================================================ and now the pictures
pi=3.14159; one=lambda m,**k:dict({'m':m,'ry':pi},**k); std=[.50,.42,1.1]
PICS={'hat-top':([one('HatTop')],std),'hat-crown':([one('HatCrown')],std),'hat-beanie':([one('HatBeanie')],std),'hat-flowers':([one('HatFlowers')],[.45,.62,1.1]),'hat-halo':([one('HatHalo')],[.40,.50,1.1]),'hat-stars':([one('HatStars')],std),
 'hat-lamp':([one('HatLamp')],std),'hat-shell':([one('HatShell')],std),'hat-acorn':([one('AcornCap')],std),'hat-party':([one('HatParty')],std),'hat-ringmaster':([one('HatRingmaster')],std),'hat-captain':([one('HatCaptain')],std),'hat-propeller':([one('HatPropeller')],std),'hat-explorer':([one('HatExplorer')],std),
 'helper-dog':([one('Biscuit')],[.55,.32,1.1]),'helper-cat':([one('Cat')],[.55,.32,1.1]),'helper-wolf':([one('Wolf')],[.55,.32,1.1]),
 'speed':([one('Boot'),one('PicWings')],[1.1,.35,.65]),'magnet':([one('PicMagnet')],[.25,.15,1.1]),'double':([one('Fly',x=-.40,y=.24),one('Fly',x=.30,y=-.20,z=.35)],[.45,.45,1.1]),'laser':([one('Frog'),one('PicLaser')],[1.0,.42,1.0]),
 'helper-training':([one('Ball')],std),'helper-guard':([one('PicGuard')],[.25,.08,1.1])}
AB={'ability-lucky':([one('Fly',tint=[1.,.78,.15],gain=5.)],[.45,.45,1.1]),'ability-quickdodge':([one('PicDodge')],[.30,.10,1.1]),'ability-combokeeper':([one('PicCombo')],[.40,.25,1.1]),'ability-superjump':([one('PicJump')],[.40,.25,1.1]),'ability-longtongue':([one('PicLong')],[.15,.10,1.1]),'ability-sticky':([one('PicSticky')],[.25,.20,1.1])}
if __name__=='__main__':
    pic('Wings',W(1)+W(-1))
    PICS.update(AB); json.dump({'p_'+k:{'items':i,'cam':{'p':[0,0,1],'t':[0,0,0],'fov':30,'d':d}} for k,(i,d) in PICS.items()},open('jobs_p.json','w')); subprocess.run(['node',os.path.join(os.path.dirname(os.path.abspath(__file__)),'stick.js'),'jobs_p.json'])
    out=sys.argv[1]; os.makedirs(out,exist_ok=True); SIZE=128; M=SIZE*4; sheet=[]
    for k in PICS:
        im=cv2.imread(f'crit/s_p_{k}.png',cv2.IMREAD_UNCHANGED); a=im[...,3]; y,x=np.where(a>8); im=im[y.min():y.max()+1,x.min():x.max()+1]; h,w=im.shape[:2]; q=(M-60)/max(h,w); im=cv2.resize(im,None,fx=q,fy=q,interpolation=cv2.INTER_AREA if q<1 else cv2.INTER_CUBIC)
        c=np.zeros((M,M,4),np.float32); h,w=im.shape[:2]; oy,ox=(M-h)//2,(M-w)//2; c[oy:oy+h,ox:ox+w]=im/255.; a=c[...,3:4].clip(0,1); rgb=c[...,:3]
        e=cv2.dilate((a[...,0]>.4).astype(np.uint8),cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(27,27))); e=np.clip((cv2.GaussianBlur(e.astype(np.float32),(0,0),2.5)[...,None]-.35)/.3,0,1)
        o=np.concatenate([np.where(a>0,rgb,0)*a+np.array((.93,.98,1.))*(1-a),np.maximum(e,a)],-1); o=(np.clip(cv2.resize(o.astype(np.float32),(SIZE,SIZE),interpolation=cv2.INTER_AREA),0,1)*255+.5).astype(np.uint8)
        cv2.imwrite(f'{out}/{k}.png',o); q=o[...,3:]/255.; sheet.append((o[...,:3]*q+np.array((38,58,96))*(1-q)).astype(np.uint8))
    while len(sheet)%8: sheet.append(np.full((SIZE,SIZE,3),(38,58,96),np.uint8))
    cv2.imwrite('crit/shop.png',cv2.resize(np.vstack([np.hstack(sheet[k:k+8]) for k in range(0,len(sheet),8)]),None,fx=1.8,fy=1.8,interpolation=cv2.INTER_CUBIC))
