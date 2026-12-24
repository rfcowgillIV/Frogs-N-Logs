# songs.py: the Frogs-N-Logs soundtrack. All original, written for this game (Dec 2026).
# The main theme's five-note hop (E G E C G) turns up, in disguise, all over the place.
from band import *
SONGS={}
def song(f): SONGS[f.__name__]=f; return f
THEME="E5q G5e E5e C5q G4q | A4e B4e C5e D5e E5q rq | F5q A5e F5e D5q A4q | B4e C5e D5e E5e D5q rq | E5q G5e E5e C5q G4q | A4e B4e C5e E5e A5q. G5e | F5q D5q E5e D5e B4q | C5q E5q C5q rq"
THEMEC="C | Am | Dm | G7 | C | Am | Dm7 G7 | C"
BRIDGE="A5q. G5e F5q C5q | G5q. F5e E5h | F5q. E5e D5q A4q | B4q D5q G5h | A5q. G5e F5q C5q | Ab5q. G5e F5q C5q | G5q E5q F5e E5e D5q | G4e A4e B4e C5e D5q rq"
BRIDGEC="F | C/E | Dm | G | F | Fm | C Dm7 | G7"
ISLAND=[(0,.5,1.),(1,.45,1.12),(1.5,.3,.8),(2.5,.4,.95),(3,.45,1.1),(3.5,.3,.8)]
def under(s,notes,lo=3,hi=9,vel=.8):   # a second voice below the tune, from the chord
    out=[]
    for q in notes:
        t=[(x+s.key)%12 for x in chord(s.chord_at(q[0]))[1]]; c=[q[2]-k for k in range(lo,hi+1) if (q[2]-k)%12 in t]
        if c: out.append((q[0],q[1],c[0],q[3]*vel,q[4] if len(q)>4 else None))
    return out
def ribbits(s,spots,p=55,vel=88):   # rib-bit!
    out=[]
    for b in spots: out+=[(b,.36,p+s.key%12-5,vel*.85,1.),(b+.5,.42,p+s.key%12,vel,1.)]
    return out
def shift(n,o): return [(q[0],q[1],q[2]+o,q[3])+tuple(q[4:]) for q in n]
def fill(s,n): s.bars=max(s.bars,n)

@song
def Title():   # "Hop Along Home": ukulele, whistling, clarinet and one enthusiastic frog
    s=Song('Title',118,swing=.13,seed=1); s.chords("C | Am | Dm7 | G7 |"+THEMEC+"|"+THEMEC+"|"+BRIDGEC+"|"+THEMEC+"| C | Am | Dm7 | G7"); N=40
    a1=s.line(THEME,4); a2=s.line(THEME,12); b=s.line(BRIDGE,20); a3=s.line(THEME,28); tag=s.line("E5q G5e E5e C5q rq | E5q G5e E5e A4q rq | F5e E5e D5e C5e A4q rq | B4e C5e D5e F5e G5q rq",36)
    s.add('whistle',shift(a1,12)+shift(b,12)+shift(a3,12),'whistle',db=-12,rev=.3,pan=.05,gate=.92)
    s.add('clarinet',a2+under(s,b,3,9)+shift(under(s,a3),0)+tag,'clarinet',db=-14,rev=.25,pan=-.25,gate=.88,cc={11:112})
    s.add('glock',[q for q in shift(a2,12) if q[1]>=.9]+[q for q in shift(a3,12) if q[1]>=.9],'glock',db=-23,rev=.3,pan=.35)
    s.add('uke',s.comp(0,N,ISLAND,62,79,4,74,.95,.022),'uke',db=-15,rev=.15,pan=-.12,opt=dict(bright=.55))
    s.add('pizz',s.arp(12,20,[0,2,1,2],1,55,72,3,62,.4)+s.arp(20,28,[0,2,1,2,0,2,1,2],.5,55,74,3,56,.4),'pizz',db=-22,rev=.25,pan=.3)
    s.add('bass',s.bass(0,20,'two',36)+s.bass(20,36,'walk',36)+s.bass(36,40,'two',36),'bass',db=-14,rev=.08)
    s.add('kit',s.drums(4,36,k44="..x...x.",k42="x.xxx.xx",k37="..x...x.")+s.drums(28,36,k36="x...x..."),'kit',prog=40,db=-23,rev=.15,loose=.004)
    s.add('shaker',s.drums(0,N,k82="xoXoxoXo"),'kit',db=-28,rev=.1,pan=.4)
    s.add('wood',s.drums(0,4,k76="x..x..x.|x..x....")+s.drums(36,40,k76="x..x..x.|x..x...."),'kit',db=-23,pan=-.4,rev=.2)
    s.add('frog',ribbits(s,[3*4+3-4*0-12+3+8,]+[4*k+3 for k in(5,7,11,13,15,19,29,31,35,36,37,38,39)]),'frog',db=-20,rev=.2,pan=-.3)
    return s,'room'
@song
def Pond():    # "Lily Pad Hop": marimba and recorder on a sunny morning
    s=Song('Pond',108,swing=.10,seed=2,key=-5); A="G4e C5e E5q' D5q' C5q' | A4e C5e F5q' E5q' C5q' | E5e F5e G5q E5q C5q | D5e E5e D5q B4q G4q | G4e C5e E5q' D5q' C5q' | A4e C5e F5q' A5q' F5q' | G5e F5e E5e D5e B4q D5q | C5h rh"; AC="C | F | C | G | C | F | G7 | C"
    B="A4q C5q E5q. D5e | B4q E5q G5h | A5e G5e F5q C5q A4q | G4e A4e C5q E5h | F5q D5q A4h | E5q C5q A4h | D5e E5e F#5q A5q F#5q | G5q. F5e D5q B4q"; BC="Am | Em | F | C | Dm | Am | D7 | G7"
    s.chords("C | G |"+AC+"|"+AC+"|"+BC+"|"+AC+"| C | G"); N=36; a1=s.line(A,2,1); a2=s.line(A,10,1); b=s.line(B,18,1); a3=s.line(A,26,1)
    s.add('marimba',shift(a1,-12)+shift(a3,-12),'marimba',db=-14,rev=.25,pan=.1); s.add('recorder',a2+a3,'recorder',db=-15,rev=.3,pan=-.1,gate=.8)
    s.add('clarinet',shift(b,-12)+shift(under(s,a3),-12),'clarinet',db=-15,rev=.25,pan=-.25,gate=.9); s.add('flute',under(s,shift(b,0),3,9),'flute',db=-21,rev=.3,pan=.25)
    s.add('uke',s.comp(0,N,[(0,.4,.8),(1,.4,1.1),(2,.4,.8),(2.5,.3,.7),(3,.4,1.1)],62,79,4,70,.8,.02),'uke',db=-17,rev=.15,pan=.2)
    s.add('pizz',s.bass(0,N,'two',36,84,.5),'pizz',db=-16,rev=.2); s.add('bass',s.bass(10,N,'two',36),'bass',db=-17,rev=.08)
    s.add('mar2',s.arp(18,26,[0,1,2,1],.5,60,79,3,52),'marimba',db=-23,rev=.25,pan=.4)
    s.add('kit',s.drums(2,34,k37="..x...x.",k44="..x...x.",k51="x...x.x."),'kit',prog=40,db=-25,rev=.15); s.add('tri',s.drums(10,34,k81="........|......x."),'kit',db=-32,pan=.5,rev=.3); s.add('wood',s.drums(0,2,k77="x.x.x.x.",k76="...x...x")+s.drums(34,36,k77="x.x.x.x.",k76="...x...x"),'kit',db=-24,pan=-.4,rev=.2)
    s.add('frog',ribbits(s,[4*9+2,4*17+2,4*33+2,4*34+3,4*35+3]),'frog',db=-22,rev=.25,pan=.35); return s,'room'
@song
def Swamp():   # "Mudpuddle Strut": a bassoon up to its knees in it
    s=Song('Swamp',100,swing=.15,seed=3); A="A3q C4e A3e E4e' Eb4e' D4e C4e | A3q. G3e A3h | D4q F4e D4e A4e' Ab4e' G4e F4e | E4q. D4e E4h | E4e' G#4e' B4e' D5e' C5q B4q | G#4e' B4e' E4q D4q' B3q' | C4e D4e E4e' C4e' A3q E4q | E4q' D4q' B3q' G#3q'"; AC="Am | Am | Dm | Am | E7 | E7 | Am | E7"
    B="A4q. G4e F4q C4q | E4q G4q C5h | B4q. A4e G#4q B4q | C5q. B4e A4h | A4q C5q F5q. E5e | D5q F4q A4h | B4e A4e F#4e D#4e F#4q A4q | G#4h rh"; BC="F | C | E7 | Am | F | Dm | B7 | E7"
    s.chords("Am | E7 |"+AC+"|"+AC+"|"+BC+"|"+AC+"| Am | E7"); N=36; a1=s.line(A,2); a2=s.line(A,10); b=s.line(B,18); a3=s.line(A,26)
    s.add('bassoon',a1+a2+a3,'bassoon',db=-13,rev=.2,pan=-.1,gate=.8); s.add('clarinet',shift(a2,12)+shift(b,12)+shift(a3,12),'clarinet',db=-17,rev=.25,pan=.25,gate=.85)
    s.add('banjo',s.comp(0,N,[(1,.4,1.),(1.5,.3,.6),(3,.4,1.)],55,72,3,72,.5,.03),'banjo',db=-20,rev=.15,pan=.35); s.add('tuba',s.bass(0,N,'two',33,86,.55),'tuba',db=-16,rev=.12); s.add('bass',s.bass(18,26,'walk',33),'bass',db=-17)
    s.add('harm',s.pad(18,26,60,76,3,56),'harmonica',db=-25,rev=.3,pan=-.4); s.add('perc',s.drums(0,N,k73="x.......|x...x...",k75="...x..x.",k37="..x...x."),'kit',db=-23,rev=.2,pan=.15); s.add('kick',s.drums(2,34,k36="x...x...",k44="..x...x."),'kit',prog=40,db=-23,rev=.1)
    s.add('frog',[(4*k+t,.4,p,90,1.) for k in range(0,N,2) for t,p in((0,45),(2.5,52))],'frog',db=-22,rev=.25,pan=-.35); return s,'room'
@song
def Night():   # "Firefly Lullaby": celesta and harp under the stars
    s=Song('Night',108,beats=3,seed=4,key=-2); A="E5q. G5q. | A5q. G5e E5q | E5q. D5e C5q | C5h. | C5q. E5q. | D5q. B4e G4q | A4q. C5e E5q | D5h."; AC="CM7 | FM7 | CM7 | FM7 | Am7 | Em7 | FM7 | Gsus4"; A2="E5q. G5q. | A5q. C6e A5q | G5q. E5e D5q | C5h. | F5q. E5e D5q | B4q. D5e F5q | E5h. | C5h."; A2C="CM7 | FM7 | CM7 | FM7 | Dm7 | G7 | CM7 | C6"
    B="A5q. G5q. | Ab5q. F5q. | G5q. E5q. | C#5q. E5q. | F5q. D5q. | C5q. A4e B4q | C5h. | rh."; BC="FM7 | Fm6 | Em7 | A7 | Dm7 | G7 | CM7 | CM7"
    s.chords("CM7 | FM7 |"+AC+"|"+A2C+"|"+BC+"|"+AC+"|"+A2C+"| CM7 | FM7"); N=44; t1=s.line(A,2)+s.line(A2,10); b=s.line(B,18); t2=s.line(A,26)+s.line(A2,34)
    s.add('celesta',shift(t1,12)+shift(t2,12),'celesta',db=-15,rev=.45,pan=.1,gate=1.); s.add('vibes',b+under(s,t2,4,9),'vibes',db=-18,rev=.45,pan=-.25,trem=(4.5,.35),gate=1.); s.add('flute',b,'flute',db=-19,rev=.45,pan=.15,gate=.98,cc={11:100})
    s.add('harp',s.arp(0,N,[0,1,2,3,2,1],.5,55,76,4,50,1.),'harp',db=-20,rev=.4,pan=-.3); s.add('strings',s.pad(10,N,52,69,3,44),'slow',db=-22,rev=.5,st=1.); s.add('bass',s.bass(2,N,'long',36,64),'bass',db=-20,rev=.2); s.add('chime',s.drums(0,N,k81="......|......|......|..x..."),'kit',db=-34,rev=.6,pan=.5); return s,'hall'
@song
def Lake():    # "Skipping Stones": steel drum and congas, feet in the water
    s=Song('Lake',116,seed=5,key=2); A="E5q. G5q. E5q | F5q. A5q. F5q | G5e F5e E5e D5e B4q D5q | E5h C5q G4q | E5q. G5q. C6q | A5q. F5q. A5q | G5e A5e G5e F5e D5q B4q | C5h. rq"; AC="C | F | G7 | C | C | F | G7 | C"
    B="C6q. B5e A5q E5q | G5q. E5e B4h | A4e C5e F5e A5e G5q F5q | E5h. rq | C6q. B5e A5q E5q | G5q. B5e G5h | F5e E5e D5e F5e A5q F5q | G5h re G5e A5e B5e"; BC="Am | Em | F | C | Am | Em | Dm | G7"
    s.chords("C | F | G7 | C |"+AC+"|"+AC+"|"+BC+"|"+AC+"| C | F | G7 | C"); N=40; a1=s.line(A,4); a2=s.line(A,12); b=s.line(B,20); a3=s.line(A,28); T=[(0,.5,1.),(1.5,.5,1.),(3,.4,1.)]
    s.add('steel',a1+a2+under(s,a2,3,9)+a3,'steeld',db=-14,rev=.25,pan=.08); s.add('flute',shift(b,0)+shift(a3,12),'flute',db=-16,rev=.3,pan=-.15,gate=.9); s.add('oohs',s.pad(20,28,60,76,3,50),'oohs',db=-25,rev=.4,st=1.)
    s.add('marimba',s.arp(0,N,[0,2,1,3,2,1,3,2],.5,60,79,4,56,.6),'marimba',db=-22,rev=.2,pan=.35); s.add('uke',s.comp(4,N,[(0,.4,.9),(.5,.3,.7),(1.5,.4,1.),(2,.3,.7),(3,.4,1.),(3.5,.3,.7)],62,79,4,68,.6,.02),'uke',db=-19,rev=.12,pan=-.3)
    s.add('bass',[(bar*4+t,.8,(s.bassnote if t<3 else s.rootnote)(s.chord_at(bar*4+t),36)+(7 if t==1.5 and 'm' not in s.chord_at(bar*4)[1:2] else 0),82*v,.8) for bar in range(N) for t,v in((0,1),(1.5,.85),(3,.9))],'bass',db=-14,rev=.08)
    s.add('conga',s.drums(0,N,k64="x.....x.",k63="..x.x..x",k62="...o...."),'kit',db=-22,rev=.2,pan=.25); s.add('shake',s.drums(0,N,k70="xoxoxoxo",k75="x..x..x...x.x..."),'kit',db=-28,rev=.15,pan=-.4); s.add('kick',s.drums(4,36,k36="x...x...",k37="..x...x."),'kit',db=-25,rev=.1); return s,'porch'
@song
def Autumn():  # "Acorn Parade": a very small marching band with leaves in its hair
    s=Song('Autumn',114,swing=.04,seed=6); A="D5q A4e D5e F5q E5e D5e | E5q C5e E5e G5q E5q | F5e E5e D5e C5e A4q D5q | C5q. B4e A4h | D5q A4e D5e F5q E5e D5e | E5q C5e E5e G5q C6q | A5e G5e E5e C5e E5q C5q | D5h. rq"; AC="Dm | C | Dm | Am | Dm | C | Am | Dm"
    B="A5q. G5e F5q C5q | G5q. F5e E5q C5q | D5q F5q Bb5q. A5e | A5h rq F5q | G5q. A5e Bb5q G5q | F5q. E5e D5h | D5q F5q Bb5q A5q | E5q C#5q A4h"; BC="F | C | Bb | F | Gm | Dm | Bb | A7"
    s.chords("Dm | Dm | Dm | A7 |"+AC+"|"+AC+"|"+BC+"|"+AC+"| Dm | C | Dm | A7"); N=40; a1=s.line(A,4); a2=s.line(A,12); b=s.line(B,20); a3=s.line(A,28); 
    s.add('oboe',a1+a3,'oboe',db=-15,rev=.25,pan=.1,gate=.85); s.add('bassoon',shift(a2,-12)+shift(under(s,b,8,16),-0)+shift(a3,-12),'bassoon',db=-16,rev=.22,pan=-.2,gate=.8); s.add('clarinet',b+under(s,a3),'clarinet',db=-16,rev=.25,pan=-.05,gate=.9); s.add('picc',[q for q in shift(a3,12)],'piccolo',db=-24,rev=.3,pan=.3,gate=.7)
    s.add('pizz',s.comp(0,N,[(1,.3,1.),(3,.3,1.)],57,74,3,72,.4),'pizz',db=-19,rev=.25,pan=.25); s.add('tuba',s.bass(0,N,'two',36,80,.5),'tuba',db=-18,rev=.15); s.add('bass',s.bass(4,N,'two',36,80,.6),'bass',db=-18); s.add('harp',s.arp(20,28,[0,1,2,3,2,1,2,1],.5,60,79,4,50),'nylon',db=-22,rev=.2,pan=-.4)
    s.add('snare',s.drums(0,N,k38="x.xxx.x.x.xxxxxo|x.xxx.x.x.x.x..."),'kit',prog=40,db=-27,rev=.2,pan=.1); s.add('perc',s.drums(4,36,k81="........|......x.",k76="..x...x."),'kit',db=-28,pan=-.35,rev=.25); s.add('glock',[q for q in shift(a2,12) if q[1]>=.9],'glock',db=-26,rev=.35,pan=.4); return s,'room'
@song
def Winter():  # "Snowflake Waltz": a music box left out in the snow
    s=Song('Winter',144,beats=3,seed=7); A="E5h C5q | D5q F5q A5q | G5h F5q | E5h. | F5q A5q C6q | A5h F5q | G#5q B5q G#5q | E5h. | E5h C5q | D5q F5q A5q | G5q F5q G5q | C6h G5q | A5q C6q A5q | B5q G#5q E5q | A5h. | A5h rq"; AC="Am | Dm | G7 | C | F | Dm | E7 | E7 | Am | Dm | G7 | C | F | E7 | Am | Am"
    B="G5h E5q | D5h B4q | C5q D5q E5q | B4h. | A4q C5q F5q | E5h C5q | D5q E5q F5q | E5h. | G5h E5q | D5h G5q | C6h A5q | G5h E5q | F5q A5q F5q | E5q G5q C5q | D5q F5q B5q | G#5h."; BC="C | G/B | Am | Em | F | C | Dm | E7 | C | G/B | Am | Em | F | C/G | Bm7b5 | E7"
    s.chords("Am | Dm | E7 | Am |"+AC+"|"+BC+"|"+AC+"| Am | Dm | E7 | Am"); N=56; a=s.line(A,4); b=s.line(B,20); a2=s.line(A,36)
    s.add('box',shift(a,12)+shift(a2,12),'musicbox',db=-14,rev=.45,pan=.1,gate=1.); s.add('violin',b,'violin',db=-18,rev=.4,pan=-.2,gate=.96,cc={11:100}); s.add('flute',shift(under(s,a2),0),'flute',db=-20,rev=.4,pan=-.25,gate=.9); s.add('celesta',shift(b,12),'celesta',db=-21,rev=.45,pan=.3)
    s.add('pizz',s.comp(0,N,[(1,.4,1.),(2,.4,.9)],57,74,3,62,.4),'pizz',db=-20,rev=.3,pan=.2); s.add('bass',s.bass(0,N,'waltz',36,76),'bass',db=-18,rev=.15); s.add('strings',s.pad(20,N,52,69,3,46),'slow',db=-23,rev=.5,st=1.); s.add('harp',s.arp(36,52,[0,1,2,3,2,1],.5,60,79,4,46,1.),'harp',db=-24,rev=.4,pan=-.35)
    s.add('bells',s.drums(4,N,k83="x.x.x."),'kit',db=-31,rev=.3,pan=.35); s.add('tri',s.drums(0,N,k81="......|......|......|x....."),'kit',db=-33,rev=.5,pan=-.5); return s,'hall'
@song
def Owl():     # "The Great Owl": hoo-hoo-HOO
    s=Song('Owl',144,seed=8); A="D5q. E5e F5q A5q | G5e F5e E5e F5e D5h | Bb5q. A5e G5q F5q | E5q G5q C#5h | D5q. E5e F5q A5q | Bb5q A5e G5e Bb5q D6q | C#6q A5q G5q E5q | D5h rh"; AC="Dm | Dm | Bb | A7 | Dm | Gm | A7 | Dm"
    B="G4e' Bb4e' D5e' Bb4e' G4e' Bb4e' D5q' | F4e' A4e' D5e' A4e' F4e' A4e' D5q' | E4e' G4e' C#5e' G4e' A4e' C#5e' E5q' | D5q' A4q' F4q' D4q' | G4e' Bb4e' D5e' G5e' D5e' Bb4e' G4q' | F4e' A4e' D5e' F5e' D5e' A4e' F4q' | E4e' G#4e' B4e' D5e' E5e' D5e' B4e' G#4e' | A4e' C#5e' E5e' G5e' A5q> A5q>"; BC="Gm | Dm | A7 | Dm | Gm | Dm | E7 | A7"
    s.chords("Dm | Dm | Bb | A7 |"+AC+"|"+AC+"|"+BC+"|"+AC+"|"+BC); N=44; a1=s.line(A,4); a2=s.line(A,12); b=s.line(B,20); a3=s.line(A,28); b2=s.line(B,36)
    hoo=[(4*k+t,d,p,86,1.) for k in(0,2,20,22,24,36,38,40) for t,d,p in((0,.45,62),(1,.25,62),(1.5,1.2,65))]
    s.add('horn',shift(a1,-12)+shift(a2,-12)+shift(a3,-12),'horn',db=-14,rev=.35,pan=-.15,gate=.9); s.add('trumpet',a2+a3,'mtrumpet',db=-19,rev=.3,pan=.2,gate=.8); s.add('clar',shift(b,0)+shift(b2,12),'clarinet',db=-17,rev=.3,pan=.2,gate=.45); s.add('pizz',b+shift(b2,0),'pizz',db=-17,rev=.3,pan=-.2)
    s.add('celli',s.bass(0,N,'pulse',38,82,.5),'cello',db=-17,rev=.25,pan=.1); s.add('contra',s.bass(0,N,'pulse',26,82,.5),'pizz',db=-18,rev=.2); s.add('trem',s.pad(12,20,57,74,3,60)+s.pad(28,36,57,74,3,64),'trem',db=-22,rev=.4,st=1.)
    s.add('hoo',hoo,'bottle',db=-17,rev=.5,pan=.3); s.add('timp',[(k*4+t,.5,38 if t<3 else 45,90*v) for k in range(4,N) for t,v in((0,1.),(2.5,.6),(3,.8))],'timp',db=-19,rev=.35); s.add('kit',s.drums(4,N,k36="x...x.x.",k38="....x...|....x..x",k42="x.x.x.x.")+s.drums(3,4,k38="x.x.xxxx"),'kit',prog=48,db=-22,rev=.25); s.add('wood',s.drums(20,28,k76="x.xxx.x.")+s.drums(36,44,k76="x.xxx.x."),'kit',db=-25,pan=-.35,rev=.2); return s,'hall'
@song
def River():   # "River Run": banjo and fiddle, going a bit too fast
    s=Song('River',134,seed=9,key=-5); a="C5e D5e E5e G5e E5e D5e C5q | E5e G5e A5e G5e E5q C5q | F5e G5e A5e C6e A5e G5e F5q | "; A=a+"E5e F5e E5e D5e C5h | C5e D5e E5e G5e E5e D5e C5q | A4e C5e E5e A5e G5e E5e C5q | D5e E5e F#5e A5e F#5e E5e D5q | G5e F5e D5e B4e G4h | "+a+"E5e G5e C6e G5e E5h | A5e G5e F5e A5e C6q A5q | G5e E5e C5e E5e G5h | F5e E5e D5e B4e G4e A4e B4e D5e | C5q C5q C5h"; AC="C | C | F | C | C | Am | D7 | G7 | C | C | F | C | F | C | G7 | C"
    B="E5h. D5e C5e | F5h A5h | G5h. E5q | D5h. rq | E5h. G5q | A5h C6h | B5q. A5e G5q D5q | G5h. rq"; BC="Am | F | C | G | Am | F | G | G7"
    s.chords("C | C |"+AC+"|"+BC+"|"+AC+"| C | G7"); N=44; t1=s.line(A,2); b=s.line(B,18); t2=s.line(A,26)
    s.add('fiddle',shift(t1,12)+shift(t2,12),'fiddle',db=-15,rev=.2,pan=.12,gate=.85); s.add('whistle',shift(b,12),'whistle',db=-15,rev=.35,gate=.95); s.add('harmony',under(s,shift(t2[len(t2)//2:],12)),'violin',db=-21,rev=.2,pan=-.25,gate=.85); s.add('harmonica',b+under(s,b,3,8),'harmonica',db=-21,rev=.25,pan=-.2)
    s.add('banjo',s.arp(0,N,[0,2,3,1,2,3,1,3],.5,60,79,4,70,.7)+[(bar*4+t+.25,.22,p,56,.7) for bar in range(0,N) for t in(0,1,2,3) for p in(s.voice(s.chord_at(bar*4+t),62,79,4)[2],)],'banjo',db=-18,rev=.12,pan=-.3); s.add('chop',s.comp(0,N,[(1,.25,1.),(3,.25,1.)],60,76,4,78,.3,.015),'uke',db=-20,rev=.12,pan=.35,opt=dict(bright=.9,ring=.985))
    s.add('bass',s.bass(0,18,'two',31,86)+s.bass(18,26,'walk',31,82)+s.bass(26,N,'two',31,86),'bass',db=-14,rev=.08); s.add('wash',s.drums(0,N,k69="xoXoxoXo",k73="..x...x."),'kit',db=-27,rev=.1,pan=.2); s.add('kick',s.drums(2,18,k36="x...x...")+s.drums(26,42,k36="x...x...",k37="..x...x."),'kit',db=-23,rev=.08); return s,'porch'
@song
def Backyard():  # "Porch Light Swing": harmonica, a warm evening, somebody mowing two gardens down
    s=Song('Backyard',94,swing=.15,seed=10,key=5); A="G4q C5q E5h | G#4q B4q E5h | A4q C5q E5q. C5e | Bb4q. C5e G4h | A4q C5q F5q. E5e | Ab4q C5q F5h | E5q. D5e C#5q E5q | F#5q. E5e D5q B4q | G4q C5q E5h | G#4q B4q E5q. F5e | E5q C5q A4h | Bb4q C5q E5q. C5e | F5q. E5e C5q A4q | A5q. F#5e Eb5q C5q | G5q. E5e C#5q E5q | D5q F#5q G5e F5e D5q"; AC="C | E7 | Am | C7 | F | Fm | C A7 | D7 G7 | C | E7 | Am | C7 | F | F#dim7 | C/G A7 | D7 G7"
    s.chords("C | G7 |"+AC+"|"+AC+"| C | G7"); N=36; t1=s.line(A,2); t2=s.line(A,18)
    s.add('harmonica',shift(t1,0),'harmonica',db=-14,rev=.25,pan=.05,gate=.94,cc={11:110}); s.add('clarinet',shift(t2,-12)+shift(under(s,[q for q in t1 if q[0]>=40]),-12),'clarinet',db=-15,rev=.25,pan=-.2,gate=.92); s.add('trumpet',under(s,[q for q in t2 if q[1]>=1]),'mtrumpet',db=-22,rev=.3,pan=.3,gate=.85)
    s.add('uke',s.comp(0,N,ISLAND,62,79,4,72,.95,.025),'uke',db=-16,rev=.12,pan=-.25); s.add('bass',s.bass(0,2,'two',36)+s.bass(2,N,'walk',36,80),'bass',db=-14,rev=.08); s.add('kit',s.drums(2,34,k51="x..xx..x",k44="..x...x.",k36="x......."),'kit',prog=40,db=-23,rev=.12); s.add('vibes',s.pad(18,34,60,76,3,44),'vibes',db=-25,rev=.35,pan=.4,trem=(5,.3)); s.add('whistle',shift(s.line("C5q G4q rh | G4e A4e B4e D5e G4q rq",34,check=False),12),'whistle',db=-20,rev=.35,pan=.2); return s,'porch'
@song
def Street():  # "Umbrella Cafe": accordion, and rain on the awning
    s=Song('Street',136,beats=3,seed=11,key=-2); A="B4q E5q G5q | E5q. D5e C5q | A4q D5q F#5q | D5q. C5e B4q | G4q C5q E5q | E5q. C5e A4q | B4q D#5q F#5q | E5h. | B5q. A5e G5q | A5q. G5e E5q | F#5q A5q C6q | B5h G5q | E5q G5q C6q | A5q. G5e F#5q | D#5q F#5q B5q | E5h."; AC="Em | Am | D7 | G | C | F#m7b5 | B7 | Em | Em | Am | D7 | G | C | F#m7b5 | B7 | Em"
    B="D5h. | F#5h D5q | E5q. F#5e G5q | D5h. | C5q E5q A5q | G5h E5q | C#5q E5q F#5q | D#5h."; BC="G | Bm | C | G | Am | Em | F#7 | B7"
    s.chords("Em | Am | D7 | G |"+AC+"|"+BC+"|"+AC+"| Em | Am | F#m7b5 | B7"); N=48; t1=s.line(A,4); b=s.line(B,20); t2=s.line(A,28)
    s.add('accordion',t1+t2,'accordion',db=-15,rev=.2,pan=-.05,gate=.92,cc={11:108}); s.add('clarinet',b+shift(under(s,t2),-0),'clarinet',db=-16,rev=.25,pan=.25,gate=.93); s.add('vibes',shift(s.arp(0,N,[0,None,2,None,1,3],.5,67,86,4,50,1.),0),'vibes',db=-23,rev=.35,pan=.35)
    s.add('drops',[(b_*3+t,.2,s.voice(s.chord_at(b_*3+t),79,96,3)[i],70) for b_ in range(0,N) for t,i in(((b_*7%6)/2,b_%3),((b_*5%6)/2+.25,(b_+1)%3))],'drops',db=-27,rev=.4); s.add('guitar',s.comp(4,N,[(1,.5,1.),(2,.5,.9)],55,72,3,62,.6,.02),'nylon',db=-20,rev=.15,pan=-.3); s.add('bass',s.bass(0,N,'waltz',35,80),'bass',db=-15,rev=.1); s.add('violin',s.pad(28,44,62,78,2,46),'slow',db=-25,rev=.4,st=1.)
    s.add('kit',s.drums(2,N,k51="x.x.xx",k44="..x...",k37="....x."),'kit',prog=40,db=-25,rev=.15); return s,'room'
@song
def Desert():  # "Melon Siesta": nylon guitar and castanets, too hot to hurry
    s=Song('Desert',106,seed=12); A="E5q. F5s E5s D5q C5q | D5q. E5s D5s B4q G4q | C5q. D5s C5s A4q F4q | G#4q B4q E5h | A5q. G5e E5q C5q | G5q. F5e D5q B4q | F5e E5e D5e C5e A4q C5q | B4e C5e B4e A4e G#4h"; AC="Am | G | F | E7 | Am | G | F | E7"
    B="A5q. F5e C5h | G5q. E5e C5h | G#5q E5q B4q D5q | C5q. B4e A4h | A5q. F5e C5q F5q | G5q. E5e C5q E5q | D#5q F#5q A5q. F#5e | G#5h rh"; BC="F | C | E7 | Am | F | C | B7 | E7"
    s.chords("Am | G | F | E7 |"+AC+"|"+AC+"|"+BC+"|"+AC); N=36; a1=s.line(A,4); a2=s.line(A,12); b=s.line(B,20); a3=s.line(A,28)
    s.add('trumpet',a1+a3,'mtrumpet',db=-15,rev=.3,pan=.08,gate=.88); s.add('guitar1',shift(a2,0)+under(s,a2,3,9),'nylon',db=-15,rev=.2,pan=-.1); s.add('marimba',shift(b,0)+under(s,b,3,9),'marimba',db=-16,rev=.25,pan=.15); s.add('flute',shift(b,12)+under(s,shift(a3,12)),'pan',db=-21,rev=.35,pan=-.3,gate=.9)
    s.add('guitar',s.comp(0,N,[(0,.4,.8),(1.5,.4,1.),(2,.3,.7),(3,.5,1.05)],55,74,4,70,.8,.03),'uke',db=-17,rev=.15,pan=.3,opt=dict(bright=.45,ring=.9975)); s.add('bass',s.bass(0,N,'habanera',33,82),'bass',db=-14,rev=.1)
    s.add('cast',s.drums(0,N,k85="x..xx.x.|x..xxxx."),'kit',db=-26,rev=.25,pan=-.35); s.add('maraca',s.drums(0,N,k70="xoxoxoxo"),'kit',db=-30,pan=.4,rev=.1); s.add('cajon',s.drums(4,N,k36="x.....x.",k63="...x....|...x..x."),'kit',db=-23,rev=.12); return s,'porch'
@song
def Treetops():  # "Leaf to Leaf": pan pipes and thumb piano, a long way up
    s=Song('Treetops',156,beats=3,seed=13,key=2); A="G5q. E5e G5q | D5h. | A5q. F5e A5q | G5h E5q | C6q. B5e A5q | G5q. E5e B4q | A4q C5q F5q | D5h. | G5q. E5e G5q | B5h. | A5q. C6e A5q | G5h. | F5q. A5e F5q | E5q. G5e E5q | D5q F5q B4q | C5h."; AC="C | G/B | F | C | Am | Em | F | G | C | G/B | F | C | Dm | C/E | G7 | C"
    B="C6q. Ab5e C6q | Bb5h G5q | F5q Bb5q D6q | C6h A5q | C6q. Ab5e Eb5q | G5h Bb5q | B5q. D6e B5q | G5h."; BC="Ab | Eb | Bb | F | Ab | Eb | G | G7"
    s.chords("C | G/B | F | G |"+AC+"|"+BC+"|"+AC+"|"+BC); N=52; t1=s.line(A,4); b=s.line(B,20); t2=s.line(A,28); b2=s.line(B,44)
    s.add('pan',t1+t2,'pan',db=-14,rev=.4,pan=.05,gate=.94); s.add('whistle',b+b2,'whistle',db=-16,rev=.45,gate=.96); s.add('recorder',under(s,t2)+under(s,b2,3,8),'recorder',db=-20,rev=.35,pan=-.3,gate=.92)
    s.add('kalimba',s.arp(0,N,[0,2,3,1,3,2],.5,60,81,4,70,.9),'kalimba',db=-17,rev=.3,pan=-.2); s.add('harp',s.arp(4,N,[0,None,1,None,2,3],.5,67,88,4,44,1.),'harp',db=-24,rev=.4,pan=.35); s.add('bass',s.bass(4,N,'long',36,74),'bass',db=-17,rev=.12); s.add('strings',s.pad(20,N,55,72,3,46),'slow',db=-23,rev=.5,st=1.)
    s.add('djembe',s.drums(4,N,k64="x.....",k62="...x..",k63=".....x|..x..x"),'kit',db=-24,rev=.2,pan=.2); s.add('shake',s.drums(4,N,k82="XooXoo"),'kit',db=-30,rev=.15,pan=-.4); return s,'hall'
@song
def Cave():    # "Glowworm Music Box": something small, shining in the dark
    s=Song('Cave',74,seed=14,key=-3); A="A5q E5e B5e C6q E5q | A5q E5e G5e E5h | G5q E5e C5e E5h | D5q G5e B5e D6h | C6q A5e E5e A5q B5q | C6q A5e F5e E5h | D5e F5e A5e C6e B5q A5q | G#5h. rq"; AC="Am | FM7 | C | G | Am | FM7 | Dm7 | E7"
    B="E5h. G5q | A5h. E5q | F5q G5e A5e C6q A5q | G5h. rq | E5h. G5q | C6h. B5q | A5q F5q D5q F5q | E5h. rq"; BC="C | Am | F | C | C | Am | Dm | E7"
    s.chords("Am | FM7 |"+AC+"|"+BC+"|"+AC); N=26; a1=s.line(A,2); b=s.line(B,10); a2=s.line(A,18); E=(.75,.55,.8)
    s.add('box',a1+a2,'musicbox',db=-14,rev=.5,pan=.1,gate=1.,echo=E); s.add('celesta',shift(b,12),'celesta',db=-18,rev=.5,pan=-.2,gate=1.,echo=E); s.add('flute',shift(b,0),'ocarina',db=-19,rev=.55,pan=.1,gate=.98); s.add('choir',s.pad(0,N,50,67,3,46),'choir',db=-23,rev=.6,st=1.,lp=2600); s.add('vibes',s.arp(0,N,[0,None,2,None,3,None,1,None],.5,60,81,4,44,1.),'vibes',db=-23,rev=.5,pan=.3,trem=(3.2,.4)); s.add('kalimba',s.arp(10,N,[None,0,None,2,None,1,None,3],.5,69,88,4,48),'kalimba',db=-25,rev=.45,pan=-.4)
    s.add('bass',s.bass(2,N,'long',33,66),'bass',db=-19,rev=.3); s.add('drops',[(k*4+t,.2,s.voice(s.chord_at(k*4+t),76,98,3)[i],74) for k in range(N) for t,i in(((k*5%8)/2,k%3),((k*3%8)/2+.25,(k+2)%3))],'drops',db=-24,rev=.7,echo=(1.5,.5,.7)); return s,'cave'
@song
def UnderPond():  # "Bubble Waltz": slow, blue and weightless
    s=Song('UnderPond',100,beats=3,seed=15); A="E5h G5q | F#5h A5q | F#5q. E5e D5q | B4h. | E5q. F#5e G5q | A5q. B5e C6q | B5h. | G5h. | E5h G5q | F#5h C6q | B5q. A5e F#5q | G5h E5q | C5q E5q A5q | F#5q. E5e D5q | G5h. | G5h rq"; AC="CM7 | D7/C | Bm7 | Em7 | CM7 | D7 | G | G6 | CM7 | D7/C | Bm7 | Em7 | Am7 | D7 | G | G6"
    B="E5q G5e E5e C5q | D5h G4q | C5q E5e C5e A4q | B4h. | E5q G5e E5e C5q | D5h B5q | A5q. G5e E5q | F#5h."; BC="C | G/B | Am | Em | C | G/B | Am7 | D7"
    s.chords("CM7 | D7/C |"+AC+"|"+BC+"|"+AC+"| CM7 | D7/C"); N=44; t1=s.line(A,2); b=s.line(B,18); t2=s.line(A,26)
    s.add('clarinet',t1+under(s,t2),'clarinet',db=-15,rev=.4,pan=-.1,gate=.97,cc={11:104}); s.add('flute',shift(t2,0),'flute',db=-16,rev=.45,pan=.12,gate=.97); s.add('box',shift(b,12),'celesta',db=-16,rev=.5,pan=.15,gate=1.); s.add('oohs',s.pad(0,N,55,72,3,48),'oohs',db=-22,rev=.5,st=1.,lp=3200)
    s.add('harp',s.arp(0,N,[0,1,2,3,2,1],.5,55,79,4,56,1.),'harp',db=-18,rev=.4,pan=-.25); s.add('vibes',s.comp(2,N,[(1,1.5,.9)],62,79,3,48,1.),'vibes',db=-22,rev=.45,pan=.35,trem=(4,.45)); s.add('bass',s.bass(2,N,'long',36,72),'fretless',db=-17,rev=.2); s.add('bubbles',[(k*3+t+j*.17,.1,s.voice(s.chord_at(k*3),76,96,3)[j%3]+(12 if j>2 else 0),60+6*j) for k in range(1,N,3) for t in((k*7%5)/2,) for j in range(4)],'drops',db=-24,rev=.45); return s,'water'
@song
def Turtle():  # "Snap!": tuba, timpani and terrible manners
    s=Song('Turtle',124,swing=.10,seed=16); A="C4q> re Eb4e G4q F#4q | F4e Eb4e C4q rh | F4q> re Ab4e C5q B4q | Bb4e Ab4e G4q Eb4h | Ab4e C5e Eb5q D5e C5e Ab4q | G4e B4e D5q F5q D5q | Eb5e D5e C5e B4e C5q G4q | G4q> B4q> D5q> F5q>"; AC="Cm | Cm | Fm | Cm | Ab | G7 | Cm | G7"
    B="C5e' Ab4e' F4e' Ab4e' C5e' Ab4e' F4q' | C5e' G4e' Eb4e' G4e' C5e' G4e' Eb4q' | D5e' B4e' G4e' B4e' D5e' B4e' F5q' | Eb5q' C5q' G4q' Eb4q' | F5e' C5e' Ab4e' C5e' F5e' C5e' Ab4q' | Eb5e' C5e' G4e' C5e' Eb5e' C5e' G4q' | F#4e' A4e' C5e' D5e' F#5e' D5e' C5e' A4e' | G4e' B4e' D5e' G5e' B5q> G5q>"; BC="Fm | Cm | G7 | Cm | Fm | Cm | D7 | G7"
    s.chords("Cm | Cm | Ab | G7 |"+AC+"|"+AC+"|"+BC+"|"+AC); N=36; a1=s.line(A,4); a2=s.line(A,12); b=s.line(B,20); a3=s.line(A,28); R_=[(k*4+t,d,s.bassnote(s.chord_at(k*4+t),31)+o,90*v,.6) for k in range(N) for t,d,o,v in((0,.9,0,1.1),(1.5,.4,0,.8),(2,.8,3 if 'm' in s.chord_at(k*4) else 4,.9),(3,.8,7,.9))]
    s.add('bari',shift(a1,-12)+shift(a2,-12)+shift(a3,-12),'bari',db=-14,rev=.2,pan=-.12,gate=.75); s.add('trombone',a2+a3,'trombone',db=-17,rev=.25,pan=.15,gate=.7); s.add('trumpets',shift(under(s,a3,3,9),12),'mtrumpet',db=-22,rev=.25,pan=.3,gate=.6); s.add('clar',shift(b,12),'clarinet',db=-17,rev=.25,pan=.15,gate=.45); s.add('mar',b+shift(under(s,b,3,9),0),'marimba',db=-17,rev=.2,pan=-.2)
    s.add('tuba',R_,'tuba',db=-14,rev=.12); s.add('timp',[(k*4+t,.5,36 if t<2 else 43,95*v) for k in range(4,N) for t,v in((0,1.),(3,.7))],'timp',db=-19,rev=.3); s.add('stabs',s.comp(4,20,[(1,.3,1.),(3,.3,1.05)],58,75,3,80,.4)+s.comp(28,36,[(1,.3,1.),(3,.3,1.05)],58,75,3,84,.4),'brass',db=-23,rev=.25,st=1.)
    s.add('kit',s.drums(0,N,k36="x...x...",k38="..x...x.",k42="x.xxx.xx")+s.drums(19,20,k38="x.x.xxXX"),'kit',db=-20,rev=.12); s.add('perc',s.drums(0,4,k77="x.x.x.x.",k76="...x...x")+s.drums(20,28,k77="x.x.x.x.",k76="...x...x",k56="......x."),'kit',db=-24,rev=.2,pan=-.35); return s,'room'
W1="E5h G5q | E5q C5q G4q | A4q B4q C5q | D5q E5h | F5h A5q | F5q D5q A4q | B4q C5q D5q | E5q D5h | E5h G5q | E5q C5q G4q | A4q B4q C5q | E5q A5q G5q | F5h D5q | E5q D5q B4q | C5q E5q G5q | C6h rq"; W1C="C | C | Am | Am | Dm | Dm | G7 | G7 | C | C | Am | Am | Dm7 | G7 | C | C"
@song
def Fair():    # "Carousel Day": the theme, dressed up and going round and round
    s=Song('Fair',186,beats=3,seed=17,key=5); B="A5h G5q | F5h C5q | G5h F5q | E5h. | F5h E5q | D5h A4q | B4q D5q G5q | G5h. | A5h G5q | F5h C5q | Ab5h G5q | F5h C5q | G5q E5q C5q | F5q E5q D5q | G4q A4q B4q | D5q F5q rq"; BC="F | F | C/E | C/E | Dm | Dm | G | G | F | F | Fm | Fm | C | Dm7 | G7 | G7"
    s.chords("C | Am | Dm7 | G7 |"+W1C+"|"+W1C+"|"+BC+"|"+W1C+"| C | Am | Dm7 | G7"); N=72; a1=s.line(W1,4); a2=s.line(W1,20); b=s.line(B,36); a3=s.line(W1,52)
    s.add('calliope',shift(a1,0)+a2+shift(a3,0),'calliope',db=-16,rev=.25,pan=0,gate=.82); s.add('picc',shift(b,0)+shift(a3,12),'piccolo',db=-19,rev=.3,pan=.25,gate=.85); s.add('accordion',b+under(s,b,3,9)+under(s,a2,3,9),'accordion',db=-19,rev=.2,pan=-.25,gate=.85); s.add('glock',[q for q in shift(a2,12) if q[1]>=1]+[q for q in shift(a3,12) if q[1]>=1],'glock',db=-23,rev=.3,pan=.35); s.add('trumpet',a3+under(s,a3),'trumpet',db=-21,rev=.25,pan=-.1,gate=.75)
    s.add('organ',s.comp(0,N,[(1,.35,1.),(2,.35,.95)],60,77,3,72,.5),'reed',db=-20,rev=.2,pan=-.3); s.add('pizz',s.comp(4,N,[(1,.3,1.),(2,.3,.95)],55,74,3,70,.4),'pizz',db=-22,rev=.2,pan=.3); s.add('tuba',s.bass(0,N,'waltz',36,92),'tuba',db=-15,rev=.12); s.add('bells',s.arp(0,4,[0,1,2,3,2,1],.5,79,98,4,60)+s.arp(68,72,[0,1,2,3,2,1],.5,79,98,4,60),'glock',db=-22,rev=.35,pan=.2)
    s.add('kit',s.drums(4,68,k36="x.....",k38="..x.x.|..x.xx",k42="..x.x.")+s.drums(20,21,k49="x.....")+s.drums(52,53,k49="x....."),'kit',db=-23,rev=.15); s.add('tamb',s.drums(20,68,k54="..x.x."),'kit',db=-30,pan=.4,rev=.15); return s,'room'
@song
def Credits():  # "Home Again": the theme once more, slowly, by the fire
    s=Song('Credits',84,swing=.06,seed=18,key=-5); s.chords("C | G/B | Am7 | FM7 |"+THEMEC+"|"+BRIDGEC+"|"+THEMEC+"| FM7 | Fm6 | C | C"); N=32; a1=s.line(THEME,4); b=s.line(BRIDGE,12); a2=s.line(THEME,20); tag=s.line("A5q. G5e E5h | Ab5q. G5e F5h | E5q G5e E5e C5h | rw",28)
    s.add('whistle',shift(a1,12)+shift(tag,12),'whistle',db=-15,rev=.4,gate=.96); s.add('flute',shift(b,12)+shift(a2,12),'flute',db=-15,rev=.4,pan=.1,gate=.95); s.add('clarinet',under(s,b,3,9)+under(s,a2)+under(s,tag),'clarinet',db=-18,rev=.35,pan=-.25,gate=.95)
    s.add('guitar',s.arp(0,N,[0,2,1,3,2,1,3,2],.5,55,79,4,70,1.),'uke',db=-15,rev=.25,pan=-.15,opt=dict(bright=.4,ring=.998)); s.add('piano',s.comp(12,N,[(0,1.8,.9),(2,1.8,.8)],58,75,3,50,1.),'piano',db=-22,rev=.35,pan=.2); s.add('strings',s.pad(4,N,52,72,3,46),'slow',db=-21,rev=.5,st=1.); s.add('cello',[(k,d*.98,p,60,1.) for k,d,c in s.spans(12,N) for p in(s.bassnote(c,43),)],'cello',db=-21,rev=.4,pan=.15); s.add('bass',s.bass(4,N,'long',36,72),'bass',db=-17,rev=.12); s.add('glock',[q for q in shift(a2,12) if q[1]>=.9],'celesta',db=-24,rev=.45,pan=.35)
    s.add('shake',s.drums(12,28,k82="o.x.o.x.",k44="..x...x."),'kit',prog=40,db=-30,rev=.2,pan=.35); s.add('frog',ribbits(s,[4*30+3],55,70),'frog',db=-24,rev=.4,pan=-.3); return s,'hall'
if __name__=='__main__':
    import sys,json; from concurrent.futures import ProcessPoolExecutor
    names=sys.argv[1:] or list(SONGS); os.makedirs('out',exist_ok=True); loops=json.load(open('out/loops.json')) if os.path.exists('out/loops.json') else {}
    for n in names:
        s,room=SONGS[n](); bad=check(s)
        if bad: print(n,'off the chord:',bad)
        L=play(s,'out/'+n,room); loops[n]=round(L,4); print('   ',mp3('out/'+n,L),'KB'); json.dump(loops,open('out/loops.json','w'),indent=1)
