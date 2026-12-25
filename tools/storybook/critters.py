# The critter scrapbook: two little creatures and a treasure for every place, and five more hats.
# (Scrapbook.cs hides them; GameDirector.BuildHat wears the hats.)  Run: python3 critters.py
from shapes import *
GAIN={}
def bead(pos,r,D=(0,.1,1.),res=None):   # a big shiny black eye
    D=np.array(D,float); D/=np.linalg.norm(D); X=np.cross((0,1,0),D); X/=np.linalg.norm(X); U=np.cross(D,X)
    def col(v,N):
        c=mix(base(v,'17100c'),H('4a3324'),smooth(-.1,-.9,N@U)*.6)
        return c
    return merge([orb(pos,r,col,20,12)]+[decal(pos,r,D+X*a+U*b,circle(s,14),'ffffff',r*.02,2) for a,b,s in((.42,.50,.36),(-.38,-.34,.16))])
def eyes(x,y,z,r,D=(.25,.12,1.)): return [bead((s*x,y,z),r,(D[0]*s,D[1],D[2])) for s in(-1,1)]
def sm(p0,p1,p2,r,col='4a2c1c'): t=np.linspace(0,1,7)[:,None]; P=np.array(p0)*(1-t)**2+2*np.array(p1)*t*(1-t)+np.array(p2)*t*t; return pipe(P,r,lambda v,N:base(v,col),5)   # a little line: smiles, whiskers
def clay(f,lo,hi,res,col): return mesh(f,lo,hi,res,col)
def cheeks(v,x,y,z,r): return smooth(r,r*.4,L(np.stack([np.abs(v[:,0])-x,v[:,1]-y,v[:,2]-z],-1)))
def out(name,ms,mask=None,gain=None):
    m=merge(ms)
    if mask is not None:
        MASKS[name]=mask.fn(); k=mask.fn()(m[0],m[2]); print(name,'mean brightness of the paintable bits',round(float((m[2][k>.5]@np.array((.299,.587,.114))).mean()),2))
    save(name,[('Body',(0,0,0),m)])

# ================================================================ little creatures
# ---- snail
def sn(p):
    d=cap(p,(0,.055,-.40),(0,.085,.16),.035,.105); d=su(d,cap(p,(0,.09,.14),(0,.30,.33),.100,.085),.07); d=su(d,ell(p,(0,.345,.355),(.110,.105,.115)),.05); return np.maximum(d,.004-p[...,1])
def snc(v,N): c=mix(base(v,'f3d3a0'),H('d9a56c'),smooth(.10,.0,v[:,1])+smooth(.3,.62,noise(v,16,2))*.35); return mix(c,H('ff9c8a'),cheeks(v,.075,.32,.43,.055)*.8)
SC=np.array((0,.335,-.12)); 
def shell_(p): q=p-SC; r=np.hypot(q[...,1],q[...,2]); a=np.arctan2(q[...,1],q[...,2]); return su(ell(p,SC,(.175,.255,.265)),ell(p,SC+np.array((0,-.12,.17)),(.14,.12,.13)),.06)+.012*smooth(.015,.055,r)*np.cos((np.log(np.maximum(r,.01))*3.2-a)*1.)
def shellc(v,N):
    q=v-SC; r=np.hypot(q[:,1],q[:,2]); a=np.arctan2(q[:,1],q[:,2]); w=np.cos(np.log(np.maximum(r,.01))*3.2*1.-a); c=mix(base(v,'e8894a'),H('ffd58c'),smooth(.0,.5,w)); c=mix(c,H('8a4426'),smooth(-.78,-.96,w)*smooth(.02,.06,r)); c=mix(c,H('b5562e'),smooth(.045,.02,r)); return mix(c,H('b5562e'),smooth(.15,-.02,v[:,1])*.5)
ms=[clay(sn,(-.13,0,-.45),(.13,.47,.49),.017,snc),clay(shell_,(-.2,.06,-.42),(.2,.62,.18),.017,shellc)]
for s in(-1,1): ms+=[rod((s*.045,.42,.36),(s*.085,.56,.40),.020,'f3d3a0',7,.016),bead((s*.088,.585,.405),.047,(s*.2,.1,1)),rod((s*.035,.33,.45),(s*.07,.31,.52),.013,'f3d3a0',6,.010)]
ms.append(sm((-.035,.305,.464),(0,.275,.485),(.035,.305,.464),.007)); out('Snail',ms)
# ---- ladybird (and beetles: the wing cases take any colour)
M=Masker(); spots=[(.0,.0)]
def lbc(v,N):
    c=mix(base(v,'d8342a'),H('f0604a'),smooth(.12,.32,v[:,1])*.6); q=np.abs(v[:,0]); return mix(c,H('1c120e'),smooth(.012,.006,q)*(v[:,1]>.1))
ms=[M(clay(lambda p:np.maximum(ell(p,(0,.08,-.03),(.265,.265,.30)),.075-p[...,1]),(-.29,.05,-.36),(.29,.37,.30),.017,lbc)),
 clay(lambda p:np.maximum(ell(p,(0,.075,-.02),(.245,.075,.29)),.01-p[...,1]),(-.27,0,-.33),(.27,.16,.30),.022,lambda v,N:base(v,'2a1b14')),
 clay(lambda p:ell(p,(0,.17,.27),(.155,.135,.115)),(-.18,.02,.13),(.18,.33,.41),.015,lambda v,N:base(v,'2a1c16'))]
for s in(-1,1): ms+=[decal((0,.08,-.03),(.265,.265,.30),(s*x,y,z),circle(r,18),'1c120e',.003) for x,y,z,r in((.434,.807,.40,.20),(.63,.766,-.13,.215),(.283,.775,-.567,.20))]+[decal((0,.17,.27),(.155,.135,.115),(s*.66,.50,.56),circle(.40,20),'fff4e2',.003,4)]
ms+=[bead((s*.068,.195,.355),.052,(s*.25,.1,1)) for s in(-1,1)]+[sm((-.035,.115,.375),(0,.085,.39),(.035,.115,.375),.0075,'fff4e2')]
for s in(-1,1):
    ms+=[bend([(s*.05,.28,.30),(s*.075,.37,.34),(s*.115,.415,.40)],[.011,.010,.009],'2a1c16',5),ball((s*.118,.42,.405),.024,tone('2a1c16'),.012)]
    for z in(.13,-.02,-.17): ms.append(pipe([(s*.18,.08,z),(s*.295,.085,z+.01),(s*.335,.012,z+.015)],[.022,.020,.014],'2a1c16',6))
out('Ladybird',ms,M)
# ---- newt (and geckos)
M=Masker()
def nw(p):
    q=mir(p); d=ell(p,(0,.135,-.02),(.115,.095,.22)); d=su(d,ell(p,(0,.205,.27),(.135,.105,.135)),.08)
    P=[(0,.12,-.18),(.03,.10,-.34),(.02,.09,-.48),(-.08,.09,-.58),(-.19,.10,-.60)]; R=[.085,.062,.045,.030,.014]
    for i in range(4): d=su(d,cap(p,P[i],P[i+1],R[i],R[i+1]),.03)
    for z,o in((.10,.05),(-.13,-.06)): d=su(d,cap(q,(.08,.12,z),(.20,.075,z+o*.6),.042,.034),.03); d=su(d,cap(q,(.20,.075,z+o*.6),(.235,.022,z+o+.05),.034,.030),.02); d=su(d,ell(q,(.245,.018,z+o+.075),(.048,.020,.052)),.02)
    return np.maximum(d,-p[...,1])
def nwc(v,N):
    c=mix(base(v,'5f9a4c'),H('88c25e'),smooth(.10,.26,v[:,1])); c=mix(c,H('ffd98a'),smooth(-.25,-.75,N[:,1])); s=puffs(v*np.array((1,.6,1)),12,3); c=mix(c,H('3c6b34'),smooth(.62,.74,s)*(N[:,1]>.15)); return c
ms=[M(clay(nw,(-.32,0,-.65),(.32,.34,.43),.0165,nwc))]+[bead((s*.082,.285,.315),.058,(s*.45,.15,1)) for s in(-1,1)]+[sm((-.075,.185,.375),(0,.145,.435),(.075,.185,.375),.008)]
ms+=[ball((s*.105,.185,.355),(.026,.018,.018),tone('ff9c8a'),.012) for s in(-1,1)]; out('Newt',ms,M)
# ---- hedgehog
def hg(p): q=mir(p); d=ell(p,(0,.20,.0),(.19,.185,.25)); d=su(d,ell(p,(0,.17,.22),(.115,.105,.12)),.07); d=su(d,cap(p,(0,.155,.29),(0,.165,.385),.062,.030),.04); d=su(d,ell(q,(.095,.275,.215),(.040,.042,.022)),.015); return su(d,cap(q,(.09,.06,.12),(.095,.022,.145),.040,.034),.02)
def hgc(v,N): c=mix(base(v,'f6dcb4'),H('e0b684'),smooth(.0,.6,N[:,1])*.4); c=mix(c,H('8a5a3a'),smooth(.12,.06,v[:,2]-.10*(v[:,1]-.2))*(v[:,1]>.1)); return mix(c,H('ff9c8a'),cheeks(v,.085,.155,.285,.05)*.8)
ms=[clay(hg,(-.23,0,-.28),(.23,.42,.43),.0165,hgc),ball((0,.175,.405),(.034,.030,.030),tone('2a1a14'),.011)]+eyes(.066,.225,.305,.036)
r=np.random.RandomState(4)
for i in range(150):
    k=(i+.5)/150; el=np.arccos(1-1.25*k); az=i*2.39996; n=np.array((np.sin(el)*np.cos(az),np.cos(el),np.sin(el)*np.sin(az))); 
    n=np.array((n[0],n[1]*np.cos(.45)+n[2]*np.sin(.45),n[2]*np.cos(.45)-n[1]*np.sin(.45))); a=np.array((0,.20,-.0))+n*np.array((.18,.175,.235))
    if a[1]<.07 or a[2]>.15: continue
    e=n+np.array((0,.10,-.55)); e/=np.linalg.norm(e); ms.append(pipe([a-e*.02,a+e*.06,a+e*(.125+.02*r.rand())],[.027,.018,.002],(lambda t0:lambda v,N:mix(base(v,'6b4329'),H('f7e3bd'),smooth(.045,.12,(v-t0[0])@t0[1])))((a,e)),4))
out('Hedgehog',ms)
# ---- moth: a fluffy one
M=Masker()
wc_=lambda v,N:(lambda r:mix(mix(base(v,'b99ad6'),H('f3e2ff'),smooth(.12,.40,r)),H('7d5fa2'),smooth(.40,.47,r)*.55))(np.hypot(v[:,0],v[:,1]-.25))
def wingline(n=72):   # both halves of a wing in one outline, gently scalloped, around the point (.215,.33)
    a=2*np.pi*np.arange(n)/n; D=np.stack([np.sin(a),np.cos(a),0*a],-1); t=np.zeros(n)
    for _ in range(60): p=np.array((.215,.33,0))+D*t[:,None]; t+=-su(ell(p,(.25,.42,0),(.235,.16,1.)),ell(p,(.18,.20,0),(.15,.13,1.)),.06)*.7
    return D[:,:2]*(t+.005*np.cos(a*14))[:,None]
ms=[]
for s in(-1,1):   # wings, swept back a little; round eye spots
    pl=lambda x,y,s=s:-.05-.25*np.abs(x+s*.215); w_=cushion(wingline()*np.array((s,1)),[(0,.019,0)]+[(t,.018,1) for t in(.2,.4,.6,.75,.87)]+[(.94,.0155,25),(.98,.009,60),(1,0,90)],lambda v,N,s=s:wc_(v+np.array((s*.215,.33,0)),N),pl); ms.append(M(xf(w_,None,(s*.215,.33,0))))
    for r,k,z in((.056,'fff3c4',.0200),(.031,'6a4a8c',.0212)):
        for e in(-1,1): ms.append(xf(patch(circle(r,22),z,k,lambda x,y,s=s:-.05-.25*np.abs(x+s*.27),e,2),None,(s*.27,.43,0)))
fz2=fur(lambda p:su(cap(p,(0,.13,.0),(0,.30,.02),.075,.100),ell(p,(0,.40,.035),(.115,.105,.105)),.03),.03)
ms.append(M(clay(fz2,(-.16,.02,-.14),(.16,.54,.18),.0155,lambda v,N:mix(mix(base(v,'d9c4ea'),H('a98cc4'),smooth(.35,.65,fz(v))*.7),H('fff4ff'),smooth(.05,.0,np.abs(v[:,1]-.31))*.8))))
ms+=eyes(.052,.415,.125,.043)+[sm((-.022,.355,.148),(0,.335,.156),(.022,.355,.148),.007)]
for s in(-1,1):
    P=[np.array((s*.04,.49,.06)),np.array((s*.09,.60,.09)),np.array((s*.17,.67,.11))]; ms.append(pipe(P,[.010,.009,.006],'6a4a8c',5))
    for t in np.linspace(.2,1,7): c=P[0]*(1-t)**2+2*P[1]*t*(1-t)+P[2]*t*t; ms.append(rod(c,c+np.array((-s*.035,.030,0))*(1.2-.6*t),.006,'8c6cb0',4,.003)); ms.append(rod(c,c+np.array((s*.030,-.035,0))*(1.2-.6*t),.006,'8c6cb0',4,.003))
out('Moth',ms,M)
# ---- duckling
M=Masker()
def dk(p): q=mir(p); d=ell(p,(0,.19,-.03),(.165,.150,.215)); d=su(d,cap(p,(0,.24,-.20),(0,.32,-.27),.055,.015),.05); d=su(d,ell(p,(0,.40,.11),(.140,.135,.135)),.055); d=su(d,cap(p,(0,.52,.09),(-.02,.585,.05),.022,.006),.02); return d-.008*(noise(p*np.array((1,1,.5)),19,2)-.5)
def dkw(p): q=mir(p); return su(ell(q,(.165,.205,-.04),(.035,.080,.125)),cap(q,(.17,.23,-.12),(.185,.265,-.20),.030,.012),.03)
dc=lambda v,N:mix(mix(base(v,'ffd83a'),H('fff08a'),smooth(.3,.7,noise(v,9,3))*.6),H('f2a92a'),smooth(.15,.06,v[:,1])*.6)
ms=[M(clay(dk,(-.2,.03,-.32),(.2,.61,.28),.0165,dc)),M(clay(dkw,(-.23,.10,-.24),(.23,.31,.11),.0155,lambda v,N:base(v,'f7bf28'))),
 clay(lambda p:su(ell(p,(0,.385,.255),(.070,.022,.075)),ell(p,(0,.362,.245),(.052,.016,.058)),.004),(-.09,.33,.16),(.09,.42,.35),.0115,lambda v,N:mix(base(v,'ff9a2a'),H('b8530f'),smooth(.006,.002,np.abs(v[:,1]-.371))*(v[:,2]>.24)))]+eyes(.082,.435,.205,.042,(.45,.12,1))
for s in(-1,1): ms+=[rod((s*.065,.09,.0),(s*.07,.02,.01),.018,'ff9a2a',6),clay(lambda p,s=s:np.maximum(su(cap(p,(s*.07,.012,.0),(s*.035,.010,.10),.020,.018),su(cap(p,(s*.07,.012,.0),(s*.075,.010,.115),.020,.018),cap(p,(s*.07,.012,.0),(s*.115,.010,.09),.020,.018),.02),.02),-p[...,1]),(s*.075-.09,0,-.04),(s*.075+.09,.04,.15),.0125,lambda v,N:base(v,'ff9a2a'))]
ms+=[ball((s*.098,.385,.205),(.030,.020,.022),tone('ff9c7a'),.012) for s in(-1,1)]; out('Duckling',ms,M)
# ---- crab
M=Masker()
cc=lambda v,N:mix(mix(base(v,'e8553a'),H('ff8a5c'),smooth(.13,.27,v[:,1])*.8),H('ffd9b0'),smooth(-.1,-.7,N[:,1])*.8+smooth(.70,.80,puffs(v,13,2))*(N[:,1]>.3)*.8)
ms=[M(clay(lambda p:ell(p,(0,.165,0),(.255,.120,.180)),(-.28,.03,-.21),(.28,.31,.21),.018,cc))]
def claw(s):
    c=np.array((s*.335,.285,.17)); f=lambda p:su(ss(ell(p,c,(.105,.135,.075)),cap((p-c)*np.array((1,1,.25)),np.array((-s*.030,.035,.0)),np.array((-s*.085,.19,.0)),.006,.070),.012),cap(p,(s*.22,.15,.12),(s*.32,.17,.16),.034,.038),.04); return M(clay(f,(min(s*.18,s*.46),.08,.06),(max(s*.18,s*.46),.44,.27),.0135,cc))
ms+=[claw(1),claw(-1)]
for s in(-1,1):
    ms+=[rod((s*.075,.25,.12),(s*.085,.37,.15),.018,'e8553a',6),bead((s*.087,.405,.155),.056,(s*.15,.1,1)),ball((s*.145,.165,.155),(.028,.018,.016),tone('ff9c8a'),.012)]
    for z,a in((.06,.03),(-.04,0),(-.13,-.05)): ms.append(M(pipe([(s*.20,.13,z),(s*.33,.18,z+a),(s*.41,.10,z+a*1.4),(s*.44,.008,z+a*1.6)],[.030,.028,.022,.010],'d9482f',6)))
ms.append(sm((-.05,.175,.178),(0,.135,.190),(.05,.175,.178),.0085)); out('Crab',ms,M)
# ---- squirrel, with an acorn
def sq(p): q=mir(p); d=ell(p,(0,.21,-.01),(.135,.175,.125)); d=su(d,ell(p,(0,.455,.05),(.140,.125,.125)),.05); d=su(d,ell(p,(0,.42,.16),(.062,.050,.055)),.03); d=su(d,cap(q,(.085,.55,.02),(.105,.655,.0),.040,.012),.025); d=su(d,ell(q,(.095,.10,.05),(.075,.085,.105)),.03); d=su(d,cap(q,(.10,.045,.08),(.10,.028,.18),.038,.032),.02); return su(d,cap(q,(.105,.30,.06),(.045,.235,.165),.036,.030),.02)
def sqc(v,N): c=mix(base(v,'c8703a'),H('a4522a'),smooth(.35,.7,fz(v))*.45); f=smooth(.095,.065,np.hypot(v[:,0],(v[:,1]-.21)*.65))*(v[:,2]>.04)+smooth(.085,.055,np.hypot(v[:,0],v[:,1]-.405))*(v[:,2]>.12); c=mix(c,H('fff0d8'),f); return mix(c,H('ff9c8a'),cheeks(v,.095,.415,.135,.045)*.8)
tl=fur(lambda p:su(su(cap(p,(0,.08,-.12),(0,.16,-.27),.050,.085),cap(p,(0,.16,-.27),(0,.42,-.30),.085,.120),.05),su(cap(p,(0,.42,-.30),(0,.60,-.22),.120,.095),cap(p,(0,.60,-.22),(0,.60,-.12),.095,.050),.04),.06),.035)
ms=[clay(sq,(-.2,0,-.16),(.2,.68,.24),.0165,sqc),clay(tl,(-.16,.0,-.46),(.16,.74,-.04),.0185,lambda v,N:mix(mix(base(v,'d07a40'),H('9a4c26'),smooth(.35,.7,fz(v))*.5),H('ffd9a8'),smooth(.55,.70,v[:,1])*.6)),ball((0,.445,.215),(.020,.016,.014),tone('2a1a14'),.008)]+eyes(.070,.480,.150,.042)
ms+=[ball((0,.225,.195),(.048,.056,.048),tone('b9813f'),.014),xf(lathe([(0,.0),(.058,.0),(.058,.0),(.056,.025),(.030,.045),(.010,.050),(.010,.075),(0,.075)],'7a4e28',10),None,(0,.255,.195)),sm((-.025,.405,.212),(0,.385,.218),(.025,.405,.212),.006)]; out('Squirrel',ms)
# ---- mouse, with cheese
M=Masker()
def mo(p): q=mir(p); d=ell(p,(0,.165,-.02),(.130,.150,.130)); d=su(d,ell(p,(0,.345,.05),(.125,.110,.120)),.05); d=su(d,cap(p,(0,.32,.13),(0,.315,.195),.055,.026),.03); d=su(d,cap(q,(.075,.035,.05),(.075,.026,.13),.036,.030),.02); return su(d,cap(q,(.105,.22,.05),(.055,.185,.145),.030,.026),.02)
def moc(v,N): c=mix(base(v,'b8a89c'),H('d6c8ba'),smooth(.35,.65,fz(v))*.5); c=mix(c,H('fff4e4'),smooth(.090,.060,np.hypot(v[:,0],(v[:,1]-.16)*.7))*(v[:,2]>.05)); return mix(c,H('ff9c9c'),cheeks(v,.090,.305,.125,.045)*.8)
def er(p): q=mir(p); return ell(q,(.135,.465,.005),(.090,.095,.022))
ms=[M(clay(mo,(-.17,0,-.18),(.17,.47,.24),.0155,moc)),M(clay(er,(-.25,.35,-.04),(.25,.58,.05),(.015,.015,.010),lambda v,N:mix(base(v,'b8a89c'),H('ffb3b8'),smooth(.068,.055,np.hypot(np.abs(v[:,0])-.135,v[:,1]-.465))*(N[:,2]>.2)))),
 ball((0,.322,.220),(.022,.019,.018),tone('ff8a9a'),.009),bend([(0,.06,-.12),(.02,.04,-.24),(.10,.05,-.32),(.20,.09,-.31),(.25,.16,-.26)],[.022,.018,.014,.011,.006],'f2a5a5',6)]+eyes(.062,.375,.140,.038)
for s in(-1,1): ms+=[sm((s*.045,.315,.185),(s*.10,.325,.20),(s*.155,.34,.18),.004,'fff8ee'),sm((s*.045,.305,.185),(s*.10,.300,.20),(s*.155,.295,.18),.004,'fff8ee')]
ch=poly([[(-.075,.15,.17),(.075,.15,.17),(0,.15,.27)],[(-.075,.215,.17),(.075,.215,.17),(0,.215,.27)],[(-.075,.15,.17),(.075,.15,.17),(.075,.215,.17),(-.075,.215,.17)],[(-.075,.15,.17),(0,.15,.27),(0,.215,.27),(-.075,.215,.17)],[(.075,.15,.17),(0,.15,.27),(0,.215,.27),(.075,.215,.17)]],'ffd24a')
cx=np.array((0,.18,.20)); cv,cn,cc_,ct=ch; ou=((cn*(cv-cx)).sum(1)<0); cn=np.where(ou[:,None],-cn,cn); ms.append((cv,cn,cc_,fixw(cv,cn,ct))); ms+=[ball((.030,.185,.232),.013,tone('e0a526'),.007),ball((-.040,.175,.215),.012,tone('e0a526'),.007)]; out('Mouse',ms,M)
# ---- penguin in a scarf
def pg(p): q=mir(p); d=ell(p,(0,.27,0),(.195,.245,.170)); d=su(d,ell(p,(0,.505,.02),(.150,.140,.140)),.06); return su(d,cap(p,(0,.07,-.13),(0,.05,-.20),.050,.020),.04)
def pgc(v,N):
    f=np.minimum(np.hypot(v[:,0]/.150,(v[:,1]-.24)/.200),np.hypot((np.abs(v[:,0])-.052)/.074,(v[:,1]-.505)/.090)); c=mix(base(v,'35405c'),H('566488'),smooth(.2,.9,N[:,1])*.6); c=mix(c,H('fffaf0'),smooth(1.06,.98,f)*(v[:,2]>.0)); return mix(c,H('ff9c8a'),cheeks(v,.098,.462,.115,.040)*.9)
def fl(p): q=mir(p); return cap(np.stack([q[...,0],q[...,1],q[...,2]*.55],-1),(.185,.37,0),(.275,.20,.01),.040,.028)
ms=[clay(pg,(-.23,.01,-.24),(.23,.67,.20),.0175,pgc),clay(fl,(-.32,.14,-.09),(.32,.43,.10),.0165,lambda v,N:base(v,'35405c')),clay(lambda p:cap(p,(0,.478,.15),(0,.468,.215),.034,.006),(-.05,.42,.10),(.05,.53,.24),.0095,lambda v,N:base(v,'ffa02e'))]+eyes(.058,.525,.128,.037)
ms+=[ring(.150,.036,'e0453a',20,7,None,(0,.385,.015)),rbox((.085,.295,.165),(.038,.085,.016),.014,lambda v,N:mix(base(v,'e0453a'),H('fff0d8'),(np.abs(((v[:,1]*18)%1)-.5)>.30)*1.),rot('z',10))]
ms+=[clay(lambda p,s=s:np.maximum(ell(p,(s*.085,.018,.09),(.070,.030,.095)),-p[...,1]),(s*.085-.08,0,-.02),(s*.085+.08,.055,.20),.0125,lambda v,N:base(v,'ffa02e')) for s in(-1,1)]; out('Penguin',ms)
# ---- robin (and a pigeon, and a parrot)
M=Masker()
def rb(p): d=ell(p,(0,.22,.0),(.150,.155,.180)); d=su(d,ell(p,(0,.375,.075),(.118,.110,.112)),.07); q=np.stack([p[...,0],p[...,1]*2.2,p[...,2]],-1); return su(d,cap(q,(0,.21*2.2,-.14),(0,.265*2.2,-.34),.062,.040)*.6,.04)
def rbc(v,N): c=mix(base(v,'8a6a4c'),H('6f5138'),smooth(.35,.7,noise(v*np.array((1,1,.4)),20,3))*.5); f=np.hypot(v[:,0]/.125,(v[:,1]-.300)/.135); c=mix(c,H('fff2dc'),smooth(.17,.11,v[:,1])*(v[:,2]>-.12)); return mix(c,H('f0683a'),smooth(1.05,.93,f)*(v[:,2]>.05))
def rw(p): q=mir(p); return su(ell(q,(.150,.235,-.02),(.028,.085,.120)),cap(q,(.150,.23,-.10),(.125,.235,-.235),.032,.012),.03)
ms=[M(clay(rb,(-.18,.04,-.42),(.18,.51,.21),.0165,rbc)),M(clay(rw,(-.20,.12,-.27),(.20,.34,.12),.0155,lambda v,N:mix(base(v,'6f5138'),H('b08e68'),(np.abs(((v[:,2]*16)%1)-.5)<.12)*.8))),clay(lambda p:cap(p,(0,.365,.175),(0,.355,.245),.026,.005),(-.04,.32,.13),(.04,.41,.27),.0085,lambda v,N:base(v,'f2a93a'))]+eyes(.066,.405,.155,.036,(.4,.1,1))
for s in(-1,1): ms+=[pipe([(s*.055,.09,.01),(s*.06,.02,.02)],.011,'8a4a2a',5)]+[rod((s*.06,.012,.02),(s*.06+a,.008,.075-abs(a)*.4),.009,'8a4a2a',5,.005) for a in(-.035,0,.035)]+[rod((s*.06,.012,.02),(s*.06,.008,-.03),.009,'8a4a2a',5,.005)]
out('Robin',ms,M)
# ---- parrot
def pa(p): d=ell(p,(0,.27,.0),(.145,.185,.150)); d=su(d,ell(p,(0,.475,.045),(.128,.122,.125)),.07); q=np.stack([p[...,0],p[...,1],p[...,2]*1.7],-1); d=su(d,cap(q,(0,.17,-.10*1.7),(0,.015,-.33*1.7),.058,.030)*.75,.04); return su(d,cap(p,(0,.58,.04),(0,.665,-.03),.034,.010),.03)
def pac(v,N):
    c=mix(base(v,'e8432f'),H('ff7a48'),smooth(.35,.7,noise(v,8,3))*.5); t=smooth(-.13,-.20,v[:,2]); c=mix(c,H('2f7fe0'),t); c=mix(c,H('ffd23a'),smooth(.10,.02,v[:,1])*t); return mix(c,H('fff4e2'),smooth(.072,.060,np.hypot(np.abs(v[:,0])-.082,(v[:,1]-.490)))*(v[:,2]>.06))
def paw(p): q=mir(p); return su(ell(q,(.150,.290,-.01),(.028,.110,.110)),cap(q,(.150,.24,-.07),(.105,.115,-.215),.036,.012),.03)
def pawc(v,N): t=v[:,1]-.45*(v[:,2]); return mix(mix(mix(base(v,'2f7fe0'),H('57c25a'),smooth(.255,.265,t)),H('ffd23a'),smooth(.305,.315,t)),H('e8432f'),smooth(.350,.360,t))
ms=[clay(pa,(-.17,-.02,-.40),(.17,.70,.19),.0165,pac),clay(paw,(-.20,.09,-.25),(.20,.42,.13),.0145,pawc),clay(lambda p:su(cap(p,(0,.475,.15),(0,.455,.215),.044,.030),cap(p,(0,.455,.215),(0,.395,.215),.030,.006),.02),(-.06,.37,.09),(.06,.54,.27),.0095,lambda v,N:mix(base(v,'4a4450'),H('8a8494'),smooth(.2,.9,N[:,1])))]+eyes(.076,.500,.135,.036,(.45,.1,1))
for s in(-1,1): ms+=[pipe([(s*.055,.11,.02),(s*.06,.02,.03)],.016,'8a7a80',5)]+[rod((s*.06,.012,.03),(s*.06+a,.008,.09-abs(a)*.4),.012,'8a7a80',5,.006) for a in(-.035,0,.035)]
out('Parrot',ms)
# ---- chameleon: takes his time
TA=[(0,.17+0*0,-.20)]+[(0,.155+.105*k*np.sin(a)+.02,-.345-.105*k*np.cos(a)*1.) for a,k in((-2.6,1.),(-1.9,1.),(-1.2,1.),(-.4,.98),(.4,.92),(1.2,.84),(2.0,.72),(2.8,.58),(3.7,.44),(4.6,.30))]
def cm(p):
    q=mir(p); d=ell(p,(0,.225,-.02),(.100,.115,.205)); d=su(d,ell(p,(0,.265,.245),(.105,.090,.125)),.06); d=su(d,cap(np.stack([p[...,0]*1.8,p[...,1],p[...,2]],-1),(0,.32,.20),(0,.425,.11),.055,.020)*.7,.03); d=su(d,ell(q,(.090,.300,.265),(.062,.062,.062)),.012)
    R=np.linspace(.070,.022,len(TA))
    t=None
    for i in range(len(TA)-1): e=cap(p,TA[i],TA[i+1],R[i],R[i+1]); t=e if t is None else np.minimum(t,e)
    d=su(d,t,.02)
    for z,o in((.10,.05),(-.12,-.03)): d=su(d,cap(q,(.07,.17,z),(.155,.10,z+o),.036,.028),.03); d=su(d,cap(q,(.155,.10,z+o),(.110,.022,z+o+.02),.028,.030),.015)
    return np.maximum(d,-p[...,1])-.010*np.maximum(0,np.cos(p[...,2]*70))*smooth(.02,.0,np.abs(p[...,0]))*smooth(.24,.30,p[...,1])
def cmc(v,N): c=mix(base(v,'4fb84a'),H('b8e85a'),smooth(.16,.32,v[:,1])*.7); c=mix(c,H('28a8a0'),smooth(.45,.85,np.sin(v[:,2]*34+v[:,1]*14))*(v[:,2]<.16)*.8); c=mix(c,H('ffd23a'),smooth(.62,.75,puffs(v,12,4))*.8*(v[:,2]<.2)); return mix(c,H('ff9f6a'),cheeks(v,.075,.225,.32,.045)*.8)
ms=[clay(cm,(-.20,0,-.50),(.20,.47,.40),.0155,cmc)]+[bead((s*.135,.312,.290),.036,(s*1.,.15,.55)) for s in(-1,1)]+[sm((-.075,.225,.335),(0,.205,.40),(.075,.225,.335),.0075,'2a5a30')]
out('Chameleon',ms)
# ---- mole, with his good glasses
M=Masker()
def ml(p): q=mir(p); d=ell(p,(0,.215,-.01),(.190,.215,.175)); d=su(d,ell(p,(0,.345,.075),(.145,.130,.140)),.07); return su(d,cap(p,(0,.315,.18),(0,.305,.265),.060,.034),.04)-.007*(fz(p)-.5)
def mlc(v,N): c=mix(base(v,'6a5566'),H('8a7284'),smooth(.35,.65,fz(v))*.7); return mix(c,H('c9b3bd'),smooth(.115,.085,np.hypot(v[:,0],(v[:,1]-.17)*.75))*(v[:,2]>.05)*.8)
ms=[M(clay(ml,(-.23,0,-.21),(.23,.50,.32),.0175,mlc)),ball((0,.310,.300),(.040,.034,.032),tone('ff8a94'),.012)]
for s in(-1,1):
    ms+=[bead((s*.071,.392,.196),.036,(s*.2,.1,1)),xf(ring(.058,.0095,'e9b54a',26,7),rot('y',s*10)@rot('x',80),(s*.071,.392,.243)),bend([(s*.128,.392,.226),(s*.152,.398,.16),(s*.152,.398,.05)],.008,'e9b54a',6,4)]
    ms.append(clay(lambda p,s=s:su(su(ell(p,(s*.195,.150,.13),(.062,.070,.040)),cap(p,(s*.220,.13,.15),(s*.262,.078,.185),.022,.011),.012),su(cap(p,(s*.192,.115,.155),(s*.208,.055,.195),.022,.011),cap(p,(s*.162,.12,.15),(s*.150,.062,.19),.022,.011),.004),.012),(s*.20-.09,.025,.07),(s*.20+.09,.24,.22),.0090,lambda v,N:mix(base(v,'ffa9a4'),H('fff2e4'),smooth(.085,.065,v[:,1]))))
    ms.append(clay(lambda p,s=s:np.maximum(ell(p,(s*.10,.02,.12),(.065,.035,.095)),-p[...,1]),(s*.10-.08,0,.01),(s*.10+.08,.06,.23),.0135,lambda v,N:base(v,'ffa9a4')))
ms.append(sm((-.017,.398,.250),(0,.412,.256),(.017,.398,.250),.008,'e9b54a')); out('Mole',ms,M)
# ---- caterpillar
cols=('9ad044','c4e25c'); ms=[]; P=[(0,.095+.09*max(0,np.sin(i*1.05))*(i<5),-.44+.145*i) for i in range(6)]
for i,q in enumerate(P):
    ms.append(ball(q,(.098,.092,.090),tone(cols[i%2],3,.12),.0145)); ms+=[decal(q,(.098,.092,.090),(s*.55,.835,0),circle(.27,14),'ff9f43',.002,2) for s in(-1,1)]
    for s in(-1,1): ms.append(ball((s*.062,q[1]-.085,q[2]),(.024,.026,.024),tone('5f8a2a'),.013))
hd=(0,.235,.39); ms+=[ball(hd,(.135,.125,.120),lambda v,N:mix(tone('b4db50',3,.10)(v,N),H('ff9c8a'),cheeks(v,.085,.205,.475,.045)*.9),.0165)]+eyes(.055,.265,.480,.046)+[sm((-.035,.188,.503),(0,.155,.515),(.035,.188,.503),.0075)]
for s in(-1,1): ms+=[bend([(s*.045,.34,.38),(s*.065,.43,.39),(s*.105,.475,.42)],[.012,.011,.009],'5f8a2a',5),ball((s*.11,.482,.425),.026,tone('ff9f43'),.012)]
out('Caterpillar',ms)
# ---- seahorse
P=[(.02,.70,.05),(0,.62,-.03),(0,.52,-.05),(0,.42,.0),(0,.32,.035),(0,.22,.0),(0,.13,-.055),(0,.065,-.03),(0,.06,.045),(0,.105,.075),(0,.135,.04)]; R=[.06,.070,.080,.115,.110,.072,.048,.038,.032,.026,.018]; P[0]=(0,.70,.04)
def sh(p):
    d=None
    for i in range(len(P)-1): e=cap(p,P[i],P[i+1],R[i],R[i+1]); d=e if d is None else (su(d,e,.03) if i<7 else np.minimum(d,e))
    d=su(d,ell(p,(0,.715,.055),(.085,.082,.095)),.03); d=su(d,cap(p,(0,.70,.12),(0,.675,.235),.036,.026),.025); d=su(d,ell(p,(0,.672,.245),(.034,.034,.022)),.01); return d-.008*np.cos(p[...,1]*75)*smooth(.62,.55,p[...,1])
def shc(v,N): c=mix(base(v,'ff9a56'),H('ffd884'),smooth(.02,.10,v[:,2])*smooth(.62,.5,v[:,1])); c=mix(c,H('e06a3a'),smooth(-.55,-.95,np.cos(v[:,1]*75))*smooth(.62,.55,v[:,1])*.5); return mix(c,H('ff7a8a'),cheeks(v,.062,.675,.12,.035)*.8)
ms=[clay(sh,(-.13,.01,-.18),(.13,.83,.29),.0145,shc)]+[bead((s*.062,.735,.095),.036,(s*1.,.1,.7)) for s in(-1,1)]
for i,(y,z,a) in enumerate(((.80,.05,75),(.795,.0,105),(.76,-.035,140),(.68,-.075,165),(.60,-.105,175))): ms.append(rod((0,y-.01,z),(0,y+np.sin(np.radians(a))*.055,z+np.cos(np.radians(a))*.055),.020,'e06a3a',6,.004))
ms.append(petal((0,.44,-.09),(0,.35,-1),(1,0,0),.17,.09,lambda t:H('ffd884')*(1-t)+H('ff7a5a')*t,.10,0,6)); ms+=[petal((s*.09,.44,.0),(s*1,.35,-.6),(0,.4,1),.11,.05,lambda t:H('ffd884')*(1-t)+H('ff7a5a')*t,.12,0,6) for s in(-1,1)]; out('Seahorse',ms)
# ---- teddy
def td(p): q=mir(p); d=ell(p,(0,.225,0),(.160,.180,.140)); d=su(d,ell(p,(0,.485,.02),(.160,.145,.140)),.03); d=su(d,ell(q,(.125,.600,.0),(.060,.060,.034)),.02); d=su(d,ell(p,(0,.450,.135),(.070,.056,.050)),.02); d=su(d,cap(q,(.13,.32,.02),(.225,.20,.09),.050,.048),.02); return su(d,cap(q,(.10,.085,.06),(.150,.075,.215),.064,.066),.02)-.007*(fz(p)-.5)
def tdc(v,N):
    c=mix(base(v,'c98d4f'),H('a96f38'),smooth(.35,.68,fz(v))*.55); q=np.abs(v[:,0]); f=smooth(.10,.075,np.hypot(v[:,0],(v[:,1]-.225)*.85))*(v[:,2]>.09); f=np.maximum(f,smooth(.062,.045,np.hypot(v[:,0],v[:,1]-.45))*(v[:,2]>.14)); f=np.maximum(f,smooth(.040,.028,np.hypot(q-.127,v[:,1]-.602))*(v[:,2]>.018)); f=np.maximum(f,smooth(.045,.033,np.hypot(q-.150,v[:,1]-.075))*(v[:,2]>.262))
    c=mix(c,H('f7dcae'),f); return mix(c,H('ff9c8a'),cheeks(v,.105,.445,.125,.040)*.7)
ms=[clay(td,(-.30,0,-.17),(.30,.68,.30),.0175,tdc),ball((0,.478,.186),(.026,.019,.016),tone('3a2014'),.008)]+eyes(.066,.515,.145,.030)+[sm((-.028,.432,.187),(0,.412,.190),(.028,.432,.187),.006)]
ms+=[petal((0,.345,.145),(s,.12,0),(0,0,1),.115,.052,lambda t:H('e0453a')*(1-t*.2),.45,0,6) for s in(-1,1)]+[ball((0,.345,.155),(.026,.026,.022),tone('b8332a'),.011)]; out('Teddy',ms)

# ================================================================ treasures
gold=lambda c0='ffcf3a',c1='c98312':(lambda v,N:mix(mix(base(v,c0),H(c1),smooth(.35,-.65,N[:,1])*.8),H('fff6c4'),smooth(.70,.98,N[:,1])*.6+smooth(.86,.97,N@np.array((.45,.55,.70)))*.7))
# golden acorn
cp=lambda v,N:mix(gold('d9962a','8a5210')(v,N),H('7a4508'),smooth(.0,-.7,np.sin(np.arctan2(v[:,0],v[:,2])*9+v[:,1]*42)*np.sin(np.arctan2(v[:,0],v[:,2])*9-v[:,1]*42)+.2)*.5)
ac=[lathe(soft([(0,.0),(.018,.012),(.055,.050),(.125,.12),(.165,.22),(.165,.31),(.15,.36)],3),gold(),36),lathe(soft([(0,.315),(.17,.315),(.17,.315),(.203,.340),(.200,.385),(.165,.445),(.10,.490),(.03,.505),(.03,.505),(.028,.57),(.028,.57),(0,.575)],8),cp,54)]
out('GoldAcorn',[xf(merge(ac),rot('z',14),(.04,.05,0),1.15)])
# lost button
def bt(p): r=np.hypot(p[...,0],p[...,1]); z=np.abs(p[...,2]); d=np.maximum(r-.27,z-.035)-.012; d=su(d,np.hypot(r-.255,p[...,2])-.045,.02); h=np.hypot(np.abs(p[...,0])-.068,np.abs(p[...,1])-.068)-.034; return ss(d,h,.012)
ms=[clay(bt,(-.33,-.33,-.08),(.33,.33,.08),(.0165,.0165,.013),lambda v,N:mix(tone('4aa0d8',3,.14)(v,N),H('c4ecff'),smooth(.215,.225,np.hypot(v[:,0],v[:,1]))*.35+smooth(.86,.97,N@np.array((.4,.55,.73)))*.6))]
ms+=[bend([(.068,.068,.02),(.0,.0,.06),(-.068,-.068,.02)],.014,'ffd24a',6),bend([(-.068,.068,.02),(.0,.0,.075),(.068,-.068,.02)],.014,'ffd24a',6),bend([(.068,.068,-.02),(.17,.11,-.10),(.29,.07,-.12),(.37,-.01,-.09),(.44,-.02,-.04)],.012,'ffd24a',6)]
out('Button',[xf(merge(ms),rot('x',-14),(0,.36,0))])
# fallen star: fast asleep
ms=[cushion(starline(.415,.575,.17,.30,6,2),[(0,.128,0),(.12,.128,0),(.22,.1275,1),(.32,.127,1),(.42,.126,2),(.52,.1245,4),(.62,.122,7),(.72,.117,12),(.82,.110,20),(.91,.094,38),(.965,.070,58),(.992,.036,78),(1,0,90)],lambda v,N:mix(gold('ffe04a','f2a020')(v,N),H('ff9c7a'),cheeks(v,.125,-.030,.10,.055)*.9))]
arc=lambda x,y,w,h,z:[(x+w*t,y-h*(1-t*t),z) for t in np.linspace(-1,1,10)]
for s in(-1,1): ms.append(pipe(arc(s*.082,.046,.036,.026,.1275),.0105,'4a2c1c',8))
ms.append(pipe(arc(0,-.036,.030,.022,.1275),.0095,'4a2c1c',8)); out('FallenStar',[xf(merge(ms),rot('z',-8),(0,.36,0))])
# singing shell
def rib(p): a=np.arctan2(p[...,0],p[...,1]+.02); return a,np.hypot(p[...,0],p[...,1]+.02)
def cs(p):
    a,r=rib(p); R=.40-.055*np.abs(a)**2.4-.012*np.cos(a*13); bow=.115*np.sqrt(np.clip(1-(r/.43)**2,0,1))+.014*np.cos(a*13)*smooth(.06,.25,r); d=(np.hypot(np.maximum(np.maximum(r-R,(np.abs(a)-1.32)*r)+.016,0),np.maximum(np.abs(p[...,2]-bow+.02)-.008,0))-.016)*.62
    return su(d,ell(p,(0,.030,.050),(.115,.045,.040)),.05)
def csc(v,N): a,r=rib(v); c=mix(base(v,'ffd9c4'),H('ff8f8a'),smooth(.10,.40,r)); c=mix(c,H('fff4e6'),smooth(.012,.004,np.abs((r%.085)-.042))*.5*smooth(.12,.2,r)); c=mix(c,H('d9606a'),smooth(-.35,-.95,np.cos(a*13))*smooth(.08,.2,r)*.6); return c
out('Shell',[xf(merge([clay(cs,(-.45,-.06,-.06),(.45,.44,.15),(.0115,.0115,.0085),csc),ball((0,.035,.135),.050,lambda v,N:mix(base(v,'fff6ee'),H('d9c4e8'),smooth(.3,-.8,N[:,1])),.013)]),rot('z',7)@rot('x',-12),(0,.03,0),1.1)])
# golden leaf (a maple's)
ml_=[(0,.42),(.036,.335),(.085,.345),(.070,.235),(.100,.172),(.160,.212),(.207,.268),(.247,.250),(.355,.300),(.312,.205),(.360,.160),(.270,.113),(.205,.058),(.270,.036),(.350,-.018),(.262,-.056),(.262,-.122),(.160,-.112),(.050,-.138)]
O_=np.array(ml_+[(0,-.105)]+[(-x,y) for x,y in ml_[:0:-1]])-np.array((0,.03)); lw=lambda x,y:.24*x*x-.035*np.sin((y+.03)*6)
r_=[.012]*len(ml_); r_[4]=r_[12]=.040; r_[3]=r_[5]=r_[11]=r_[13]=.03; r_=r_+[.03]+r_[:0:-1]
ms=[cushion(dense(rounded(O_,r_,4,2),.03),[(0,.013,0)]+[(t,.013,0) for t in(.2,.4,.6,.78,.90)]+[(.955,.0115,25),(.985,.008,55),(1,0,90)],lambda v,N:mix(base(v,'ffd23a'),H('f28a1e'),smooth(.15,.42,np.hypot(v[:,0],v[:,1]))),lw)]
for s in(-1,1):   # the veins, painted on both sides
    for (ax,ay),(bx,by),r in[((0,-.13),(0,.350),.0080)]+[((0,-.12),(k*.312,.238),.0072) for k in(-1,1)]+[((0,-.12),(k*.300,-.050),.0066) for k in(-1,1)]+[((0,.17),(k*.060,.272),.0048) for k in(-1,1)]+[((k*.160,.064),(k*.196,.196),.0048) for k in(-1,1)]+[((k*.200,.110),(k*.312,.122),.0048) for k in(-1,1)]+[((k*.150,-.085),(k*.232,-.136),.0048) for k in(-1,1)]:
        t=np.linspace(0,1,14)[:,None]; ms.append(stripe(np.array((ax,ay))*(1-t)+np.array((bx,by))*t,r*(1-.75*t[:,0]),.0148,'fff3b0',lw,side=s))
ms.append(bend([(0,-.10,.02),(.004,-.17,.03),(.040,-.29,.04)],[.013,.013,.018],'d98a1e',8)); out('GoldLeaf',[xf(merge(ms),rot('x',-12),(0,.30,0))])
# silver bell with a bow
sil=lambda v,N:mix(mix(base(v,'aebbd2'),H('66769c'),smooth(.45,-.5,N[:,1])*.7+smooth(.30,.0,np.abs(N[:,0]+.45))*.45+smooth(.16,.0,np.abs(N[:,0]-.72))*.35),H('ffffff'),smooth(.86,.97,N@np.array((.45,.5,.74)))*.9)
ms=[lathe([(.235,.06),(.265,.05),(.275,.075),(.235,.12),(.185,.20),(.165,.32),(.130,.41),(.06,.455),(0,.465)],sil,24),lathe([(.225,.075),(.15,.20),(.12,.35),(0,.40)],'4a5470',16),ball((0,.075,0),.058,gold('ffcf3a'),.016),ring(.200,.012,'ffcf3a',24,6,None,(0,.165,0))]
for s in(-1,1): ms+=[petal((0,.485,.01),(s,.42,0),(0,0,1),.20,.085,lambda t:H('e0453a')*(1-t*.15),.45,.0,8),petal((0,.475,.02),(s*.55,-1,.15),(0,.1,1),.20,.045,lambda t:H('c9382f')*(1-t*.1),.22,.0,6)]
ms.append(ball((0,.49,.02),(.045,.042,.040),tone('b8332a'),.014)); out('Bell',[xf(merge(ms),rot('z',9),(0,.02,0))])
# marble
def mball(n=60,m=60):   # its swirls run along the lines of the ball, so they stay crisp
    e=np.pi*np.arange(1,m)/m; y=-np.cos(e); f=2*np.pi*np.arange(n)[None]/n-2.6*y[:,None]; s=np.sin(e)[:,None]; q=np.concatenate([[(0,-1.,0)],np.stack([np.sin(f)*s,np.broadcast_to(y[:,None],f.shape),np.cos(f)*s],-1).reshape(-1,3),[(0,1.,0)]])
    a=1+np.arange((m-1)*n).reshape(m-1,n); b=np.roll(a,-1,1); F=np.concatenate([np.stack([np.zeros(n,int),a[0],b[0]],-1),np.stack([a[:-1],a[1:],b[1:]],-1).reshape(-1,3),np.stack([a[:-1],b[1:],b[:-1]],-1).reshape(-1,3),np.stack([np.full(n,len(q)-1),b[-1],a[-1]],-1)]); v=q*.235+np.array((0,.25,0)); return v,q,np.clip(mb(v,q),0,1),fixw(v,q,F)
def mb(v,N): q=(v-np.array((0,.25,0)))/.235; a=np.arctan2(q[:,0],q[:,2])+q[:,1]*2.6; w=np.sin(a*3); c=mix(base(v,'8fdcf2'),H('2a7fd0'),smooth(.2,-.9,N[:,1])*.8); c=mix(c,H('ff6a8a'),smooth(.60,.78,w)*smooth(.98,.7,np.abs(q[:,1]))); c=mix(c,H('ffe04a'),smooth(-.66,-.84,w)*smooth(.98,.7,np.abs(q[:,1]))); return mix(c,H('ffffff'),smooth(.55,.98,-N@np.array((.4,.5,-.75)))*.25)
out('Marble',[mball(),decal((0,.25,0),.235,(.42,.62,.66),circle(.31,26),'ffffff',.0015,4),decal((0,.25,0),.235,(-.05,.90,.50),circle(.075,14),'ffffff',.0015,1)])
# lucky penny, with a frog on it
def fr(x,y): return np.minimum(np.minimum(np.hypot(x/1.35,(y+.015))-.068,np.hypot(np.abs(x)-.062,y-.060)-.036),9)
def cn(p): r=np.hypot(p[...,0],p[...,1]); d=np.maximum(r-.285,np.abs(p[...,2])-.028)-.010; d=su(d,np.hypot(r-.272,p[...,2]*.8)-.034,.012); f=np.maximum(fr(p[...,0]/1.35,p[...,1]/1.35)*1.35,np.abs(p[...,2])-.046); return su(d,f,.010)
def cnc(v,N): r=np.hypot(v[:,0],v[:,1]); f=fr(v[:,0]/1.35,v[:,1]/1.35)*1.35; c=mix(gold('f2a05a','a4562a')(v,N),H('8a4420'),smooth(.020,.006,np.abs(f-.006))*.55); x,y=np.abs(v[:,0]),v[:,1]; c=mix(c,H('6b3216'),(np.hypot(x-.084,y-.084)<.020)*.9+smooth(.010,.005,np.abs(y+.050-.35*(x*1.)**1.6*1.6))*(x<.075)*.9); return c
out('Coin',[xf(clay(cn,(-.33,-.33,-.075),(.33,.33,.075),(.0125,.0125,.011),cnc),rot('x',-10),(0,.36,0))])
# golden scarab
def sb(p): q=mir(p); d=ell(p,(0,.13,-.05),(.20,.125,.235)); d=su(d,ell(p,(0,.125,.17),(.165,.095,.095)),.015); d=su(d,ell(p,(0,.105,.265),(.105,.065,.070)),.015); d=ss(d,cap(p,(0,.27,-.30),(0,.27,.09),.010),.02); return d
def sbc(v,N): c=gold('ffc93a','b87412')(v,N); q=np.abs(v[:,0]); c=mix(c,H('2ab5a8'),smooth(.055,.045,np.hypot((q-.10)*1.,(v[:,2]+.05)*.42))*(v[:,1]>.12)); c=mix(c,H('2a62c8'),smooth(.028,.020,np.abs(v[:,2]-.17))*(np.abs(v[:,0])<.12)*(v[:,1]>.12)); return mix(c,H('7a4508'),smooth(.010,.005,q)*(v[:,2]<.09)*(v[:,1]>.12)*.9+smooth(.012,.005,np.abs(v[:,2]-.095+.2*q*q))*(v[:,1]>.1)*.8)
ms=[clay(sb,(-.24,0,-.32),(.24,.29,.36),.0145,sbc),ball((0,.20,.355),.060,lambda v,N:mix(base(v,'ff7a3a'),H('ffd24a'),smooth(-.2,.9,N[:,1])),.016)]
for s in(-1,1): ms+=[pipe([(s*.08,.115,.30),(s*.105,.16,.36),(s*.055,.20,.385)],[.018,.017,.012],gold('e8a92a'),6)]+[pipe([(s*.15,.09,z),(s*.28,.12,z+a),(s*.31,.012,z+a*1.7)],[.024,.020,.012],gold('e8a92a'),6) for z,a in((.10,.05),(-.06,-.02),(-.19,-.07))]
out('GoldBeetle',ms)
# sky feather
sp=lambda t: np.array((.16*np.sin(t*1.7)-.05,.04+.66*t,.05*np.sin(t*3))); ms=[pipe([sp(t) for t in np.linspace(0,1,12)],np.linspace(.016,.004,12),'fff6e4',6)]
for s in(-1,1):
    n=17
    for i in range(n):
        t=.20+.78*i/(n-1); w=.165*np.sin(np.pi*min(1,(t-.12)*1.02))**.6+.02; q=sp(t); c0,c1=(H('5aa8e8'),H('d9f3ff')) if i%5 else (H('fff6e4'),H('ffffff')); k=smooth(.70,.9,t); c0=c0*(1-k)+H('3a62b8')*k
        if i in(6,11) and s>0: w*=.72
        ms.append(petal(q,(s*1,.85+.5*t,.10),(0,-.1,1),w*1.15,.034,(lambda c0,c1:lambda u:c0*(1-u)+(c0*.55+c1*.45)*u)(c0,c1),.16,.0,6))
out('Feather',[xf(merge(ms),rot('z',-12),(.02,0,0),1.05)])
# cave jewel: a cut stone
n=8; A=[2*np.pi*(i+.5)/n for i in range(n)]; B=[2*np.pi*i/n for i in range(n)]; P1=lambda a,r,y:(np.cos(a)*r,y,np.sin(a)*r); F=[[P1(a,.135,.50) for a in A[::-1]]]; cols=[]
for i in range(n):
    j=(i+1)%n; F+=[[P1(A[i],.135,.50),P1(A[j],.135,.50),P1(B[j],.225,.43)],[P1(A[i],.135,.50),P1(B[i],.225,.43),P1(B[j],.225,.43)],[P1(B[i],.225,.43),P1(B[j],.225,.43),P1(A[i],.275,.345)],[P1(B[j],.225,.43),P1(A[i],.275,.345),P1(A[j],.275,.345)],[P1(A[i],.275,.345),P1(A[j],.275,.345),P1(B[j],.165,.19)],[P1(A[i],.275,.345),P1(B[i],.165,.19),P1(B[j],.165,.19)],[P1(B[i],.165,.19),P1(B[j],.165,.19),(0,.02,0)]]
V,N,c,T_=poly(F,'ffffff'); o=((V-np.array((0,.32,0)))*N).sum(1)<0; N=np.where(o[:,None],-N,N); rr=np.random.RandomState(8); k=np.floor(noise(N,3.1,7)*7)/7; c=mix(mix(np.tile(H('9a5af0'),(len(V),1)),H('ff8ae0'),k),H('4ad8f2'),smooth(.35,-.6,N[:,1])*.7); c=mix(c,H('ffffff'),smooth(.80,.95,N@np.array((.4,.6,.69)))*.85); out('Gem',[xf((V,N,np.clip(c,0,1),fixw(V,N,T_)),rot('z',8),(0,.0,0),1.12)])
# rusty key
rs=lambda v,N:mix(mix(base(v,'b9793f'),H('7a4a2a'),smooth(.35,.7,noise(v,11,4))),H('ffd9a0'),smooth(.86,.97,N@np.array((.4,.55,.73)))*.6+smooth(.72,.80,noise(v,19,8))*.3)
def ky(p):
    r=np.hypot(p[...,0],p[...,1]-.50); d=np.minimum(np.hypot(np.hypot(np.abs(p[...,0])-.075,p[...,1]-.495)-.072,p[...,2])-.028,np.hypot(np.hypot(p[...,0],p[...,1]-.605)-.072,p[...,2])-.028); d=su(d,cap(p,(0,.43,0),(0,.06,0),.034,.032),.02); d=su(d,ell(p,(0,.40,0),(.060,.024,.060)),.01)
    q=np.maximum(np.maximum(np.abs(p[...,1]-.115)-.055,np.abs(p[...,0]-.085)-.075),np.abs(p[...,2])-.020)-.006; q=np.maximum(q,-(np.maximum(np.abs(p[...,1]-.115)-.014,.095-p[...,0]))); return su(d,q,.008)
ms=[clay(ky,(-.20,-.0,-.075),(.20,.74,.075),.0125,rs)]+[petal((0,.425,.045),(s,.25,.1),(0,0,1),.13,.055,lambda t:H('4aa0d8')*(1-t*.2),.4,0,6) for s in(-1,1)]+[petal((0,.42,.045),(s*.5,-1,.2),(0,.1,1),.14,.030,lambda t:H('3a86ba')*(1-t*.1),.2,0,6) for s in(-1,1)]+[ball((0,.427,.055),.026,tone('2f6f9e'),.010)]
out('Key',[xf(merge(ms),rot('z',12),(.05,0,0))])
# golden ticket
tz=lambda x,y:-.035*np.sin(x*7)
bite=[(.37-.055*np.cos(a),.055*np.sin(a)) for a in np.radians(np.linspace(75,-75,9))]; rt=[(.37,.185),(.37,.053)]+bite+[(.37,-.053),(.37,-.185)]; rr_=[.024,.012]+[.003]*9+[.012,.024]; O_=dense(rounded(rt+[(-x,-y) for x,y in rt],rr_+rr_,3,1),.035)
ms=[cushion(O_,[(0,.015,0)]+[(t,.015,0) for t in(.14,.28,.42,.56,.70,.84,.94)]+[(.972,.0135,25),(.991,.0095,55),(1,0,90)],lambda v,N:gold('ffd84a','d9921e')(v,N),tz)]
f_=dense(rounded([(-.308,-.143),(.308,-.143),(.308,.143),(-.308,.143)],.02,4,1),.035)
for s in(-1,1):
    ms+=[stripe(f_,.0052,.0165,'b8620f',tz,True,s),patch(starline(.108,.60,.12,.10,4,2),.0165,'e0453a',tz,s)]
    ms+=[stripe([(x,y-.011),(x,y+.011)],.0048,.0165,'b8620f',tz,side=s) for x in(-.245,.245) for y in np.linspace(-.108,.108,6)]
out('Ticket',[xf(merge(ms),rot('z',14)@rot('x',-8),(0,.33,0))])

# ================================================================ more hats (0.47 = as wide as a frog's crown; they sit at y = 0)
def hatout(n,parts): save(n,parts)
# party hat
def swirl(prof,turn,n=45,every=5):   # a paper cone with crisp stripes winding round it
    P=[]; q=[np.array(p,float) for p in prof]; A=2*np.pi*np.arange(n)/n; V=[];N=[];C=[];F=[]; k=len(q)
    for g in range(n):   # each strip has its own colour
        col='ffe04a' if (g//every)%3==1 else 'ff6a9a'; b=len(V)*0+sum(len(x) for x in V); v=[];m=[]
        for i,(r,y) in enumerate(q):
            d=q[min(i+1,k-1)]-q[max(i-1,0)]; nn=np.array((d[1],-d[0])); nn/=max(np.linalg.norm(nn),1e-9)
            for a in(A[g],A[g]+2*np.pi/n): a=a-turn*y; v.append((np.cos(a)*r,y,np.sin(a)*r)); m.append((np.cos(a)*nn[0],nn[1],np.sin(a)*nn[0]))
        v,m=np.array(v),np.array(m); V.append(v); N.append(m); C.append(tone(col,2,.10)(v,m)); i=2*np.arange(k-1); F+=[np.stack([i,i+1,i+2],-1)+b,np.stack([i+1,i+3,i+2],-1)+b]
    V,N,C,F=np.concatenate(V),np.concatenate(N),np.concatenate(C),np.concatenate(F); return V,N,np.clip(C,0,1),fixw(V,N,F)
ms=[swirl([(.215,-.03),(.218,.0)]+[(.218-.204*t,.52*t) for t in np.linspace(.08,1,12)]+[(0,.53)],2.6/3*2*np.pi)]
for i in range(26): a=i*2.4; ms.append(ball((np.cos(a)*.028,.545+.03*np.sin(i*1.7),np.sin(a)*.028),.024,tone(('ffffff','8fdcf2','ffe04a')[i%3]),.013))
for i in range(18): a=2*np.pi*i/18; ms.append(ball((np.cos(a)*.215,-.015,np.sin(a)*.215),.026,tone(('ffffff','8fdcf2')[i%2]),.014))
hatout('HatParty',[('Hat',(0,0,0),xf(merge(ms),rot('x',-4),(0,.022,.012)))])
# ringmaster's topper
ms=[lathe([(0,.0),(.20,.0),(.33,.012),(.375,.045),(.38,.06),(.36,.05),(.31,.030),(.205,.030),(.205,.030),(.200,.10),(.212,.26),(.248,.42),(.248,.42),(.235,.435),(0,.43)],tone('d8342e',2,.12),28),lathe([(.206,.032),(.212,.032),(.209,.105),(.203,.108)],gold('ffcf3a'),28)]
O3=np.array((-.77,0,.64)); T3=np.array((.64,0,.77)); c3=O3*.222+np.array((0,.085,0))
for l,w,k,o,q in((.285,.050,-.34,.25,'ffe04a'),(.235,.045,.26,.30,'8fdcf2')): ms.append(petal(c3+O3*(.004 if k<0 else .012),np.array((0,1,0))+T3*k+O3*o,O3,l,w,(lambda q:lambda t:H('fffaf0')*(1-t)+H(q)*t)(q),.24,.10,8))
ms.append(ball(c3+O3*.010+np.array((0,-.012,0)),(.024,.024,.020),gold('ffcf3a'),.012))
hatout('HatRingmaster',[('Hat',(0,0,0),merge(ms))])
# captain's cap
ms=[lathe([(.225,-.02),(.232,.0),(.228,.095),(.228,.095),(0,.095)],tone('2a3f6e',2,.10),26),lathe([(.225,.090),(.285,.130),(.315,.185),(.290,.225),(.18,.245),(0,.250)],lambda v,N:mix(tone('fffaf0',2,.05)(v,N),H('c9d3e6'),smooth(.2,-.7,N[:,1])*.7),28),
brim(np.radians(np.linspace(-84,84,45)),.215,lambda a:.215+.132*np.cos(a*90/84)**.62,lambda x,z:.006-.34*max(z-.15,0),.013,lambda v,N:mix(base(v,'1c2436'),H('5a6c94'),smooth(.5,.95,N[:,1])*.5)),
 ring(.230,.013,'ffcf3a',26,6,None,(0,.022,0))]
G_=gold('ffcf3a'); an_=[rod((0,-.060,0),(0,.052,0),.0105,G_,8),xf(ring(.0185,.0075,G_,16,7),rot('x',90),(0,.074,0)),rod((-.036,.030,0),(.036,.030,0),.0085,G_,8),bend([(-.064,-.012,0),(-.050,-.046,0),(0,-.066,0),(.050,-.046,0),(.064,-.012,0)],[.007,.0105,.0115,.0105,.007],G_,8,4)]+[ball((s*.064,-.010,0),(.0165,.0165,.012),G_,.006) for s in(-1,1)]
ms.append(xf(merge(an_),rot('x',12),(0,.135,.300)))
hatout('HatCaptain',[('Hat',(0,0,0),merge(ms))])
# propeller beanie
cl=('ff5a4a','ffd23a','3fa9e8','7ccb4a'); 
def pbc(v,N): a=(np.arctan2(v[:,0],v[:,2])/(2*np.pi)*8)%8; i=np.floor(a).astype(int)%4; c=np.stack([H(x) for x in cl])[i]; return mix(np.clip(c*(1+.10*N[:,1])[:,None],0,1),H('fff6e4'),smooth(.030,.018,np.abs(a-np.round(a)))*.5)
ms=[lathe([(.228,.0),(.235,.03),(.215,.12),(.155,.195),(.07,.235),(0,.243)],pbc,48),ring(.230,.022,'fff6e4',30,7,None,(0,.012,0)),ball((0,.245,0),(.034,.022,.034),tone('ff5a4a'),.013),rod((0,.25,0),(0,.335,0),.013,'e9e4da',7)]
pr=[petal((0,.342,0),(s,.0,0),(0,1,s*.45),.215,.050,(lambda c:lambda t:H(c))(c),.18,0,8) for s,c in((-1,'ffd23a'),(1,'ff5a4a'))]+[ball((0,.345,0),.026,tone('3fa9e8'),.011)]
hatout('HatPropeller',[('Hat',(0,0,0),merge(ms)),('Prop',(0,.342,0),merge(pr))])
# explorer's helmet
kh=lambda v,N:mix(tone('e6cd96',2,.10)(v,N),H('b99a5e'),smooth(.013,.006,np.abs(((np.arctan2(v[:,0],v[:,2])/(2*np.pi)*6)%1)-.5)*np.hypot(v[:,0],v[:,2]))*(v[:,1]>.10)*.7)
ms=[xf(lathe([(0,.0),(.23,.0),(.33,-.022),(.36,-.030),(.355,-.010),(.29,.022),(.236,.045),(.232,.12),(.20,.20),(.12,.262),(.04,.283),(0,.285)],kh,36,wob=lambda V:V+np.c_[0*V[:,0],.62*np.maximum(-V[:,2]-.17,0)*(np.hypot(V[:,0],V[:,2])>.24),0*V[:,0]]),None,(0,0,.0),(1,1,1.12)),xf(ring(.233,.020,'8a5a30',26,6,None,(0,.058,0)),None,(0,0,0),(1,1,1.12)),ball((0,.288,0),(.034,.020,.036),tone('b99a5e'),.012)]
ms+=[xf(ring(.052,.014,'5a4636',14,6),rot('x',90),(s*.062,.085,.275)) for s in(-1,1)]+[ball((s*.062,.085,.272),(.044,.044,.014),lambda v,N:mix(base(v,'7ad0f2'),H('ffffff'),smooth(.10,.13,v[:,1])*.8),.010) for s in(-1,1)]
hatout('HatExplorer',[('Hat',(0,0,0),merge(ms))])
