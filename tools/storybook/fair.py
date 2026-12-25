# Chapter 2: the giant snapping turtle, and the County Fair.
from shapes import *
# ============================================================ the snapping turtle (faces +Z, about 3 m long before scaling)
def plates(p):   # the big scutes of the shell: distance to the nearest edge between plates
    C=np.array([(0,z) for z in(.78,.30,-.22,-.72)]+[(s*.62,z) for s in(-1,1) for z in(.62,.12,-.42)]+[(s*(1.02 if abs(z)<.6 else .86),z) for s in(-1,1) for z in(.80,.40,-.08,-.55,-.92)]+[(0,1.15),(0,-1.12),(.45,-1.05),(-.45,-1.05),(.45,1.08),(-.45,1.08)]); d=np.sqrt(((p[...,None,(0,2)]-C)**2).sum(-1)); q=np.sort(d,-1); return q[...,1]-q[...,0],q[...,0],d.argmin(-1)
def shl(p):
    e,c,i=plates(p); d=ell(p,(0,.36,0),(1.12,.62,1.22)); k=smooth(.0,.12,e); spike=.13*np.exp(-(c/.17)**2)*(i<10); d=d+.055*(1-k)-spike*smooth(.1,.6,p[...,1]); d=np.maximum(d,.30-p[...,1]-.0); rim=su(d,np.maximum(ell(p,(0,.30,0),(1.28,.14,1.38)),-9.),.06); return rim-.020*(noise(p,7,2)-.5)
def shlc(v,N):
    e,c,i=plates(v); t=np.random.RandomState(4).rand(40)[i]; x=mix(base(v,'6f7a3c'),H('8f8a48'),t*.8); x=mix(x,H('a9a55c'),np.exp(-(c/.16)**2)*.8); x=mix(x,H('3d3f26'),smooth(.10,.015,e)*.85); rr=.5+.5*np.sin(c*42); x=mix(x,x*.82,rr*.5*(e>.08)); m=smooth(.52,.66,noise(v,2.6,7)*.65+noise(v,7,3)*.35)*smooth(.1,.7,N[:,1]); x=mix(x,mix(base(v,'4f8f3a'),H('9acb4c'),noise(v,9,5)),m*.95); return mix(x,H('4a4a2c'),smooth(.30,.18,v[:,1])*.7)
sh=[mesh(shl,(-1.36,.12,-1.46),(1.36,1.20,1.46),.048,shlc),mesh(lambda p:np.maximum(ell(p,(0,.26,0),(1.0,.26,1.12)),p[...,1]-.30),(-1.1,-.04,-1.2),(1.1,.33,1.2),.085,tone('c9b26a',3,.2))]
r=np.random.RandomState(9)
for i in range(12): a=r.rand()*6.28; q=.3+r.rand()*.6; x,z=np.cos(a)*q,np.sin(a)*q; y=.36+.62*np.sqrt(max(0,1-(x/1.12)**2-(z/1.22)**2)); o=[sh.append(petal((x,y-.02,z),(np.cos(a+k*2.1)*.5,1,np.sin(a+k*2.1)*.5),(np.cos(a),.2,np.sin(a)),.17,.035,lambda t:H('4f8f3a')*(1-t)+H('b6de62')*t,.3,-.2,5)) for k in range(3)]
SK=('8a8c54','5f6238','b9b478')
def skin(v,N,seed=3):
    c=mix(base(v,SK[0]),H(SK[1]),smooth(.3,.7,noise(v,6,seed))*.6+smooth(.2,-.7,N[:,1])*.25); b=puffs(v,9,seed); return mix(c,H(SK[2]),smooth(.55,.75,b)*.55)
wr=lambda p,k=1.: .030*k*(puffs(p,9,3)-.5)
def hd(p):
    q=mir(p); d=su(ell(p,(0,.12,.28),(.36,.28,.40)),ell(p,(0,.10,.62),(.27,.20,.32)),.12); d=su(d,cap(p,(0,.0,-.55),(0,.06,.10),.30,.28),.12); d=su(d,cap(q,(.10,.36,.52),(.31,.30,.36),.075,.065),.05); d=su(d,cap(p,(0,.12,.88),(0,-.10,.99),.085,.030),.05)     # stern brows, hooked beak
    d=np.maximum(d,-(p[...,1]+.015+.0*q[...,0])*1.*(p[...,2]>.12)+(-9.)*(p[...,2]<=.12)); return d-wr(p,.7)*(p[...,2]<.55)
def hdc(v,N):
    c=skin(v,N); c=mix(c,mix(base(v,'d9cf96'),H('a89a5e'),noise(v,8,2)),smooth(.66,.76,v[:,2]+.05*np.sin(v[:,0]*20))); inn=(N[:,1]<-.7)*(v[:,2]>.14)*(np.abs(v[:,0])<.26)*(v[:,1]<.06); return mix(c,H('d9707a'),inn*.95)
def jw(p):
    d=su(ell(p,(0,-.02,.42),(.29,.15,.48)),cap(p,(0,-.02,.80),(0,.015,.90),.075,.04),.05); return np.maximum(d,p[...,1]+.035)-wr(p,.4)
def jwc(v,N): c=mix(skin(v,N),H('d9cf96'),smooth(.64,.76,v[:,2])); inn=(N[:,1]>.7)*(v[:,2]<.80); c=mix(c,H('d9707a'),inn*.95); return c
HP=np.array((0,.42,1.05))
eyes=[]
for s in(-1,1): eyes+=[ball((s*.215,.225,.555),(.085,.090,.080),lambda v,N:base(v,'ffb62e'),.028),ball((s*.235,.235,.620),(.030,.062,.030),lambda v,N:base(v,'1c130c'),.016),ball((s*.215,.270,.632),(.016,.016,.014),lambda v,N:base(v,'ffffff'),.012),ball((s*.055,.165,.935),(.020,.016,.018),lambda v,N:base(v,'3a2f1e'),.013)]
head=xf(merge([mesh(hd,(-.46,-.36,-.90),(.46,.50,1.08),.040,hdc)]+eyes),None,HP); jaw=xf(merge([mesh(jw,(-.36,-.24,-.12),(.36,.03,1.0),.040,jwc),ball((0,-.035,.42),(.14,.035,.24),tone('f08a92'),.05)]),None,HP)
def leg(front,s):
    def f(p):
        q=p*np.array((s,1,1)); 
        if front: d=su(cap(q,(.0,.02,.0),(.62,-.06,.32),.25,.22),ell(q,(.80,-.12,.46),(.27,.12,.26)),.10)
        else: d=su(cap(q,(.0,.02,.0),(.52,-.06,-.40),.27,.22),ell(q,(.68,-.12,-.52),(.26,.12,.25)),.10)
        return d-wr(p)
    lo,hi=((-.32,-.34,-.32),(1.14,.34,.80)) if front else ((-.34,-.34,-.84),(1.02,.34,.34)); lo,hi=np.array(lo,float),np.array(hi,float)
    if s<0: lo[0],hi[0]=-hi[0],-lo[0]
    o=[mesh(f,lo,hi,.060,skin)]; fx,fz=(.80,.46) if front else (.68,-.52); a0=.55 if front else -.75
    for i in range(4): a=a0+(i-1.5)*.42; d=np.array((np.cos(a),0,np.sin(a))); b=np.array((fx,-.12,fz))+d*.22; t=b+d*.20+np.array((0,-.06,0)); o.append(rod((b[0]*s,b[1],b[2]),(t[0]*s,t[1],t[2]),.060,'f0e4b8',6,.012))
    return merge(o)
LG=[('Leg1',(.82,.26,.62),True,1),('Leg2',(-.82,.26,.62),True,-1),('Leg3',(.80,.26,-.66),False,1),('Leg4',(-.80,.26,-.66),False,-1)]
def tl(p): 
    d=cap(p,(0,.02,.05),(0,-.04,-.95),.20,.045); return d-.05*np.maximum(0,np.cos(p[...,2]*18))*smooth(.02,.12,p[...,1]+.10*p[...,2]*-1*0)*smooth(-1.0,-.2,p[...,2])-wr(p,.6)
save('Turtle',[('Shell',(0,0,0),merge(sh)),('Head',tuple(HP),head),('Jaw',(0,.40,1.13),jaw),('Tail',(0,.28,-1.18),xf(mesh(tl,(-.26,-.26,-1.06),(.26,.32,.28),.045,skin),None,(0,.28,-1.18)))]+[(n,p,xf(leg(f,s),None,p)) for n,p,f,s in LG])
# ============================================================ the county fair
# Ferris wheel: the wheel turns about Z at y = 2.55; the rim (where the seats hang) is 2.05 out
R0=2.05; HY=2.55; cols=('ff5a5a','ffcf45','4ab0ff','6fdc6a')
rm=[]
for z in(-.20,.20):
    rm.append(xf(ring(R0,.055,lambda v,N:mix(tone('fff4e0')(v,N),H('ff6a6a'),(np.sin(np.arctan2(v[:,2],v[:,0])*16)>0)*1.),48,6),rot('x',90),(0,0,z))); rm.append(xf(ring(1.05,.030,'ffd86a',32,5),rot('x',90),(0,0,z)))
    for i in range(8): a=i*np.pi/4; rm.append(rod((np.cos(a)*.12,np.sin(a)*.12,z),(np.cos(a)*R0,np.sin(a)*R0,z),.030,cols[i%4],5))
for i in range(8):
    a=i*np.pi/4; x,y=np.cos(a)*R0,np.sin(a)*R0; rm.append(rod((x,y,-.24),(x,y,.24),.035,'5a6a9a',6)); a+=np.pi/8; x,y=np.cos(a)*R0,np.sin(a)*R0; rm+=[rod((x,y,-.2),(x,y,.2),.022,'ffd86a',5)]
for i in range(24):
    a=i*np.pi/12+.06
    for z in(-.27,.27): rm.append(ball((np.cos(a)*R0,np.sin(a)*R0,z),(.052,.052,.04),lambda v,N,i=i:base(v,('fffbd0','ffe27a','ffc0d8')[i%3]),.045))
hub=[xf(lathe([(0,-.34),(.26,-.34),(.26,-.34),(.30,-.26),(.30,.26),(.26,.34),(.26,.34),(0,.34)],'ff5a7a',16),rot('x',90)),]
for z in(-.36,.36):
    pts=[]
    for i in range(10): a=np.pi/2+i*np.pi/5; q=.20 if i%2==0 else .085; pts.append((np.cos(a)*q,np.sin(a)*q,z))
    V=np.array([(0,0,z*1.08)]+pts); N=np.tile((0,0,np.sign(z)),(11,1)).astype(float); F=np.array([(0,1+i,1+(i+1)%10) for i in range(10)]); hub.append((V,N,base(V,'fff2a0'),fixw(V,N,F)))
sup=[rbox((0,.07,0),(1.75,.07,.95),.05,'8a6ab8'),rbox((0,.17,0),(1.45,.05,.75),.04,'b48adf')]
for z in(-.48,.48):
    for s in(-1,1): sup.append(rod((s*1.30,.15,z*1.35),(s*.02,HY,z),.075,'f4ecff',7))
    sup+=[rod((-.66,1.36,z*1.18),(.66,1.36,z*1.18),.045,'c9a8ea',6),ball((0,HY,z),(.15,.15,.10),tone('ffd86a'),.05)]
sup.append(rod((0,HY,-.55),(0,HY,.55),.07,'5a6a9a',8)); sup+=[rbox((0,.42,.98),(.42,.26,.05),.03,'ff7a5a'),rbox((0,.42,1.03),(.35,.19,.02),.02,'fff4d8'),rod((-.3,.05,.98),(-.3,.3,.98),.03,'8a5a34'),rod((.3,.05,.98),(.3,.3,.98),.03,'8a5a34')]
save('FerrisWheel',[('Stand',(0,0,0),merge(sup)),('Wheel',(0,HY,0),xf(merge(rm+hub),None,(0,HY,0)))])
G0='7e7e84'
def cupc(v,N): return tone(G0,3,.12)(v,N)
gm=[lathe([(0,-.52),(.16,-.52),(.22,-.46),(.26,-.26),(.26,-.26),(.22,-.27),(.18,-.42),(0,-.44)],cupc,12),lathe([(.32,-.02),(.31,.0),(.16,.09),(0,.12)],cupc,12),lathe([(0,-.03),(.31,-.03)],cupc,12)]
n0=sum(len(m[0]) for m in gm); gx=[ring(.26,.022,'fff4e0',16,5,t=(0,-.26,0))]+[rod((s*.22,-.27,z),(s*.24,-.02,z),.014,'fff4e0',4) for s in(-1,1) for z in(-.10,.10)]
MASKS['Gondola']=lambda v,c,n0=n0:(np.arange(len(v))<n0)*1.; save('Gondola',[('Seat',(0,0,0),merge(gm+gx))])
# a striped tent, about 1.4 m in radius
def stripe(n,a0='7e7e84',b0='e9e9ee'):
    def c(v,N): a=np.arctan2(v[:,2],v[:,0])/(2*np.pi)*n; w=(np.floor(a+.0001).astype(int)%2==0); k=(1+.10*N[:,1]-.12*smooth(.5,0,v[:,1]))[:,None]; return np.where(w[:,None],H(a0),H('fff6e6'))*k
    return c
def striped(prof,n,sub=1):   # a lathe in n separate wedges, so that the stripes are crisp; returns (coloured half, white half)
    A,B=[],[]; P=np.array(prof,float)
    for i in range(n):
        a0,a1=2*np.pi*i/n,2*np.pi*(i+1)/n; V=[];N=[]; aa=np.linspace(a0,a1,sub+1); seg=np.gradient(P,axis=0); nn=np.stack([seg[:,1],-seg[:,0]],-1); nn/=np.linalg.norm(nn,axis=1)[:,None]; nn*=1 if nn[:,0].mean()>0 else -1
        for (r,y),(nr,ny) in zip(P,nn):
            for a in aa: V.append((np.cos(a)*r,y,np.sin(a)*r)); N.append((np.cos(a)*nr,ny,np.sin(a)*nr))
        k=np.arange(len(P)*(sub+1)).reshape(len(P),sub+1); F=np.concatenate([np.stack([k[:-1,:-1],k[1:,:-1],k[:-1,1:]],-1).reshape(-1,3),np.stack([k[1:,:-1],k[1:,1:],k[:-1,1:]],-1).reshape(-1,3)]); V,N=np.array(V),np.array(N); g=(1+.10*N[:,1]-.14*smooth(.5,0,V[:,1]))[:,None]; m=(V,N,np.clip((H('7e7e84') if i%2==0 else H('fff6e6'))*g,0,1),fixw(V,N,F)); (A if i%2==0 else B).append(m)
    return A,B
def scal(r,y0,h,n,z=1.):   # a scalloped valance
    A,B=[],[]
    for i in range(n):
        a0,a1=2*np.pi*i/n,2*np.pi*(i+1)/n; V=[(np.cos((a0+a1)/2)*r,y0-h*.4,np.sin((a0+a1)/2)*r)]; N=[(np.cos((a0+a1)/2),0,np.sin((a0+a1)/2))]
        ring_=[(a0,y0),(a1,y0),(a1,y0-h*.55),(a0+(a1-a0)*.80,y0-h*.86),((a0+a1)/2,y0-h),(a0+(a1-a0)*.20,y0-h*.86),(a0,y0-h*.55)]
        for a,y in ring_: V.append((np.cos(a)*r,y,np.sin(a)*r)); N.append((np.cos(a),0,np.sin(a)))
        F=np.array([(0,1+k,1+(k+1)%7) for k in range(7)]); V,N=np.array(V),np.array(N); m=(V,N,base(V,'fff6e6') if i%2==0 else base(V,'767679'),fixw(V,N,F)); (B if i%2==0 else A).append(m)
    return A,B
a1,b1=striped([(1.22,0),(1.26,1.05)],16); a2,b2=striped([(1.42,1.02),(.95,1.38),(.50,1.80),(.16,2.28),(.03,2.55)],16); a3,b3=scal(1.42,1.06,.24,16)
M_=a1+a2+a3; n1=sum(len(m[0]) for m in M_); flag=(np.array([(0,2.98,0),(0,2.68,0),(.46,2.83,.04)]),np.tile((0,0,1.),(3,1)),base(np.zeros((3,3)),'ffcf45'),np.array([(0,1,2)])); fl2=(flag[0]+np.array((0,0,-.01)),-flag[1],flag[2]*.8,np.array([(0,2,1)]))
door=[rbox((0,.48,1.20),(.36,.48,.06),.04,'3a2a4a'),rbox((-.30,.50,1.26),(.10,.50,.05),.04,'ffd86a',rot('z',-9)),rbox((.30,.50,1.26),(.10,.50,.05),.04,'ffd86a',rot('z',9)),rod((0,2.45,0),(0,3.02,0),.025,'8a5a34',5),ball((0,3.03,0),(.05,.05,.05),tone('ffd86a'),.035),flag,fl2]
MASKS['Tent']=lambda v,c,n1=n1:(np.arange(len(v))<n1)*1.; save('Tent',[('Tent',(0,0,0),merge(M_+b1+b2+b3+door))])
# a teacup to ride in, on its saucer
A_=[lathe([(0,.12),(.26,.12),(.40,.24),(.54,.46),(.60,.72),(.60,.72),(.55,.72),(.48,.46),(.34,.28),(0,.24)],lambda v,N:mix(tone('7e7e84',3,.10)(v,N),H('9a9aa0'),(np.hypot(v[:,0],v[:,2])>.53)*(v[:,1]>.70)*1.),20),bend([(.578,.62,0),(.80,.63,0),(.84,.44,0),(.68,.31,0),(.462,.32,0)],.045,'7e7e84',7)]; n2=sum(len(m[0]) for m in A_)
B_=[lathe([(0,.02),(.46,.02),(.80,.10),(.80,.10),(.78,.14),(.44,.09),(0,.09)],'fff6e6',20),ring(.585,.018,'ffe27a',20,5,t=(0,.72,0)),lathe([(0,.34),(.40,.34),(.40,.34),(.36,.42),(0,.42)][::1],'ffb3c8',16)]
for i in range(6): a=i*1.047; q=.555; B_.append(ball((np.cos(a)*.555,.50,np.sin(a)*.555),(.055,.055,.055),lambda v,N:base(v,'fff6e6'),.045))
MASKS['TeaCup']=lambda v,c,n2=n2:(np.arange(len(v))<n2)*1.; save('TeaCup',[('Cup',(0,0,0),merge(A_+B_))])
def fluff(p): return su(su(ell(p,(0,.95,0),(.34,.36,.34)),ell(p,(.05,1.22,0),(.24,.24,.24)),.1),ell(p,(0,.72,0),(.24,.20,.24)),.1)-.13*(puffs(p,4.2,4)-.45)
fc=mesh(fluff,(-.50,.42,-.50),(.50,1.60,.50),.045,lambda v,N:mix(base(v,'76767c'),H('a4a4aa'),smooth(.2,.75,puffs(v,4.2,4)))); n3=len(fc[0]); MASKS['CottonCandy']=lambda v,c,n3=n3:(np.arange(len(v))<n3)*1.; save('CottonCandy',[('Candy',(0,0,0),merge([fc,lathe([(.02,.0),(.13,.62),(.13,.62),(0,.64)],'fff2d8',12),ring(.10,.018,'ff8ab0',12,5,t=(0,.46,0)),ring(.075,.016,'ff8ab0',12,5,t=(0,.32,0))]))])
a1,b1=striped([(.30,0),(.42,.52)],12); red_=[(m[0],m[1],np.clip(m[2]*0+H('e8392f')*(.86+.28*np.clip(m[0][:,1:2]/.52,0,1)),0,1),m[3]) for m in a1]; o=red_+b1+[ring(.42,.03,'ffcf45',18,5,t=(0,.52,0))]
pop=mesh(lambda p:np.maximum(ell(p,(0,.52,0),(.46,.30,.46)),.45-p[...,1])-.12*(puffs(p,7.5,2)-.45),(-.62,.36,-.62),(.62,1.0,.62),.040,lambda v,N:mix(mix(base(v,'fff6dc'),H('ffd98a'),smooth(.55,.25,puffs(v,7.5,2))),H('ffb84a'),smooth(.72,.80,noise(v,9,3))*.5)); save('Popcorn',[('Popcorn',(0,0,0),merge(o+[pop]))])
bl=lathe([(.03,-.44),(.10,-.40),(.19,-.31),(.27,-.20),(.335,-.08),(.365,.05),(.365,.17),(.33,.28),(.265,.37),(.17,.44),(.08,.473),(0,.48)],lambda v,N:mix(tone('80808a',2,.06)(v,N),H('9c9ca6'),smooth(.2,.9,N[:,1])),24); n4=len(bl[0]); MASKS['Balloon']=lambda v,c,n4=n4:(np.arange(len(v))<n4)*1.; save('Balloon',[('Balloon',(0,0,0),merge([bl,lathe([(.0,-.50),(.06,-.50),(.02,-.43)],'c9c9d0',6),bend([(0,-.48,0),(.05,-.75,.02),(-.04,-1.05,0),(.03,-1.35,-.02)],.010,'fff6e6',4)]))])
