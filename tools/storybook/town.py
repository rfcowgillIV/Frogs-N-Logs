# Chapter 2: Rainy Street, the Desert Oasis, the Treetops and the Glowworm Cave.
from shapes import *
# ============================================================ street
hyd='d8402f'; o=[lathe([(.25,0),(.25,.07),(.25,.07),(.17,.10),(.17,.50),(.17,.50),(.21,.51),(.21,.56),(.21,.56),(.18,.64),(.10,.72),(.10,.72),(.05,.73),(.05,.80),(0,.81)],hyd,14),lathe([(.10,-.03),(.10,.05),(.10,.05),(.055,.06),(.055,.10),(0,.10)],'ffcf45',10,rot('x',90),(0,.36,.19))]
for s in(-1,1): o.append(lathe([(.075,-.03),(.075,.05),(.075,.05),(.04,.06),(.04,.10),(0,.10)],'ffcf45',10,rot('z',-90*s),(s*.18,.38,0)))
save('Hydrant',[('Hydrant',(0,0,0),merge(o))])
mb='3f78c9'; o=[rbox((0,.63,0),(.27,.40,.24),.04,mb,sub=1),xf(lathe([(.24,-.27),(.24,.27),(.24,.27),(0,.27)],mb,20),rot('z',90),(0,1.0,0)),lathe([(.24,0),(0,0)],mb,20,rot('z',90)@rot('x',180),(-.27,1.0,0)),rbox((0,1.02,.225),(.19,.05,.03),.02,'2a558f'),rbox((0,1.09,.215),(.20,.015,.03),.01,'e9ecf4'),rbox((0,.66,.235),(.17,.15,.02),.02,'f4f1e6'),rbox((0,.70,.255),(.13,.008,.006),.004,'9aa3b8'),rbox((0,.64,.255),(.13,.008,.006),.004,'9aa3b8'),rbox((0,.58,.255),(.09,.008,.006),.004,'9aa3b8')]
for a in(-1,1):
    for b in(-1,1): o.append(rbox((a*.20,.12,b*.17),(.045,.13,.045),.02,'2f5c9c'))
save('Mailbox',[('Mailbox',(0,0,0),merge(o))])
save('Cone',[('Cone',(0,0,0),merge([rbox((0,.04,0),(.30,.04,.30),.03,'ff7a2a'),lathe([(.22,.07),(.055,.80),(.04,.82),(0,.82)],lambda v,N:mix(tone('ff7a2a',1,.06)(v,N),H('fffdf4'),((np.abs(v[:,1]-.44)<.085)|(np.abs(v[:,1]-.66)<.05))*1.),14) if 0 else lathe([(.22,.07),(.156,.35),(.156,.35),(.115,.53),(.115,.53),(.088,.65),(.088,.65),(.066,.74),(.066,.74),(.05,.81),(0,.82)],lambda v,N:mix(tone('ff7a2a',1,.06)(v,N),H('fffdf4'),0.*v[:,0]),14)]))])
def conec(v,N): return tone('ff7a2a',1,.06)(v,N)
wh=lambda v,N: tone('fffdf4',1,.06)(v,N)
save('Cone',[('Cone',(0,0,0),merge([rbox((0,.04,0),(.30,.04,.30),.03,conec),lathe([(.22,.07),(.156,.35)],conec,14),lathe([(.158,.35),(.117,.53)],wh,14),lathe([(.115,.53),(.092,.63)],conec,14),lathe([(.094,.63),(.072,.72)],wh,14),lathe([(.070,.72),(.05,.81),(0,.82)],conec,14)]))])
o=[rbox((0,.0,0),(.95,.035,.55),.02,'2b2c34')]
for s in(-1,1): o+=[rbox((0,.03,s*.52),(1.0,.055,.07),.03,'6a6f80'),rbox((s*.94,.03,0),(.07,.055,.56),.03,'6a6f80')]
for i in range(8): o.append(rbox((-.77+.22*i,.035,0),(.045,.045,.47),.02,'7b8193'))
save('Drain',[('Drain',(0,0,0),merge(o))])
# an umbrella with someone in a raincoat under it
M=Masker(); n=8; S=n*6
def dome(sign):
    V=[];N=[];C=[];F=[]; T=np.linspace(0,1,9)
    for t in T:
        for k in range(S):
            a=2*np.pi*k/S; u=(k%6)/6; sc=1-.10*np.sin(np.pi*u)*t**2; r=np.sin(t*1.22)/np.sin(1.22)*1.0*sc; y=.46*np.cos(t*1.22)+.0-.158+.05*np.sin(np.pi*u)*t**2; V.append((np.cos(a)*r,y-(.02 if sign<0 else 0),np.sin(a)*r)); m=np.array((np.cos(a)*np.sin(t*1.1)*.8,np.cos(t*1.1)+.12,np.sin(a)*np.sin(t*1.1)*.8)); N.append(sign*m/np.linalg.norm(m))
            g=.50-.06*(k//6%2)-.15*(abs(u-0)<.01)*(t>.05)-.10*(t>.93); g*=.62 if sign<0 else 1; C.append((g,g*.98,g*.97))
    a=np.arange(len(T)*S).reshape(-1,S); b=np.roll(a,-1,1); F=np.concatenate([np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]); V,N,C=np.array(V),np.array(N),np.array(C); return V,N,C,fixw(V,N,F)
def coat(p):
    q=mir(p); d=np.hypot(p[...,0]/1.12,p[...,2]); r=.20+.16*smooth(-.42,-1.05,p[...,1]); d=np.maximum((d-r)*.85,np.abs(p[...,1]+.72)-.33); d=su(d,ell(p,(0,-.45,0),(.23,.16,.18)),.06); return su(d,cap(q,(.21,-.47,0),(.05,-.52,.25),.075,.055),.04)
def coatc(v,N):
    c=tone('d9b36a',4,.16)(v,N); c=mix(c,H('a9803f'),(np.abs(v[:,0])<.018)*(v[:,2]>.1)*1.); return mix(c,H('f3c39c'),(np.hypot(v[:,0],v[:,2]-.29)<.07)*(np.abs(v[:,1]+.52)<.08)*1.)
o=[M(dome(1)),M(dome(-1)),lathe([(.035,.29),(.025,.42),(0,.43)],'e9e2d2',8),rod((0,-.60,.27),(0,.28,.0),.022,'8a5a34',6),mesh(coat,(-.46,-1.10,-.42),(.46,-.24,.42),.045,coatc),mesh(lambda p:ell(p,(0,-.20,.02),(.15,.17,.15)),(-.2,-.4,-.2),(.2,.0,.22),.045,lambda v,N:mix(tone('f3c39c')(v,N),H('5a3a26'),smooth(-.14,-.19,-v[:,1]*-1+.0)*0+(v[:,2]<.03)*1.+(v[:,1]>-.12)*1.))]
MASKS['Umbrella']=M.fn(); save('Umbrella',[('Umbrella',(0,0,0),merge(o))])
# a rain boot
M=Masker()
def bootf(p):
    leg=np.maximum(np.hypot(p[...,0],(p[...,2]+.12)*.92)-(.150+.02*smooth(.5,.75,p[...,1])),np.abs(p[...,1]-.46)-.30); d=su(leg,ell(p,(0,.17,.12),(.155,.15,.27)),.08); return np.maximum(d,.045-p[...,1])
def bootc(v,N): c=tone('7d7f86',3,.10)(v,N); c=mix(c,H('5c5e66'),(v[:,1]>.70)*1.); hole=(np.hypot(v[:,0],v[:,2]+.12)<.125)*(v[:,1]>.72); return mix(c,H('26242c'),hole*1.)
o=[M(mesh(bootf,(-.22,.0,-.34),(.22,.80,.44),.034,bootc)),rbox((0,.035,.02),(.165,.04,.36),.035,'2f2d36')]; MASKS['Boot']=M.fn(); save('Boot',[('Boot',(0,0,0),merge(o))])
# a bicycle and its rider
M=Masker(); wr=.44; G='8a8a90'
def wheel():
    k=[ring(wr,.045,'34333c',20,6),ring(wr-.05,.018,'cfd3de',20,5),lathe([(.05,-.05),(.05,.05),(.05,.05),(0,.05)],'cfd3de',8)]
    for i in range(8): a=np.pi*i/8; k.append(rod((np.cos(a)*(wr-.05),0,np.sin(a)*(wr-.05)),(-np.cos(a)*(wr-.05),0,-np.sin(a)*(wr-.05)),.007,'cfd3de',4))
    return xf(merge(k),rot('z',90))
f=lambda a,b,r=.034:M(rod(a,b,r,G,6)); ZF,ZB=.66,-.60
o=[f((0,wr,ZB),(0,.86,-.24)),f((0,wr,ZB),(0,.40,-.05)),f((0,.40,-.05),(0,.92,-.28)),f((0,.40,-.05),(0,.84,.42),.042),f((0,.86,-.22),(0,.92,.40)),f((0,wr,ZF),(0,1.04,.40)),rod((-.27,1.10,.30),(.27,1.10,.30),.022,'cfd3de',6),rod((-.30,1.10,.22),(-.27,1.10,.32),.030,'2f2d36',6),rod((.30,1.10,.22),(.27,1.10,.32),.030,'2f2d36',6),rbox((0,.96,-.30),(.10,.04,.15),.035,'2f2d36'),
 lathe([(.13,-.11),(.18,.11),(.18,.11),(.15,.11),(.11,-.08),(0,-.08)],'d9a860',12,t=(0,.98,.66)),ball((0,1.05,.64),(.12,.08,.12),tone('8fbf45'),.05)]
for i,(x,z) in enumerate(((-.07,.68),(.07,.70),(0,.60),(.0,.74))): o.append(ball((x,1.12,z),(.055,.05,.055),tone(('ff7a8a','ffffff','ffd23f','f06aa8')[i],i),.035))
for s in(-1,1): o+=[M(rbox((0,wr*2+.03,ZF if s>0 else ZB),(.06,.014,.20),.012,G)),rbox((s*.13,.40-s*.13,-.05),(.07,.02,.05),.015,'2f2d36')]
def rider(p):
    q=mir(p); d=cap(p,(0,1.02,-.26),(0,1.42,-.06),.20,.17); d=su(d,ell(p,(0,1.03,-.30),(.235,.16,.24)),.08); d=su(d,cap(q,(.17,1.42,-.02),(.25,1.13,.24),.075,.055),.05); return su(d,ell(p,(0,1.66,-.02),(.175,.185,.18)),.05)
def riderc(v,N): c=tone('7e7e84',5,.10)(v,N); return mix(c,H('5e5e66'),(np.abs(v[:,1]-1.50)<.02)*1.)
o.append(M(mesh(rider,(-.40,.80,-.60),(.40,1.92,.36),.05,riderc))); o.append(ball((0,1.645,.075),(.125,.13,.10),tone('f3c39c'),.045))
for s in(-1,1): o+=[ball((s*.05,1.66,.165),(.016,.024,.012),tone('1c130c'),.012),pipe([(s*.11,1.0,-.18),(s*.15,.86 if s>0 else .92,.10),(s*.14,.30 if s>0 else .56,-.02)],[.085,.075,.055],'4a5a86',7),ball((s*.14,.285 if s>0 else .55,.04),(.065,.06,.12),tone('c8553a'),.04)]
MASKS['Bike']=M.fn(); save('Bike',[('Bike',(0,0,0),merge(o)),('WheelF',(0,wr,ZF),xf(wheel(),None,(0,wr,ZF))),('WheelB',(0,wr,ZB),xf(wheel(),None,(0,wr,ZB)))])
# ============================================================ desert
def palm():
    pts=[(0,-.1,0),(.05,.5,0),(.17,1.1,.02),(.36,1.7,.05),(.60,2.25,.08)]; t=np.linspace(0,1,9); P=np.array(pts); tt=np.linspace(0,1,5); Q=np.stack([np.interp(t,tt,P[:,i]) for i in range(3)],-1); o=[]
    for i in range(8): a,b=Q[i],Q[i+1]; o.append(rod(tuple(a),tuple(b+(b-a)*.12),.13-.007*i,'b98a58' if i%2 else 'a5774a',9,.160-.008*i))
    top=Q[-1]; r=np.random.RandomState(2)
    for i in range(9):
        a=2*np.pi*i/9+.2; d=np.array((np.cos(a),0,np.sin(a))); l=1.35+.18*(i%2); n=9; V=[];N=[];C=[];F=[]; s=np.array((-d[2],0,d[0]))
        for k in range(n):
            u=k/(n-1); c=top+d*l*u+np.array((0,.42*np.sin(u*1.9)-.95*u**2.2+.08,0)); w=.30*np.sin(np.pi*min(1,(u*.92+.08)))**.7*(1-.35*u)
            for q,(m,dy) in enumerate(((-1,-.35),(-.5,-.06),(0,.06),(.5,-.06),(1,-.35))):
                jag=1-.28*(k%2)*(abs(m)==1); V.append(c+s*m*w*jag+np.array((0,dy*w,0))); nn=np.array((0,1.,0))+s*m*.7-d*.2; N.append(nn/np.linalg.norm(nn)); C.append(H('4f9a3a')*(1-u*.6)+H('a8d455')*(u*.6)-.10*(m==0)+.05*(abs(m)==.5))
        a_=np.arange(n*5).reshape(n,5); f=np.concatenate([np.stack([a_[:-1,:-1],a_[1:,:-1],a_[:-1,1:]],-1).reshape(-1,3),np.stack([a_[1:,:-1],a_[1:,1:],a_[:-1,1:]],-1).reshape(-1,3)]); V,N,C=np.array(V),np.array(N),np.array(C); o.append((V,N,np.clip(C,0,1),fixw(V,N,f))); o.append((V-np.array((0,.015,0)),-N,np.clip(C*.62,0,1),fixw(V-np.array((0,.015,0)),-N,f)))
    for i in range(3): a=2.1*i; o.append(ball(top+np.array((np.cos(a)*.14,-.10,np.sin(a)*.14)),(.11,.12,.11),tone('7a4a2a',i),.05))
    return merge(o)
save('Palm',[('Palm',(0,0,0),palm())])
def ribs(p,cx,cz,n,amp): return amp*np.cos(np.arctan2(p[...,2]-cz,p[...,0]-cx)*n)
def cact(v,n,cx=0,cz=0):
    pass
def tallc(p):
    d=cap(p,(0,.0,0),(0,1.95,0),.27,.25)-ribs(p,0,0,9,.028); d=su(d,su(cap(p,(.1,.95,0),(.52,1.0,.05),.14),cap(p,(.52,1.0,.05),(.56,1.55,.06),.15,.14)-ribs(p,.54,.055,7,.018),.08),.06); d=su(d,su(cap(p,(-.1,.65,0),(-.48,.70,-.08),.13),cap(p,(-.48,.70,-.08),(-.52,1.18,-.09),.14,.13)-ribs(p,-.5,-.085,7,.018),.08),.06); return np.maximum(d,-p[...,1]-.05)
def tallcc(v,N):
    lum=noise(v*np.array((1,.4,1)),4,3); c=mix(base(v,'4f9a52'),H('7cc06a'),smooth(.35,.7,lum)*.6+.2*smooth(.2,.9,N[:,1])); a=np.arctan2(v[:,2],v[:,0]); r=np.hypot(v[:,0],v[:,2]); inn=smooth(.27,.235,r)*(r<.33); c=mix(c,H('2f6e40'),inn*.75*(v[:,1]<1.95)); sp=noise(v,17,6); return mix(c,H('fff3c4'),smooth(.80,.86,sp))
o=[mesh(tallc,(-.75,-.06,-.38),(.80,2.30,.38),.062,tallcc)]
for x,y,z in((0,2.22,0),(.56,1.70,.06),(-.52,1.32,-.09)):
    for i in range(5): a=1.257*i; o.append(petal((x,y-.02,z),(np.cos(a),.9,np.sin(a)),(0,1,0),.15,.06,lambda t:H('ff5f8a')*(1-t)+H('ffb3c8')*t,.3,.0,5))
    o.append(ball((x,y+.02,z),(.04,.04,.04),tone('ffd84a'),.03))
save('CactusTall',[('Cactus',(0,0,0),merge(o))])
def barrel(cx,cz,r,h): return lambda p: np.maximum(ell(p,(cx,h*.52,cz),(r,h*.60,r))-ribs(p,cx,cz,11,.030*r/.4)*smooth(h*1.15,h*.8,p[...,1]),-p[...,1]-.04)
o=[]
for cx,cz,r,h in((0,0,.44,.80),(.55,.22,.29,.50),(-.40,.40,.24,.40)):
    def bc(v,N,cx=cx,cz=cz,r=r): a=np.arctan2(v[:,2]-cz,v[:,0]-cx); g=np.cos(a*11); c=mix(base(v,'5aa356'),H('2f7044'),smooth(.0,-.8,g)*.85); return mix(c,H('ffe9b0'),smooth(.80,.97,g)*(noise(v,14,2)>.45)*.9)
    o.append(mesh(barrel(cx,cz,r,h),(cx-r-.08,-.05,cz-r-.08),(cx+r+.08,h*1.2,cz+r+.08),.050 if r>.3 else .042,bc))
    for i in range(6): a=1.047*i; o.append(petal((cx,h*1.10,cz),(np.cos(a),.7,np.sin(a)),(0,1,0),r*.45,r*.17,lambda t:H('ffb02e')*(1-t)+H('fff08a')*t,.3,.0,5))
save('Cactus',[('Cactus',(0,0,0),merge(o))])
def drock(p):
    d=su(ell(p,(0,.35,0),(1.02,.75,.82)),ell(p,(.55,.85,.05),(.52,.62,.50)),.18); d=su(d,ell(p,(-.62,.2,.35),(.5,.45,.5)),.15)
    for n,o_ in(((.2,1,.1),1.22),((-.9,.5,.2),.88),((1,.25,.3),.98),((.1,.2,1),.72),((.1,.2,-1),.70)): n=np.array(n,float); n/=np.linalg.norm(n); d=np.maximum(d,p@n-o_)
    y=p[...,1]+.10*noise(p,1.2,2); return np.maximum(d-.045*np.sin(y*15)-.05*(noise(p,2.4,5)-.5),-p[...,1]-.05)
def drockc(v,N):
    y=v[:,1]+.10*noise(v,1.2,2); s=np.sin(y*15); c=mix(base(v,'d8814e'),H('a9532f'),smooth(.1,-.8,s)*.8); c=mix(c,H('f2b377'),smooth(.45,1,s)*.6+smooth(.55,.9,N[:,1])*.5); return mix(c,H('e8a06a'),smooth(.6,.75,noise(v,2,8))*.4)
save('DesertRock',[('Rock',(0,0,0),mesh(drock,(-1.3,-.06,-1.05),(1.3,1.62,1.05),(.080,.052,.080),drockc))])
def melonc(v,N): a=np.arctan2(v[:,2],v[:,1]-.40); s=np.sin(a*7+1.6*noise(v,6,3)+.9*np.sin(v[:,0]*9)); c=mix(base(v,'8fcf5a'),H('2f7d3c'),smooth(-.1,.35,s)); return mix(c,H('c9b07a'),smooth(.54,.60,np.abs(v[:,0])))
save('Melon',[('Melon',(0,0,0),merge([mesh(lambda p:ell(p,(0,.40,0),(.60,.42,.43)),(-.68,-.06,-.5),(.68,.88,.5),.045,melonc),pipe([(.56,.44,0),(.68,.52,.02),(.72,.62,.08),(.66,.66,.14)],[.035,.028,.022,.015],'7a9a3a',5)]))])
def weed():
    r=np.random.RandomState(4); o=[]
    for i in range(34):
        a=r.randn(3); a/=np.linalg.norm(a); b=r.randn(3); b-=a*(a@b); b/=np.linalg.norm(b); R=.44+.18*r.rand(); t=np.linspace(0,3.6+r.rand()*2,9); c=r.randn(3)*.06; P=[c+(a*np.cos(x)+b*np.sin(x))*R*(1+.08*np.sin(x*3+i)) for x in t]; o.append(pipe(P,.020+.012*r.rand(),('b98a4e','d3a864','96683a')[i%3],4))
    return merge(o)
save('Tumbleweed',[('Weed',(0,0,0),weed())])
# scorpion (a ground hunter: about 1.6 m long, facing +Z)
SC='d9702e'
def scb(p):
    q=mir(p); d=ell(p,(0,.27,.18),(.26,.17,.34)); d=su(d,ell(p,(0,.27,-.22),(.24,.17,.36)),.08); d-=.016*np.cos(p[...,2]*26)*smooth(.30,.05,p[...,2]); d=su(d,cap(q,(.16,.24,.42),(.42,.24,.62),.075,.065),.03); d=su(d,cap(q,(.42,.24,.62),(.36,.26,.80),.065,.07),.03); cl=ell(q,(.33,.27,.96),(.135,.095,.19)); cl=ss(cl,cap(q,(.29,.27,1.02),(.27,.27,1.3),.040,.055),.02); return su(d,cl,.04)
def scc(v,N): c=mix(base(v,'d9702e'),H('f5a24a'),smooth(.2,.9,N[:,1])*.6); c=mix(c,H('8f3f1c'),smooth(.2,.9,-np.cos(v[:,2]*26))*(v[:,2]<.12)*.7); return mix(c,H('8f3f1c'),smooth(1.0,1.16,v[:,2])*.8)
tp=[(0,.30,-.52),(0,.42,-.78),(0,.66,-.94),(0,.93,-.92),(0,1.10,-.72)]; tl=[]
for i,(a,b) in enumerate(zip(tp,tp[1:])): m=(np.array(a)+np.array(b))/2; tl.append(mesh(lambda p,a=a,b=b,i=i:cap(p,a,b,.125-.012*i,.115-.012*i),np.minimum(a,b)-.17,np.maximum(a,b)+.17,.045,tone('d9702e' if i%2 else 'e8853a',i)))
tl+=[mesh(lambda p:su(ell(p,(0,1.13,-.56),(.10,.11,.14)),cap(p,(0,1.12,-.44),(0,.99,-.26),.05,.010),.04),(-.15,.93,-.75),(.15,1.28,-.2),.032,lambda v,N:mix(tone('8f3f1c')(v,N),H('3a1a14'),smooth(-.42,-.30,v[:,2])))]
legs=[]
for s in(-1,1):
    for i in range(4): z=.30-.20*i; legs.append(pipe([(s*.18,.24,z),(s*.42,.40,z+.05-.06*i),(s*.60,.24,z+.08-.10*i),(s*.70,.02,z+.10-.14*i)],[.045,.042,.034,.018],'b9551f',6))
eyes=[]
for s in(-1,1): eyes+=[ball((s*.105,.415,.40),(.075,.080,.075),lambda v,N:base(v,'ffffff'),.024),ball((s*.112,.425,.455),(.038,.046,.030),lambda v,N:base(v,'1c130c'),.016),rod((s*.03,.475,.46),(s*.18,.515,.42),.020,'8f3f1c',5)]
save('Scorpion',[('Body',(0,0,0),merge([mesh(scb,(-.55,.05,-.65),(.55,.50,1.22),.032,scc)]+legs+eyes)),('Tail',(0,.30,-.50),merge(tl))])
