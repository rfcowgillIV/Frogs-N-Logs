# Sculpts the Storybook models as smooth blended shapes (signed distance fields) and
# writes them as small binary meshes: positions, normals, vertex colours.  +Z is forward, +Y up.
import numpy as np, struct, os, sys, json
from skimage import measure
OUT=sys.argv[1] if len(sys.argv)>1 else 'out'
os.makedirs(OUT,exist_ok=True)
def L(p): return np.sqrt((p**2).sum(-1))
def ell(p,c,r):
    q=(p-np.array(c))/np.array(r); k0=L(q); k1=L(q/np.array(r)); return k0*(k0-1)/np.maximum(k1,1e-9)
def cap(p,a,b,ra,rb=None):
    rb=ra if rb is None else rb; a=np.array(a,float);b=np.array(b,float); ba=b-a
    h=np.clip(((p-a)@ba)/(ba@ba),0,1); return L(p-a-h[...,None]*ba)-(ra+(rb-ra)*h)
def su(a,b,k):
    h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def ss(a,b,k): return -su(-a,b,k)
def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def mix(a,b,t): t=np.asarray(t)[...,None]; return a*(1-t)+np.array(b)*t
def noise(p,s,seed=0):
    p=p*s+seed*17.3; i=np.floor(p).astype(int); f=p-i; f=f*f*(3-2*f)
    def h(x,y,z): n=(x*374761393+y*668265263+z*2147483647+seed*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535.
    r=0
    for dx in(0,1):
        for dy in(0,1):
            for dz in(0,1):
                w=(f[...,0] if dx else 1-f[...,0])*(f[...,1] if dy else 1-f[...,1])*(f[...,2] if dz else 1-f[...,2])
                r=r+w*h(i[...,0]+dx,i[...,1]+dy,i[...,2]+dz)
    return r
def mesh(f,lo,hi,res,color):
    lo=np.array(lo,float);hi=np.array(hi,float); n=np.maximum(((hi-lo)/res).astype(int)+1,4)
    g=[np.linspace(lo[i],hi[i],n[i]) for i in range(3)]
    P=np.stack(np.meshgrid(*g,indexing='ij'),-1); d=f(P)
    sp=[(hi[i]-lo[i])/(n[i]-1) for i in range(3)]
    v,t,_,_=measure.marching_cubes(d,0,spacing=sp); v=v+lo
    e=res*.5; N=np.stack([f(v+np.eye(3)[i]*e)-f(v-np.eye(3)[i]*e) for i in range(3)],-1); N/=np.maximum(L(N)[:,None],1e-9)
    a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; cr=np.cross(b-a,c-a); fl=(cr*(N[t].mean(1))).sum(-1)<0
    t=t.copy(); t[fl]=t[fl][:,::-1]; t=t[L(cr)>1e-10]
    col=np.clip(color(v,N),0,1); return v,N,col,t
MASK={'Frog':lambda c:(c[:,1]-np.maximum(c[:,0],c[:,2])>.09)*1.,'Fly':lambda c:(c.max(1)<.5)*1.}
def save(name,parts):
    # parts: list of (part name, pivot, mesh)
    with open(f'{OUT}/{name}.bytes','wb') as o:
        o.write(b'FNL1'+struct.pack('<i',len(parts))); tv=0
        for pn,pv,(v,N,c,t) in parts:
            b=pn.encode(); o.write(struct.pack('<B',len(b))+b+struct.pack('<3f',*pv)+struct.pack('<ii',len(v),len(t)*3))
            o.write((v-np.array(pv)).astype('<f4').tobytes()); o.write(N.astype('<f4').tobytes())
            o.write((np.concatenate([c,(MASK[name](c) if name in MASK else np.zeros(len(c)))[:,None]],1)*255+.5).astype('u1').tobytes()); o.write(t.astype('<u2' if len(v)<65536 else '<u4').tobytes()); tv+=len(v)
            assert len(v)<65536
        print(name,len(parts),'parts',tv,'verts',o.tell()//1024,'KB')
mir=lambda p: np.stack([np.abs(p[...,0]),p[...,1],p[...,2]],-1)
H=lambda s: np.array([int(s[i:i+2],16)/255. for i in(0,2,4)])
base=lambda v,c: np.tile(H(c),(len(v),1))

# ---------------------------------------------------------------- frog
G,GD,CR=H('6cc23a'),H('3f8f2c'),H('f3efb4')
def frogbody(p):
    q=mir(p)
    d=ell(p,(0,.40,-.16),(.40,.31,.52))
    d=su(d,ell(p,(0,.50,.36),(.42,.27,.36)),.18)      # big friendly head
    d=su(d,ell(q,(.23,.74,.38),(.155,.155,.155)),.07) # eye bumps
    d=su(d,ell(p,(0,.30,.42),(.37,.14,.29)),.08)      # wide jaw
    return d
def frogcol(v,N):
    c=mix(base(v,'6cc23a'),GD,smooth(.2,.9,N[:,1])*.10)
    belly=smooth(.40,.30,v[:,1]+.05*np.sin(v[:,0]*9))*smooth(.35,-.2,N[:,1]); c=mix(c,CR,belly)
    jaw=smooth(.10,.25,v[:,2])*smooth(.0,-.012,v[:,1]-(.415+.22*np.abs(v[:,0])**1.7+.02*(v[:,2]-.4)))*smooth(.6,.2,N[:,1]); c=mix(c,CR,jaw)
    for x,z,r in((0,-.42,.10),(.19,-.25,.085),(-.20,-.20,.095),(.05,-.12,.07),(.17,-.52,.06),(-.14,-.48,.065),(-.08,.12,.05),(.10,.08,.045)):
        c=mix(c,GD,smooth(r,r*.72,np.hypot(v[:,0]-x,(v[:,2]-z)))*smooth(.35,.6,N[:,1])*.85)
    ch=np.hypot(np.abs(v[:,0])-.33,v[:,1]-.555); c=mix(c,H('f79a72'),smooth(.085,.03,ch)*smooth(.25,.45,v[:,2])*.75)
    line=np.abs(v[:,1]-(.415+.22*np.abs(v[:,0])**1.7+.02*(v[:,2]-.4))); c=mix(c,H('2c4a1c'),smooth(.017,.004,line)*smooth(.16,.26,v[:,2]))
    nos=np.hypot(np.hypot(np.abs(v[:,0])-.055,v[:,1]-.56),v[:,2]-.70); c=mix(c,H('2c4a1c'),smooth(.032,.018,nos))
    return c
def eye(side):
    C=np.array((.235*side,.765,.415)); D=np.array((.30*side,.34,.89)); D/=np.linalg.norm(D)
    f=lambda p: ell(p,C,(.128,.128,.128))
    def col(v,N):
        a=np.arccos(np.clip(N@D,-1,1)); c=mix(base(v,'fff8dc'),H('f5b625'),smooth(1.02,.94,a)); c=mix(c,H('c97a10'),smooth(.94,.98,a)*smooth(1.04,.98,a))
        up=np.array((0,1,0)); c=mix(c,H('16120f'),smooth(.66,.60,a))
        D2=D+np.array((-.18*side+.12,.36,0)); D2/=np.linalg.norm(D2); c=mix(c,H('ffffff'),smooth(.26,.20,np.arccos(np.clip(N@D2,-1,1))))
        D3=D+np.array((.10,-.26,0)); D3/=np.linalg.norm(D3); return mix(c,H('ffffff'),smooth(.12,.08,np.arccos(np.clip(N@D3,-1,1))))
    return mesh(f,C-.15,C+.15,.0062,col)
def toes(p,c,d,r,l):
    o=None
    for a in(-.55,0,.55):
        x,z=np.sin(a),np.cos(a); e=(c[0]+x*l*d,c[1],c[2]+z*l); t=su(cap(p,c,e,r*.62,r*.5),L(p-np.array(e))-r,.03); o=t if o is None else np.minimum(o,t)
    return o
def leg(p): # back leg, folded
    d=ell(p,(.42,.24,-.30),(.17,.20,.30)); d=su(d,cap(p,(.46,.16,-.08),(.50,.07,-.40),.085,.06),.06); d=su(d,cap(p,(.50,.055,-.40),(.56,.045,-.10),.055,.045),.05)
    return su(d,toes(p,(.56,.04,-.10),1,.042,.17),.03)
def arm(p):
    d=cap(p,(.28,.32,.12),(.41,.15,.20),.095,.07); d=su(d,cap(p,(.41,.15,.20),(.36,.045,.36),.065,.05),.05); return su(d,toes(p,(.36,.04,.36),1,.038,.12),.03)
limb=lambda v,N: mix(mix(base(v,'62b736'),GD,smooth(.35,.75,N[:,1])*(noise(v,9,3)>.62)*.7),H('f6b35c'),smooth(.075,.03,v[:,1])*.75)
flip=lambda f:(lambda p:f(p*np.array((-1,1,1))))
def capm():
    C=np.array((0,.0,0))
    def f(p):
        r=np.hypot(p[...,0],p[...,2]); a=np.arctan2(p[...,2],p[...,0]); th=np.arctan2(r,p[...,1]+.12)
        bump=.011*np.sin(a*13+th*16)*np.sin(a*13-th*16)*smooth(.03,.12,r)
        d=ell(p,(0,0,0),(.30,.235,.30))-bump; d=ss(d,p[...,1]+.035,.0) if 0 else np.maximum(d,-(p[...,1]+.045))
        rim=np.hypot(r-.285,p[...,1]+.03)-.034; d=su(d,rim,.03)
        return su(d,cap(p,(0,.2,0),(.045,.36,-.02),.032,.026),.04)
    def col(v,N):
        r=np.hypot(v[:,0],v[:,2]); a=np.arctan2(v[:,2],v[:,0]); th=np.arctan2(r,v[:,1]+.12); b=np.sin(a*13+th*16)*np.sin(a*13-th*16)
        c=mix(base(v,'8a5526'),H('b87a3c'),smooth(-.2,.8,b)); c=mix(c,H('5d3616'),smooth(-.35,-.8,b)*.8); c=mix(c,H('6b431f'),smooth(.235,.26,v[:,1])); return mix(c,H('c58a49'),smooth(.02,-.04,v[:,1])*.7)
    return mesh(f,(-.36,-.09,-.36),(.36,.42,.36),.0135,col)
B=((-.62,-.02,-.75),(.62,.98,.80))
save('Frog',[('Body',(0,.35,0),mesh(frogbody,*B,.0158,frogcol)),('EyeL',(-.235,.765,.415),eye(-1)),('EyeR',(.235,.765,.415),eye(1)),
 ('LegR',(.34,.26,-.24),mesh(leg,(.16,-.02,-.68),(.80,.50,.16),.019,limb)),('LegL',(-.34,.26,-.24),mesh(flip(leg),(-.80,-.02,-.68),(-.16,.50,.16),.019,limb)),
 ('ArmR',(.28,.30,.12),mesh(arm,(.14,-.02,-.02),(.62,.46,.58),.017,limb)),('ArmL',(-.28,.30,.12),mesh(flip(arm),(-.62,-.02,-.02),(-.14,.46,.58),.017,limb))])
save('AcornCap',[('Cap',(0,0,0),capm())])

# ---------------------------------------------------------------- Biscuit the dog
O,OD,OL=H('ee8f3c'),H('c4661f'),H('fbd9a0')
fz=lambda v,s=0: noise(v,22,5+s)*.5+noise(v,47,9+s)*.5
def fur(f,amp=.022): # tufts
    return lambda p: f(p)-amp*(noise(p*np.array((1,1,.40)),13,2)-.35)
def dogbody(p):
    d=ell(p,(0,.50,-.18),(.235,.235,.42)); d=su(d,ell(p,(0,.50,.14),(.235,.26,.24)),.12); return su(d,cap(p,(0,.60,.24),(0,.80,.36),.165,.15),.10)
def dogbcol(v,N):
    c=mix(base(v,'ee8f3c'),OD,smooth(.45,.75,fz(v))*.45+smooth(.5,1,N[:,1])*.12); return mix(c,OL,smooth(.47,.36,v[:,1])*.85+0*N[:,0])
def dhead(p):
    q=mir(p); d=ell(p,(0,.94,.42),(.225,.205,.215)); d=su(d,ell(p,(0,.875,.62),(.115,.095,.15)),.07); d=su(d,ell(p,(0,.82,.58),(.085,.05,.13)),.03)
    d=su(d,ell(q,(.10,.87,.62),(.07,.06,.09)),.05); return su(d,np.minimum(ell(p,(0,1.14,.46),(.09,.06,.10)),np.minimum(cap(p,(.03,1.13,.46),(.07,1.24,.52),.035,.012),cap(p,(-.03,1.13,.45),(-.03,1.25,.50),.035,.012))),.06)
def dhcol(v,N):
    c=mix(base(v,'ee8f3c'),OD,smooth(.45,.75,fz(v,3))*.4); q=np.abs(v[:,0])
    c=mix(c,OL,smooth(.50,.60,v[:,2])*smooth(.99,.90,v[:,1])); c=mix(c,OL,smooth(.055,.02,np.hypot(q-.10,v[:,1]-1.075))*smooth(.5,.55,v[:,2])*.9)
    m=np.abs(v[:,1]-(.825+.35*q**1.5))+0*q; c=mix(c,H('4a2412'),smooth(.013,.005,m)*smooth(.62,.68,v[:,2])*smooth(.13,.10,q)); return c
def ball(c,r,col,res=.012): 
    c=np.array(c); r=np.array(r)*np.ones(3); return mesh(lambda p:ell(p,c,r),c-r-.03,c+r+.03,res,col)
def deye(s):
    D=np.array((.22*s,.10,.95)); D/=np.linalg.norm(D)
    def col(v,N):
        c=base(v,'21130c'); a=np.arccos(np.clip(N@D,-1,1)); c=mix(c,H('5a3214'),smooth(.95,.7,a)*.7); c=mix(c,H('120a06'),smooth(.55,.45,a)); D2=D+np.array((.18,.34,0)); D2/=np.linalg.norm(D2); return mix(c,H('ffffff'),smooth(.36,.28,np.arccos(np.clip(N@D2,-1,1))))
    return ball((.105*s,.985,.600),(.044,.052,.036),col,.0075)
def merge(ms):
    V=[];n=0;T=[];NN=[];C=[]
    for v,N,c,t in ms: V.append(v);NN.append(N);C.append(c);T.append(t+n);n+=len(v)
    return np.concatenate(V),np.concatenate(NN),np.concatenate(C),np.concatenate(T)
def ear(p): return su(ell(p,(.215,1.04,.36),(.075,.085,.10)),ell(p,(.285,.93,.38),(.05,.145,.095)),.06)
earc=lambda v,N: mix(base(v,'c4661f'),H('8f4513'),smooth(.45,.75,fz(v,1))*.5)
def dleg(x,z): return lambda p: su(cap(p,(x,.42,z),(x,.10,z+.01),.095,.062),ell(p,(x,.05,z+.045),(.072,.052,.095)),.04)
dlc=lambda v,N: mix(mix(base(v,'ee8f3c'),OD,smooth(.45,.75,fz(v))*.35),OL,smooth(.17,.09,v[:,1]))
def tail(p): return su(cap(p,(0,.60,-.55),(0,.86,-.74),.075,.085),cap(p,(0,.86,-.74),(0,1.02,-.68),.085,.04),.06)
def scarf(p):
    q=p-np.array((0,.70,.30)); a=-.52; y=q[...,1]*np.cos(a)-q[...,2]*np.sin(a); z=q[...,1]*np.sin(a)+q[...,2]*np.cos(a); r=np.hypot(q[...,0],z)
    ring=np.maximum(np.abs(r-.195)-.026,np.abs(y)-.055)
    # hanging triangle on the chest
    t=p-np.array((0,.66,.455)); w=.19*(1-np.clip((-t[...,1]+.03)/.30,0,1)); tri=np.maximum(np.maximum(np.abs(t[...,0])-w,np.abs(t[...,2]+.16*t[...,1]*0-.03*np.cos(t[...,0]*9))-.018),np.abs(t[...,1]+.11)-.15)
    kn=np.minimum(ell(p,(0,.80,.10),(.05,.045,.045)),np.minimum(cap(p,(0,.79,.09),(.13,.72,0),.035,.05),cap(p,(0,.79,.09),(-.12,.70,.01),.035,.05)))
    return su(su(ring,tri,.03),kn,.03)
def scol(v,N):
    c=mix(base(v,'d8252c'),H('a81720'),smooth(.4,.7,noise(v,9,4))*.5); g=(np.abs(((v[:,0]*11)%1)-.5)<.17)&(np.abs(((v[:,1]*11)%1)-.5)<.17)&(v[:,2]>.40); return mix(c,H('ffe9c9'),g*.9)
hd=[mesh(fur(dhead,.034),(-.30,.72,.15),(.30,1.32,.85),.0165,dhcol),deye(-1),deye(1),ball((0,.905,.765),(.043,.034,.03),lambda v,N:mix(base(v,'1d1210'),H('8a7a74'),smooth(.75,.95,N[:,1])*.8),.0085)]
LX=.125
parts=[('Body',(0,.5,0),mesh(fur(dogbody,.040),(-.34,.18,-.70),(.34,1.02,.60),.021,dogbcol)),('Head',(0,.80,.34),merge(hd)),
 ('EarR',(.19,1.08,.36),mesh(ear,(.10,.74,.22),(.38,1.18,.52),.0145,earc)),('EarL',(-.19,1.08,.36),mesh(flip(ear),(-.38,.74,.22),(-.10,1.18,.52),.0145,earc)),
 ('Tail',(0,.60,-.55),mesh(fur(tail,.03),(-.17,.45,-.92),(.17,1.12,-.42),.0185,lambda v,N:mix(mix(base(v,'ee8f3c'),OD,smooth(.45,.75,fz(v))*.35),OL,smooth(.90,1.0,v[:,1]))))]
for n,x,z in(('LegFR',LX,.14),('LegFL',-LX,.14),('LegBR',LX,-.42),('LegBL',-LX,-.42)): parts.append((n,(x,.42,z),mesh(dleg(x,z),(x-.14,-.02,z-.14),(x+.14,.55,z+.18),.0155,dlc)))
parts.append(('Scarf',(0,.70,.30),mesh(scarf,(-.27,.34,-.08),(.27,.93,.60),.0135,scol)))
save('Biscuit',parts)

# ---------------------------------------------------------------- rolling log (lies along X, radius .45, 4.4 long)
def bark(p,a,x): 
    g=np.sin(a*15+3.2*noise(np.stack([x*.9,a*0,a*0],-1),1.3,1)+1.4*np.sin(x*1.9)); return g
def logf(p):
    x,y,z=p[...,0],p[...,1],p[...,2]; r=np.hypot(y,z); a=np.arctan2(z,y); g=bark(p,a,x)
    R=.415+.030*np.tanh(g*1.6)+.03*np.sin(a*2+x*.8)+.022*(noise(p,3.2,7)-.5); d=np.maximum(r-R,np.abs(x)-2.17)
    d=su(d,cap(p,(-.75,.33,.18),(-.68,.55,.38),.10,.085),.06); d=su(d,cap(p,(1.05,-.30,.25),(1.12,-.46,.42),.085,.07),.05)
    moss=noise(p*np.array((1,1.6,1.6)),1.7,11); return d-.035*smooth(.56,.72,moss)*(np.abs(x)<2.12)*(r>.3)*(1+.8*(noise(p,16,3)-.5))
def logc(v,N):
    x,y,z=v[:,0],v[:,1],v[:,2]; r=np.hypot(y,z); a=np.arctan2(z,y); g=bark(v,a,x)
    c=mix(base(v,'8d5a31'),H('b27b47'),smooth(.1,1,g)*.8); c=mix(c,H('4e2d15'),smooth(-.1,-.9,g)*.9); c=mix(c,H('6d4424'),(noise(v,5,2)>.6)*.35)
    moss=noise(v*np.array((1,1.6,1.6)),1.7,11); c=mix(c,mix(base(v,'6da22d'),H('a3c94a'),noise(v,14,6)),smooth(.55,.62,moss)*(np.abs(x)<2.12)*(r>.3))
    end=smooth(.75,.95,np.abs(N[:,0]))*(np.abs(x)>2.12); ring=.5+.5*np.sin(r*78+2*np.sin(a*3)); e=mix(base(v,'edc78c'),H('c08a4e'),smooth(.55,.95,ring)*.8); e=mix(e,H('7a4b26'),smooth(.375,.41,r)); return c*(1-end[:,None])+e*end[:,None]
save('Log',[('Log',(0,0,0),mesh(logf,(-2.24,-.62,-.62),(2.24,.68,.62),.040,logc))])

# ---------------------------------------------------------------- snake head + body bead, fly
SG,SY=H('5f9e34'),H('f0d95a')
def snh(p):
    q=mir(p); d=ell(p,(0,0,.02),(.30,.20,.36)); d=su(d,ell(p,(0,-.02,.26),(.21,.135,.24)),.10); return su(d,ell(q,(.165,.135,.12),(.095,.085,.10)),.05)
def snc(v,N):
    c=mix(base(v,'5f9e34'),SY,smooth(-.02,-.09,v[:,1])); s=smooth(.05,.03,np.abs(np.abs(v[:,0])-.10-.35*np.maximum(-v[:,2],0)))*smooth(.2,.5,N[:,1])*smooth(.10,-.02,v[:,2]); c=mix(c,H('2f5a1d'),s)
    m=np.abs(v[:,1]+.045-.12*np.abs(v[:,0]));c=mix(c,H('28401a'),smooth(.015,.006,m)*smooth(.12,.22,v[:,2])); return mix(c,H('28401a'),smooth(.026,.014,np.hypot(np.hypot(np.abs(v[:,0])-.06,v[:,1]-.06),v[:,2]-.475)))
def sneye(s):
    D=np.array((.62*s,.25,.72));D/=np.linalg.norm(D)
    def col(v,N):
        a=np.arccos(np.clip(N@D,-1,1)); c=mix(base(v,'ffe04a'),H('e39a12'),smooth(.7,1.0,a)); X=np.cross((0,1,0),D);X/=np.linalg.norm(X); u=N@X; c=mix(c,H('130d08'),smooth(.24,.16,np.abs(u)+0.15*a)*(a<1.1)); D2=D+np.array((.2,.35,0)); D2/=np.linalg.norm(D2); return mix(c,H('ffffff'),smooth(.3,.22,np.arccos(np.clip(N@D2,-1,1))))
    return ball((.185*s,.155,.165),.078,col,.010)
save('SnakeHead',[('Head',(0,0,0),merge([mesh(snh,(-.36,-.28,-.42),(.36,.30,.56),.021,snc),sneye(-1),sneye(1)]))])
def flyb(p): return su(ell(p,(0,0,-.16),(.17,.155,.27)),ell(p,(0,.03,.12),(.165,.16,.16)),.05)
def flyc(v,N):
    c=mix(base(v,'33363f'),H('5d6675'),smooth(.3,.9,N[:,1])*.7); return mix(c,H('20222a'),(np.abs(((v[:,2]*9)%1)-.5)<.16)*(v[:,2]<-.05)*.8)
def flye(s): return ball((.115*s,.07,.27),(.105,.115,.10),lambda v,N:mix(mix(base(v,'d3222a'),H('8f0f1c'),smooth(.2,-.5,N[:,1])),H('ffffff'),smooth(.955,.975,N@(np.array((.25,.75,.61))/np.linalg.norm((.25,.75,.61))))),.028)
def wing(s):
    f=lambda p: ell(p,(.27*s,.15,-.15),(.24,.022,.135)); return mesh(f,(min(.02*s,.54*s),.10,-.32),(max(.02*s,.54*s),  .20,.03),.022,lambda v,N:mix(base(v,'dff1fb'),H('9dc4da'),smooth(.45,.5,np.abs(((np.abs(v[:,0])*9+v[:,2]*5)%1)-.5))*.8))
lg=lambda p: np.minimum.reduce([cap(mir(p),(.10,-.08,z),(.22,-.20,z+dz),.021) for z,dz in((.12,.08),(0,0),(-.1,-.08))])
save('Fly',[('Body',(0,0,0),merge([mesh(flyb,(-.24,-.24,-.48),(.24,.26,.34),.040,flyc),flye(-1),flye(1),mesh(lg,(-.27,-.24,-.22),(.27,-.03,.24),.019,lambda v,N:base(v,'20222a'))])),('WingR',(.06,.13,-.05),wing(1)),('WingL',(-.06,.13,-.05),wing(-1))])
