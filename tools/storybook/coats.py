# The frog's patterned coats: the same frog (Frog.bytes), painted differently.  Each coat is just
# a colour for every point of the model, so it costs nothing extra to draw.  usage:
#   python3 coats.py            writes Resources/Storybook/Coats/<Name>.bytes
#   python3 coats.py preview    also writes whole frogs to out/ for stick.html to draw
import os, struct, sys
import numpy as np
os.environ.setdefault('CLAY_OUT','/tmp/clay_out')
from clay import smooth, mix, noise, H
A=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../Documents/Coding Projects/Unity Projects/Frogs-N-Logs/Assets/Resources/Storybook/')

def load(path):
    import pack; os.makedirs('out',exist_ok=True); pack.write('out/_full.bytes',pack.read(path),False)   # (it ships squeezed)
    d=open('out/_full.bytes','rb').read(); o=4; n,=struct.unpack_from('<i',d,o); o+=4; parts=[]
    for _ in range(n):
        l=d[o]; name=d[o+1:o+1+l].decode(); o+=1+l; piv=np.array(struct.unpack_from('<3f',d,o)); o+=12
        v,i=struct.unpack_from('<2i',d,o); o+=8
        P=np.frombuffer(d,'<f4',v*3,o).reshape(-1,3).astype(float); o+=v*12; N=np.frombuffer(d,'<f4',v*3,o).reshape(-1,3).astype(float); o+=v*12
        parts.append((name,P+piv,N,np.frombuffer(d,'u1',v*4,o).reshape(-1,4)/255.,o)); o+=v*4+i*2
    return d,parts

flat=lambda v,c: np.tile(H(c),(len(v),1))
hyp=lambda *a: np.sqrt(sum(x*x for x in a))
def fbm(v,s,k=0): return noise(v,s,k)*.6+noise(v,s*2.1,k+3)*.3+noise(v,s*4.3,k+7)*.1
def rnd(i,k=0): n=(i[...,0]*374761393+i[...,1]*668265263+k*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535.

# ---- the frog's own features (from sculpt.py)
def mouth(v): return v[:,1]-(.400+.72*np.abs(v[:,0])**1.7+.02*(v[:,2]-.4))
def bellyat(v,N): return smooth(.40,.30,v[:,1]+.05*np.sin(v[:,0]*9))*smooth(.35,-.2,N[:,1])
def jawat(v,N): return smooth(.10,.25,v[:,2])*smooth(.0,-.012,mouth(v))*smooth(.6,.2,N[:,1])
def face(c,v,N,cheek,line):
    c=mix(c,H(cheek),smooth(.085,.03,hyp(np.abs(v[:,0])-.33,v[:,1]-.555))*smooth(.25,.45,v[:,2])*.75)
    c=mix(c,H(line),smooth(.017,.004,.85*np.abs(mouth(v)))*smooth(.16,.26,v[:,2]))
    return mix(c,H(line),smooth(.032,.018,hyp(np.abs(v[:,0])-.055,v[:,1]-.56,v[:,2]-.70)))
def eye(side,v,N,a1,a2):
    D=np.array((.30*side,.34,.89)); D/=np.linalg.norm(D); a=np.arccos(np.clip(N@D,-1,1))
    c=mix(flat(v,'fff8dc'),H(a1),smooth(1.02,.94,a)); c=mix(c,H(a2),smooth(.94,.98,a)*smooth(1.04,.98,a)); c=mix(c,H('16120f'),smooth(.66,.60,a))
    D2=D+np.array((-.18*side+.12,.36,0)); D2/=np.linalg.norm(D2); c=mix(c,H('ffffff'),smooth(.26,.20,np.arccos(np.clip(N@D2,-1,1))))
    D3=D+np.array((.10,-.26,0)); D3/=np.linalg.norm(D3); return mix(c,H('ffffff'),smooth(.12,.08,np.arccos(np.clip(N@D3,-1,1))))

# ---- the coats: back(v,N,limb) paints everything but the tummy
def bee(v,N,limb):
    c=mix(flat(v,'ffc21f'),H('ffdc58'),smooth(.3,.9,N[:,1])*.6); w=(fbm(v,5,2)-.5)*.17; z=v[:,2]+w
    if limb: return mix(c,H('2a1a14'),smooth(.35,.75,np.sin((v[:,2]*1.3+v[:,1]*1.6+w)*21)))
    d=np.zeros(len(v))
    for at,half in ((.12,.062),(-.17,.075),(-.46,.07)): d=np.maximum(d,smooth(half,half-.022,np.abs(z-at)))
    spot=smooth(.066,.045,hyp(v[:,0]+w*.4,v[:,2]-.40))*smooth(.5,.8,N[:,1])
    return mix(c,H('2a1a14'),np.maximum(d,spot))
def seeds(v,N,step=.115,r=.024,long=1.7):
    # little drops, laid out over the top and round the sides
    out=np.zeros(len(v)); front=N[:,2]>.62; a=np.where(front,v[:,0],np.arctan2(v[:,0],v[:,1]-.25)*.36); b=np.where(front,v[:,1]+.03,v[:,2])
    keep=1-smooth(.12,.08,hyp(v[:,0],v[:,1]-.55))*front   # (not on his nose)
    j=np.floor(b/step); off=(j%2)*.5; i=np.floor(a/step+off)
    for dj in(-1,0,1):
        for di in(-1,0,1):
            J=j+dj; I=np.floor(a/step+(J%2)*.5)+di; ca=(I+.5-(J%2)*.5)*step; cb=(J+.5)*step
            out=np.maximum(out,smooth(r,r*.55,hyp(a-ca,(b-cb)/long)))
    return out*keep
def strawberry(v,N,limb):
    c=mix(flat(v,'e02440'),H('ff5a62'),smooth(.45,-.1,N[:,1])*.55); c=mix(c,H('b81532'),smooth(.45,.75,fbm(v,6,4))*.35)
    s=seeds(v,N); c=mix(c,H('9c0f2a'),seeds(v,N,r=.034)*.55); c=mix(c,H('ffe08a'),s)
    if limb: return c
    # a leafy top, like a little collar behind his eyes
    x,z=v[:,0],v[:,2]-.06; r=hyp(x,z); t=np.arctan2(x,z); star=.135+.105*np.abs(np.cos(t*3.5))**1.6
    leaf=smooth(star,star-.022,r)*smooth(.25,.5,N[:,1]); c=mix(c,H('4c9a35'),leaf); vein=smooth(.012,.004,np.abs(r*np.sin((t*3.5+np.pi/2)%np.pi-np.pi/2)/3.5))*leaf
    return mix(mix(c,H('7cc653'),leaf*smooth(star*.95,star*.2,r)*.55),H('2f7426'),vein*.8*smooth(.03,.06,r))
def melon(v,N,limb):
    a=np.arctan2(v[:,0],v[:,1]-.2) if not limb else v[:,2]*2.6+v[:,1]*2; jag=.10*np.sin(v[:,2]*34+np.sin(v[:,2]*13)*2)+(fbm(v,9,5)-.5)*.35
    s=np.cos((a+jag*.55)*(6.0 if not limb else 7)); c=mix(flat(v,'8ed05c'),H('b7e37c'),smooth(.4,.8,fbm(v,12,1))*.5)
    return mix(c,H('1d6a35'),smooth(.02,.30,s))
def tree(v,N,limb):
    c=mix(flat(v,'52cf2e'),H('8be84a'),smooth(.5,1,N[:,1])*.5)
    if limb:
        inner=smooth(.10,.45,-np.abs(N[:,1])+.55)*smooth(.30,.16,v[:,1]); return mix(c,H('2f7be0'),inner*.85)
    side=smooth(.46,.41,v[:,1]+.02*np.sin(v[:,2]*20))*smooth(.24,.14,v[:,2]); c=mix(c,H('2a68d8'),side)
    bars=smooth(.45,.8,np.cos(v[:,2]*36+v[:,1]*6)); return mix(c,H('ffe45c'),side*bars)
def koi(v,N,limb):
    # one big patch over his head, more down his back, and a few drops of ink
    c=mix(flat(v,'fffaf0'),H('ffe9dc'),smooth(.2,-.5,N[:,1])*.6); n=fbm(v*np.array((1,.8,.85)),4.1,23)
    if not limb: n=n-.30*smooth(.15,.35,v[:,2])+.62*smooth(.24,.10,hyp(v[:,0]-.10,v[:,1]-.80,v[:,2]-.28))
    c=mix(c,H('ff6a1f'),smooth(.535,.565,n)); c=mix(c,H('e8470f'),smooth(.62,.75,n)*.6)
    m=fbm(v,5.6,29); return mix(c,H('2a2226'),smooth(.625,.65,m)*(0. if limb else smooth(.24,.12,v[:,2])))
def moo(v,N,limb):
    n=fbm(v*np.array((1.05,.7,.9)),4.4,41)
    if not limb: n=n-.30*smooth(.12,.30,v[:,2])+.5*smooth(.27,.15,hyp(v[:,0]-.25,v[:,1]-.72,(v[:,2]-.40)*.8)+(fbm(v,8,6)-.5)*.10)   # a patch over one eye
    return mix(flat(v,'fffaf2'),H('2c2523'),smooth(.525,.55,n))
def galaxy(v,N,limb):
    n=fbm(v,3.2,5); m=fbm(v,4.6,17); c=mix(flat(v,'1b1650'),H('5a2fc0'),smooth(.38,.62,n)); c=mix(c,H('2f7be8'),smooth(.52,.72,m)*.75); c=mix(c,H('f060b8'),smooth(.60,.78,fbm(v,4.0,33))*.85)
    for step,r,k,amt in ((.085,.0155,1,.55),(.17,.027,9,.42)):    # little stars and big ones
        for ax in(0,1,2):
            q=np.delete(v,ax,1); w=smooth(.55,.8,np.abs(N[:,ax])); i=np.floor(q/step).astype(int); h=rnd(i,k+ax); o=np.stack([rnd(i,k+ax+20),rnd(i,k+ax+40)],1)*.5+.25; d=(q/step-i-o)*step
            t=np.arctan2(d[:,1],d[:,0]); rr=r*(1+.0*np.cos(4*t)); c=mix(c,H('fff6d8'),smooth(rr,rr*.45,hyp(d[:,0],d[:,1]))*(h<amt)*w)
    return c
def candy(v,N,limb):
    t=v[:,2]*1.0+v[:,0]*.75+v[:,1]*.55 if not limb else v[:,2]*1.1+v[:,1]*1.3+np.abs(v[:,0])*.3; s=np.cos(t*2*np.pi/.225); c=mix(flat(v,'fffaf4'),H('e01f30'),smooth(-.02,.14,s))
    return mix(c,H('38a04a'),smooth(.92,.975,-s))
def dough(v,N): return mix(mix(flat(v,'b96a2e'),H('d28a45'),smooth(-.2,.9,N[:,1])*.45),H('8f4a1b'),smooth(.55,.8,fbm(v,14,3))*.4)
def ginger(v,N,limb):
    c=dough(v,N); icing=H('fffdf6')
    if limb:
        foot=v[:,1]-.115-.018*np.sin(np.arctan2(v[:,2]*2,v[:,0])*5+v[:,2]*46); return mix(c,icing,smooth(.021,.011,np.abs(foot)))
    edge=v[:,1]-.405-.030*np.sin(v[:,2]*30); c=mix(c,icing,smooth(.021,.010,np.abs(edge))*smooth(.22,.12,v[:,2]))              # a wavy line round the middle
    c=mix(c,icing,smooth(.019,.009,np.abs(v[:,1]-.668-.020*np.sin(v[:,0]*46+1.6)))*smooth(.30,.40,v[:,2])*smooth(.235,.215,np.abs(v[:,0])))      # and a fringe
    for s in(-1,1):                                                                                                               # squiggles down his back
        c=mix(c,icing,smooth(.019,.009,np.abs(v[:,0]-s*(.185+.028*np.sin(v[:,2]*32)))*.8)*smooth(.35,.6,N[:,1])*smooth(.20,.12,v[:,2])*smooth(-.60,-.54,v[:,2]))
    for z,col in((.06,'e8334a'),(-.13,'fff6dd'),(-.32,'3fae55')):                                                                 # gumdrops
        r=hyp(v[:,0],v[:,2]-z); top=smooth(.4,.6,N[:,1]); c=mix(c,H('7d3f16'),smooth(.062,.050,r)*top*.7); c=mix(c,H(col),smooth(.050,.040,r)*top); c=mix(c,H('ffffff'),smooth(.016,.008,hyp(v[:,0]-.014,v[:,2]-z-.014))*top*.85)
    return c
QUILT=['f28b82','fbc56d','8ecf8a','7cbfe8','c9a2ea','f7e3b0','f6a5c0','6fc7b8']
def patchy(v,N,limb):
    step=.185 if not limb else .15; c=np.zeros((len(v),3)); ax=np.argmax(np.abs(N)*np.array((1,1.25,1)),1); st=np.zeros(len(v))
    for a in range(3):
        m=ax==a; q=np.delete(v,a,1)[m]+np.array((.0925,.03)); i=np.floor(q/step).astype(int); f=q/step-i; k=(rnd(i,a*7+2)*len(QUILT)).astype(int)%len(QUILT); pal=np.array([H(x) for x in QUILT]); cc=pal[k]; how=rnd(i,a*7+50)
        dots=smooth(.17,.12,hyp((f[:,0]*3)%1-.5,(f[:,1]*3)%1-.5)); bars=smooth(.1,.3,np.cos(f[:,0]*np.pi*8)); chk=((np.floor(f[:,0]*4)+np.floor(f[:,1]*4))%2)
        cc=mix(cc,(1,1,1),dots*(how<.30)*.85); cc=mix(cc,(1,1,1),bars*((how>=.30)&(how<.52))*.45); cc=mix(cc,(1,1,1),chk*((how>=.52)&(how<.70))*.35); c[m]=cc
        e=np.minimum(np.minimum(f[:,0],1-f[:,0]),np.minimum(f[:,1],1-f[:,1]))*step; along=np.where(np.minimum(f[:,0],1-f[:,0])<np.minimum(f[:,1],1-f[:,1]),q[:,1],q[:,0]); st[m]=smooth(.013,.006,e)*(np.cos(along*2*np.pi/.046)>-.25)
    return mix(c,H('6b4a34'),st*.85)

# name: back, tummy, jaw, toes, cheeks, lines, iris, iris edge
COATS={
 'Bumblebee':  (bee,'fff0b8','fff0b8','2a1a14','ff9a4a','3a2114','f58a25','b85a10'),
 'Strawberry': (strawberry,'ffe0d8','ffd9d2','7cc653','ff9aa8','6e0f22','8fd05c','4c9a35'),
 'Watermelon': (melon,'ff6478','ff7a8a','3f9a4a','ffd0d4','1d4a26','ffb52e','c97a10'),
 'TreeFrog':   (tree,'fdf7e2','fdf7e2','ff7d1c','ff9a5c','245214','f0301c','a3120c'),
 'Koi':        (koi,'fffaf2','fffaf2','ffc7a6','ffa58c','6b3a28','ffb52e','c97a10'),
 'Moo':        (moo,'ffe3dc','ffb9b4','5a463c','ff9f9a','4a2f28','8fc7f0','3f7fb8'),
 'Galaxy':     (galaxy,'b7a4ff','b7a4ff','ff9ae0','ff8fd6','1c1140','8fe6ff','3a8fe0'),
 'CandyCane':  (candy,'fffaf4','fffaf4','e01f30','ff9a9a','7a1420','7fd06a','2f8a3f'),
 'Gingerbread':(ginger,'d9995a','dfa468','a85c25','f0806a','5a2a0e','ffd36b','c98a20'),
 'Patchwork':  (patchy,'fdf1d6','fdf1d6','f2a65a','f7908a','5a3d2c','ffc13b','c97a10'),
}
def paint(name,part,v,N):
    back,tummy,jaw,toes,cheek,line,i1,i2=COATS[name]
    if part.startswith('Eye'): return eye(-1 if part=='EyeL' else 1,v,N,i1,i2)
    limb=part!='Body'; c=back(v,N,limb)
    if limb: return mix(c,H(toes),smooth(.100,.062,v[:,1])*.92)
    b,j=bellyat(v,N),jawat(v,N)
    if name=='Watermelon':
        c=mix(c,H('eef8d0'),np.maximum(smooth(.47,.42,v[:,1]+.05*np.sin(v[:,0]*9))*smooth(.6,.1,N[:,1])*smooth(.2,.1,v[:,2]),0))
    c=mix(mix(c,H(tummy),b),H(jaw),j)
    if name=='Watermelon':
        a,h=v[:,0],v[:,1]
        for x,y in((-.22,.30),(.22,.30),(0,.27),(-.12,.20),(.12,.20),(-.30,.38),(.30,.38)): c=mix(c,H('33171c'),smooth(.020,.012,hyp(a-x,(h-y)/1.5))*smooth(.2,.4,v[:,2])*smooth(.2,-.1,N[:,1]))
    return face(c,v,N,cheek,line)

# "Plain" is for the one-colour skins (pink, gold...).  FrogsToon.shader paints those with a colour
# from the shop, by this much at each point (the alpha).  His cheeks, toes and tummy keep their own
# colours, so there the point is all cheek (or toe) and the alpha says how much of it shows.
GD='3f8f2c'
def plain(part,v,N,old):
    if part.startswith('Eye'): return np.concatenate([old[:,:3],np.zeros((len(v),1))],1)
    if part!='Body':
        g=mix(flat(v,'62b736'),H(GD),smooth(.35,.75,N[:,1])*(noise(v,9,3)>.62)*.7); u=smooth(.095,.055,v[:,1])*.8; own=flat(v,'f6b35c')
    else:
        g=mix(flat(v,'6cc23a'),H(GD),smooth(.2,.9,N[:,1])*.10)
        for x,z,r in((0,-.42,.10),(.19,-.25,.085),(-.20,-.20,.095),(.05,-.12,.07),(.17,-.52,.06),(-.14,-.48,.065),(-.08,.12,.05),(.10,.08,.045)): g=mix(g,H(GD),smooth(r,r*.72,hyp(v[:,0]-x,v[:,2]-z))*smooth(.35,.6,N[:,1])*.85)
        b,j=bellyat(v,N),jawat(v,N); u=b*(1-j)+j; own=flat(v,'f3efb4'); w=smooth(.085,.03,hyp(np.abs(v[:,0])-.33,v[:,1]-.555))*smooth(.25,.45,v[:,2])*.75
        u2=u*(1-w)+w; own=mix(own,H('f79a72'),np.where(u2>1e-3,w/np.maximum(u2,1e-3),0)); u=u2; no=H('6cc23a')
        g,own=face(g,v,N,'6cc23a','2c4a1c'),mix(mix(own,H('2c4a1c'),smooth(.017,.004,.85*np.abs(mouth(v)))*smooth(.16,.26,v[:,2])),H('2c4a1c'),smooth(.032,.018,hyp(np.abs(v[:,0])-.055,v[:,1]-.56,v[:,2]-.70)))
    return np.concatenate([np.where(u[:,None]>.02,own,g),1-u[:,None]],1)
def shaded(tint,v,c,gain=2.6):  # what the shader makes of it, for the pictures in the shop
    if tint is None: return c[:,:3]
    lin=np.where(c[:,:3]<=.04045,c[:,:3]/12.92,((c[:,:3]+.055)/1.055)**2.4); lum=np.clip(lin@np.array((.3,.59,.11))*gain,0,1)[:,None]
    if isinstance(tint,str): import colorsys; tint=np.array([colorsys.hsv_to_rgb(h%1,.62,1) for h in v[:,2]*.9+v[:,0]*.3+.55])*1.25
    out=np.clip(lin*(1-c[:,3:])+lum*np.array(tint)**1.35*c[:,3:]*.60,0,1); return np.where(out<=.0031308,out*12.92,1.055*out**(1/2.4)-.055) # (.56: about how bright they come out in the game)
PLAIN={'Classic':None,'Gold':(1,.82,.3),'Blue':(.35,.6,1.25),'Pink':(1.3,.6,.85),'Shadow':(.35,.35,.42),'Lime':(.75,1.35,.3),'Swamp':(.55,.62,.32),'Glow':(.55,1.7,1.25),'Sunset':(1.45,.7,.3),'Lily':(1.35,1.05,1.2),'Ice':(.8,1.15,1.5),'River':(.35,1.2,1.35),'Rainbow':'rainbow','Comet':(.55,.75,1.6)}

if __name__=='__main__':
    d,parts=load(A+'Frog.bytes'); os.makedirs(A+'Coats',exist_ok=True); show='preview' in sys.argv; S='/home/claude/sb/out/Coat_'
    b8=lambda c:(np.clip(c,0,1)*255+.5).astype(np.uint8); none=lambda v:np.zeros((len(v),1))
    def whole(name,cols):
        raw=bytearray(d)
        for (part,v,N,old,o),c in zip(parts,cols): raw[o:o+len(v)*4]=b8(np.concatenate([c[:,:3],none(v)],1)).tobytes()
        open(S+name+'.bytes','wb').write(raw)
    for name in COATS:
        cols=[np.concatenate([paint(name,part,v,N),none(v)],1) for part,v,N,old,o in parts]; open(A+'Coats/'+name+'.bytes','wb').write(b''.join(b8(c).tobytes() for c in cols))
        if show: whole(name,cols)
    cols=[plain(part,v,N,old) for part,v,N,old,o in parts]; open(A+'Coats/Plain.bytes','wb').write(b''.join(b8(c).tobytes() for c in cols))
    if show:
        for name,tint in PLAIN.items(): whole(name,[shaded(tint,v,c) if tint is not None else old for (part,v,N,old,o),c in zip(parts,cols)])
