# Chapter 2: the Treetops, the Glowworm Cave and Under the Pond.
from shapes import *
leafy=lambda c0,c1:(lambda t:H(c0)*(1-t)+H(c1)*t)
# ============================================================ treetops
# the top of a big old tree: a broken trunk with a wide mossy shelf to stand on (2 m across the middle, at y = 0.27)
def col(p):
    a=np.arctan2(p[...,2],p[...,0]); r=np.hypot(p[...,0],p[...,2]); y=p[...,1]; R=.62+.10*smooth(-.3,-3.5,y)+.05*np.sin(a*7+1.5*noise(p*np.array((1,.3,1)),1.2,3)); d=np.maximum(r-R,y-1.55-.28*np.sin(a*2+1)-.16*np.sin(a*5))
    d=np.maximum(d,-(np.maximum(r-.38,1.02-y))); sh=np.maximum(r-1.86-.10*np.sin(a*3+2)-.07*np.sin(a*5),np.abs(y-.05-.10*smooth(1.6,.6,r))-.20+.10*smooth(1.2,1.9,r)); d=su(d,sh,.22)
    for i in range(5): b=i*1.257+.4; d=su(d,cap(p,(np.cos(b)*.45,-1.4,np.sin(b)*.45),(np.cos(b)*1.5,-.06,np.sin(b)*1.5),.20,.12),.16)
    return d
def colc(v,N):
    a=np.arctan2(v[:,2],v[:,0]); r=np.hypot(v[:,0],v[:,2]); g=np.sin(a*7+1.5*noise(v*np.array((1,.3,1)),1.2,3)); c=mix(base(v,'8a6240'),H('553a24'),smooth(.2,-.8,g)*.8); c=mix(c,H('3a2a1e'),(r<.42)*(v[:,1]>.9)*smooth(.6,-.2,N[:,1])*.8+smooth(-.8,-3.6,v[:,1])*.45)
    m=smooth(.35,.75,N[:,1])*smooth(.30,.46,noise(v,1.6,4)*.6+noise(v,4.5,2)*.4)*(v[:,1]<1.2); c=mix(c,mix(base(v,'5d9434'),H('a3cf52'),noise(v,6,5)),m); rg=.5+.5*np.sin(r*30); return mix(c,mix(base(v,'dcb27a'),H('b0824e'),rg*.7),(v[:,1]>1.05)*smooth(.3,.8,N[:,1])*1.)
o=[mesh(col,(-2.1,-3.6,-2.1),(2.1,1.98,2.1),.105,colc)]
r=np.random.RandomState(3)
for i in range(16):
    a=r.rand()*6.28; q=.75+r.rand()*1.0; o.append(petal((np.cos(a)*q,.22,np.sin(a)*q),(np.cos(a),.5,np.sin(a)),(0,1,0),.42,.13,leafy('4f8f34','a9d957'),.2,-.3,5))
for i in range(3): a=.8+i*2.1; o+=[lathe([(.05,.15),(.045,.36),(.045,.36),(0,.36)],'f4ead6',8,t=(np.cos(a)*1.25,0,np.sin(a)*1.25)),lathe([(.16,.34),(.15,.40),(.09,.47),(0,.50)],'e0503a',10,t=(np.cos(a)*1.25,0,np.sin(a)*1.25))]
save('TreeColumn',[('Column',(0,0,0),merge(o))])
def br(p):
    d=np.hypot(p[...,1]-.02-.05*np.sin(p[...,0]*1.1),(p[...,2]-.10*np.sin(p[...,0]*.9))*.62)-(.27-.03*np.abs(p[...,0])/3.4); a=np.arctan2(p[...,1],p[...,2]); d=np.maximum(d-.018*np.sin(a*8+2*noise(p*np.array((.5,1,1)),1.3,3)),np.abs(p[...,0])-3.42); d=su(d,cap(p,(1.6,0,.2),(2.2,.10,1.0),.13,.07),.08); return su(d,cap(p,(-1.2,0,-.2),(-1.9,.05,-.95),.12,.06),.08)
def brc(v,N):
    a=np.arctan2(v[:,1],v[:,2]); g=np.sin(a*8+2*noise(v*np.array((.5,1,1)),1.3,3)); c=mix(base(v,'96683f'),H('5f4127'),smooth(.1,-.8,g)*.8); m=smooth(.45,.85,N[:,1])*smooth(.44,.56,noise(v,1.5,6)*.7+noise(v,4,2)*.3); return mix(c,mix(base(v,'6a9f38'),H('aad456'),noise(v,7,4)),m)
o=[mesh(br,(-3.6,-.42,-1.15),(3.6,.42,1.25),(.13,.07,.085),brc)]
for i in range(18):
    s=-1 if i%2 else 1; x=(2.2 if s>0 else -1.9)+r.randn()*.3; z=(1.0 if s>0 else -.95)+r.randn()*.25; a=r.rand()*6.28; o.append(petal((x,.10,z),(np.cos(a),.25,np.sin(a)+s*.5),(0,1,0),.62,.20,leafy('4c8c33','a4d653'),.16,-.35,5))
save('Branch',[('Branch',(0,0,0),merge(o))])
# one great leaf, 1 m in radius, seen from above
def bleaf():
    V=[];N=[];C=[];F=[]; nr,na=8,44
    def P(u,a):   # a = 0 at the stalk notch
        k=min(a,2*np.pi-a); R=.985-.36*np.exp(-(k/.20)**2)+.045*np.exp(-((a-np.pi)/.22)**2)+.012*np.sin(a*9); x,z=np.sin(a)*R*u,-np.cos(a)*R*u; vein=abs((a/(2*np.pi)*14)%1-.5)*2; y=.035*(1-u**3)-.015*(vein>.82)*(u<.95)*float(smooth(.15,.60,u))+.045*max(0,u-.8)/.2+.012*np.sin(a*6)*u; return x,y,z,vein
    for i in range(nr+1):
        u=(i/nr)**.85
        for j in range(na):
            a=2*np.pi*(j+.5)/na; x,y,z,ve=P(u,a); V.append((x,y,z)); n_=np.array((x*.18-.25*(u>.8)*x,1,z*.18-.25*(u>.8)*z)); N.append(n_/np.linalg.norm(n_)); mid=np.exp(-(x/.035)**2)*(z>-.55); c=H('4fa03c')*(1-u)+H('86c94a')*u; c=c*(1-.55*max(ve>.80,0)*(u>.1)*(u<.97))+H('c8ec86')*(.55*(ve>.80)*(u>.1)*(u<.97)); c=c*(1-mid*.8)+H('d2f094')*mid*.8; c=c*(1-.35*(u>.985))+H('3f7d2f')*.35*(u>.985); C.append(c)
    a_=np.arange((nr+1)*na).reshape(nr+1,na); b=np.roll(a_,-1,1); F=np.concatenate([np.stack([a_[:-1],a_[1:],b[:-1]],-1).reshape(-1,3),np.stack([a_[1:],b[1:],b[:-1]],-1).reshape(-1,3)]); V,N,C=np.array(V),np.array(N),np.array(C); top=(V,N,np.clip(C,0,1),fixw(V,N,F)); W=V*np.array((.985,1,.985))-np.array((0,.055,0)); bot=(W,-N,np.clip(C*.55,0,1),fixw(W,-N,F))
    rim=a_[-1]; Vr=np.concatenate([V[rim],W[rim]]); d=V[rim]*np.array((1,0,1)); d/=L(d)[:,None]; Nr=np.concatenate([d,d]); k=np.arange(na); kb=(k+1)%na; Fr=np.concatenate([np.stack([k,kb,k+na],-1),np.stack([kb,kb+na,k+na],-1)]); side=(Vr,Nr,np.tile(H('5f9a38'),(2*na,1)),fixw(Vr,Nr,Fr)); return top,bot,side
t_,b_,s_=bleaf(); lf=merge([t_,b_,s_,bend([(0,-.02,-.62),(0,-.10,-.95),(.05,-.40,-1.25),(.10,-1.0,-1.35)],[.045,.045,.05,.055],'5f8f3a',6)])
MASKS['BigLeaf']=lambda v,c:np.ones(len(v)); save('BigLeaf',[('Leaf',(0,0,0),lf)])
# flytrap: two jaws that shut, facing +Z
def jaw(sg):
    def f(p):
        q=(p-np.array((0,.62,.0))); y=q[...,1]*sg; d=ell(q,(0,0,.38),(.40,.30,.46)); inn=ell(q,(0,0,.40),(.33,.235,.40)); return np.maximum(np.maximum(d,-inn),.012-y)
    def c(v,N): q=v-np.array((0,.62,.38)); inn=(np.sqrt((q[:,0]/.40)**2+(q[:,1]/.30)**2+(q[:,2]/.46)**2)<.93); return mix(mix(base(v,'6fae3c'),H('a9d957'),smooth(-.2,.9,N[:,1])*.7),mix(base(v,'e0486a'),H('ff8aa0'),noise(v,14,3)),inn*1.)
    o=[mesh(f,(-.46,.28 if sg<0 else .60,-.14),(.46,.64 if sg<0 else .96,.90),.034,c)]
    for i in range(9): a=-1.25+2.5*i/8; x,z=np.sin(a)*.385,.38+np.cos(a)*.445; o.append(rod((x,.62+sg*.02,z),(x*1.10,.62-sg*.20,z+.05*np.cos(a)),.030,'fdf6d8',5,.006))
    return merge(o)
o=[bend([(0,-.7,-.35),(0,-.1,-.42),(0,.34,-.30),(0,.60,-.02)],[.11,.09,.08,.10],'5f9a3a',8)]
for i in range(6): a=i*1.047; o.append(petal((0,-.15,-.40),(np.cos(a),.45,np.sin(a)),(0,1,0),.62,.17,leafy('4c8c33','9fd050'),.2,-.35,5))
for s in(-1,1): o+=[ball((s*.16,.93,.18),(.085,.095,.080),lambda v,N:base(v,'ffffff'),.026),ball((s*.165,.945,.245),(.044,.054,.034),lambda v,N:base(v,'1c130c'),.017)]
eyes=o[-4:]; o=o[:-4]
save('Flytrap',[('Stem',(0,0,0),merge(o)),('JawTop',(0,.62,-.05),merge([jaw(1)]+eyes)),('JawBottom',(0,.62,-.05),jaw(-1))])
# ============================================================ cave
def stal(p):
    a=np.arctan2(p[...,2],p[...,0]); y=p[...,1]; d=None
    for cx,cz,h,R in((0,0,1.35,.42),(.42,.16,.72,.26),(-.34,.28,.52,.24),(.05,-.42,.42,.22)):
        r=np.hypot(p[...,0]-cx-.05*np.sin(y*4+cx*9),p[...,2]-cz); k=np.clip(y/h,0,1.); e=np.maximum((r-R*(1-k)**.8*(1+.10*np.sin(y*17))-.035)*.75,y-h); d=e if d is None else su(d,e,.08)
    return np.maximum(d,-y-.06)
def stalc(v,N): c=mix(base(v,'7d7396'),H('4e4668'),smooth(.6,.0,v[:,1])*.6+smooth(.1,-.6,N[:,1])*.3); c=mix(c,H('b9a9cf'),smooth(.5,1.3,v[:,1])*.7); return mix(c,H('a394bd'),smooth(.5,1,np.sin(v[:,1]*17))*.35)
save('Stalagmite',[('Rock',(0,0,0),mesh(stal,(-.75,-.07,-.80),(.85,1.42,.72),.050,stalc))])
def crock(p):
    d=su(ell(p,(0,.30,0),(.90,.58,.75)),ell(p,(.45,.45,.2),(.45,.42,.45)),.15); d=su(d,ell(p,(-.45,.2,-.3),(.5,.4,.45)),.15)
    for n,o_ in(((.2,1,.1),.78),((-.9,.5,.2),.78),((1,.25,.3),.82),((.1,.2,1),.62)): n=np.array(n,float); n/=np.linalg.norm(n); d=np.maximum(d,p@n-o_)
    return np.maximum(d-.06*(noise(p,2.2,5)-.5),-p[...,1]-.06)
def crockc(v,N): c=mix(base(v,'6f6788'),H('453e5c'),smooth(.3,-.5,N[:,1])*.6); c=mix(c,H('9a8eb4'),smooth(.55,.95,N[:,1])*.6); c=mix(c,H('3a3450'),smooth(.030,.010,np.abs(noise(v,2.4,9)-.5))*.6); return mix(c,H('4f9a8a'),smooth(.62,.74,noise(v,3,4))*smooth(.2,.8,N[:,1])*.7)
save('CaveRock',[('Rock',(0,0,0),mesh(crock,(-1.1,-.07,-.95),(1.1,1.0,.95),.066,crockc))])
o=[]; r=np.random.RandomState(8)
for i in range(13):
    x,z=r.uniform(-1.0,1.0),r.uniform(-.8,.8); l=.6+r.rand()*1.1; o.append(rod((x,.3,z),(x,-l,z),.008,'a8f0e0',4))
    for k in range(4): y=-l*(k+1)/4; o.append(ball((x,y,z),(.030,.040,.030),lambda v,N:base(v,'c8fff0'),.030))
save('Glowworms',[('Threads',(0,0,0),merge(o))])
def gem(h,r0,R,t,c):
    k=6; V=lathe([(r0*.75,0),(r0,h*.72),(r0,h*.72),(0,h)],lambda v,N:mix(base(v,'6a6a72'),H('9c9ca6'),smooth(0,h,v[:,1])),k); v,N,cc,f=V; tri=v[f]; n=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]); n/=np.maximum(L(n)[:,None],1e-9); m=N[f].mean(1); n*=np.sign((n*m).sum(-1))[:,None]; vv=tri.reshape(-1,3); nn=np.repeat(n,3,0); sh=.80+.35*np.repeat(np.random.RandomState(int(h*100)).rand(len(f)),3); cc=np.clip(cc[f].reshape(-1,3)*sh[:,None],0,1); ff=np.arange(len(vv)).reshape(-1,3); return xf((vv,nn,cc,fixw(vv,nn,ff)),R,t)
o=[]
for h,r0,rz,rx,t in((1.25,.20,4,-3,(0,-.05,0)),(.85,.16,-26,8,(.16,-.05,.05)),(.95,.15,24,10,(-.16,-.05,.04)),(.62,.13,-8,38,(.02,-.05,.18)),(.55,.12,38,-28,(-.14,-.05,-.14)),(.60,.12,-34,-24,(.16,-.05,-.12))): o.append(gem(h,r0,rot('z',rz)@rot('x',rx),t,0))
MASKS['Crystal']=lambda v,c:np.ones(len(v)); save('Crystal',[('Crystal',(0,0,0),merge(o))])
# a bat, with the parts StoryBird flaps
BC='8a5f9e'
def batb(p):
    q=mir(p); d=ell(p,(0,.45,-.05),(.21,.20,.30)); d=su(d,ell(p,(0,.55,.24),(.20,.185,.18)),.08); d=su(d,np.maximum(cap(q,(.11,.68,.22),(.20,.95,.18),.095,.025),-cap(q,(.135,.72,.30),(.20,.90,.25),.05,.012)),.03); return su(d,ell(p,(0,.50,.41),(.085,.06,.05)),.03)
def batc(v,N): c=mix(base(v,'8a5f9e'),H('63407a'),smooth(.2,-.7,N[:,1])*.7); c=mix(c,H('d9b0dc'),smooth(.12,.05,np.abs(np.abs(v[:,0])-.155))*(v[:,1]>.74)*(v[:,2]>.20)*.8); c=mix(c,H('caa0d4'),smooth(.11,.07,np.hypot(v[:,0],(v[:,1]-.49)*1.3))*(v[:,2]>.36)*.9); return c-.05*(noise(v,20,3)-.5)[:,None]
o=[mesh(batb,(-.30,.18,-.40),(.30,1.02,.50),.026,batc),ball((0,.525,.455),(.028,.020,.018),tone('3a1f3a'),.012)]
for s in(-1,1): o+=[ball((s*.082,.605,.385),(.058,.064,.050),lambda v,N:base(v,'ffe45a'),.018),ball((s*.086,.610,.428),(.026,.034,.018),lambda v,N:base(v,'1c130c'),.011),rod((s*.035,.475,.445),(s*.035,.425,.455),.014,'ffffff',4,.002)]
def wing(x0,x1,s,tip):   # skin between long finger bones
    def Y(x): return .52
    lead=lambda x:.20+.10*np.sin(np.clip(x,0,1.6)*1.9); n=9; V=[];C=[]
    fingers=(0,.42,.80,1.12,1.50)
    def trail(x):
        for a,b in zip(fingers,fingers[1:]):
            if x<=b+1e-9: u=(x-a)/(b-a); return -.58*(1-max(0,x-1.0)*1.1)+.22*np.sin(np.pi*np.clip(u,0,1))+.10*(x>1.3)*(x-1.3)*3
        return lead(x)
    xs=np.linspace(x0,x1,n)
    for x in xs:
        l,t=lead(x),trail(x)
        if x>1.42: k=(x-1.42)/.10; t=t+(l-t)*min(1,max(0,k))
        for j in range(5):
            u=j/4; bone=min(abs(x-f) for f in fingers[1:]); V.append((x*s,.52,l+(t-l)*u)); C.append(H('6b4584')*(1-u*.55)+H('c07fc4')*(u*.55)-.10*(bone<.05))
    a_=np.arange(n*5).reshape(n,5); F=np.concatenate([np.stack([a_[:-1,:-1],a_[1:,:-1],a_[:-1,1:]],-1).reshape(-1,3),np.stack([a_[1:,:-1],a_[1:,1:],a_[:-1,1:]],-1).reshape(-1,3)]); V,C=np.array(V),np.clip(np.array(C),0,1); U=np.tile((0,1.,0),(len(V),1)); W=V-np.array((0,.014,0)); o=[(V,U,C,fixw(V,U,F)),(W,-U,C*.6,fixw(W,-U,F))]
    o.append(pipe([(x*s,.525,lead(x)) for x in np.linspace(x0,x1,5)],.026,'6b4584',5)); 
    for f in fingers[1:]:
        if x0-.01<=f<=x1+.01 and f<1.45: o.append(rod((f*s,.525,lead(f)),(f*s,.525,trail(f)+.02),.017,'6b4584',5,.008))
    return merge(o)
parts=[('Body',(0,.45,0),merge(o)),('Tail',(0,.45,-.30),merge([petal((0,.43,-.28),(0,-.1,-1),(0,1,0),.22,.12,lambda t:H('6b4584'),.2,0,6)]))]
for n,s in(('R',1),('L',-1)): parts+=[('Wing'+n,(.14*s,.52,.05),wing(.10,.80,s,0)),('Tip'+n,(.80*s,.52,.12),wing(.80,1.50,s,1))]
save('Bat',parts)
# ============================================================ under the pond
gl=lambda v,N:mix(mix(base(v,'5fb98a'),H('c9f5d9'),smooth(.0,.9,N[:,1])*.6),H('2f7d62'),smooth(.2,-.8,N[:,1])*.5)
def bot(v,N): c=gl(v,N); return mix(c,H('f2e6c4'),((v[:,1]>.25)*(v[:,1]<.72))*(np.hypot(v[:,0],v[:,2])>.2)*.9)
o=lathe([(0,0),(.24,0),(.26,.05),(.26,.25),(.26,.25),(.265,.25),(.265,.72),(.265,.72),(.26,.72),(.25,.82),(.11,1.06),(.095,1.12),(.095,1.36),(.095,1.36),(.115,1.36),(.115,1.42),(.115,1.42),(0,1.42)],bot,16)
ship=[]; save('Bottle',[('Bottle',(0,0,0),xf(merge([o,lathe([(.085,1.40),(.085,1.54),(.085,1.54),(0,1.54)],'b98850',10)]),rot('x',78)@rot('y',30),(0,.24,-.65)))])
wd=lambda c,s:tone(c,s,.22)
o=[rbox((0,.26,0),(.62,.26,.40),.04,wd('8a5a34',1),sub=2)]
for x in(-.50,0,.50): o.append(rbox((x,.27,0),(.055,.285,.425),.02,'d9a441'))
L_=[];n=10
prof=[(np.cos(t)*.41,np.sin(t)*.27) for t in np.linspace(0,np.pi,n)]
lid=xf(lathe([(.41,-.62),(.41,.62)],wd('9a6538',2),20),rot('z',90)); v,N,c,f=lid; keep=(v[f][:,:,1].min(1)>-.02); lid=(v*np.array((1,.66,1)),N,c,f[keep]); R=rot('x',-38); T=(0,.52,-.40)
def up(m): return xf(xf(m,None,(0,0,.40)),R,T)
o.append(up(lid)); o.append(up(xf((lid[0]*np.array((.97,.94,.94)),-lid[1],lid[2]*.45,fixw(lid[0]*np.array((.97,.94,.94)),-lid[1],lid[3])),None)))
for s in(-1,1): o.append(up(poly([[(s*.62,np.sin(k)*.27,np.cos(k)*.41) for k in np.linspace(0,np.pi,9)]],wd('9a6538',3))))
for x in(-.50,0,.50):
    b=xf(lathe([(.425,-.05),(.425,.05)],'d9a441',20),rot('z',90),(x,0,0)); v,N,c,f=b; k=(v[f][:,:,1].min(1)>-.02); o.append(up((v*np.array((1,.68,1)),N,c,f[k])))
o.append(rbox((0,.44,.43),(.10,.10,.04),.03,'f0c04a')); rs=np.random.RandomState(5)
for i in range(34): x,z=rs.uniform(-.52,.52),rs.uniform(-.30,.30); o.append(xf(lathe([(.075,-.012),(.075,.012),(.075,.012),(0,.014)],('ffd23f','f5b52a','ffe27a')[i%3],10),rot('x',rs.uniform(-40,40))@rot('z',rs.uniform(-40,40)),(x,.52+.10*(1-(x/.6)**2)+rs.rand()*.04,z)))
for i,c in enumerate(('ff4a6a','4ac0ff','7ee07a')): o.append(ball((-.25+.25*i,.66,.06*i),(.07,.06,.07),tone(c),.045))
save('Chest',[('Chest',(0,0,0),merge(o))])
rs=np.random.RandomState(6); o=[]
for i in range(9):
    a=i*2.4; q=.10+.22*np.sqrt(i/9); h=.9+rs.rand()*.9; n=8; V=[];N=[];C=[]; d=np.array((np.cos(a),0,np.sin(a))); s=np.array((-d[2],0,d[0]))
    for k in range(n):
        u=k/(n-1); c=d*(q+.22*u**1.6)+np.array((0,h*u,0))+s*.12*np.sin(u*5+i); w=.085*(1-u**2.2)+.004
        for m in(-1,0,1): V.append(c+s*m*w); m_=d*.8+s*m*.45+np.array((0,.35,0)); N.append(m_/np.linalg.norm(m_)); C.append(H(('2f8a5a','4f9e3c','3a9a78')[i%3])*(1-u)+H(('8fe0a0','c4ec6a','90ecc4')[i%3])*u-.07*(m==0))
    a_=np.arange(n*3).reshape(n,3); F=np.concatenate([np.stack([a_[:-1,:-1],a_[1:,:-1],a_[:-1,1:]],-1).reshape(-1,3),np.stack([a_[1:,:-1],a_[1:,1:],a_[:-1,1:]],-1).reshape(-1,3)]); V,N,C=np.array(V),np.array(N),np.clip(np.array(C),0,1); o+=[(V,N,C,fixw(V,N,F)),(V-d*.012,-N,C*.7,fixw(V-d*.012,-N,F))]
save('PondPlant',[('Plant',(0,0,0),merge(o))])
def shell(sg):
    def f(p):
        a=np.arctan2(p[...,0],p[...,2]+.42); rib=.016*np.cos(a*16); d=ell(p,(0,.14,.05),(.60-0,.24,.50))-rib; inn=ell(p,(0,.14,.05),(.52,.175,.42)); return np.maximum(np.maximum(d,-inn),.012-(p[...,1]-.14)*sg)
    def c(v,N): inn=np.sqrt((v[:,0]/.60)**2+((v[:,1]-.14)/.24)**2+((v[:,2]-.05)/.50)**2)<.93; a=np.arctan2(v[:,0],v[:,2]+.42); r=np.hypot(v[:,0],v[:,2]+.42); x=mix(base(v,'c98ab0'),H('f0c4d8'),smooth(-.4,.8,np.cos(a*16))*.7); x=mix(x,H('9a5a8a'),smooth(.5,1,np.sin(r*18))*.35); return mix(x,H('ffeef4'),inn*1.)
    return mesh(f,(-.68,-.12 if sg<0 else .13,-.52),(.68,.15 if sg<0 else .42,.62),(.042,.034,.042),c)
save('Clam',[('Base',(0,0,0),shell(-1)),('Lid',(0,.14,-.42),shell(1))])
def fishb(p): return su(ell(p,(0,0,.02),(.105,.155,.25)),cap(p,(0,0,-.18),(0,0,-.27),.05,.03),.05)
def fishc(v,N): c=mix(base(v,'7c7c82'),H('9a9aa0'),smooth(.0,-.8,N[:,1])*.8); return mix(c,H('5c5c62'),smooth(.6,1,np.sin(v[:,2]*28))*(v[:,2]<.12)*.6)
fin=lambda P,X,U,l,w:petal(P,X,U,l,w,lambda t:H('6e6e74')*(1-t)+H('9a9aa0')*t,.10,0,5)
f_=[mesh(fishb,(-.14,-.20,-.34),(.14,.20,.31),.028,fishc),fin((0,.0,-.24),(0,.75,-1),(1,0,0),.24,.07),fin((0,.0,-.24),(0,-.75,-1),(1,0,0),.24,.07),fin((0,.12,.04),(0,.8,-.7),(1,0,0),.18,.08)]
for s in(-1,1): f_+=[fin((s*.08,-.03,.08),(s,-.4,-.7),(0,1,0),.15,.05)]
ey=[]
for s in(-1,1): ey+=[ball((s*.085,.035,.155),(.034,.046,.046),lambda v,N:base(v,'ffffff'),.017),ball((s*.108,.036,.165),(.018,.028,.026),lambda v,N:base(v,'1c130c'),.012)]
ff=merge(f_); nn_=len(ff[0]); MASKS['MiniFish']=lambda v,c:(np.arange(len(v))<nn_)*1.; save('MiniFish',[('Fish',(0,0,0),merge([ff]+ey))])
# the pike: long, green and toothy, facing +Z, middle at y = 0
def pk(p):
    q=mir(p); d=cap(p,(0,0,-.75),(0,.0,.35),.155,.235); d=su(d,ell(p,(0,.0,.05),(.235,.265,.65)),.1); sn=ell(p,(0,.0,.72),(.165,.105,.46)); d=su(d,sn,.14); d=ss(d,ell(p,(0,-.035,1.06),(.25,.026,.42)),.02); return su(d,ell(q,(.115,.135,.52),(.085,.085,.095)),.04)
def pkc(v,N):
    c=mix(base(v,'5f8f3a'),H('3d6630'),smooth(.2,.9,N[:,1])*.7); c=mix(c,H('f2ecc0'),smooth(.05,-.6,N[:,1])); s=puffs(v*np.array((1,1,.55)),6.5,3); c=mix(c,H('dbe88a'),smooth(.52,.66,s)*smooth(-.3,.1,N[:,1])*(v[:,2]<.45)*.9); return mix(c,H('b84a4a'),(np.abs(v[:,1]+.035)<.034)*(v[:,2]>.66)*.9)
o=[mesh(pk,(-.30,-.32,-.98),(.30,.32,1.24),.036,pkc)]; fn_=lambda P,X,U,l,w:petal(P,X,U,l,w,lambda t:H('c9703a')*(1-t)+H('f0a04a')*t,.10,0,5)
o+=[fn_((0,.16,-.45),(0,1,-.8),(1,0,0),.42,.16),fn_((0,-.16,-.45),(0,-1,-.8),(1,0,0),.36,.13)]
for s in(-1,1):
    o+=[fn_((s*.16,-.10,.28),(s,-.35,-.6),(0,1,0),.34,.10),fn_((s*.12,-.16,-.15),(s,-.6,-.6),(0,1,0),.26,.08),ball((s*.130,.185,.565),(.060,.066,.066),lambda v,N:base(v,'ffe45a'),.020),ball((s*.150,.195,.598),(.030,.040,.034),lambda v,N:base(v,'1c130c'),.013),rod((s*.05,.245,.66),(s*.21,.265,.55),.022,'2f5226',5)]
    for i in range(6): z=.74+i*.062; w=.155*np.sqrt(max(0,1-((z-.72)/.46)**2)); o.append(rod((s*w*.92,.005,z),(s*w*.92,-.060,z+.01),.014,'ffffff',4,.002))
save('Pike',[('Body',(0,0,0),merge(o)),('Tail',(0,0,-.78),merge([mesh(lambda p:cap(p,(0,0,-.72),(0,0,-1.05),.155,.075),(-.2,-.2,-1.18),(.2,.2,-.55),.045,pkc),fn_((0,0,-1.0),(0,.8,-1),(1,0,0),.52,.16),fn_((0,0,-1.0),(0,-.8,-1),(1,0,0),.52,.16)]))])
