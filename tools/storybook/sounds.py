# Chapter 2 sounds, made from scratch.
import numpy as np, soundfile as sf, os
from scipy.signal import butter,sosfilt
R=44100; OUT='snd'; os.makedirs(OUT,exist_ok=True); rng=np.random.RandomState(1)
T=lambda s: np.arange(int(R*s))/R
def bp(x,lo,hi,o=2): return sosfilt(butter(o,[lo/(R/2),min(hi,R*.49)/(R/2)],'band',output='sos'),x)
def lp(x,f,o=2): return sosfilt(butter(o,f/(R/2),'low',output='sos'),x)
def env(t,a,d): return np.minimum(t/a,1)*np.exp(-np.maximum(t-a,0)/d)
def save(n,x,g=.8,fade=.01):
    k=int(R*fade); x=x.copy(); x[-k:]*=np.linspace(1,0,k); x=x/np.abs(x).max()*g; sf.write(f'{OUT}/{n}.ogg',x.astype(np.float32),R,format='OGG',subtype='VORBIS'); print(n,round(len(x)/R,2),'s',os.path.getsize(f'{OUT}/{n}.ogg')//1024,'KB')
def loop(x,s):   # cross-fade the end into the start
    k=int(R*s); y=x[k:].copy(); w=np.linspace(0,1,k); y[-k:]=y[-k:]*np.sqrt(1-w)+x[:k]*np.sqrt(w); return y
sw=lambda f0,f1,t: 2*np.pi*np.cumsum(f0+(f1-f0)*(t/t[-1]))/R
# a page turning: a swish of paper, then it settles
t=T(.95); n=rng.randn(len(t)); swish=bp(n,900,7000)*np.exp(-((t-.30)/.14)**2)*(1+.5*np.sin(2*np.pi*31*t)*rng.rand()); crk=np.zeros(len(t))
for i in range(26): k=int(R*(.10+.55*rng.rand())); m=int(R*.006); crk[k:k+m]+=rng.randn(m)*np.exp(-np.arange(m)/m*4)*rng.rand()*.8
flap=lp(n,500)*np.exp(-((t-.66)/.035)**2)*2.6+bp(n,1500,5000)*np.exp(-((t-.67)/.03)**2)*.6; save('PageTurn',swish+bp(crk,1200,9000)*.8+flap,.6)
# a lawnmower, going round and round
t=T(3.4); f=46; ph=2*np.pi*f*t+.5*np.sin(2*np.pi*.7*t); putt=(np.maximum(0,np.sin(ph))**6-.15)*1.2; x=lp(putt,420)+.45*np.sin(ph*2)*.4+.35*np.sin(ph*.5)*.5+bp(rng.randn(len(t)),700,3800)*(.12+.10*np.maximum(0,np.sin(ph*.5)))+.10*np.sin(2*np.pi*f*9*t+np.sin(ph))*.5; save('Mower',loop(x,.4),.6,.0001)
# ring ring!
t=T(1.15); x=np.zeros(len(t))
for at in(.0,.085,.17,.255,.52,.605,.69,.775):
    u=t-at; m=u>=0; 
    for fr,a,d in((2640,1,.16),(3480,.6,.11),(5290,.35,.07),(7040,.15,.04)): x[m]+=a*np.sin(2*np.pi*fr*u[m])*np.exp(-u[m]/d)
save('BikeBell',x,.55)
# a gust
t=T(4.4); n=rng.randn(len(t)); slow=np.interp(t,np.linspace(0,4.4,12),rng.rand(12)); w=bp(n,180,700)*(.6+.6*slow)+bp(n,700,1500)*(.10+.35*slow**2)+.0; save('Wind',loop(w,.5),.6,.0001)
# jaws
t=T(.42); x=bp(rng.randn(len(t)),700,5200)*env(t,.001,.022)*1.6+np.sin(sw(420,130,t))*env(t,.002,.06)+.5*bp(rng.randn(len(t)),1800,8000)*env(np.maximum(t-.045,0),.001,.014)*(t>.045)+.35*np.sin(sw(160,70,t))*env(t,.004,.16); save('Snap',x,.85)
# a bat
t=T(.36); x=np.zeros(len(t))
for at,f0,f1,l in((0,5200,7600,.06),(.09,6900,4700,.07),(.20,5600,8200,.05)): m=(t>=at)&(t<at+l); u=t[m]-at; x[m]+=np.sin(sw(f0,f1,u)+.8*np.sin(2*np.pi*210*u))*np.sin(np.pi*u/l)
save('BatSqueak',x,.35)
# bubbles
t=T(.75); x=np.zeros(len(t))
for i in range(8): at=.03+i*.075+rng.rand()*.03; f0=360+rng.rand()*420; l=.05+rng.rand()*.05; m=(t>=at)&(t<at+l); u=t[m]-at; x[m]+=np.sin(sw(f0,f0*(1.7+rng.rand()*.6),u))*np.sin(np.pi*u/l)**.7*(.5+.5*rng.rand())
save('Bubbles',x,.55)
# crunch, crunch: a mouthful of log
t=T(.95); x=np.zeros(len(t))
for at in(0,.27,.55):
    for i in range(34): k=int(R*(at+rng.rand()**1.6*.17)); m=int(R*(.004+.010*rng.rand())); m=min(m,len(x)-k); x[k:k+m]+=rng.randn(m)*np.exp(-np.arange(m)/max(m,1)*4)*(.4+rng.rand())
    u=t-at; q=u>=0; x[q]+=.7*np.sin(2*np.pi*95*u[q])*np.exp(-u[q]/.05)
save('Crunch',bp(x,60,6500,1),.85)
# fireworks: whistle, boom, crackle
t=T(2.3); up=t<.55; x=np.zeros(len(t)); x[up]+=.16*np.sin(sw(900,2300,t[up]))*np.sin(np.pi*t[up]/.55)**.6; u=np.maximum(t-.58,0); b=(t>.58); x+=b*(1.5*np.sin(2*np.pi*(62*u+14*(1-np.exp(-u*9))))*np.exp(-u/.22)+lp(rng.randn(len(t)),900)*np.exp(-u/.16)*1.6+bp(rng.randn(len(t)),900,6000)*np.exp(-u/.07)*.7); cr=np.zeros(len(t))
for i in range(150): k=int(R*(.75+1.35*rng.rand()**.8)); m=int(R*.004); m=min(m,len(t)-k); cr[k:k+m]+=rng.randn(m)*np.exp(-np.arange(m)/m*4)*rng.rand()
x+=bp(cr,2200,11000)*1.1*np.exp(-np.maximum(t-1.0,0)/.7); save('Firework',x,.75)
# photo mode's shutter: a click, a tiny whirr, a clack
t=T(.34); x=np.zeros(len(t)); 
for at,f,a in((0,2100,1.),(.115,1500,.85)): u=t-at; m=u>=0; x[m]+=a*(np.sin(2*np.pi*f*u[m])*np.exp(-u[m]/.006)*.5+rng.randn(m.sum())*np.exp(-u[m]/.004)+.8*np.sin(2*np.pi*240*u[m])*np.exp(-u[m]/.018))
x=bp(x,140,9000,1)+bp(rng.randn(len(t)),1200,4200)*np.exp(-((t-.07)/.028)**2)*.10; save('Shutter',x,.6)
