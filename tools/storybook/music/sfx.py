# sfx.py: cute sounds for Frogs-N-Logs, made from scratch (and jingles played by the same band as the music).
from band import *
OUT='sfx'; os.makedirs(OUT,exist_ok=True); rng=np.random.RandomState(7); T=lambda s:np.arange(int(R*s))/R
def env(t,a,d): return np.minimum(np.maximum(t,0)/a,1)*np.exp(-np.maximum(t-a,0)/d)
def sw(f0,f1,t,k=1.): return 2*np.pi*np.cumsum(f0+(f1-f0)*(np.clip(t/t[-1],0,1)**k))/R
def noise(t): return rng.randn(len(t))
def save(n,x,peak=.8,fade=.012,room=None,wet=.2):
    x=np.asarray(x,float); 
    if room: v=fftconvolve(np.pad(x,(0,int(R*min(1.6,len(ROOMS[room])/R*.6)))),ROOMS[room][:,0]); x=np.pad(x,(0,int(R*min(1.6,len(ROOMS[room])/R*.6)))); x=x+v[:len(x)]*wet
    k=max(1,int(R*fade)); x[-k:]*=np.linspace(1,0,k); x=x/np.abs(x).max()*peak; sf.write(f'{OUT}/{n}.ogg',x.astype(np.float32),R,format='OGG',subtype='VORBIS'); print(f'{n} {len(x)/R:.2f}s {os.path.getsize(f"{OUT}/{n}.ogg")//1024}KB',end='  ')
def loop(x,s): k=int(R*s); y=x[k:].copy(); w=np.linspace(0,1,k); y[-k:]=y[-k:]*np.sqrt(1-w)+x[:k]*np.sqrt(w); return y
def form(x,fs): return sum(g*bp(x,f/1.18,f*1.18,1) for f,g in fs)   # a voice: a few resonances
# ---- hopping about
t=T(.24); save('Hop',np.sin(sw(250,640,t,.55))*env(t,.006,.055)+.35*np.sin(sw(500,1280,t,.55))*env(t,.004,.03)+.10*bp(noise(t),900,4000)*env(t,.002,.02),.55)
t=T(.22); save('Land',np.sin(sw(190,85,t,.4))*env(t,.003,.045)+.30*lp(noise(t),900)*env(t,.002,.03)+.18*bp(noise(t),2200,6500)*env(t-.012,.01,.035),.5)
t=T(.55); w=np.sin(2*np.pi*(9+5*t/t[-1])*t); save('Boing',np.sin(sw(170,430,t,.6)+2.6*w*np.exp(-t/.22))*env(t,.004,.17)+.4*np.sin(2*sw(170,430,t,.6)+3*w*np.exp(-t/.2))*env(t,.004,.09),.7)
t=T(.38); save('Dash',bp(noise(t),500,1300)*np.sin(np.pi*np.clip(t/.34,0,1))**1.5*.9+bp(noise(t),1600,4200)*np.sin(np.pi*np.clip(t/.26,0,1))**2*.5+.25*np.sin(sw(420,980,t,.8))*np.sin(np.pi*np.clip(t/.22,0,1))**2,.5)
t=T(.62); fl=.6+.4*np.sin(2*np.pi*13*t); save('Glide',bp(noise(t),700,2600)*np.sin(np.pi*t/t[-1])**1.2*fl+.18*np.sin(sw(500,760,t))*np.sin(np.pi*t/t[-1])**2,.4)
t=T(.26); save('Thwip',np.sin(sw(380,1750,t,.7))*np.where(t<.10,np.minimum(t/.004,1),np.exp(-(t-.10)/.018))*.7+bp(noise(t),1500,6500)*env(t,.002,.03)*.5+np.sin(sw(1100,420,t))*env(t-.12,.004,.025)*.6,.6)
t=T(.20); g=np.sin(sw(520,170,t,.45))*env(t,.004,.032)+.9*np.sin(sw(240,560,t,.8))*env(t-.065,.006,.036); save('Gulp',lp(g,2600)+.12*bp(noise(t),700,2400)*env(t,.002,.02),.7)
# ---- a thumb-piano note: the fly combo plays a tune with it (C5, retuned in the game)
n=[(0.,.8,72,100)]; x=sampled(n,GM['kalimba'],dur=1.2)[:int(R*.9)].mean(1); y=sampled([(0.,.8,84,64)],GM['marimba'],dur=1.2)[:int(R*.9)].mean(1); m=min(len(x),len(y)); save('Note',x[:m]/np.abs(x).max()+.30*y[:m]/np.abs(y).max(),.7,.2)
# ---- friends
def bark(f,l,seed,up=1.25):
    r=np.random.RandomState(seed); t=T(l+.05); hz=f*(1+(up-1)*np.sin(np.pi*np.clip(t/l,0,1))**.8); ph=np.cumsum(hz)/R; src=np.sign(np.sin(2*np.pi*ph))*.5+2*(ph%1)-1+r.randn(len(t))*.35; e=np.minimum(t/.006,1)*np.clip((l-t)/l,0,1)**.8; sweep=np.clip(t/l,0,1); y=form(src,((780,1.),(1500,.8),(2700,.35)))*(1-.5*sweep)+form(src,((520,.8),(1050,.7)))*sweep; return y*e
a=bark(430,.13,1); b=bark(470,.15,2,1.32); x=np.zeros(int(R*.52)); x[:len(a)]+=a; k=int(R*.215); x[k:k+len(b)]+=b*1.1; save('Bark',x,.7,room='room',wet=.12)
t=T(.62); u=t/t[-1]; hz=np.interp(u,(0,.18,.55,1),(520,780,700,430)); ph=np.cumsum(hz*(1+.008*np.sin(2*np.pi*6*t)))/R; src=2*(ph%1)-1+.12*noise(t); m_=np.interp(u,(0,.25,.6,1),(0,1,.8,0)); save('Meow',(form(src,((420,1.),(2300,.5)))*(1-m_)+form(src,((950,1.),(1500,.8),(2900,.35)))*m_)*np.minimum(t/.04,1)*np.clip((t[-1]-t)/.16,0,1),.6,room='room',wet=.12)
t=T(1.35); u=t/t[-1]; hz=np.interp(u,(0,.22,.72,1),(300,560,545,380)); ph=np.cumsum(hz*(1+.006*np.sin(2*np.pi*5*t)))/R; src=np.sin(2*np.pi*ph)+.45*np.sin(4*np.pi*ph)+.16*np.sin(6*np.pi*ph)+.03*noise(t); save('Awoo',src*np.minimum(t/.09,1)*np.clip((t[-1]-t)/.4,0,1),.55,room='hall',wet=.3)
def hoot(f,l): t=T(l); return (np.sin(sw(f*.96,f,t,.3))+.18*np.sin(2*sw(f*.96,f,t,.3))+.06*bp(noise(t),300,1200))*np.minimum(t/.05,1)*np.clip((l-t)/.10,0,1)
x=np.zeros(int(R*1.35)); 
for at,f,l in((0,392,.17),(.27,392,.15),(.50,466,.62)): h=hoot(f,l); k=int(R*at); x[k:k+len(h)]+=h
save('Hoot',x,.6,room='hall',wet=.35)
# ---- the turtle
t=T(2.7); u=t; inn=np.sin(np.pi*np.clip(u/1.05,0,1))**1.3; out_=np.sin(np.pi*np.clip((u-1.25)/1.3,0,1))**1.2; rat=np.maximum(0,np.sin(2*np.pi*np.cumsum(27+5*inn)/R))**3; save('Snore',form(noise(t)*rat,((190,1.2),(420,1.),(880,.4)))*inn*2.2+(.5*bp(noise(t),500,1500)*.5+.25*np.sin(sw(620,470,t))*(u>1.25))*out_*.55,.55)
t=T(1.25); hz=np.interp(t,(0,.3,1.25),(62,88,54)); ph=np.cumsum(hz*(1+.03*noise(t)))/R; src=2*(ph%1)-1; gr=.55+.45*np.sin(2*np.pi*31*t); save('Growl',form(src*gr+.4*noise(t)*gr,((180,1.2),(430,1.),(900,.5),(1900,.2)))*np.minimum(t/.08,1)*np.clip((1.25-t)/.5,0,1),.8,room='room',wet=.2)
# ---- things that happen
t=T(.62); w=noise(t); sl=np.sin(sw(420,1300,t,1.4)+6*np.sin(2*np.pi*26*t)); save('Slurp',(bp(w,900,3600)*(.4+.6*np.maximum(0,np.sin(2*np.pi*26*t)))*.8+.30*sl)*np.minimum(t/.05,1)*np.where(t<.42,1,np.exp(-(t-.42)/.02))+np.sin(sw(330,150,t))*env(t-.45,.004,.05)*.8,.6)
x=np.zeros(int(R*1.5)); 
for i,(p,at) in enumerate(((84,0),(88,.07),(91,.14),(96,.21),(100,.30))): t=T(1.1); f=440*2**((p-69)/12); y=(np.sin(2*np.pi*f*t)+.35*np.sin(2*np.pi*f*2.76*t)*np.exp(-t/.10)+.12*np.sin(2*np.pi*f*5.4*t)*np.exp(-t/.04))*np.exp(-t/.34)*np.minimum(t/.002,1); k=int(R*at); x[k:k+len(y)]+=y[:len(x)-k]*(.75+.05*i)
save('Pearl',x,.5,room='hall',wet=.35)
t=T(.30); save('Fwump',lp(noise(t),700)*env(t,.012,.045)*1.4+np.sin(sw(150,95,t))*env(t,.006,.05)+.35*bp(noise(t),2500,7000)*env(t-.01,.004,.02),.6)
t=T(.95); gl=sum(np.sin(sw(f,f*1.7,T(.07)))[None,:].repeat(1,0)[0]*0 if False else 0 for f in(1,)); x=bp(noise(t),300,1500)*np.sin(np.pi*np.clip(t/.8,0,1))*(.6+.4*np.sin(2*np.pi*(7+10*t)*t)); 
for i in range(11): at=.05+.07*i; l=.055; m=(t>=at)&(t<at+l); q=t[m]-at; f=260+45*i+90*rng.rand(); x[m]+=.9*np.sin(2*np.pi*(f*q+f*3*q*q))*np.sin(np.pi*q/l)
save('Drain',x,.65,room='cave',wet=.25)
x=np.zeros(int(R*.85))
for i in range(7): t=T(.05); k=int(R*(.02+.105*i)); y=bp(noise(t),2600,9000)*env(t,.001,.010)+.5*bp(noise(t),900,2200)*env(t,.001,.006); x[k:k+len(y)]+=y*(.7+.3*(i%2))
t=T(.85); save('Sprinkler',x+.22*bp(noise(t),3000,9000)*np.sin(np.pi*np.clip(t/.85,0,1)),.45)
t=T(.75); save('LampOn',bp(noise(t),1500,5000)*env(t,.0005,.003)*1.6+np.sin(2*np.pi*180*t)*env(t,.001,.012)+.35*(np.sin(2*np.pi*1175*t)+.5*np.sin(2*np.pi*1760*t))*env(t-.03,.01,.16),.5)
x=np.zeros(int(R*.62))
for i in range(11): t=T(.05); f=420+700*rng.rand(); y=np.sin(sw(f,f*.6,t))*env(t,.0008,.008)+.7*bp(noise(t),1200,5000)*env(t,.0005,.004); k=int(R*(.5*rng.rand()**1.3)); x[k:k+len(y)]+=y*(.5+.5*rng.rand())
save('Popcorn',x,.6)
t=T(.34); save('BalloonPop',bp(noise(t),500,7000)*env(t,.0005,.018)*1.5+np.sin(sw(700,190,t,.3))*env(t,.001,.03)+.25*np.sin(sw(2100,2900,t))*env(t-.06,.02,.05),.6)
t=T(.72); ph=np.cumsum(np.interp(t,(0,.3,.72),(11,26,9)))/R; tick=np.maximum(0,np.sin(2*np.pi*ph))**24; save('Creak',form(tick*(1+.4*noise(t)),((420,1.),(880,.9),(1650,.5)))*np.sin(np.pi*np.clip(t/.72,0,1))**.7,.6)
t=T(.5); save('Ouchie',np.sin(sw(720,300,t,.7)+1.5*np.sin(2*np.pi*17*t))*env(t,.008,.15)+.3*np.sin(2*sw(720,300,t,.7))*env(t,.006,.08),.6)
t=T(.10); save('Tok',(np.sin(2*np.pi*640*t)*np.exp(-t/.016)+.6*np.sin(2*np.pi*1510*t)*np.exp(-t/.007)+.25*bp(noise(t),1500,6000)*np.exp(-t/.003))*np.minimum(t/.0006,1),.6)
t=T(.13); save('TokBack',(np.sin(2*np.pi*430*t)*np.exp(-t/.022)+.5*np.sin(2*np.pi*1020*t)*np.exp(-t/.009)+.2*bp(noise(t),1200,5000)*np.exp(-t/.003))*np.minimum(t/.0006,1),.6)
# ---- jingles, played by the band
def jingle(n,parts,l,peak=.8,room='room',wet=.22):
    x=np.zeros((int(R*l),2))
    for inst,notes,db,kw in parts:
        y=CUSTOM[inst](notes,l) if inst in CUSTOM else sampled(notes,0,font=FL,drum=True,dur=l) if inst=='kit' else sampled(notes,GM[inst],dur=l,**kw); y=y[:len(x)]; g=10**((db-active(y))/20); x[:len(y)]+=y*g
    save(n,x.mean(1),peak,.25,room,wet)
N=lambda text,b,v=92,g=.9:[(i*b,d*b*g,p,v) for i,d,p in text]
hop=[(0,.5,76),(.5,.5,79),(1,.5,76),(1.5,.5,72),(2,1.4,84)]
jingle('LevelUp',[('marimba',N(hop,.2),-16,{}),('glock',[(a,e,p+12,v) for a,e,p,v in N(hop,.2)],-24,{}),('uke',[(q+.018*i,q+.35+.5*(q>.3),p,80) for q in(0,.2,.4) for i,p in enumerate((64,67,72,76))],-19,{}),('bass',[(0,.18,48,90),(.2,.38,43,84),(.4,.9,36,95)],-17,{}),('frog',[(.82,.95,50,80),(.98,1.2,57,95)],-22,{})],1.5)
fan=[(0,.5,76),(.5,.5,79),(1,.5,76),(1.5,.5,72),(2,.5,77),(2.5,.5,81),(3,.5,77),(3.5,.5,74),(4,.66,79),(4.66,.66,83),(5.33,.66,86),(6,3,88)]; CH=[(0,(60,64,67)),(1,(57,60,65)),(2,(55,59,65)),(3,(60,64,67,72))]
jingle('Win',[('trumpet',N(fan,.155,96,.8),-17,{}),('clarinet',[(a,e,p-12,v) for a,e,p,v in N(fan,.155)],-20,{}),('glock',[(a,e,p+12,v) for a,e,p,v in N(fan[-4:],.155)],-24,{}),('uke',[(k*.31+.015*i,k*.31+.28+(1. if k==3 else 0),p,84) for k,c in CH for i,p in enumerate(c)],-20,{}),('tuba',[(0,.25,36,92),(.31,.55,41,88),(.62,.86,43,90),(.93,2.,36,98)],-17,{}),('kit',[(i*.0775,i*.0775+.05,38,60+3*i) for i in range(12)]+[(.93,1.4,49,96),(.93,1.1,36,100)],-22,{}),('frog',[(1.75,1.9,50,84),(1.92,2.2,57,98)],-22,{})],2.7)
jingle('GameOver',[('bassoon',[(0,.24,52,88),(.27,.51,51,86),(.54,.78,50,84),(.81,1.75,43,92)],-15,dict(cc={11:112})),('clarinet',[(0,.24,67,72),(.27,.51,66,70),(.54,.78,65,68),(.81,1.75,64,72)],-20,{}),('pizz',[(0,.2,48,88),(.27,.45,47,84),(.54,.7,46,82),(.81,1.2,36,96)],-18,{}),('frog',[(1.45,1.62,45,84),(1.66,2.0,40,90)],-20,{})],2.2)
jingle('PowerUp',[('kalimba',[(i*.055,i*.055+.4,p,86+2*i) for i,p in enumerate((67,72,76,79,84,88))],-17,{}),('glock',[(i*.055+.03,i*.055+.5,p,70) for i,p in enumerate((79,84,88,91,96,100))],-23,{}),('harp',[(i*.03,i*.03+.5,p,70) for i,p in enumerate((60,64,67,72,76,79,84,88,91))],-22,{})],1.05,.7,'hall',.25)
jingle('Star',[('celesta',[(0,.5,84,90),(.09,.6,91,96)],-17,{}),('glock',[(.09,.6,96,70)],-23,{})],.8,.6,'hall',.25)
jingle('Turn',[('harp',[(i*.028,i*.028+.6,p,58+2*i) for i,p in enumerate((55,60,62,64,67,72,74,76,79,84,86,88))],-18,{}),('celesta',[(.42,1.1,91,64),(.55,1.3,96,60)],-23,{})],1.5,.5,'hall',.3)
# ---- all round you (loops)
def bed(n,s,f,x=1.2,g=.5): t=T(s+x); y=loop(f(t),x); save(n,y,g,.0001)
def rain(t):
    y=bp(noise(t),1200,9000,1)*.16*(1+.25*np.interp(t,np.linspace(0,t[-1],9),rng.rand(9)))+lp(noise(t),420)*.10
    for i in range(int(t[-1]*46)): l=int(R*.03); k=rng.randint(0,len(t)-l); q=np.arange(l)/R; f=900+2600*rng.rand(); y[k:k+l]+=np.sin(2*np.pi*f*q*(1+q*9))*np.exp(-q/.005)*(.05+.30*rng.rand()**4)
    return y
bed('Rain',11,rain,g=.55)
def stream(t):
    y=bp(noise(t),350,1500,1)*.10+bp(noise(t),1500,5000,1)*.05
    for i in range(int(t[-1]*30)): l=int(R*(.03+.05*rng.rand())); k=rng.randint(0,len(t)-l); q=np.arange(l)/R; f=320+760*rng.rand(); y[k:k+l]+=np.sin(2*np.pi*(f*q+f*4*q*q))*np.sin(np.pi*q/q[-1])*(.04+.16*rng.rand()**2)
    return y
bed('Stream',10,stream,g=.5)
def drips(t):
    y=lp(noise(t),260)*.02
    for i in range(17): l=int(R*.12); k=rng.randint(0,len(t)-l); q=np.arange(l)/R; f=700+1300*rng.rand(); y[k:k+l]+=np.sin(2*np.pi*f*q*(1+.5*np.clip(q/.03,0,1)))*np.exp(-q/.02)*(.3+.7*rng.rand())
    v=fftconvolve(np.concatenate([y,y]),ROOMS['cave'][:,0])[len(y):2*len(y)]; return y*.5+v*.5
bed('Drips',12,drips,g=.5)
def deep(t):
    y=lp(noise(t),240)*.5*(1+.4*np.sin(2*np.pi*t*2/12.2))+bp(noise(t),240,700,1)*.05
    for i in range(int(t[-1]*3.2)):
        at=rng.rand()*(t[-1]-.6)
        for j in range(rng.randint(2,6)): l=int(R*(.03+.03*rng.rand())); k=int(R*(at+.06*j)); q=np.arange(l)/R; f=280+520*rng.rand(); y[k:k+l]+=np.sin(2*np.pi*(f*q+f*6*q*q))*np.sin(np.pi*q/q[-1])*.10
    return y
bed('Underwater',12,deep,g=.5)
def birds(t):
    y=bp(noise(t),500,2400,1)*.012*(1+.6*np.sin(2*np.pi*t/6.1))
    for i in range(15):
        at=rng.rand()*(t[-1]-1.); f=2300+1900*rng.rand(); kind=rng.randint(3); vol=.10+.45*rng.rand()**2; n=rng.randint(2,6)
        for j in range(n):
            l=.05+.07*rng.rand() if kind else .035; k=int(R*(at+j*(.13 if kind else .062))); q=T(l); g=f*(1+(.25,-.22,.10)[kind]*(q/l)*(1 if j%2 else -.6)); w=np.sin(2*np.pi*np.cumsum(g)/R)*np.sin(np.pi*q/l)*vol
            if k+len(w)<len(y): y[k:k+len(w)]+=w
    v=fftconvolve(np.concatenate([y,y]),ROOMS['hall'][:,0])[len(y):2*len(y)]; return y+v*.25
bed('Birds',14,birds,g=.45)
def night(t):
    y=np.zeros(len(t))
    for f,rate,duty,v,ph in((4300,2.1,.36,.20,0),(4720,1.7,.30,.14,.4),(3900,2.6,.25,.09,.7)): g=((t*rate+ph)%1<duty)*np.maximum(0,np.sin(2*np.pi*31*t))**.6; y+=np.sin(2*np.pi*f*t)*lp(g.astype(float),220,1)*v*(.7+.3*np.sin(2*np.pi*t/5+ph*9))
    for i in range(9):   # far-off peepers
        at=rng.rand()*(t[-1]-.4); q=T(.16); f=rng.choice((1050,1180,1320)); w=np.sin(sw(f*.9,f*1.12,q))*np.sin(np.pi*q/.16)*(.05+.12*rng.rand()); k=int(R*at); y[k:k+len(w)]+=w
    return y
bed('Crickets',12,night,g=.35)
def breeze(t): s=np.interp(t,np.linspace(0,t[-1],10),rng.rand(10)); c=np.sin(2*np.pi*5200*t)*(np.maximum(0,np.sin(2*np.pi*44*t))**2)*np.clip(np.interp(t,np.linspace(0,t[-1],7),(0,0,1,.7,0,0,0)),0,1); return bp(noise(t),220,800,1)*(.3+.7*s)*.5+bp(noise(t),800,1800,1)*s**2*.16+c*.035
bed('Breeze',13,breeze,g=.45)
def crowd(t):
    y=np.zeros(len(t))
    for i in range(110): l=.10+.16*rng.rand(); q=T(l); f=130+190*rng.rand(); ph=np.cumsum(f*(1+.08*np.sin(np.pi*q/l)))/R; w=form(2*(ph%1)-1,((450+350*rng.rand(),1.),(1100+700*rng.rand(),.6)))*np.sin(np.pi*q/l); k=rng.randint(0,len(t)-len(q)); y[k:k+len(q)]+=w*(.2+.8*rng.rand())
    v=fftconvolve(np.concatenate([y,y]),ROOMS['hall'][:,0])[len(y):2*len(y)]; return lp(y*.4+v*.6,2600)
bed('Crowd',11,crowd,g=.35)
print()
