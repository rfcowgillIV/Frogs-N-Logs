# band.py: a tiny recording studio. Songs (songs.py) are written as notes and chords; this plays them with
# sampled instruments (FluidSynth + the MIT-licensed MuseScore_General and FluidR3 sound banks) and a few
# made from scratch here (a ukulele, a whistle, a ribbiting frog), then mixes and masters them.
import numpy as np, subprocess, os, re, mido, hashlib
from scipy.signal import lfilter, butter, sosfilt, fftconvolve
import pyloudnorm as pyln, soundfile as sf
R=44100; MS='/usr/share/sounds/sf3/MuseScore_General_Full.sf3'; FL='/usr/share/sounds/sf2/FluidR3_GM.sf2'; TMP='/tmp/band'; os.makedirs(TMP,exist_ok=True)
STEP={'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}; LEN={'w':4,'h':2,'q':1,'e':.5,'s':.25,'t':1/3,'T':2/3,'x':.125}
def pitch(s):
    m=re.match(r'([A-G])([#b]*)(-?\d)',s); return 12*(int(m[3])+1)+STEP[m[1]]+m[2].count('#')-m[2].count('b')
QUAL={'':(0,4,7),'m':(0,3,7),'7':(0,4,7,10),'m7':(0,3,7,10),'M7':(0,4,7,11),'6':(0,4,7,9),'m6':(0,3,7,9),'9':(0,4,7,10,14),'M9':(0,4,7,11,14),'m9':(0,3,7,10,14),'add9':(0,4,7,14),'sus4':(0,5,7),'sus2':(0,2,7),'dim':(0,3,6),'dim7':(0,3,6,9),'m7b5':(0,3,6,10),'aug':(0,4,8),'7b9':(0,4,7,10,13),'5':(0,7)}
def chord(s):   # -> root, tones, bass
    m=re.match(r'([A-G][#b]?)([^/]*)(?:/([A-G][#b]?))?$',s); r=pitch(m[1]+'0')%12; b=pitch(m[3]+'0')%12 if m[3] else r; return r,tuple((r+q)%12 for q in QUAL[m[2]]),b
class Song:
    def __init__(s,name,bpm,beats=4,swing=0.,seed=1,key=0): s.name,s.bpm,s.beats,s.swing,s.key=name,bpm,beats,swing,key; s.parts=[]; s.rng=np.random.RandomState(seed); s.at=0; s.bars=0; s.ch={}; s.notes_checked=[]
    # ---- writing
    def chords(s,text,bar=None):   # "C | Am | Dm G7 | C" (bars; several chords share the bar equally, or "C:3 G:1")
        bar=s.bars if bar is None else bar
        for i,b in enumerate(x for x in text.split('|') if x.strip()):
            cs=b.split(); t=0
            for c in cs:
                c,_,d=c.partition(':'); d=float(d) if d else s.beats/len(cs); s.ch[(bar+i)*s.beats+t]=(c,d); t+=d
            assert abs(t-s.beats)<1e-6,(s.name,'chords',b)
        s.bars=max(s.bars,bar+i+1); return bar
    def chord_at(s,beat):
        k=max((q for q in s.ch if q<=beat+1e-6),default=0); return s.ch[k][0]
    def spans(s,a,b):   # chords between two bars: (beat, length, name)
        return [(k,min(d,b*s.beats-k),c) for k,(c,d) in sorted(s.ch.items()) if a*s.beats<=k<b*s.beats-1e-6]
    def add(s,name,notes,inst,**kw): s.parts.append(dict(name=name,notes=notes,inst=inst,**kw))
    def line(s,text,bar,oct=0,tr=0,vel=84,check=True):   # a tune
        out=[]; bars=[x for x in text.split('|') if x.strip()]
        for i,b in enumerate(bars):
            t=0
            for tok in b.split():
                m=re.match(r'^((?:[A-G][#b]*-?\d\+?)+|r)([whqestTx])(\.?)([>~\'_^]*)$',tok); assert m,(s.name,'?',tok); d=LEN[m[2]]*(1.5 if m[3] else 1)
                if m[1]!='r':
                    for p in m[1].split('+'):
                        n=pitch(p)+12*oct+tr+s.key; beat=(bar+i)*s.beats+t
                        if '~' in m[4]: out.append((beat-.09,.09,n-1,vel*.7))
                        v=vel*(1.14 if '>' in m[4] else 1); g=.45 if "'" in m[4] else 1.04 if '_' in m[4] else None
                        out.append((beat,d,n,v,g)); 
                        if check: s.notes_checked.append((beat,d,n,name_of(n)))
                t+=d
            assert abs(t-s.beats)<1e-3,(s.name,'bar',i+1,b,t)
        return out
    # ---- comping
    def voice(s,c,lo,hi,n=3,near=None):   # a close voicing between lo and hi
        r,tones,b=chord(c); tones=[(q+s.key)%12 for q in tones]
        if len(tones)>n: tones=tones[1:] if n>=3 else [tones[1],tones[-1]]
        cand=[p for p in range(lo,hi+1) if p%12 in tones]; best=None
        for i in range(len(cand)):
            v=cand[i:i+n]
            if len(v)<n or v[-1]-v[0]>13 or len(set(q%12 for q in v))<min(n,len(tones)): continue
            cost=abs(np.mean(v)-(near if near is not None else (lo+hi)/2)); 
            if best is None or cost<best[0]: best=(cost,v)
        return best[1] if best else cand[:n]
    def bassnote(s,c,lo=36): p=(chord(c)[2]+s.key)%12; q=lo+(p-lo)%12; return q
    def rootnote(s,c,lo=36): p=(chord(c)[0]+s.key)%12; return lo+(p-lo)%12
    def comp(s,a,b,pattern,lo=55,hi=72,n=3,vel=62,gate=.5,roll=0.):   # pattern: list of (beat within the chord's bar, length, accent)
        out=[]; near=None
        for bar in range(a,b):
            for t,d,ac in pattern:
                beat=bar*s.beats+t; v=s.voice(s.chord_at(beat),lo,hi,n,near); near=np.mean(v)*.5+(lo+hi)/4
                for i,p in enumerate(v): out.append((beat+roll*i,d,p,vel*ac,gate))
        return out
    def bass(s,a,b,style='two',lo=36,vel=80,gate=.8):
        out=[]; sp=s.spans(a,b)
        for i,(k,d,c) in enumerate(sp):
            r=s.bassnote(c,lo); root=s.rootnote(c,lo); tones=[(q+s.key)%12 for q in chord(c)[1]]; fifth=root+(7 if 7 in [(q-root)%12 for q in tones] else 6); fifth-=12 if fifth>lo+13 else 0; nxt=s.bassnote(sp[(i+1)%len(sp)][2],lo)
            if style=='two':     # oom ... pah
                out.append((k,.9,r,vel))
                if d>=4: out.append((k+2,.9,fifth if r==root else root,vel*.92))
                elif d==3: pass
            elif style=='waltz': out.append((k,min(d,3)*.6,r if (int(k/s.beats)%2==0 or r!=root) else fifth,vel))
            elif style=='walk':
                n=int(d); line=[r]; third=root+min([(q-root)%12 for q in tones if (q-root)%12 in(3,4)] or [5]); pool=[third,fifth,root+9 if (root+9)%12 in tones or 1 else root+12]
                for j in range(1,n): line.append(pool[(j-1)%3] if j<n-1 else (nxt-1 if (int(k)//4)%2 else nxt+(2 if nxt<lo+10 else -1)))
                for j,p in enumerate(line): out.append((k+j,.92,p,vel*(1 if j%2==0 else .9)))
            elif style=='long': out.append((k,d*.98,r,vel))
            elif style=='pulse':
                for j in range(int(d*2)): out.append((k+j*.5,.42,r if j%4!=3 else r+12,vel*(1 if j%2==0 else .8)))
            elif style=='habanera':
                for t,p,v in((0,r,1),(1.5,fifth,.85),(2,r+12,.8),(3,fifth,.9)):
                    if t<d: out.append((k+t,.7,p,vel*v))
        return [(q[0],q[1],q[2],q[3],gate) for q in out]
    def arp(s,a,b,order,step=.5,lo=60,hi=84,n=4,vel=58,gate=.95):   # broken chords
        out=[]
        for bar in range(a,b):
            t=0;i=0
            while t<s.beats-1e-6:
                v=s.voice(s.chord_at(bar*s.beats+t),lo,hi,n); v=v+[q+12 for q in v]; o=order[i%len(order)]
                if o is not None: out.append((bar*s.beats+t,step,v[o],vel*(1.12 if t%1==0 else .94),gate))
                t+=step; i+=1
        return out
    def pad(s,a,b,lo=52,hi=72,n=3,vel=50): return [(k,d,p,vel,1.0) for k,d,c in s.spans(a,b) for p in s.voice(c,lo,hi,n)]
    def drums(s,a,b,**rows):   # rows: k36="x...x...", 1 bar each (any number of steps); capital = accent, o = soft
        out=[]
        for key,pat in rows.items():
            p=int(key[1:]); pats=pat.split('|')
            for bar in range(a,b):
                q=pats[(bar-a)%len(pats)].replace(' ',''); 
                for i,ch in enumerate(q):
                    if ch in 'xXo': out.append((bar*s.beats+i*s.beats/len(q),.2,p,{'x':78,'X':104,'o':46}[ch]))
        return out
    # ---- playing
    def swing_(s,t):
        if not s.swing: return t
        b=np.floor(t+1e-6); f=t-b; m=.5+s.swing; return b+(f/.5*m if f<.5 else m+(f-.5)/.5*(1-m))
    def sec(s,t): return s.swing_(t)*60/s.bpm
    def timed(s,part):
        r=s.rng; out=[]; gate0=part.get('gate',.9); loose=part.get('loose',.007); L=s.bars*s.beats
        for q in part['notes']:
            t,d,p,v=q[:4]; g=q[4] if len(q)>4 and q[4] is not None else gate0; a=s.sec(t)+r.randn()*loose; e=s.sec(t)+(s.sec(t+d)-s.sec(t))*g; v=np.clip(v*(1+r.randn()*.05)*(1+.05*np.sin(t/s.beats/4*2*np.pi)),8,125); out.append((max(a,0),max(e,a+.05),int(p),float(v)))
        return sorted(out)
    def length(s): return s.bars*s.beats*60/s.bpm
def name_of(n): return ['C','Db','D','Eb','E','F','Gb','G','Ab','A','Bb','B'][n%12]+str(n//12-1)
# ================================================================ instruments
def sampled(notes,prog,bank=0,font=MS,drum=False,cc=None,bend=None,dur=None):
    m=mido.MidiFile(ticks_per_beat=960); tr=mido.MidiTrack(); m.tracks.append(tr); ch=9 if drum else 0; ev=[]
    ev.append((0,0,mido.Message('control_change',channel=ch,control=0,value=bank))); ev.append((0,1,mido.Message('program_change',channel=ch,program=prog)))
    for k,v in (cc or {}).items(): ev.append((0,2,mido.Message('control_change',channel=ch,control=k,value=v)))
    for a,e,p,v in notes: ev.append((a,4,mido.Message('note_on',channel=ch,note=p,velocity=max(1,int(v))))); ev.append((e,3,mido.Message('note_off',channel=ch,note=p,velocity=40)))
    if dur: ev.append((dur,5,mido.Message('control_change',channel=ch,control=91,value=0)))
    ev.sort(key=lambda x:(x[0],x[1])); last=0
    for t,_,msg in ev: k=int(round(t*1920)); msg.time=k-last; last=k; tr.append(msg)     # 120 bpm: 1920 ticks a second
    f=f'{TMP}/{os.getpid()}'; m.save(f+'.mid'); subprocess.run(['fluidsynth','-ni','-q','-g','.7','-R','0','-C','0','-r',str(R),'-F',f+'.wav',font,f+'.mid'],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL); x,_=sf.read(f+'.wav',dtype='float32',always_2d=True); return x
def bp(x,lo,hi,o=2): return sosfilt(butter(o,[lo/(R/2),hi/(R/2)],'band',output='sos'),x,axis=0)
def hp(x,f,o=2): return sosfilt(butter(o,f/(R/2),'high',output='sos'),x,axis=0)
def lp(x,f,o=2): return sosfilt(butter(o,min(f,R*.49)/(R/2),'low',output='sos'),x,axis=0)
_ks={}
def pluck(p,v,dur,bright=.5,ring=.9965,seed=0):   # a plucked nylon string (Karplus-Strong), with the box of a ukulele round it
    key=(p,int(v/12),round(dur,1),bright,ring,seed%3)
    if key in _ks: return _ks[key]*v
    f=440*2**((p-69)/12); r=np.random.RandomState(seed%3+p); n=int(R*(dur+.35)); N=R/f-.5; k=int(N); fr=N-k; ex=np.zeros(n); b=r.uniform(-1,1,k+1); b=lp(b,1800+5200*bright*(.4+v/127*.8),1); pk=max(2,int(k*.18)); b=b-np.concatenate([np.zeros(pk),b[:-pk]])*.85; ex[:k+1]=b
    g=ring**(1 if p<70 else 1.3); a=np.zeros(k+3); a[0]=1; a[k]=-g*.5*(1-fr); a[k+1]=-g*.5; a[k+2]=-g*.5*fr; y=lfilter([1],a,ex); y=y+.9*bp(y,240,420,1)+.5*bp(y,520,800,1)+.15*bp(ex,900,3000,1); e=np.ones(n); rel=int(R*.30); e[-rel:]=np.linspace(1,0,rel)**2; y=y*e; y/=np.abs(y).max()+1e-9; _ks[key]=y; return y*v
def uke(notes,dur,bright=.55,ring=.9962,pan=.12):
    x=np.zeros((int(R*(dur+3)),2),np.float32); r=np.random.RandomState(4)
    for i,(a,e,p,v) in enumerate(notes):
        y=pluck(p,v,min(max(e-a,.12),2.2),bright,ring,i); k=int(a*R); q=pan*r.uniform(-1,1); m=min(len(y),len(x)-k)
        if m>0: x[k:k+m,0]+=y[:m]*(1-q); x[k:k+m,1]+=y[:m]*(1+q)
    return x/90
def whistle(notes,dur,breath=.10,vib=.0065):   # somebody whistling: slides between notes, a little wobble, a little air
    n=int(R*(dur+2)); f=np.zeros(n); amp=np.zeros(n); last=None
    for i,(a,e,p,v) in enumerate(notes):
        k0,k1=int(a*R),min(int(e*R),n-1); hz=440*2**((p-69)/12); nx=notes[i+1][0] if i+1<len(notes) else e+1; k2=min(int(min(nx,e+.12)*R),n-1); f[k0:k2]=hz
        if last is not None and a-last[1]<.14: s=min(int(.055*R),k1-k0); f[k0:k0+s]=last[0]+(hz-last[0])*(.5-.5*np.cos(np.linspace(0,np.pi,s)))
        else: s=min(int(.06*R),k1-k0); f[k0:k0+s]=hz*(1-.055*(1-np.linspace(0,1,s))**2)
        t=np.arange(k1-k0)/R; env=np.minimum(t/.035,1)*np.minimum((t[-1]-t)/.05+.02,1) if len(t) else t; amp[k0:k1]=np.maximum(amp[k0:k1],env*(.55+.45*v/110)*(1-.12*np.exp(-t*3))); last=(hz,e)
        t2=np.arange(k2-k0)/R; f[k0:k2]*=1+vib*np.sin(2*np.pi*5.4*t2+i)*np.clip((t2-.18)/.25,0,1)
    f=np.where(f<=0,1000,f); amp=lp(amp,30,1); ph=2*np.pi*np.cumsum(f)/R; w=np.random.RandomState(2).randn(n); y=np.sin(ph)+.045*np.sin(2*ph)+.018*np.sin(3*ph); air=bp(w,1400,5200,1)*.5; y=y*amp+air*amp*breath; return np.stack([y,y],1).astype(np.float32)*.35
def frog(notes,dur,seed=0):   # a small singing frog: brrrip!
    x=np.zeros((int(R*(dur+2)),2),np.float32); r=np.random.RandomState(seed)
    for a,e,p,v in notes:
        l=min(max(e-a,.09),.42); n=int(R*(l+.05)); t=np.arange(n)/R; u=np.clip(t/l,0,1); hz=440*2**((p-69)/12)*(1+.10*u**1.5); ph=np.cumsum(hz)/R; saw=2*((ph)%1)-1; pulse=np.maximum(0,np.cos(2*np.pi*ph))**6; rate=46+18*u; gr=.35+.65*(np.sin(2*np.pi*np.cumsum(rate)/R)>-.2); y=(pulse*.9+saw*.25)*lp(gr,320,1); y=bp(y,300,900,1)*1.3+bp(y,1100,2300,1)*(.6+.9*u)+bp(y,2600,3800,1)*.25; y*=np.minimum(t/.008,1)*np.clip((l+.03-t)/.04,0,1); y/=np.abs(y).max()+1e-9; k=int(a*R); m=min(n,len(x)-k); q=r.uniform(-.35,.35); x[k:k+m,0]+=(y*v/110*(1-q))[:m]; x[k:k+m,1]+=(y*v/110*(1+q))[:m]
    return x*.5
def drops(notes,dur,seed=3):   # a pitched drip: bloop
    x=np.zeros((int(R*(dur+2)),2),np.float32); r=np.random.RandomState(seed)
    for a,e,p,v in notes:
        n=int(R*.20); t=np.arange(n)/R; hz=440*2**((p-69)/12)*(1+.45*np.clip(t/.07,0,1)**2); y=np.sin(2*np.pi*np.cumsum(hz)/R)*np.exp(-t/.05)*np.minimum(t/.003,1); k=int(a*R); m=min(n,len(x)-k); q=r.uniform(-.6,.6); x[k:k+m,0]+=(y*v/110*(1-q))[:m]; x[k:k+m,1]+=(y*v/110*(1+q))[:m]
    return x*.5
CUSTOM={'uke':uke,'whistle':whistle,'frog':frog,'drops':drops}
GM=dict(piano=0,epiano=4,harpsi=6,clav=7,celesta=8,glock=9,musicbox=10,vibes=11,marimba=12,xylo=13,bells=14,dulcimer=15,organ=19,reed=20,accordion=21,harmonica=22,nylon=24,steel=25,jazzgtr=26,muted=28,bass=32,ebass=33,fretless=35,violin=40,viola=41,cello=42,contra=43,trem=44,pizz=45,harp=46,timp=47,strings=48,slow=49,choir=52,oohs=53,trumpet=56,trombone=57,tuba=58,mtrumpet=59,horn=60,brass=61,soprano=64,bari=67,oboe=68,corang=69,bassoon=70,clarinet=71,piccolo=72,flute=73,recorder=74,pan=75,bottle=76,shaku=77,ocarina=79,calliope=82,warm=89,halo=94,sitar=104,banjo=105,shami=106,koto=107,kalimba=108,fiddle=110,steeld=114,wood=115,taiko=116)
DRY=dict(rev=.12); 
def ir(sec,bright,seed):
    r=np.random.RandomState(seed); n=int(R*sec*1.3); t=np.arange(n)/R; y=r.randn(n,2)*np.exp(-6.9*t/sec)[:,None]; y=lp(y,bright,1)*.7+lp(y,bright*.35,1)*np.exp(-2*t)[:,None]; y=hp(y,180,1); y*=np.minimum(t/.012,1)[:,None]
    for d,g in((.011,.5),(.019,.42),(.027,.35),(.041,.28)): k=int(d*R); y[k,0]+=g*6; y[k+37,1]+=g*6
    return (y/np.sqrt((y**2).sum(0)))
ROOMS={'room':ir(.7,5200,1),'hall':ir(1.9,4800,2),'cave':ir(3.6,3600,3),'porch':ir(.45,6000,4),'water':ir(2.6,2600,5)}
meter=pyln.Meter(R)
def loud(x):
    try: v=meter.integrated_loudness(x)
    except Exception: v=-70
    return v if np.isfinite(v) else -70.
def active(x):   # loudness of the bits where it's playing
    b=int(R*.4); m=len(x)//b
    if m<2: return 20*np.log10(np.sqrt((x**2).mean())+1e-9)
    e=np.sqrt((x[:m*b]**2).reshape(m,-1).mean(1)); e=e[e>e.max()*.12]; return 20*np.log10(np.sqrt((e**2).mean())+1e-9)
def weigh(x): return active(hp(x,45,1)+.6*hp(x,1500,1))   # roughly how loud it seems (K-weighting, near enough)
def play(song,out,room='room',target=-17.,tail=3.5,stems=False,width=1.):
    L=song.length(); n=int(R*(L+tail)); mix=np.zeros((n,2),np.float64); wet=np.zeros((n,2),np.float64); rep=[]
    for part in song.parts:
        notes=song.timed(part); 
        if not notes: continue
        inst=part['inst']
        if inst in CUSTOM: x=CUSTOM[inst](notes,L,**part.get('opt',{}))
        elif inst=='kit': x=sampled(notes,part.get('prog',0),part.get('bank',128 if 0 else 0),part.get('font',FL),drum=True,dur=L+tail)
        else: x=sampled(notes,GM[inst],0,part.get('font',MS),cc=part.get('cc'),dur=L+tail)
        x=x[:n].astype(np.float64); x=np.pad(x,((0,n-len(x)),(0,0)))
        if part.get('hp'): x=hp(x,part['hp'])
        if part.get('lp'): x=lp(x,part['lp'])
        if part.get('trem'): f,dp=part['trem']; x=x*(1-dp*.5*(1+np.sin(2*np.pi*f*np.arange(n)/R)))[:,None]
        g=part.get('db',-10)-weigh(x); x*=10**(g/20); pan=part.get('pan',0); m=x.mean(1,keepdims=True); st=part.get('st',.6); x=m+(x-m)*st; x=x*np.array([np.cos((pan+1)*np.pi/4),np.sin((pan+1)*np.pi/4)])*1.414
        if part.get('echo'): t,fb,lv=part['echo']; k=int(t*60/song.bpm*R); y=x.copy()
        if part.get('echo'):
            e=np.zeros_like(x); s_=x.copy()
            for i in range(1,6): s_=lp(s_,4200,1)*fb; e[k*i:]+=(s_[:n-k*i][:,::-1] if i%2 else s_[:n-k*i]) if k*i<n else 0
            x=x+e*lv
        mix+=x; wet+=x*part.get('rev',.22); rep.append((part['name'],round(part.get('db',-10),1),len(notes)))
    v=np.stack([fftconvolve(wet[:,c],ROOMS[room][:,c])[:n] for c in(0,1)],1); y=mix+v; y=hp(y,34); y=y+.22*hp(y,3800,1); m=y.mean(1,keepdims=True); y=m+(y-m)*width
    # master: gentle glue, then a soft ceiling
    env=np.sqrt(lp((y**2).mean(1),6,1).clip(1e-9)); th=np.sqrt((y**2).mean())*1.5; gr=np.where(env>th,(th/env)**.35,1.); y*=gr[:,None]; y*=10**((target-loud(y))/20); c=.92; y=np.where(np.abs(y)>.6,np.sign(y)*(.6+(c-.6)*np.tanh((np.abs(y)-.6)/(c-.6))),y); f=int(R*min(tail,2.5)); y[-f:]*=(np.linspace(1,0,f)**1.5)[:,None]
    sf.write(out+'.wav',y.astype(np.float32),R); print(f'{song.name:18s} {L:6.2f} s loop, {song.bars} bars, {loud(y):.1f} LUFS, peak {np.abs(y).max():.2f}',' '.join(f'{a}{b}' for a,b,_ in rep)); return L
def check(song):   # notes on strong beats that don't belong to the chord
    bad=[]
    for beat,d,n,nm in song.notes_checked:
        if beat%1<1e-3 and d>=.99:
            c=song.chord_at(beat); r,t,b=chord(c); t=[(q+song.key)%12 for q in t]
            if n%12 not in t: bad.append(f'bar {int(beat//song.beats)+1} beat {beat%song.beats+1:g}: {nm} over {c}')
    return bad
def mp3(name,L,q=4): subprocess.run(['lame','--quiet','-V',str(q),'--resample','44.1',f'{name}.wav',f'{name}.mp3'],check=True); return os.path.getsize(name+'.mp3')//1024
