# Trees, rocks, bushes, mushrooms, reeds, lily pads and leaf piles.
# "masked" parts (leaves, moss, petals of grass) are the ones Autumn turns orange and Winter turns
# white: see Biome.cs. Trees are kept light (about 3,000 points) because there are lots of them.
from clay import *
def leafnoise(p,s,k): return noise(p,s,k)*.6+noise(p,s*2.1,k+3)*.4
def blobs(p,B,k):
    d=None
    for c,r in B:
        e=ell(p,c,r); d=e if d is None else su(d,e,k)
    return d
def trunkc(v,N,a='8b5e3a',b='5c3a20',l='b98a58',f=9):
    an=np.arctan2(v[:,2],v[:,0]); g=np.sin(an*f+2.5*noise(v*np.array((.4,1.2,.4)),2,3)); c=mix(base(v,a),H(b),smooth(.1,-.8,g)*.8); return mix(c,H(l),smooth(.5,1,g)*.5)
def leafc(v,N,dark,mid,light,s=2.6,sd=0,y0=0,y1=1):
    n=leafnoise(v,s,sd); h=smooth(y0,y1,v[:,1]); u=puffs(v,s*.72,sd); c=mix(base(v,dark),H(mid),smooth(.22,.62,u*.55+n*.15+h*.30+.20*N[:,1])); return mix(c,H(light),smooth(.56,.86,u*.42+n*.12+h*.26+.36*N[:,1])*.95)
def roots(p,r0,h,n,spread,seed=0):
    d=cap(p,(0,-.05,0),(0,h,0),r0,r0*.62)
    for i in range(n):
        a=i*2*np.pi/n+seed; d=su(d,cap(p,(np.cos(a)*r0*.5,.34*h**.5*.6,np.sin(a)*r0*.5),(np.cos(a)*spread,-.04,np.sin(a)*spread),r0*.48,r0*.16),r0*.5)
    return d
def two(name,trunk,tb,tr,tcol,leaf,lb,lr,lcol):
    MASKS[name]=lambda v,c: MASKS['_'](v,c)
    a=mesh(trunk,*tb,tr,tcol); b=mesh(leaf,*lb,lr,lcol); m=merge([a,b]); n=len(a[0]); MASKS['_']=lambda v,c:(np.arange(len(v))>=n)*1.; save(name,[('Tree',(0,0,0),m)])
G3=('3f7a26','6aa934','a9d451')

# ---- round, puffy trees (three shapes)
def puffy(name,B,h,lo,hi,sd,cols=G3,y=(1.4,4.2),lean=(0,0),amp=.20):
    tr=lambda p: su(roots(p,.24,h,5,.62,sd),cap(p,(0,h*.75,0),(.55,h*1.18,.15),.13,.08),.12)
    lf=lambda p: blobs(p,B,  .26)-amp*2.1*(puffs(p,1.73,sd)-.42)
    two(name,tr,((-.85,-.08,-.85),(.95,h*1.3,.85)),.085,trunkc,lf,(lo,hi),.135,lambda v,N:leafc(v,N,*cols,2.4,sd,*y))
puffy('Tree1',[((0,2.75,0),(1.25,1.0,1.2)),((.75,2.35,.35),(.8,.65,.75)),((-.8,2.45,-.2),(.8,.7,.8)),((.1,3.55,-.1),(.85,.7,.8)),((-.2,2.3,.8),(.7,.55,.6)),((.2,2.4,-.85),(.7,.55,.6))],1.9,(-1.9,1.35,-1.8),(1.9,4.6,1.8),1)
puffy('Tree2',[((0,2.5,0),(1.05,.8,1.0)),((.15,3.35,.05),(.95,.8,.9)),((-.1,4.15,0),(.68,.65,.65)),((.75,2.85,-.2),(.55,.5,.55)),((-.75,3.0,.25),(.55,.5,.55))],1.8,(-1.6,1.4,-1.4),(1.6,5.1,1.4),2,('35702a','5a9f38','9ccc55'),(1.6,4.8))
puffy('Tree3',[((-.55,2.6,.1),(.95,.75,.9)),((.75,3.05,-.15),(1.0,.78,.95)),((.05,3.65,.1),(.75,.6,.7)),((.2,2.35,.65),(.65,.5,.6))],2.0,(-1.9,1.5,-1.5),(2.1,4.6,1.6),5,('4d8426','7fb636','bfdc5c'),(1.6,4.2))

# ---- pines: layered skirts with scalloped hems
def pine(name,T,h,cols,sd):
    def lf(p):
        r=np.hypot(p[...,0],p[...,2]); a=np.arctan2(p[...,2],p[...,0]); d=None
        for i,(y0,y1,R) in enumerate(T):
            hem=y0+.13*np.abs(np.sin(a*4+i*1.3+sd))-.10*(r/R); t=np.clip((p[...,1]-y0)/(y1-y0),0,1); e=np.maximum((r-R*(1-t)**.85-.05)*.72,(hem-p[...,1])*.8); e=np.maximum(e,p[...,1]-y1-.03); d=e if d is None else np.minimum(d,e)
        return d-.07*(noise(p,4.5,sd)-.5)
    def col(v,N):
        r=np.hypot(v[:,0],v[:,2]); c=leafc(v,N,*cols,3.2,sd,.5,h); return mix(c,H(cols[2]),smooth(.0,-.5,N[:,1])*0+smooth(.6,.95,noise(v,5,7))*.25)
    R=T[0][2]+.25; two(name,lambda p:roots(p,.20,1.3,5,.48,sd),((-.6,-.08,-.6),(.6,1.5,.6)),.085,lambda v,N:trunkc(v,N,'7d5232','4e301b','a87c50'),lf,((-R,T[0][0]-.25,-R),(R,h+.12,R)),(.12,.105,.12),col)
pine('Pine1',[(.75,2.3,1.35),(1.55,3.1,1.10),(2.35,3.9,.85),(3.15,4.8,.60)],4.8,('1f5a3a','347d4a','6cb060'),0)
pine('Pine2',[(.65,2.0,1.15),(1.35,2.75,.90),(2.05,3.6,.66)],3.6,('26633a','418a47','82bf62'),2)

# ---- swamp trees: crooked, with a drooping curtain of willow leaves
def willow(name,pts,B,sd):
    def tr(p):
        d=roots(p,.27,.7,6,.85,sd)
        for i in range(len(pts)-1): d=su(d,cap(p,pts[i],pts[i+1],.23-.04*i,.19-.04*i),.12)
        return d
    def lf(p):
        r=np.hypot(p[...,0],p[...,2]); a=np.arctan2(p[...,2],p[...,0]); q=p.copy(); drop=.5+.5*np.sin(a*9+sd+2*noise(p*np.array((1,.15,1)),1.5,sd)); d=blobs(p,B,.25)
        c=B[0][0]; rr=np.hypot(p[...,0]-c[0],p[...,2]-c[2]); shell=np.maximum(np.abs(rr-1.22)-.13-.05*drop,np.maximum(p[...,1]-c[1]-.05,(c[1]-1.05-.75*drop)-p[...,1])); return su(d,shell*.8,.16)-.13*(leafnoise(p*np.array((1,.45,1)),3.0,sd)-.42)
    c=B[0][0]
    two(name,tr,((-1.05,-.08,-1.05),(1.05,3.0,1.05)),.09,lambda v,N:mix(trunkc(v,N,'6b5a42','43382a','8f8060'),H('6f9a3a'),smooth(.55,.7,noise(v,2.3,4))*smooth(1.6,.4,v[:,1])*.8),lf,((c[0]-1.75,c[1]-2.0,c[2]-1.75),(c[0]+1.75,c[1]+1.25,c[2]+1.75)),(.125,.125,.125),lambda v,N:mix(leafc(v*np.array((1,.5,1)),N,'3c5c26','668c38','a3b85a',3.0,sd,.5,2.0),H('2f4a22'),np.maximum(smooth(2.2,1.0,v[:,1])*.30,smooth(.1,.9,np.sin(np.arctan2(v[:,2]-c[2],v[:,0]-c[0])*23+3*noise(v*np.array((1,.2,1)),1.5,sd)))*smooth(c[1]+.15,c[1]-.25,v[:,1])*.75)))
willow('Swamp1',[(0,.5,0),(.25,1.2,.1),(.05,1.9,-.1),(.15,2.6,0)],[((.15,2.75,0),(1.25,.62,1.2)),((.5,3.1,.2),(.75,.5,.7))],1)
willow('Swamp2',[(0,.5,0),(-.30,1.1,0),(-.15,1.8,.2),(-.35,2.4,.15)],[((-.3,2.6,.1),(1.3,.60,1.2)),((-.7,2.9,-.1),(.7,.48,.7))],4)

# ---- night trees: bare and twisty, with a sleepy face in the bark
def bare(name,limbs,sd,face=True):
    def f(p):
        d=roots(p,.30,.9,6,.80,sd)
        for a,b,r0,r1 in limbs: d=su(d,cap(p,a,b,r0,r1),.09)
        if face:
            q=mir(p); d=ss(d,ell(q,(.115,1.12,.30),(.060,.085,.13)),.03); d=ss(d,ell(p,(0,.84,.33),(.085,.120,.13)),.03)
        return d
    def c(v,N):
        x=trunkc(v,N,'6d5a6e','43364a','9a86a0',7); 
        if face:
            q=np.abs(v[:,0]); hole=np.minimum(np.hypot((q-.115)/.075,(v[:,1]-1.12)/.10),np.hypot(v[:,0]/.10,(v[:,1]-.84)/.135)); x=mix(x,H('1c1424'),smooth(1.0,.8,hole)*(v[:,2]>.05)*.95)
        return mix(x,H('7f9a6a'),smooth(.60,.72,noise(v,2.5,8))*smooth(.2,.7,N[:,1])*.7)
    P=np.array([q for l in limbs for q in l[:2]]); lo=np.minimum(P.min(0)-.25,(-1,-.08,-1)); hi=np.maximum(P.max(0)+.25,(1,1,1)); m=mesh(f,lo,hi,.066,c); save(name,[('Tree',(0,0,0),m)])
bare('Night1',[((0,.6,0),(.05,1.7,0),.27,.20),((.05,1.7,0),(.75,2.4,.15),.15,.09),((.75,2.4,.15),(.95,3.1,.05),.09,.045),((.75,2.4,.15),(1.35,2.55,.35),.075,.035),((.05,1.7,0),(-.45,2.6,-.1),.16,.10),((-.45,2.6,-.1),(-.35,3.5,.1),.10,.04),((-.45,2.6,-.1),(-1.15,3.0,-.25),.085,.04),((-1.15,3.0,-.25),(-1.25,3.5,-.15),.045,.03)],0)
bare('Night2',[((0,.6,0),(-.1,1.6,0),.27,.19),((-.1,1.6,0),(-.75,2.1,.1),.14,.09),((-.75,2.1,.1),(-1.2,2.75,.2),.085,.04),((-.1,1.6,0),(.35,2.5,-.1),.16,.10),((.35,2.5,-.1),(.95,2.85,-.2),.085,.045),((.95,2.85,-.2),(1.05,3.35,-.1),.05,.03),((.35,2.5,-.1),(.15,3.3,.05),.09,.04)],3)

# ---- mossy rocks (the moss is masked: it turns to snow in Winter)
def rock(name,B,sd,planes):
    def f(p):
        d=blobs(p,B,.10)
        for n,o in planes: n=np.array(n,float); n/=np.linalg.norm(n); d=np.maximum(d,p@n-o)
        w=puffs(p*np.array((1,1.5,1)),1.5,sd); return np.maximum(d-.075*(w-.45)-.02*(noise(p,6,sd+2)-.5),-p[...,1]-.05)     # chunky, as if chipped by hand
    moss=lambda v,N: smooth(.36,.52,N[:,1]*.62+.62*(noise(v,2.4,sd+5)-.30)+.10*smooth(.3,1.0,v[:,1]))
    st={}
    def c(v,N):
        q=v*np.array((1,1.5,1)); u=puffs(q,1.5,sd); x=mix(base(v,'7f8492'),H('585d6e'),smooth(.55,.15,u)*.85+smooth(.1,-.6,N[:,1])*.35); x=mix(x,H('a9adb6'),smooth(.62,.85,u)*.65); x=mix(x,H('8d7f74'),smooth(.58,.72,noise(v,1.6,sd+4))*.55); x=mix(x,H('3f4352'),smooth(.030,.010,np.abs(noise(v*np.array((1,.7,1)),2.6,sd+9)-.5))*.6)
        lich=smooth(.70,.76,noise(v,5.5,sd+12)); x=mix(x,H('b8bd8a'),lich*.55); m=moss(v,N); st['m']=m; return mix(x,mix(base(v,'53852a'),H('9cc644'),smooth(.3,.75,noise(v,5,sd)*.6+.4*noise(v,12,sd+1))),m)
    P=np.array([[b[0][i]+s*b[1][i] for i in range(3)] for b in B for s in(-1,1)]); m=mesh(f,np.minimum(P.min(0)-.14,(9,-.06,9)),P.max(0)+.16,.058,c); MASKS[name]=lambda v,c_: st['m']; save(name,[('Rock',(0,0,0),m)])
rock('Rock1',[((0,.45,0),(.95,.70,.75)),((.65,.25,.3),(.55,.45,.5)),((-.7,.2,-.1),(.5,.4,.5))],1,[((.3,1,.2),.92),((1,.35,.2),1.02),((-.8,.5,.6),.80),((0,.2,1),.72)])
rock('Rock2',[((0,.65,0),(.70,.95,.62)),((.5,.25,.2),(.5,.45,.45))],2,[((-.25,1,.1),1.30),((1,.4,0),.78),((-1,.3,.2),.62),((.2,.25,1),.60),((0,.2,-1),.52)])
rock('Rock3',[((0,.30,0),(1.0,.48,.85)),((-.35,.45,.1),(.55,.45,.5))],3,[((.1,1,0),.66),((1,.5,.3),.92),((-.6,.4,.8),.86)])

# ---- bushes, toadstools, reeds
def bush(name,fl):
    B=[((0,.38,0),(.55,.44,.52)),((.45,.28,.15),(.38,.32,.38)),((-.42,.30,-.05),(.40,.34,.38)),((.05,.30,.42),(.38,.30,.32)),((0,.28,-.40),(.38,.30,.32))]
    f=lambda p: np.maximum(blobs(p,B,.10)-.17*(puffs(p,3.6,3)-.42),-p[...,1]-.04)
    a=mesh(f,(-1.0,-.05,-.9),(1.0,1.0,.95),.066,lambda v,N:leafc(v,N,'3c7428','66a236','a4cf52',5,3,0,.9)); ms=[a]
    if fl:
        rng=np.random.default_rng(4)
        for i in range(13):
            th=rng.uniform(0,2*np.pi); ph=rng.uniform(.25,1.2); D=np.array((np.cos(th)*np.sin(ph),np.cos(ph),np.sin(th)*np.sin(ph))); lo,hi=0,1.4
            for _ in range(18):
                m=(lo+hi)/2; 
                if f((np.array((0,.2,0))+D*m)[None])[0]<0: lo=m
                else: hi=m
            c=np.array((0,.2,0))+D*(lo+.02); pc='ffd84a' if i%3==0 else 'ff8fb0' if i%3==1 else 'fff4e6'; pet=lambda p,c=c:su(ell(p,c,(.085,.085,.085)),ell(p,c+D*.05,(.03,.03,.03)),.01); ms.append(mesh(pet,c-.12,c+.12,.042,lambda v,N,c=c,pc=pc:mix(base(v,pc),H('f2a93a'),smooth(.6,.85,N@D))))
    n=len(a[0]); MASKS[name]=lambda v,c:(np.arange(len(v))<n)*1.; save(name,[('Bush',(0,0,0),merge(ms))])
bush('Bush',0); bush('BushFlowers',1)
def shroom(name,capcol,dark,spot,gill,stem):
    def c1(p):
        r=np.hypot(p[...,0],p[...,2]); d=ell(p,(0,.60,0),(.56,.42,.56)); d=ss(d,ell(p,(0,.46,0),(.50,.20,.50)),.05); return np.maximum(d,.50-p[...,1]-.02)
    S=[(0,.0),(1.0,.55),(2.05,.62),(3.2,.50),(4.3,.60),(5.4,.52),(.5,1.05),(1.7,1.12),(2.8,1.02),(3.8,1.1),(4.9,1.05),(5.9,1.12)]
    def cc(v,N):
        c=mix(base(v,capcol),H(dark),smooth(.75,.52,v[:,1])*.7); q=(v-np.array((0,.60,0)))/np.array((.56,.42,.56)); q/=np.maximum(L(q)[:,None],1e-9)
        for a,t in S: D=np.array((np.cos(a)*np.sin(t),np.cos(t),np.sin(a)*np.sin(t))); c=mix(c,H(spot),smooth(.974,.990,q@D))
        un=smooth(-.1,-.4,N[:,1]); an=np.arctan2(v[:,2],v[:,0]); return mix(c,mix(base(v,gill),H('c9a87a'),smooth(.2,.9,np.sin(an*26))*.6),un)
    st=lambda p: su(cap(p,(0,.0,0),(0,.52,0),.17,.125),np.maximum(np.abs(np.hypot(p[...,0],p[...,2])-.16)-.045,np.abs(p[...,1]-.38)-.03),.04)
    save(name,[('Mushroom',(0,0,0),merge([mesh(st,(-.28,-.04,-.28),(.28,.62,.28),.032,lambda v,N:mix(base(v,stem),H('cdb48c'),smooth(.45,.8,noise(v*np.array((3,.6,3)),4,2))*.6)),mesh(c1,(-.62,.42,-.62),(.62,1.08,.62),.030,cc)]))])
shroom('Toadstool','e23b2e','a81d1f','fff6e4','f6e3c0','f7ead0'); shroom('NightShroom','3fc6d8','2a78b8','d9fbff','a5ecf0','cfe6ee')
def reeds():
    rng=np.random.default_rng(7); ms=[]; 
    for i in range(16):
        a=rng.uniform(0,2*np.pi); r=rng.uniform(.02,.34); h=rng.uniform(.95,1.55); b=np.array((np.cos(a)*r,0,np.sin(a)*r)); o=np.array((np.cos(a),0,np.sin(a)))*rng.uniform(.10,.42); t=np.linspace(0,1,6); pts=[b+np.array((0,h*x,0))+o*x**2.2 for x in t]; g=rng.uniform(0,1)
        ms.append(tube(pts,[.034*(1-x)**.7+.003 for x in t],lambda x,g=g:H('3f6d28')*(1-x)+(H('9cc048') if g>.35 else H('c9c25a'))*x,4,.35))
    n=sum(len(m[0]) for m in ms)
    for i in range(4):
        a=i*1.6+.4; r=.16; h=1.45+.16*(i%3); b=np.array((np.cos(a)*r,0,np.sin(a)*r)); top=b+np.array((np.cos(a)*.10,h,np.sin(a)*.10)); ms.append(tube([b,(b+top)/2+.01,top],[.016,.014,.012],lambda x:H('6f8f3a'),4)); d=(top-b)/np.linalg.norm(top-b)
        ms.append(tube([top-d*.02,top,top+d*.14,top+d*.28,top+d*.30],[.012,.042,.050,.042,.010],lambda x:H('7a4524')*(1-.25*x),7)); ms.append(tube([top+d*.29,top+d*.44],[.009,.003],lambda x:H('c9a45a'),4))
    MASKS['Reeds']=lambda v,c:(np.arange(len(v))<n)*1.; save('Reeds',[('Reeds',(0,0,0),merge(ms))])
reeds()

# ---- lily pads, a pink lily, and a pile of leaves
def pad(p):
    r=np.hypot(p[...,0],p[...,2]); a=np.arctan2(p[...,0],p[...,2]); y=p[...,1]-.07*smooth(.62,1.0,r)-.012*np.sin(a*7)*smooth(.5,1,r); d=np.maximum(r-(.98+.018*np.sin(a*9)),np.abs(y)-.030); wedge=np.maximum(np.abs(a)-.20*smooth(1.1,.0,r*.6),0*r); cut=(.20-np.abs(a))*r; return ss(d,-cut+0.0,.03)*.8
def padc(v,N):
    r=np.hypot(v[:,0],v[:,2]); a=np.arctan2(v[:,0],v[:,2]); c=mix(base(v,'4f9a34'),H('7cc048'),smooth(.25,.95,r)*.75); ve=smooth(.045,.012,np.abs(((a/(2*np.pi)*13+.5)%1)-.5)*r*.9)*smooth(.08,.2,r); c=mix(c,H('a9d968'),ve*.8); c=mix(c,H('3a7a2c'),smooth(.45,.75,noise(v,4,2))*.35); c=mix(c,H('c98a4a'),smooth(.95,.99,r)*.45); return mix(c,H('8a3f55'),smooth(.0,-.5,N[:,1])*.8)
save('LilyPad',[('Pad',(0,0,0),mesh(pad,(-1.05,-.08,-1.05),(1.05,.17,1.05),(.033,.018,.033),padc))])
def lily():
    ms=[]
    for ring,(n,tilt,l,w,cc) in enumerate(((9,.30,.40,.105,('ee6f9d','ffc4d6')),(8,.72,.35,.098,('f48fb2','ffdbe6')),(6,1.12,.28,.085,('f9b0c8','fff1f4')))):
        for i in range(n):
            a=i*2*np.pi/n+ring*.36; o=np.array((np.cos(a),0,np.sin(a))); D=o*np.cos(tilt)+np.array((0,np.sin(tilt),0)); U=-o*np.sin(tilt)+np.array((0,np.cos(tilt),0)); ms.append(petal(np.array((0,.02+.02*ring,0))+o*.05,D,U,l,w,lambda t,cc=cc:H(cc[0])*(1-t**.7)+H(cc[1])*t**.7,.14,.28))
    ms.append(ball((0,.13,0),(.075,.075,.075),lambda v,N:mix(base(v,'ffd23f'),H('f09a1e'),smooth(.5,.8,noise(v,30,1))),.024)); save('Lily',[('Lily',(0,0,0),merge(ms))])
lily()
def leafpile():
    B=[((0,.08,0),(.80,.38,.76)),((.42,.06,.28),(.46,.27,.44)),((-.42,.05,-.24),(.48,.27,.46))]; f=lambda p:np.maximum(blobs(p,B,.15)-.08*(noise(p,4,1)-.5),-p[...,1]-.03); C=['f2852a','d9481f','f7b733','b8502a','eda12f','e2662a']
    ms=[mesh(f,(-1.0,-.05,-.95),(1.0,.62,.95),.085,lambda v,N:mix(base(v,'b8551f'),H('e08a2c'),noise(v,5,3)))]; rng=np.random.default_rng(3)
    for i in range(190):
        a=rng.uniform(0,6.28); r=np.sqrt(rng.uniform(.0,1.25)) if i<80 else rng.uniform(.62,.98); P=np.array((np.cos(a)*r,0,np.sin(a)*r)); lo,hi=0.,1.
        if f(P[None])[0]<0:
            for _ in range(14):
                m=(lo+hi)/2
                if f((P+np.array((0,m,0)))[None])[0]<0: lo=m
                else: hi=m
        P[1]=lo+.012; e=.03; N=np.array([f((P+np.eye(3)[k]*e)[None])[0]-f((P-np.eye(3)[k]*e)[None])[0] for k in range(3)]); N=N/np.linalg.norm(N) if lo>0 else np.array((0,1.,0)); N=N+rng.normal(0,.22,3); t=rng.uniform(0,6.28); X=np.array((np.cos(t),0,np.sin(t))); l=rng.uniform(.20,.32); k=H(C[rng.integers(6)]); ms.append(petal(P-X*l*.5,X,N,l,l*.30,lambda q,k=k:k*(1.08-.30*q),.10,rng.uniform(-.1,.35)))
    save('LeafPile',[('Leaves',(0,0,0),merge(ms))])
leafpile()
