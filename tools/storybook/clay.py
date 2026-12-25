# clay.py: the tools the Storybook models are sculpted with (sculpt.py, animals.py, scenery.py).
# Each model is a set of smooth blended shapes (signed distance fields) and
# writes them as small binary meshes: positions, normals, vertex colours.  +Z is forward, +Y up.
import numpy as np, struct, os, sys, json
from skimage import measure
OUT=os.environ.get('CLAY_OUT','out')
os.makedirs(OUT,exist_ok=True)
def L(p): return np.sqrt((p**2).sum(-1))
def ell(p,c,r):
    q=(p-np.array(c))/np.array(r); k0=L(q); k1=L(q/np.array(r)); return k0*(k0-1)/np.maximum(k1,1e-9)
def cap(p,a,b,ra,rb=None):
    rb=ra if rb is None else rb; a=np.array(a,float);b=np.array(b,float); ba=b-a
    h=np.clip(((p-a)@ba)/(ba@ba),0,1); return L(p-a-h[...,None]*ba)-(ra+(rb-ra)*h)
def su(a,b,k):
    h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def ss(a,b,k): return -su(-a,b,k)
def smooth(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def mix(a,b,t): t=np.asarray(t)[...,None]; return a*(1-t)+np.array(b)*t
def noise(p,s,seed=0):
    p=p*s+seed*17.3; i=np.floor(p).astype(int); f=p-i; f=f*f*(3-2*f)
    def h(x,y,z): n=(x*374761393+y*668265263+z*2147483647+seed*1274126177)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535.
    r=0
    for dx in(0,1):
        for dy in(0,1):
            for dz in(0,1):
                w=(f[...,0] if dx else 1-f[...,0])*(f[...,1] if dy else 1-f[...,1])*(f[...,2] if dz else 1-f[...,2])
                r=r+w*h(i[...,0]+dx,i[...,1]+dy,i[...,2]+dz)
    return r
def puffs(p,s,seed=0):   # 1 in the middle of each little puff, 0 in the creases: billowy leaves
    q=p*s+seed*5.13; i=np.floor(q).astype(int); best=np.full(q.shape[:-1],9.)
    for dx in(-1,0,1):
        for dy in(-1,0,1):
            for dz in(-1,0,1):
                j=i+np.array((dx,dy,dz)); h=(j[...,0]*374761393+j[...,1]*668265263+j[...,2]*1440662683+seed*1274126177)&0xffffffff; h=((h^(h>>13))*1274126177)&0xffffffff; h=h^(h>>16)
                o=np.stack([(h&1023)/1023.,((h>>10)&1023)/1023.,((h>>20)&1023)/1023.],-1)*.7+.15; best=np.minimum(best,((q-j-o)**2).sum(-1))
    return 1-np.clip(np.sqrt(best)/.95,0,1)
def sweep(v,N,t):   # crumbs: specks that came loose from the rest (a root that got too thin, say) go
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    k,l=connected_components(coo_matrix((np.ones(len(t)*2),(np.r_[t[:,0],t[:,1]],np.r_[t[:,1],t[:,2]])),shape=(len(v),)*2),directed=False)
    if k<2: return v,N,t
    n=np.bincount(l); keep=(n>=24)|(n>=.04*len(v))
    if keep.all(): return v,N,t
    m=keep[l]; new=np.cumsum(m)-1; return v[m],N[m],new[t[m[t[:,0]]]]
def mesh(f,lo,hi,res,color):
    lo=np.array(lo,float);hi=np.array(hi,float); res=np.ones(3)*np.array(res); n=np.maximum(((hi-lo)/res).astype(int)+1,4)
    g=[np.linspace(lo[i],hi[i],n[i]) for i in range(3)]
    P=np.stack(np.meshgrid(*g,indexing='ij'),-1); d=f(P)
    sp=[(hi[i]-lo[i])/(n[i]-1) for i in range(3)]
    v,t,_,_=measure.marching_cubes(d,0,spacing=sp); v=v+lo
    e=res.min()*.5; N=np.stack([f(v+np.eye(3)[i]*e)-f(v-np.eye(3)[i]*e) for i in range(3)],-1); N/=np.maximum(L(N)[:,None],1e-9)
    v,N,t=sweep(v,N,t); a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; cr=np.cross(b-a,c-a); fl=(cr*(N[t].mean(1))).sum(-1)<0
    t=t.copy(); t[fl]=t[fl][:,::-1]; t=t[L(cr)>1e-10]
    col=np.clip(color(v,N),0,1); return v,N,col,t
MASK={'Frog':lambda c:(c[:,1]-np.maximum(c[:,0],c[:,2])>.09)*1.,'Fly':lambda c:(c.max(1)<.5)*1.}
MASKS={}   # name -> function(vertices, colours) giving 1 where the model can be recoloured
def save(name,parts):
    # parts: list of (part name, pivot, mesh)
    with open(f'{OUT}/{name}.bytes','wb') as o:
        o.write(b'FNL1'+struct.pack('<i',len(parts))); tv=0
        for pn,pv,(v,N,c,t) in parts:
            b=pn.encode(); o.write(struct.pack('<B',len(b))+b+struct.pack('<3f',*pv)+struct.pack('<ii',len(v),len(t)*3))
            o.write((v-np.array(pv)).astype('<f4').tobytes()); o.write(N.astype('<f4').tobytes())
            o.write((np.concatenate([c,(MASK[name](c) if name in MASK else MASKS[name](v,c) if name in MASKS else np.zeros(len(c)))[:,None]],1)*255+.5).astype('u1').tobytes()); o.write(t.astype('<u2' if len(v)<65536 else '<u4').tobytes()); tv+=len(v)
            assert len(v)<65536
        print(name,len(parts),'parts',tv,'verts',o.tell()//1024,'KB')
mir=lambda p: np.stack([np.abs(p[...,0]),p[...,1],p[...,2]],-1)
H=lambda s: np.array([int(s[i:i+2],16)/255. for i in(0,2,4)])
base=lambda v,c: np.tile(H(c),(len(v),1))

fz=lambda v,s=0: noise(v,22,5+s)*.5+noise(v,47,9+s)*.5
def fur(f,amp=.022): # tufts
    return lambda p: f(p)-amp*(noise(p*np.array((1,1,.40)),13,2)-.35)
def orb(c,r,col,n=12,m=8):   # a small ball with properly round sides
    c=np.array(c,float); r=np.array(r)*np.ones(3); A=2*np.pi*np.arange(n)/n; q=[np.array([(0,-1.,0)])]+[np.stack([np.cos(A)*np.sin(e),np.full(n,-np.cos(e)),np.sin(A)*np.sin(e)],-1) for e in np.pi*np.arange(1,m)/m]+[np.array([(0,1.,0)])]
    q=np.concatenate(q); a=1+np.arange((m-1)*n).reshape(m-1,n); b=np.roll(a,-1,1); e=len(q)-1; F=np.concatenate([np.stack([np.zeros(n,int),a[0],b[0]],-1),np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3),np.stack([np.full(n,e),b[-1],a[-1]],-1)])
    v=c+q*r; N=q/r; N/=L(N)[:,None]; x,y,z=v[F[:,0]],v[F[:,1]],v[F[:,2]]; fl=(np.cross(y-x,z-x)*N[F].mean(1)).sum(-1)<0; F[fl]=F[fl][:,::-1]; return v,N,np.clip(col(v,N),0,1),F
def ball(c,r,col,res=.012): 
    c=np.array(c); r=np.array(r)*np.ones(3)
    k=r.max()/res
    if k<3.4: return orb(c,r,col,*((7,4) if k<1.1 else (9,5) if k<1.7 else (12,8) if k<2.6 else (16,10)))   # (too small to carve)
    return mesh(lambda p:ell(p,c,r),c-r-.03,c+r+.03,res,col)
def merge(ms):
    V=[];n=0;T=[];NN=[];C=[]
    for v,N,c,t in ms: V.append(v);NN.append(N);C.append(c);T.append(t+n);n+=len(v)
    return np.concatenate(V),np.concatenate(NN),np.concatenate(C),np.concatenate(T)
flip=lambda f:(lambda p:f(p*np.array((-1,1,1))))

# ---- plain strips and tubes, for thin things that clay can't do (reeds, grass, twigs)
def tube(pts,rad,col,sides=5,flat=1.):
    pts=np.array(pts,float); n=len(pts); T=np.gradient(pts,axis=0); T/=np.maximum(L(T)[:,None],1e-9)
    ref=np.array((0,0,1.)) if abs(T[0]@np.array((0,0,1.)))<.9 else np.array((1.,0,0)); V=[];N=[];C=[];F=[]
    for i in range(n):
        X=np.cross(ref,T[i]); X/=max(np.linalg.norm(X),1e-9); Y=np.cross(T[i],X)
        for s_ in range(sides):
            a=2*np.pi*s_/sides; V.append(pts[i]+X*np.cos(a)*rad[i]+Y*np.sin(a)*rad[i]*flat); m=X*np.cos(a)*flat+Y*np.sin(a); N.append(m/np.linalg.norm(m)); C.append(col(i/(n-1)))
    for i in range(n-1):
        for s_ in range(sides):
            a,b=i*sides+s_,i*sides+(s_+1)%sides; F+=[(a,b,a+sides),(b,b+sides,a+sides)]
    V,N,C,F=np.array(V),np.array(N),np.array(C),np.array(F); a,b,c=V[F[:,0]],V[F[:,1]],V[F[:,2]]; fl=(np.cross(b-a,c-a)*N[F].mean(1)).sum(-1)<0; F[fl]=F[fl][:,::-1]; return V,N,C,F
def petal(P,X,U,l,w,colr,thick=.12,curl=0.,sides=6):   # a leaf or petal: starts at P, grows along X, faces U
    X=np.array(X,float); X/=np.linalg.norm(X); U=np.array(U,float); U-=X*(U@X); U/=np.linalg.norm(U); S=np.cross(X,U); V=[];N=[];C=[];F=[]; T=(0,.18,.42,.68,.88,1.); W=(.25,.72,1.,.86,.48,.03)
    for i,(t,q) in enumerate(zip(T,W)):
        c=np.array(P)+X*l*t+U*curl*l*t*t
        for k in range(sides):
            a=2*np.pi*k/sides; V.append(c+S*np.cos(a)*w*q+U*(np.sin(a)*w*q*thick+abs(np.cos(a))*w*q*.18)); m=U*np.sin(a)+S*np.cos(a)*.35; N.append(m/np.linalg.norm(m)); C.append(colr(t))
    n=len(T)
    for i in range(n-1):
        for k in range(sides): a,b=i*sides+k,i*sides+(k+1)%sides; F+=[(a,b,a+sides),(b,b+sides,a+sides)]
    V,N,C,F=np.array(V),np.array(N),np.array(C),np.array(F); a,b,c=V[F[:,0]],V[F[:,1]],V[F[:,2]]; fl=(np.cross(b-a,c-a)*N[F].mean(1)).sum(-1)<0; F[fl]=F[fl][:,::-1]; return V,N,np.clip(C,0,1),F
