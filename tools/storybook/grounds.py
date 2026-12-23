# Chapter 2 grounds: four tiling textures, and three painted maps (100 x 100 m, north up).
import numpy as np, cv2
rng=np.random.RandomState(3); S=1024
def fb(lo,hi,seed,S=S,ax=1.,ay=1.,p=1.1):   # smooth noise that tiles, 0..1
    r=np.random.RandomState(seed); f=np.fft.fft2(r.randn(S,S)); k=np.hypot(np.fft.fftfreq(S)[:,None]*S*ay,np.fft.fftfreq(S)[None]*S*ax); m=np.where((k>=lo)&(k<=hi),1/np.maximum(k,1)**p,0); x=np.real(np.fft.ifft2(f*m)); x=(x-x.mean())/x.std(); return np.clip(.5+x*.22,0,1).astype(np.float32)
H=lambda s:np.array([int(s[i:i+2],16)/255 for i in(0,2,4)],np.float32)
sm=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
def mix(a,b,t): return a*(1-t[...,None])+(H(b) if isinstance(b,str) else b)*t[...,None]
flat=lambda c,S=S:np.tile(H(c),(S,S,1))
def put(n,im): cv2.imwrite(n,(np.clip(im,0,1)[...,[2,1,0]+([3] if im.shape[-1]==4 else [])]*255+.5).astype(np.uint8))
def strokes(im,n,l,w,cols,seed,ang=None,jit=.5):   # little brush strokes, wrapped round the edges
    r=np.random.RandomState(seed); u=(im*255).astype(np.uint8).copy(); big=cv2.copyMakeBorder(u,64,64,64,64,cv2.BORDER_WRAP)
    for i in range(n):
        x,y=r.randint(0,S,2); a=(ang if ang is not None else 0)+r.randn()*jit; L=l*(.6+.8*r.rand()); c=(H(cols[r.randint(len(cols))])*255*(.93+.14*r.rand())); dx,dy=np.sin(a)*L,-np.cos(a)*L; pts=np.array([(-w*np.cos(a),-w*np.sin(a)),(dx*.6-w*.6*np.cos(a),dy*.6-w*.6*np.sin(a)),(dx,dy),(dx*.6+w*.6*np.cos(a),dy*.6+w*.6*np.sin(a)),(w*np.cos(a),w*np.sin(a))])
        for ox in((0,) if 64<x<S-64 else (0,-S,S)):
            for oy in((0,) if 64<y<S-64 else (0,-S,S)): cv2.fillPoly(big,[((pts+(x+64+ox,y+64+oy))*16).astype(np.int32)],tuple(float(q) for q in np.clip(c,0,255)),cv2.LINE_AA,4)
    return big[64:-64,64:-64].astype(np.float32)/255
# grass, short and springy
g=mix(mix(flat('6fa53c'),'8bbf49',sm(.4,.7,fb(2,9,1))),'5a9135',sm(.55,.8,fb(3,14,2))); g=strokes(g,5200,17,2.3,('7db244','8fc64e','679c38','a3d45c','588d32'),1); put('tex/Ground_Lawn.png',g)
# wet tarmac
a=mix(mix(flat('5d6474'),'6d7586',sm(.4,.75,fb(2,8,3))),'4c5262',sm(.55,.8,fb(4,18,4))); sp=fb(90,260,5,p=0); a=mix(a,'8d95a6',sm(.80,.95,sp)*.8); a=mix(a,'3e4352',sm(.22,.08,sp)*.7); c=np.abs(fb(2,24,8,p=1.4)-.5); a=mix(a,'3a3f4e',sm(.008,.0,c)*sm(.5,.62,fb(1,4,9))*.8); put('tex/Ground_Asphalt.png',a)
# sand, blown into ripples
y=np.arange(S)[:,None]/S; w=fb(1,6,10); r_=np.sin(2*np.pi*(y*26)+(w-.5)*16+(fb(4,12,11)-.5)*5); d=mix(mix(flat('ecc98c'),'f7dca6',sm(.1,.95,r_)*.85),'d3a566',sm(-.35,-1,r_)*.75); d=mix(d,'e0b377',sm(.55,.8,fb(2,7,12))*.45); sp=fb(120,300,13,p=0); d=mix(d,'c28f55',sm(.86,.97,sp)*.6); d=mix(d,'fff0cc',sm(.12,.03,sp)*.6); put('tex/Ground_Sand.png',d)
# cave floor: worn slabs with dark cracks
def cells(n,seed):
    r=np.random.RandomState(seed); P=r.rand(n*n,2); P=(np.stack(np.meshgrid(np.arange(n),np.arange(n)),-1).reshape(-1,2)+.15+.7*P)/n; Q=np.concatenate([P+(i,j) for i in(-1,0,1) for j in(-1,0,1)]); ids=np.tile(np.arange(n*n),9); X,Y=np.meshgrid(np.arange(S)/S,np.arange(S)/S); X=X+(fb(3,16,seed+1)-.5)*.05; Y=Y+(fb(3,16,seed+2)-.5)*.05
    from scipy.spatial import cKDTree
    dd,ii=cKDTree(Q).query(np.stack([X,Y],-1),k=2); return ((dd[...,1]-dd[...,0])*n).astype(np.float32),ids[ii[...,0]]
e,i=cells(7,20); t=np.random.RandomState(2).rand(49)[i].astype(np.float32); k=mix(mix(flat('6a6288'),'7f769f',t),'544c70',sm(.5,.8,fb(3,14,21))*.6); k=mix(k,'9a90ba',sm(.12,.26,e)*sm(.42,.28,e)*.35); k=mix(k,'2f2946',sm(.13,.03,e)*.9); k=mix(k,'4d8f86',sm(.66,.82,fb(4,20,22))*.45); put('tex/Ground_Rock.png',k)
# ---- the painted maps
M=2048; ax=(np.arange(M)+.5)/M*100-50; X,Z=np.meshgrid(ax,-ax); X=X.astype(np.float32); Z=Z.astype(np.float32)
N=lambda lo,hi,s:cv2.resize(fb(lo,hi,s),(M,M),interpolation=cv2.INTER_LINEAR)
n1,n2,n3=N(8,60,30),N(2,10,31),N(60,200,32)
wob=(n1-.5)*.35
def slabs(sx,sz,off,seed,gap=.10):   # paving stones: colour and edge distance
    row=np.floor(Z/sz); x=X/sx+off*(row%2); cx=np.floor(x); fx=(x-cx-.5)*sx; fz=(Z/sz-row-.5)*sz; e=np.minimum(sx/2-np.abs(fx),sz/2-np.abs(fz)); h=np.sin(cx*12.9898+row*78.233+seed)*43758.5453; return e,(h-np.floor(h)).astype(np.float32)
def over(base,al,col,a): return base*(1-a[...,None])+col*a[...,None],np.maximum(al,a)
FL=lambda c:np.tile(H(c),(M,M,1))
# Backyard: a winding path of stones, a brick patio by the house, flower beds along the fence
c,a=FL('8a6a48'),np.zeros((M,M),np.float32)
bed=np.maximum(sm(30.6,31.0,np.abs(X)+wob),sm(-24.0,-24.4,Z+wob))*sm(33.7,33.5,np.abs(X))*sm(-26.6,-26.4,Z); soil=mix(mix(FL('6b4a33'),'553927',sm(.4,.7,n1)),'86603f',sm(.7,.9,n3)); c,a=over(c,a,soil,bed)
pc=5*np.sin(Z*.11)+1; e,h=slabs(1.55,1.25,.5,3); px=np.abs(X-pc)+wob*.6; path=sm(1.45,1.25,px)*sm(19,18.6,Z)*sm(-24.2,-23.8,Z); stone=sm(.03,.12,e+(n1-.5)*.10); st=mix(mix(FL('c9bda6'),'e2d8c2',h),'a89c88',sm(.55,.8,n1)*.6); c,a=over(c,a,mix(FL('7d9a4a'),'6b8a3e',n1),path*.75*(1-stone)); c,a=over(c,a,st,path*stone)
e,h=slabs(1.15,.56,.5,7); pat=sm(18.5,18.7,Z)*sm(31.2,30.9,np.abs(X)); br=mix(mix(mix(FL('c5765a'),'dc9170',h),'a95f48',sm(.6,.9,np.abs(h*7%1))*.7),'b98a78',sm(.55,.85,n1)*.4); br=mix(br,'e6d6bc',sm(.055,.02,e)); c,a=over(c,a,br,pat); c,a=over(c,a,FL('e6d6bc'),pat*sm(18.95,18.85,Z)); put('tex/Paint_Backyard.png',np.dstack([c,a]))
# Rainy street: everything is paint here (road, kerbs, pavement, little front gardens)
az=np.abs(Z); road=mix(mix(FL('545b6d'),'626a7d',sm(.35,.7,n2)),'474d5e',sm(.55,.85,n1)*.6); road=mix(road,'7f8798',sm(.85,.97,n3)*.5); c,a=road,np.ones((M,M),np.float32)
paintw=sm(.95,.55,n1)*.25+.72
bike=sm(1.15,1.10,np.abs(az-5.4)); c=mix(c,'4f8f7a',bike*.55*paintw); c=mix(c,'f2efe2',(np.abs(np.abs(az-5.4)-1.18)<.07)*paintw)
c=mix(c,'ffd45a',((az<.10)*1.)*(((X+100)%4.4)<2.4)*paintw)
for x0 in(-20.,12.):
    z_=sm(2.3,2.25,np.abs(X-x0)); c=mix(c,road,z_); c=mix(c,'f6f3e8',z_*(((Z+100)%1.7)<.92)*(az<7.9)*paintw); c=mix(c,'f6f3e8',(np.abs(np.abs(X-x0)-3.0)<.16)*(az<7.9)*paintw)
kerb=(az>8.2)*(az<8.75); c=mix(c,'b7bccb',kerb*1.); c=mix(c,'8e94a6',kerb*(((X+100)%2.2)<.09)*1.); c=mix(c,'3b404f',sm(8.02,8.2,az)*(az<8.2)*.7)
e,h=slabs(2.0,1.15,.5,11); pv=(az>=8.75)*(az<13.4); ps=mix(mix(FL('a2a8b8'),'b9bfcc',h),'8b91a3',sm(.55,.85,n1)*.5); ps=mix(ps,'757b8e',sm(.06,.02,e)); c=mix(c,ps,pv*1.)
gd=sm(13.35,13.45,az); grs=mix(mix(FL('5f9a42'),'78b04e',sm(.4,.7,n2)),'4c8438',sm(.5,.8,n1)*.7); c=mix(c,grs,gd); c=mix(c,'8e94a6',(np.abs(az-13.45)<.10)*1.)
for k,x0 in enumerate([-42+i*12 for i in range(8)]):
    q=x0 if True else 0; w=np.where(Z>0,np.abs(X-x0),np.abs(X-x0-5)); f=(w<.85)*(az>13.4); e2,h2=slabs(.85,.7,.5,13); c=mix(c,mix(mix(FL('cbb79a'),'dccbb0',h2),'8f7d64',sm(.05,.02,e2)),f*1.)
put('tex/Paint_Street.png',np.dstack([c,a]))
# The fair: sawdust paths, and painted circles under the rides
c,a=FL('d9b27a'),np.zeros((M,M),np.float32); d1=np.minimum(np.abs(X)-2.6,np.abs(Z+2)-2.4); d1=np.minimum(d1,15.-Z)
for x0,z0,r0 in((-13,6.5,4.0),(13,6.5,4.0),(-13,-11,3.6)): d1=np.minimum(d1,np.hypot(X-x0,Z-z0)-r0)
p=sm(.25,-.25,d1+wob*1.6); saw=mix(mix(FL('d9b27a'),'e8c791',sm(.4,.7,n1)),'c0945c',sm(.7,.92,n3)*.7+sm(.6,.85,n2)*.3); saw=mix(saw,'b98d58',sm(-.7,-.1,d1)*.5); c,a=over(c,a,saw,p)
for x0,z0,r0,k in((-13,6.5,3.0,'ff8a7a'),(13,6.5,3.0,'7ac4ff'),(-13,-11,2.6,'ffd86a')):
    r=np.hypot(X-x0,Z-z0); an=np.arctan2(Z-z0,X-x0); s=(np.floor(an/(2*np.pi)*16)%2==0); c=np.where((sm(r0+.65,r0+.60,r)[...,None]>0),mix(np.where(s[...,None],H(k),H('fff4de')).astype(np.float32),'d9b27a',sm(.6,.9,n1)*.25),c)
cf=np.random.RandomState(5)
for i in range(520):
    x,z=cf.uniform(-34,34),cf.uniform(-26,30); r=(np.hypot(ax-x,0)<.5); u,v=int((x+50)/100*M),int((50-z)/100*M)
    if a[v,u]>.6: q=np.zeros(1); cv2.circle(c,(u,v),2,tuple(float(t) for t in H(('ff6a8a','ffd23f','5ac8ff','8fe06a','ffffff')[i%5])),-1,cv2.LINE_AA)
put('tex/Paint_Fair.png',np.dstack([c,a]))
