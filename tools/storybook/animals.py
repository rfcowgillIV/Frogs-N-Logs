# The eagle, the Great Owl, Marmalade the cat, Shadow the wolf and the fox.
# The four-legged ones use the same part names and pivots as Biscuit, so they trot the same way
# (StorybookDog.cs); the two birds share theirs too (StoryBird.cs). Run: python3 animals.py
from clay import *

def gaze(pos,r,D,iris,rim,pupil=.60,slit=False,white=None,hl=.30,res=.0085,flat=None):
    D=np.array(D,float); D/=np.linalg.norm(D); X=np.cross((0,1,0),D); X/=np.linalg.norm(X)
    def col(v,N):
        a=np.arccos(np.clip(N@D,-1,1)); c=mix(base(v,white or rim),H(rim),smooth(1.30,1.20,a)); c=mix(c,H(iris),smooth(1.08,1.0,a))
        if slit: c=mix(c,H('130d08'),smooth(.30,.22,np.abs(N@X)+.22*a)*(a<1.0))
        else: c=mix(c,H('130d08'),smooth(pupil+.05,pupil-.03,a))
        D2=D+np.array((.20,.36,0)); D2/=np.linalg.norm(D2); c=mix(c,H('ffffff'),smooth(hl,hl-.07,np.arccos(np.clip(N@D2,-1,1))))
        D3=D+np.array((-.16,-.26,0)); D3/=np.linalg.norm(D3); return mix(c,H('ffffff'),smooth(hl*.5,hl*.5-.05,np.arccos(np.clip(N@D3,-1,1)))*.8)
    return ball(pos,flat or (r,r,r),col,res)

# ================================================================ birds
def along(p,a,b):
    a=np.array(a,float);b=np.array(b,float);ba=b-a; h=((p-a)@ba)/(ba@ba); q=p-a-np.clip(h,0,1)[...,None]*ba; return h,L(q)
def scallop(v,sx,sz,off=0.):   # overlapping feathers, like roof tiles
    u=v[:,0]*sx; w=v[:,2]*sz+off; r=np.floor(w); fu=((u+.5*(r%2))%1)-.5; fw=w-r; return smooth(.10,.0,np.abs(np.hypot(fu,(fw-.62)*.9)-.46))*(fw<.62)
YW=.52; FL=3.4                      # wings: height, and how many times flatter than round
def squash(p,y=YW): return np.stack([p[...,0],(p[...,1]-y)*FL,p[...,2]],-1)
def fan(feathers,bone,k):
    def f(p,y=YW):
        q=squash(p,y); d=None
        for a,b,ra,rb in feathers:
            e=cap(q,(a[0],0,a[1]),(b[0],0,b[1]),ra,rb); d=e if d is None else su(d,e,k)
        for a,b,ra,rb in bone: d=su(d,cap(q,(a[0],0,a[1]),(b[0],0,b[1]),ra,rb),.05)
        return d*.55
    return f
def fancol(feathers,cols,edge):
    base_,mid,tip,line=cols
    def col(v,N):
        q=v.copy(); q[:,1]=0; best=np.full(len(v),9.); H_=np.zeros(len(v)); S=np.zeros(len(v)); I=np.zeros(len(v))
        for i,(a,b,ra,rb) in enumerate(feathers):
            h,d=along(q,(a[0],0,a[1]),(b[0],0,b[1])); r=ra+(rb-ra)*np.clip(h,0,1); s=d/r; m=s<best; best=np.where(m,s,best); H_=np.where(m,h,H_); I=np.where(m,i,I)
        c=mix(mix(base(v,base_),H(mid),smooth(.18,.36,H_)),H(tip),smooth(edge-.06,edge+.06,H_)); c=mix(c,H(line),smooth(.62,.92,best)*smooth(.2,.4,H_)*.75)
        return mix(c,H(line),scallop(v,9,9)*smooth(.42,.25,H_)*.55)
    return col
def bird(name,body,tailf,tailc,inner,ibone,outer,obone,wc,edge,elbow,k=.035):
    side=lambda s:(lambda p:p*np.array((s,1,1)))
    parts=[('Body',(0,.45,0),body),('Tail',(0,.47,-.46),mesh(lambda p:fan(tailf,[],k)(p,.47),(-.52,.36,-1.22),(.52,.58,-.34),(.024,.0125,.024),fancol(tailf,tailc[:4],tailc[4])))]
    ix=max(max(a[0],b[0]) for a,b,_,_ in inner)+.14; ox0=min(min(a[0],b[0]) for a,b,_,_ in outer)-.14; ox1=max(max(a[0],b[0]) for a,b,_,_ in outer)+.12
    for n,s in(('R',1),('L',-1)):
        m=side(s); X=lambda a,b:(min(a*s,b*s),max(a*s,b*s)); fi,fo=fan(inner,ibone,k),fan(outer,obone,k); ci,co=fancol(inner,wc,edge),fancol(outer,wc,edge)
        x=X(.0,ix); parts.append(('Wing'+n,(.17*s,YW,.05),mesh(lambda p,f=fi:f(m(p)),(x[0],YW-.10,-.74),(x[1],YW+.10,.36),(.025,.0125,.025),lambda v,N,c=ci:c(m(v),N))))
        x=X(ox0,ox1); parts.append(('Tip'+n,(elbow*s,YW,.10),mesh(lambda p,f=fo:f(m(p)),(x[0],YW-.10,-.86),(x[1],YW+.10,.36),(.025,.0125,.025),lambda v,N,c=co:c(m(v),N))))
    save(name,parts)

# ---- the eagle
def eag(p):
    q=mir(p); d=ell(p,(0,.45,-.04),(.265,.245,.50)); d=su(d,ell(p,(0,.47,.22),(.255,.25,.28)),.12); d=su(d,ell(p,(0,.60,.50),(.215,.205,.225)),.10)
    d=su(d,cap(q,(.03,.725,.665),(.17,.76,.585),.045,.040),.03)                 # stern brows
    d=su(d,ell(p,(0,.76,.36),(.10,.07,.14)),.08)                                 # ruffled crown
    return su(d,cap(q,(.115,.32,.02),(.125,.19,.02),.10,.065),.06)               # feathery legs
def eagc(v,N):
    top=scallop(v,8,7); c=mix(base(v,'8a5a30'),H('5f3a1c'),top*.75); c=mix(c,H('b98550'),smooth(.42,.25,v[:,1])*.45+smooth(-.2,-.8,N[:,1])*.2)
    z=v[:,2]+.10*(v[:,1]-.5)+.035*np.sin(np.arctan2(v[:,0],v[:,1]-.5)*9); return mix(mix(c,H('fffaf0'),smooth(.30,.335,z)),H('d9dfe8'),smooth(.335,.40,z)*smooth(.35,.75,noise(v*np.array((1,1,.4)),17,3))*.45)
beak=lambda p: su(su(cap(p,(0,.60,.66),(0,.60,.80),.105,.080),cap(p,(0,.60,.80),(0,.545,.93),.078,.045),.03),cap(p,(0,.545,.93),(0,.45,.945),.042,.012),.03)
def beakc(v,N):
    c=mix(base(v,'f9b62d'),H('d98412'),smooth(.2,-.7,N[:,1])*.7); c=mix(c,H('7a4408'),smooth(.013,.005,np.abs(v[:,1]-.545-.10*(.9-v[:,2])))*(v[:,2]<.90)); return mix(c,H('6b3a08'),smooth(.02,.010,np.hypot(np.hypot(np.abs(v[:,0])-.045,v[:,1]-.635),v[:,2]-.79)))
def feet(p):
    q=mir(p); d=None
    for a in(-.6,0,.6):
        e=np.array((.13+np.sin(a)*.10,.075,.04+np.cos(a)*.13)); t=su(cap(q,(.13,.12,.03),e,.036,.028),cap(q,e,e+np.array((np.sin(a)*.03,-.035,np.cos(a)*.05)),.026,.006),.015); d=t if d is None else np.minimum(d,t)
    return np.minimum(d,cap(q,(.13,.12,.03),(.13,.07,-.07),.034,.012))
def feetc(v,N): 
    q=np.abs(v[:,0]); tip=np.hypot(q-.13,v[:,2]-.04); return mix(base(v,'f4a922'),H('3a2414'),smooth(.150,.172,tip))
body=merge([mesh(eag,(-.36,.08,-.60),(.36,.90,.78),.0215,eagc),mesh(beak,(-.13,.42,.54),(.13,.72,.98),.0125,beakc),mesh(feet,(-.28,.01,-.13),(.28,.20,.26),.0125,feetc),
 gaze((-.145,.665,.625),.062,(-.52,.10,.85),'ffd21f','2a1a0c',.50),gaze((.145,.665,.625),.062,(.52,.10,.85),'ffd21f','2a1a0c',.50)])
F=lambda x0,z0,x1,z1,r0,r1:((x0,z0),(x1,z1),r0,r1)
tail=[F(.05*i,-.40,.165*i,-1.02+.028*abs(i)**1.6,.060,.082) for i in(-2,-1,0,1,2)]
inner=[F(.20+.105*i,.14,.215+.118*i,-.40-.05*np.sin(i*.9),.085,.066) for i in range(7)]
outer=[F(.84+.055*i,.12-.004*i,.87+.80*np.sin(.10+i*.225)*(.62+.08*i),.06-.62*np.cos(.10+i*.225)*(.74+.045*i),.078,.046) for i in range(7)]
bird('Eagle',body,tail,('fffaf0','fffaf0','ffffff','b9c2d0',.9),inner,[((.10,.06),(.86,.15),.115,.105)],outer,[((.84,.15),(1.20,.10),.105,.050)],('9a6838','7a4b27','42291a','3a2314'),.74,.84)

# ---- the Great Owl: a snowy owl with slate wings, so it stands out against the snow
def owl(p):
    q=mir(p); d=ell(p,(0,.46,-.06),(.32,.31,.50)); d=su(d,ell(p,(0,.60,.40),(.385,.335,.30)),.14)
    d=su(d,cap(q,(.20,.84,.42),(.285,1.01,.40),.085,.020),.06)                   # ear tufts
    disc=ell(q,(.150,.60,.625),(.190,.215,.090)); d=su(d,disc,.035)              # face
    return su(d,cap(q,(.14,.30,.02),(.15,.18,.02),.11,.07),.06)
def owlc(v,N):
    q=np.abs(v[:,0]); sp=scallop(v,7.5,6.5); c=mix(base(v,'eef2fa'),H('5c6f92'),sp*.85*smooth(.0,.35,N[:,1])); c=mix(c,H('ffffff'),smooth(.0,-.5,N[:,1])*.6)
    r=np.hypot((q-.150)/.190,(v[:,1]-.60)/.215); f=smooth(.52,.60,v[:,2]); c=mix(c,H('fffdf6'),f*smooth(1.0,.9,r)); c=mix(c,H('ffd9a8'),f*smooth(.95,.62,r)*.55); c=mix(c,H('4a5c80'),f*smooth(.10,.03,np.abs(r-1.0))*.9)
    return mix(c,H('5c6f92'),smooth(.90,.97,v[:,1])*.9)
obeak=lambda p: su(ell(p,(0,.575,.715),(.050,.070,.055)),cap(p,(0,.565,.735),(0,.475,.745),.042,.010),.03)
ob=merge([mesh(owl,(-.46,.07,-.62),(.46,1.09,.78),.0235,owlc),mesh(obeak,(-.09,.43,.63),(.09,.69,.82),.0115,lambda v,N:mix(base(v,'f2a62a'),H('b56a12'),smooth(.1,-.7,N[:,1])*.7)),mesh(feet,(-.28,.01,-.13),(.28,.20,.26),.0125,feetc),
 gaze((-.150,.625,.645),.105,(-.16,.05,.98),'ffc21a','3a2a10',.58,res=.0095),gaze((.150,.625,.645),.105,(.16,.05,.98),'ffc21a','3a2a10',.58,res=.0095)])
tail=[F(.055*i,-.40,.15*i,-.92+.03*abs(i)**1.6,.068,.095) for i in(-2,-1,0,1,2)]
inner=[F(.20+.105*i,.16,.21+.115*i,-.46-.05*np.sin(i*.8),.095,.078) for i in range(7)]
outer=[F(.84+.05*i,.14,.86+.70*np.sin(.12+i*.215)*(.66+.06*i),.08-.62*np.cos(.12+i*.215)*(.82+.03*i),.088,.066) for i in range(7)]
bird('Owl',ob,tail,('eef2fa','9fb0cf','eef2fa','4a5c80',.72),inner,[((.10,.08),(.86,.17),.125,.115)],outer,[((.84,.17),(1.18,.12),.115,.06)],('dfe6f4','7d90b6','4c5f86','3f5074'),.70,.84,.05)

# ================================================================ four legs
LX=.125
def pointy(x,y,z,h,w,lean):   # an upright ear, hollow at the front
    def f(p):
        a=(x,y,z); b=(x+lean,y+h,z-.02); q=p.copy(); q[...,2]=z+(p[...,2]-z)*1.7; d=cap(q,a,b,w,.014)*.8; return ss(d,ell(p,(x+lean*.42,y+h*.36,z+.062),(w*.52,h*.52,.040)),.02)
    return f
def pcol(out,inn,tip,x,y,z,h):
    return lambda v,N: mix(mix(base(v,out),H(tip),smooth(y+h*.55,y+h*.80,v[:,1])),H(inn),smooth(.25,.55,N[:,2])*smooth(y+h*.80,y+h*.62,v[:,1])*smooth(y-.06,y+.01,v[:,1]))
def tailpath(pts,r):
    def f(p):
        d=None
        for i in range(len(pts)-1):
            e=cap(p,pts[i],pts[i+1],r[i],r[i+1]); d=e if d is None else su(d,e,.05)
        return d
    return f
def quad(name,body,bcol,head,hcol,extras,ear,tailp,tailr,tcol,legr,lcol,furb=.03,furh=.022,furt=.03,hb=1.36,tb=None,neck=(.34,.18,-.70,1.02,.60)):
    parts=[('Body',(0,.5,0),mesh(fur(body,furb),(-neck[0],neck[1],neck[2]),(neck[0],neck[3],neck[4]),.021,bcol)),('Head',(0,.80,.34),merge([mesh(fur(head,furh),(-.36,.62,.12),(.36,hb,1.02),.0165,hcol)]+extras))]
    ex,ey,ez,eh,ew,el,ec=ear; f=pointy(ex,ey,ez,eh,ew,el); cc=pcol(*ec,ex,ey,ez,eh); lo,hi=(ex-ew-.05,ey-ew-.03,ez-.12),(ex+el+ew+.05,ey+eh+.04,ez+.14)
    parts+= [('EarR',(ex,ey-.02,ez),mesh(f,lo,hi,.0135,cc)),('EarL',(-ex,ey-.02,ez),mesh(flip(f),(-hi[0],lo[1],lo[2]),(-lo[0],hi[1],hi[2]),.0135,cc))]
    P=np.array(tailp); m=max(tailr)+.06; parts.append(('Tail',tuple(tailp[0]),mesh(fur(tailpath(tailp,tailr),furt),P.min(0)-m,P.max(0)+m,.0185,tcol)))
    for n,x,z in(('LegFR',LX,.14),('LegFL',-LX,.14),('LegBR',LX,-.42),('LegBL',-LX,-.42)):
        def g(p,x=x,z=z):
            d=su(cap(p,(x,.42,z),(x,.10,z+.01),legr[0],legr[1]),ell(p,(x,.05,z+.045),(legr[2],.050,legr[2]*1.35)),.04); return d
        parts.append((n,(x,.42,z),mesh(g,(x-.14,-.02,z-.15),(x+.14,.56,z+.19),.0155,lcol)))
    save(name,parts)
def tone(a,b,s=0,k=.45): return lambda v: mix(base(v,a),H(b),smooth(.45,.75,fz(v,s))*k)
def nose(y,z,r,c='1d1210'): return ball((0,y,z),r,lambda v,N:mix(base(v,c),H('ffffff'),smooth(.80,.97,N[:,1])*.45),.0085)
def smile(v,c,y,z0,z1,w,col='4a2412',up=.45):
    q=np.abs(v[:,0]); m=np.abs(v[:,1]-(y+up*q**1.5)); return mix(c,H(col),smooth(.013,.005,m)*smooth(z0,z1,v[:,2])*smooth(w,w*.75,q))

# ---- Marmalade the cat
OR,ST,CRM='f2993f','c25c1c','fff0d2'
def stripes(t,w=.22): return smooth(.5-w,.5-w*.45,np.abs((t%1)-.5)*-1+.5) 
def bands(t,duty=.42): x=np.abs((t%1)-.5)*2; return smooth(duty+.12,duty-.08,x)
def cbody(p): 
    d=ell(p,(0,.48,-.17),(.195,.205,.40)); d=su(d,ell(p,(0,.50,.14),(.195,.225,.20)),.12); return su(d,cap(p,(0,.58,.22),(0,.76,.34),.140,.125),.10)
def cbc(v,N):
    c=tone(OR,'e07f28')(v); s=bands(v[:,2]*5.2+.22*np.sin(np.abs(v[:,0])*16)+.12*(noise(v,6,3)-.5))*smooth(-.15,.35,N[:,1])*smooth(.42,.52,v[:,1]); c=mix(c,H(ST),s*.9)
    ch=smooth(.12,.22,v[:,2])*smooth(.72,.62,v[:,1])*smooth(.0,.4,N[:,2]); return mix(c,H(CRM),np.maximum(ch,smooth(.34,.29,v[:,1])))
def chead(p):
    q=mir(p); d=ell(p,(0,.915,.41),(.255,.215,.205)); d=su(d,ell(q,(.145,.850,.45),(.115,.095,.12)),.06); return su(d,ell(q,(.048,.835,.605),(.072,.056,.062)),.04)
def chc(v,N):
    q=np.abs(v[:,0]); c=tone(OR,'e07f28',3)(v); top=smooth(.98,1.04,v[:,1]); c=mix(c,H(ST),top*np.maximum(bands(v[:,0]*8.4+.5,.36)*(q<.14),0)*smooth(.62,.35,v[:,2]+.0)*.95)
    ck=bands((v[:,1]+.35*q)*12,.36)*smooth(.17,.205,q)*smooth(.98,.93,v[:,1]); c=mix(c,H(ST),ck*.8); m=smooth(.525,.575,v[:,2])*smooth(.905,.865,v[:,1])*smooth(.155,.115,q); c=mix(c,H(CRM),m)
    return smile(v,c,.803,.62,.645,.085,'7a3a1c',.9)
ce=[gaze((-.105,.945,.575),.060,(-.20,.03,.96),'8fd14a','23401a',slit=False,pupil=.62,flat=(.056,.064,.040)),gaze((.105,.945,.575),.060,(.20,.03,.96),'8fd14a','23401a',pupil=.62,flat=(.056,.064,.040)),nose(.872,.664,(.030,.022,.020),'e8788a')]
def bell(p): return ell(p,(0,.60,.415),(.045,.045,.045))
collar=mesh(lambda p:(lambda q:np.maximum(np.abs(np.hypot(q[...,0],q[...,2]*np.cos(.5)-q[...,1]*np.sin(.5)*-1)-.158)-.018,np.abs(q[...,1]*np.cos(.5)+q[...,2]*np.sin(.5)*-1*-1)-.028))(p-np.array((0,.665,.275))),(-.22,.46,.04),(.22,.88,.52),.0125,lambda v,N:base(v,'2f8fb5'))
quad('Cat',cbody,cbc,chead,chc,ce,(.150,1.045,.385,.190,.080,.035,(OR,'f5a9a4',ST)),[(0,.56,-.52),(0,.62,-.74),(0,.86,-.90),(0,1.12,-.86),(0,1.26,-.74)],(.055,.055,.052,.050,.040),
 lambda v,N:mix(mix(tone(OR,'e07f28')(v),H(ST),bands((v[:,1]-v[:,2]*.6)*6.3,.40)*.9),H(CRM),smooth(1.17,1.22,v[:,1])),(.074,.052,.062),lambda v,N:mix(mix(tone(OR,'e07f28')(v),H(ST),bands(v[:,1]*9,.36)*(v[:,1]>.16)*.75),H(CRM),smooth(.115,.075,v[:,1])),.016,.012,.014)

# ---- Shadow the wolf
W1,W2,W3='5d6578','3b4152','d3d8e2'
def wbody(p):
    d=ell(p,(0,.52,-.20),(.215,.225,.42)); d=su(d,ell(p,(0,.58,.13),(.270,.285,.25)),.12); return su(d,cap(p,(0,.68,.22),(0,.86,.33),.200,.165),.10)
def wbc(v,N):
    c=tone(W1,W2)(v); c=mix(c,H(W2),smooth(.35,.8,N[:,1])*smooth(.55,.68,v[:,1])*.8); return mix(c,H(W3),np.maximum(smooth(.44,.36,v[:,1]),smooth(.15,.27,v[:,2])*smooth(.76,.64,v[:,1])*smooth(.1,.5,N[:,2]))*.95)
def whead(p):
    q=mir(p); d=ell(p,(0,.965,.40),(.215,.195,.205)); d=su(d,ell(q,(.175,.900,.36),(.105,.125,.095)),.05); d=su(d,cap(p,(0,.900,.52),(0,.870,.775),.112,.070),.06); return su(d,cap(p,(0,.825,.54),(0,.815,.72),.066,.046),.03)
def wc(v,N):
    q=np.abs(v[:,0]); c=tone(W1,W2,3)(v); c=mix(c,H(W2),smooth(1.02,1.10,v[:,1])*.7+smooth(.045,.02,q)*smooth(.93,.98,v[:,1])*.5); w=np.maximum(smooth(.925,.865,v[:,1]),smooth(.060,.028,np.hypot(q-.088,v[:,1]-1.075))*(v[:,2]>.5)); c=mix(c,H(W3),w)
    return smile(v,c,.838,.60,.66,.11,'2a2d38',.55)
we=[gaze((-.105,.995,.575),.05,(-.24,.08,.95),'ffd34a','15171f',.46,flat=(.047,.050,.036)),gaze((.105,.995,.575),.05,(.24,.08,.95),'ffd34a','15171f',.46,flat=(.047,.050,.036)),nose(.902,.840,(.046,.036,.030))]
quad('Wolf',wbody,wbc,whead,wc,we,(.130,1.090,.370,.195,.078,.030,(W2,'b8a6a8',W2)),[(0,.64,-.56),(0,.60,-.78),(0,.52,-1.00),(0,.50,-1.18)],(.085,.125,.115,.035),
 lambda v,N:mix(mix(tone(W1,W2)(v),H(W3),smooth(.54,.44,v[:,1])*.8),H(W2),smooth(-1.05,-1.12,v[:,2])),(.092,.060,.076),lambda v,N:mix(mix(tone(W1,W2)(v),H(W3),smooth(.30,.18,v[:,1])*.75),H(W2),smooth(.05,.02,v[:,1])*.5),.050,.036,.050,1.38)

# ---- the fox
X1,X2,X3,X4='f07a26','c9531a','fff4e2','3a2420'
def xbody(p):
    d=ell(p,(0,.48,-.18),(.180,.190,.40)); d=su(d,ell(p,(0,.52,.14),(.205,.225,.21)),.12); return su(d,cap(p,(0,.60,.22),(0,.78,.33),.150,.130),.10)
def xbc(v,N):
    c=tone(X1,X2)(v); return mix(c,H(X3),np.maximum(smooth(.36,.30,v[:,1]),smooth(.12,.24,v[:,2])*smooth(.72,.62,v[:,1])*smooth(.0,.45,N[:,2])))
def xhead(p):
    q=mir(p); d=ell(p,(0,.915,.38),(.215,.180,.185)); d=su(d,cap(q,(.13,.865,.38),(.245,.815,.33),.090,.030),.05); d=su(d,cap(p,(0,.865,.50),(0,.815,.80),.105,.040),.06); return d
def xc(v,N):
    q=np.abs(v[:,0]); c=tone(X1,X2,3)(v); w=smooth(.895,.855,v[:,1]+.0)*1.; w=np.maximum(w,smooth(.875,.845,v[:,1]-.10*np.maximum(q-.08,0))); c=mix(c,H(X3),w); return smile(v,c,.790,.62,.70,.075,'5a2a14',.5)
xe=[gaze((-.100,.935,.535),.05,(-.28,.06,.95),'ffb52e','24140c',.52,flat=(.044,.052,.034)),gaze((.100,.935,.535),.05,(.28,.06,.95),'ffb52e','24140c',.52,flat=(.044,.052,.034)),nose(.828,.838,(.036,.030,.026))]
quad('Fox',xbody,xbc,xhead,xc,xe,(.135,1.030,.350,.235,.088,.055,(X1,X3,X4)),[(0,.56,-.52),(0,.62,-.74),(0,.74,-.98),(0,.90,-1.20)],(.070,.135,.140,.030),
 lambda v,N:mix(tone(X1,X2)(v),H(X3),smooth(-.98,-1.05,v[:,2]+.03*np.sin(v[:,0]*40))),(.078,.050,.062),lambda v,N:mix(tone(X1,X2)(v),H(X4),smooth(.27,.20,v[:,1])),.030,.024,.050,1.30)
