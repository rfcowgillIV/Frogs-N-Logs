# The hats from before the party update, sculpted properly (they used to be balls and cylinders).
# 0.47 = as wide as a frog's crown; they sit at y = 0.  Run: python3 hats.py
from shapes import *
TAU=2*np.pi
pol=lambda p:(np.hypot(p[...,0],p[...,2]),np.arctan2(p[...,0],p[...,2]))   # how far out, and which way round (0 = the front)
def sx(a,b,k): return ss(a,-b,k)   # both at once, with a soft edge where they meet
def hat(n,parts): save(n,[(k,pv,m) for k,pv,m in parts])
def star2(x,y,R=1.,inner=.46):   # signed distance to a five-pointed star, point up
    a=np.arctan2(x,y); r=np.hypot(x,y); k=TAU/5; a=np.abs((a+k/2)%k-k/2); px,py=np.sin(a)*r,np.cos(a)*r
    B=np.array((np.sin(k/2)*inner*R,np.cos(k/2)*inner*R)); A=np.array((0.,R)); e=B-A; t=np.clip(((px-A[0])*e[0]+(py-A[1])*e[1])/(e@e),0,1); d=np.hypot(px-A[0]-e[0]*t,py-A[1]-e[1]*t); return np.where(e[0]*(py-A[1])-e[1]*(px-A[0])<0,-d,d)
def star(R,th,res,c='ffcf3a'):   # a puffy star, facing forward
    e=th*.34
    def f(p): d=star2(p[...,0],p[...,1],R); return (np.hypot(np.maximum(d+e,0),np.maximum(np.abs(p[...,2])-th*.66*np.sqrt(np.clip(-d/(R*.42),0,1)),0))-e)*.8
    v,N,k,t=clay(f,(-R*1.25,-R*1.15,-th*2.6),(R*1.25,R*1.25,th*2.6),res,lambda v,N:mix(mix(base(v,c),H('fff3b0'),smooth(.2,.9,N[:,1])*.55),H('d98a1e'),smooth(-.1,-.9,N[:,1])*.6))
    z=L(N)<.5; N[z]=np.stack([0*v[z,2],0*v[z,2],np.where(v[z,2]<0,-1.,1.)],-1); return v,N,k,t   # (the flat middle faces straight out)
def gem(p,r,c,D): D=np.array(D,float); D/=np.linalg.norm(D); return ball(p,(r,r*1.1,r),lambda v,N:mix(mix(base(v,c),H('ffffff'),smooth(.86,.95,N@np.array((.3,.75,.59)))*.85),np.array(H(c))*.55,smooth(0,-.9,N[:,1])*.7),r/3.6)
def clay(f,lo,hi,res,col): return mesh(f,lo,hi,res,col)

# ---- top hat
sat=lambda v,N:mix(mix(tone('34344c',2,.10)(v,N),H('6c6f9c'),smooth(.55,.98,N@np.array((.55,.45,.70)))*.55),H('1d1c2c'),smooth(.2,-.8,N[:,1])*.5)
ms=[lathe([(0,.0),(.205,.0),(.33,.008),(.380,.040),(.392,.066),(.372,.056),(.31,.030),(.212,.030),(.212,.030),(.203,.12),(.204,.28),(.216,.40),(.230,.475),(.230,.475),(.222,.492),(.19,.497),(0,.493)],sat,40),
    lathe([(.214,.030),(.222,.034),(.215,.118),(.206,.122)],lambda v,N:mix(tone('d02a44',2,.08)(v,N),H('ff8a8a'),smooth(.7,.98,N@np.array((.55,.35,.75)))*.5),40)]
ms+=[petal((.205,.078,.085),(.25,s,.12),(.9,0,.42),.115,.046,lambda t:H('e23c52')*(1-t*.15),.35,0,8) for s in(-.75,.95)]+[ball((.214,.078,.090),(.020,.022,.020),tone('b01f36'),.008)]
hat('HatTop',[('Hat',(0,0,0),merge(ms))])

# ---- crown
def cr(p):
    r,a=pol(p); w=np.abs(((a/TAU*6)%1)-.5)*2; h=.115+.165*w**1.35; R=.222+.10*np.clip(p[...,1],0,1)
    return sx(sx(np.abs(r-R)-.013,p[...,1]-h,.012),-p[...,1],.012)*.8
gd=lambda v,N:mix(mix(base(v,'ffc62e'),H('fff0a0'),smooth(.35,.95,N@np.array((.4,.6,.69)))*.75),H('d07f16'),smooth(.1,-.9,N[:,1])*.6+smooth(.0,-.6,N@np.array((.4,.6,.69)))*.25)
ms=[clay(cr,(-.30,-.02,-.30),(.30,.32,.30),.0105,gd),ring(.226,.020,'ffd75a',40,8,None,(0,.012,0)),ring(.2345,.011,'ffd75a',40,6,None,(0,.098,0)),
    lathe([(.212,.03),(.222,.10),(.205,.165),(.150,.205),(.07,.222),(0,.225)],lambda v,N:mix(tone('b8264a',3,.12)(v,N),H('ff7a90'),smooth(.5,1,noise(v,16,2))*.3),30)]
for i in range(6):
    a=TAU*i/6; s,c=np.sin(a),np.cos(a); ms.append(ball((s*.251,.290,c*.251),.028,tone('fff3e2'),.010)); ms.append(gem((s*.240,.054,c*.240),.026,('e8304a','2f9bea','35b86a')[i%3],(s,0,c)))
hat('HatCrown',[('Hat',(0,0,0),merge(ms))])

# ---- beanie: blue wool, a ribbed cuff, a zigzag and a big soft pom-pom
def bn(p):
    r,a=pol(p); d=ell(p,(0,.045,-.012),(.243,.262,.243)); d=su(d,ell(p,(0,.255,-.045),(.115,.080,.115)),.09)
    return sx(d-.0045*np.cos(a*30)*smooth(.02,.10,r)-.003*np.cos(p[...,1]*150),-p[...,1]+.01,.01)*.8
def bnc(v,N):
    r,a=pol(v); y=v[:,1]; z=.035*np.abs(((a/TAU*14)%1)*2-1); c=mix(tone('3d8fd0',2,.10)(v,N),H('2a6aa8'),smooth(.3,-.8,np.cos(a*30))*.35)
    c=mix(c,H('fff4de'),smooth(.0175,.0125,np.abs(y-.150-z))); c=mix(c,H('ff6a5a'),smooth(.010,.006,np.abs(y-.225))+smooth(.010,.006,np.abs(y-.128))); return c
def cf(p): r,a=pol(p); d=np.hypot(np.maximum(np.abs(p[...,1]-.040)-.034,0),r-.243)-.026; return (d-.0075*np.cos(a*34))*.8
def cfc(v,N): r,a=pol(v); return mix(tone('2f76b8',2,.08)(v,N),H('1f4f86'),smooth(.2,-.9,np.cos(a*34))*.6)
def pm(p): q=p-np.array((0,.375,-.055)); d=L(q); u=q/np.maximum(d,1e-6)[...,None]; return (d-.082-.030*(puffs(u,3.1,3)-.35))*.65
ms=[clay(bn,(-.27,-.01,-.29),(.27,.36,.27),.0130,bnc),clay(cf,(-.29,-.04,-.29),(.29,.11,.29),.0120,cfc),clay(pm,(-.13,.24,-.185),(.13,.51,.075),.0100,lambda v,N:mix(base(v,'fff6e6'),H('d9c4a4'),smooth(.45,.05,puffs((v-np.array((0,.375,-.055)))/np.maximum(L(v-np.array((0,.375,-.055)))[:,None],1e-6),3.1,3))*.75))]
hat('HatBeanie',[('Hat',(0,0,0),merge(ms))])

# ---- flower crown: two twisted vines, leaves, and flowers all the way round
ms=[]
for k,cc in((0,'6b9a3a'),(np.pi,'4f7f2e')):
    t=np.linspace(0,TAU,61); P=np.stack([np.sin(t)*(.222+.018*np.cos(t*7+k)),.040+.018*np.sin(t*7+k),np.cos(t)*(.222+.018*np.cos(t*7+k))],-1); ms.append(pipe(P,.015,tone(cc),6))
def flower(P,D,R,col,mid,n=5,w=.46,cup=.25):
    D=np.array(D,float); D/=np.linalg.norm(D); X=np.cross((0,1,0),D); X/=np.linalg.norm(X); U=np.cross(D,X); o=[]
    for i in range(n): a=TAU*i/n+.3; e=X*np.sin(a)+U*np.cos(a); o.append(petal(tuple(np.array(P)+e*R*.12),tuple(e+D*cup),tuple(D-e*cup),R,R*w,(lambda c:lambda t:H(c)*(1-t)+np.minimum(H(c)*1.12+.05,1)*t)(col),.25,0,7))
    return o+[ball(tuple(np.array(P)+D*R*.10),(R*.24,)*3,lambda v,N:mix(base(v,mid),H('d98a1e'),smooth(.45,.7,noise(v,60,3))*.6),R*.085)]
F=[('ffffff','ffcf3a',9,.24,.095),('ff8fbd','ffe07a',5,.50,.090),('b79bff','ffe07a',5,.50,.080),('ffd84a','f08a2a',6,.40,.082),('ff7a7a','ffe07a',5,.50,.084)]
for i in range(10):
    a=TAU*i/10; s,c=np.sin(a),np.cos(a); col,mid,n,w,R=F[(0,1,3,2,4)[i%5]]; ms+=flower((s*.232,.062,c*.232),(s,.62,c),R,col,mid,n,w)
for i in range(20):
    a=TAU*(i+.5)/20; s,c=np.sin(a),np.cos(a); up=(-1)**i; ms.append(petal((s*.232,.040,c*.232),(s*.8+c*.5*up,.35*up,c*.8-s*.5*up),(s*.3,1,c*.3),.095,.032,lambda t:H('5fa83a')*(1-t)+H('9ad15a')*t,.3,.1,6))
hat('HatFlowers',[('Hat',(0,0,0),merge(ms))])

# ---- halo (it glows: GameDirector gives it the light)
hat('HatHalo',[('Halo',(0,.268,0),xf(ring(.196,.030,'ffd75a',44,12),rot('x',4),(0,.268,0)))])

# ---- star crown: a band of night sky, and five stars from it
def sb(p):
    r,a=pol(p); R=.224+.05*np.clip(p[...,1],0,1); return sx(np.abs(r-R)-.012,np.abs(p[...,1]-.055)-.050,.010)*.85
def sbc(v,N):
    return mix(mix(np.tile(H('2c3a86'),(len(v),1)),H('6a4fb8'),smooth(.35,.7,noise(v,7,2))),H('8fa6f0'),smooth(.4,1,N[:,1])*.35)
ms=[clay(sb,(-.27,-.01,-.27),(.27,.12,.27),.0125,sbc),ring(.226,.015,'e9eefc',44,7,None,(0,.006,0)),ring(.2315,.013,'e9eefc',44,7,None,(0,.105,0))]
for i in range(5):
    a=TAU*i/5; R=.112 if i==0 else .088; m=star(R,.030,.0098 if i==0 else .0092); ms.append(xf(m,rot('y',np.degrees(a))@rot('x',12),(np.sin(a)*.240,.188+(R-.088)*.75,np.cos(a)*.240)))
rr=np.random.RandomState(4)
for i in range(24): a=TAU*(i+rr.rand()*.6)/24; y=.030+.052*rr.rand(); ms.append(ball((np.sin(a)*(.237+.05*y),y,np.cos(a)*(.237+.05*y)),(.0095,.0055,.0085)[i%3],tone('ffffff',1,0),.0065))   # little stars
for i in range(5): a=TAU*(i+.5)/5; ms.append(ball((np.sin(a)*.234,.128,np.cos(a)*.234),.022,tone('e9eefc'),.009))
hat('HatStars',[('Hat',(0,0,0),merge(ms))])

# ---- miner's lamp: a scuffed yellow hard hat. The glass is a part of its own, so it can shine
def hh(p):
    r,a=pol(p); d=ell(p,(0,.035,0),(.245,.225,.262)); x=p[...,0]; rg=np.minimum(np.abs(x)-.022,np.abs(np.abs(x)-.085)-.013); d=np.minimum(d,sx(d-.016*smooth(.06,.13,p[...,1]),rg,.012)); d=sx(d,-p[...,1]+.012,.012)
    b=sx(np.hypot(x,(p[...,2]-.030)*np.where(p[...,2]>.03,.86,1.))-.292,np.abs(p[...,1]-.022+.30*np.maximum(p[...,2]-.17,0)**1.)-.012,.010); return su(d,b,.022)*.8
def hhc(v,N): c=mix(tone('ffc21f',2,.10)(v,N),H('fff0a6'),smooth(.6,.95,N@np.array((.4,.65,.65)))*.5); c=mix(c,H('c88a3a'),smooth(.68,.76,noise(v,13,5))*.28); return mix(c,H('c97f12'),smooth(.1,-.8,N[:,1])*.6)
LP=(0,.150,.262); T_=rot('x',-6)
ms=[clay(hh,(-.31,-.06,-.29),(.31,.29,.39),.0118,hhc),
    xf(lathe([(0,-.045),(.055,-.045),(.074,-.020),(.080,.030),(.080,.030),(.074,.036),(.064,.036),(.064,.020),(0,.018)],lambda v,N:mix(tone('8c93a6',2,.08)(v,N),H('e6ecfa'),smooth(.6,.95,N@np.array((.4,.65,.65)))*.7),26),rot('x',90)@rot('x',0),LP),
    xf(rbox((0,0,0),(.034,.050,.020),.010,'5a4636'),None,(0,.140,.224)),ring(.2475,.0135,'5a4636',40,6,None,(0,.075,.008))]
hat('HatLamp',[('Hat',(0,0,0),merge(ms)),('Bulb',(LP[0],LP[1],LP[2]+.030),ball((LP[0],LP[1],LP[2]+.030),(.063,.063,.026),lambda v,N:mix(base(v,'fff2b8'),H('ffffff'),smooth(.7,.95,N@np.array((.3,.6,.74)))),.010))])

# ---- turtle shell: a dome of plates, and a rim of little ones
def pts():
    P=[(0,1,0)]
    for n,el,o in((6,47,.0),(12,10,.5)):
        for i in range(n): a=TAU*(i+o)/n; e=np.radians(el); P.append((np.sin(a)*np.cos(e),np.sin(e),np.cos(a)*np.cos(e)))
    return np.array(P)
PL=pts(); 
def scute(u):   # how near the crack between two plates; and which plate
    d=np.stack([np.arccos(np.clip((u*q).sum(-1),-1,1))*(1. if i<7 else 1.) for i,q in enumerate(PL)],-1); s=np.sort(d,-1); return s[...,1]-s[...,0],np.argmin(d,-1),s[...,0]
def uq(p): q=(p-np.array((0,.0,0)))/np.array((.262,.262,.275)); return q/np.maximum(L(q)[...,None],1e-6)
def sh(p):
    g,_,m=scute(uq(p)); d=ell(p,(0,.0,0),(.255,.262,.270))+.016*smooth(.13,.0,g)-.010*smooth(.35,.0,m); return sx(d,-p[...,1]+.012,.012)*.7
def shc(v,N):
    g,i,m=scute(uq(v)); c=np.stack([H('7fb04a'),H('6d9f42'),H('8dbb55')])[i%3]; c=mix(np.clip(c*(1+.10*N[:,1])[:,None],0,1),H('c4dd7c'),smooth(.22,.05,m)*.6); c=mix(c,H('5c8a38'),smooth(.03,.0,np.abs(np.modf(m*9)[0]-.5)-.10)*.35*(i<7)); c=mix(c,H('46602a'),smooth(.085,.035,g)); return mix(c,H('fffbe0'),smooth(.90,.98,N@np.array((.4,.65,.65)))*.45)
def rm(p):
    r,a=pol(p); z=np.hypot(p[...,0],p[...,2]*.955); d=np.hypot((z-.272)/1.35,p[...,1]-.020)-.026; return (d+.006*smooth(.86,1.,np.cos(a*12)))*.75
ms=[clay(sh,(-.29,-.01,-.30),(.29,.30,.30),.0112,shc),clay(rm,(-.33,-.03,-.345),(.33,.07,.345),.0112,lambda v,N:mix(tone('f0dc9a',2,.10)(v,N),H('b8964e'),smooth(.80,1.,np.cos(pol(v)[1]*12))*.8))]
hat('HatShell',[('Hat',(0,0,0),merge(ms))])
