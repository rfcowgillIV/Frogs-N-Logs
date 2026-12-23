# shapes.py: crisp made things (fences, houses, bicycles...) next to the clay ones in clay.py.
from clay import *
def fixw(V,N,F):
    a,b,c=V[F[:,0]],V[F[:,1]],V[F[:,2]]; cr=np.cross(b-a,c-a); fl=(cr*N[F].mean(1)).sum(-1)<0; F=F.copy(); F[fl]=F[fl][:,::-1]; return F[L(cr)>1e-12]
def tone(c,seed=1,amt=.16,foot=0.,scale=2.3):   # hand-painted: a little lighter on top, darker underneath and here and there
    c=H(c) if isinstance(c,str) else np.array(c)
    def f(v,N):
        k=1+amt*(noise(v,scale,seed)-.5)*1.3+.10*N[:,1]; x=np.clip(np.tile(c,(len(v),1))*k[:,None],0,1)
        x=x+(np.array((1,.93,.78))-x)*(np.clip(N[:,1],0,1)*.10)[:,None]+(np.array((.22,.18,.38))-x)*(np.clip(-N[:,1],0,1)*.22)[:,None]
        return mix(x,x*.62,smooth(foot,0,v[:,1])) if foot>0 else x
    return f
def aspaint(col,seed=1): return tone(col,seed) if isinstance(col,(str,np.ndarray,tuple)) else col
def rot(ax,deg):
    a=np.radians(deg); c,s=np.cos(a),np.sin(a); return np.array({'x':((1,0,0),(0,c,-s),(0,s,c)),'y':((c,0,s),(0,1,0),(-s,0,c)),'z':((c,-s,0),(s,c,0),(0,0,1))}[ax],float)
def xf(m,R=None,t=(0,0,0),s=1.):
    v,N,c,f=m; s=np.ones(3)*np.array(s); v=v*s; N=N/s; N/=np.maximum(L(N)[:,None],1e-9)
    if R is not None: v=v@R.T; N=N@R.T
    return v+np.array(t),N,c,fixw(v,N,f)
def rbox(c,h,r,col,R=None,sub=0):   # a box with soft edges
    h=np.array(h,float); r=min(r,h.min()*.98); V=[];N=[];F=[];n=0
    for ax in range(3):
        u,w=(ax+1)%3,(ax+2)%3
        gu=np.unique(np.concatenate([[-h[u],-(h[u]-r)],np.linspace(-(h[u]-r),h[u]-r,sub+2),[h[u]-r,h[u]]])); gw=np.unique(np.concatenate([[-h[w],-(h[w]-r)],np.linspace(-(h[w]-r),h[w]-r,sub+2),[h[w]-r,h[w]]]))
        for s in(-1,1):
            q=np.zeros((len(gu),len(gw),3)); q[...,ax]=s*h[ax]; q[...,u]=gu[:,None]; q[...,w]=gw[None]; q=q.reshape(-1,3); i=np.clip(q,-(h-r),h-r); d=q-i; d/=np.maximum(L(d)[:,None],1e-9); V.append(i+d*r); N.append(d)
            a=np.arange(len(gu)*len(gw)).reshape(len(gu),len(gw))+n; F+=[np.stack([a[:-1,:-1],a[1:,:-1],a[:-1,1:]],-1).reshape(-1,3),np.stack([a[1:,:-1],a[1:,1:],a[:-1,1:]],-1).reshape(-1,3)]; n+=len(q)
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(c,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def slab(c,h,col,R=None,soft=.35):   # the plainest box (24 corners), for roof tiles and slats
    h=np.array(h,float); V=[];N=[];F=[]
    for ax in range(3):
        u,w=(ax+1)%3,(ax+2)%3
        for s in(-1,1):
            n=len(V)
            for a,b in((-1,-1),(1,-1),(1,1),(-1,1)):
                q=np.zeros(3); q[ax]=s; q[u]=a; q[w]=b; m=q*soft; m[ax]=s; V.append(q*h); N.append(m/np.linalg.norm(m))
            F+=[(n,n+1,n+2),(n,n+2,n+3)]
    V,N,F=np.array(V),np.array(N),np.array(F)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(c,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def lathe(prof,col,sides=16,R=None,t=(0,0,0),wob=None):   # spin a profile of (radius, height); repeat a point for a sharp edge
    P=np.array(prof,float); groups=[[0]]; turn=-1. if ((P[1:,0]+P[:-1,0])*(P[1:,1]-P[:-1,1])).sum()<-1e-6 else 1.   # (written from the top down? then turn it right side out)
    for i in range(1,len(P)):
        if np.allclose(P[i],P[i-1]): groups.append([i])
        else: groups[-1].append(i)
    V=[];N=[];F=[];n=0; A=2*np.pi*np.arange(sides)/sides
    for g in groups:
        if len(g)<2: continue
        q=P[g]; seg=q[1:]-q[:-1]; sn=np.stack([seg[:,1],-seg[:,0]],-1); sn/=np.maximum(np.linalg.norm(sn,axis=1)[:,None],1e-9); pn=np.concatenate([sn[:1],(sn[1:]+sn[:-1]),sn[-1:]]); pn/=np.maximum(np.linalg.norm(pn,axis=1)[:,None],1e-9)
        pn=pn*turn
        for (r,y),(nr,ny) in zip(q,pn): V.append(np.stack([np.cos(A)*r,np.full(sides,y),np.sin(A)*r],-1)); N.append(np.stack([np.cos(A)*nr,np.full(sides,ny),np.sin(A)*nr],-1))
        k=len(g); a=np.arange(k*sides).reshape(k,sides)+n; b=np.roll(a,-1,1); F+=[np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]; n+=k*sides
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F)
    if wob is not None: V=wob(V)
    if R is not None: V=V@R.T; N=N@R.T
    V=V+np.array(t,float); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
def disc(prof_r,y,col,sides=16,up=1,R=None,t=(0,0,0)): return lathe([(0,y),(prof_r,y)] if up<0 else [(prof_r,y),(0,y)],col,sides,R,t)
def ring(R0,r,col,sides=32,k=8,R=None,t=(0,0,0)):   # a doughnut lying flat
    a=np.linspace(0,2*np.pi,k+1); return lathe([(R0+r*np.cos(x),r*np.sin(x)) for x in a],col,sides,R,t)
def tubes(pts,rad,sides=6):   # a pipe that doesn't twist
    pts=np.array(pts,float); n=len(pts); rad=np.ones(n)*np.array(rad); T=np.gradient(pts,axis=0); T/=np.maximum(L(T)[:,None],1e-9); X=np.cross(T[0],(0,1,0)) if abs(T[0][1])<.9 else np.cross(T[0],(1,0,0)); X/=np.linalg.norm(X); V=[];N=[]; A=2*np.pi*np.arange(sides)/sides
    for i in range(n):
        X=X-T[i]*(X@T[i]); X/=np.linalg.norm(X); Y=np.cross(T[i],X); d=np.cos(A)[:,None]*X+np.sin(A)[:,None]*Y; V.append(pts[i]+d*rad[i]); N.append(d)
    a=np.arange(n*sides).reshape(n,sides); b=np.roll(a,-1,1); F=[np.stack([a[:-1],a[1:],b[:-1]],-1).reshape(-1,3),np.stack([a[1:],b[1:],b[:-1]],-1).reshape(-1,3)]; k=n*sides
    for e,q in((0,-1),(n-1,1)): V.append(pts[e][None]+T[e]*q*rad[e]*.3); N.append((T[e]*q)[None]); F.append(np.stack([a[e],b[e],np.full(sides,k)],-1)); k+=1
    V,N,F=np.concatenate(V),np.concatenate(N),np.concatenate(F); return V,N,fixw(V,N,F)
def pipe(pts,r,col,sides=6): V,N,F=tubes(pts,r,sides); return V,N,np.clip(aspaint(col)(V,N),0,1),F
def rod(a,b,r,col,sides=6,r2=None): return pipe([a,b],[r,r if r2 is None else r2],col,sides)
def poly(quads,col):   # flat faces: lists of corner points
    V=[];N=[];F=[]
    for q in quads:
        q=np.array(q,float); nn=np.cross(q[1]-q[0],q[2]-q[0]); nn/=np.linalg.norm(nn); n=len(V); V+=list(q); N+=[nn]*len(q); F+=[(n,n+i,n+i+1) for i in range(1,len(q)-1)]
    V,N,F=np.array(V),np.array(N),np.array(F); return V,N,np.clip(aspaint(col)(V,N),0,1),fixw(V,N,F)
class Masker:   # remembers which bits can be recoloured (colour is stored with a marker)
    def __init__(s): s.keys=[]
    def __call__(s,m): s.keys.append(np.round(m[0],5)); return m
    def fn(s):
        K=set(map(tuple,np.concatenate(s.keys))); return lambda v,c: np.array([tuple(q) in K for q in np.round(v,5)])*1.
