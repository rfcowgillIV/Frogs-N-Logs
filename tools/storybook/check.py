# Health check of every model as it ships (the packed file), next to the plain originals in full/.  Run from the folder with full/.
import sys,glob,os,numpy as np; sys.path.insert(0,'/home/claude/repos/fnl-extras/tools/storybook'); import pack
D="/home/claude/repos/fnl-extras/Documents/Coding Projects/Unity Projects/Frogs-N-Logs/Assets/Resources/Storybook/"
rows=[]
for f in sorted(glob.glob(D+'*.bytes')):
    n=os.path.basename(f)[:-6]; P=pack.read(f); O=pack.read('/home/claude/sb/full/'+n+'.bytes')
    size=max((p[2].max(0)+np.array(p[1])).max() for p in P)-min((p[2].min(0)+np.array(p[1])).min() for p in P)
    r=dict(n=n,parts=len(P),v=0,t=0,move=0.,flip=0,bad=0,spike=0,frag=0,nan=0,zero=0,bent=0)
    for (nm,pv,x,nn,c,t),(_,_,x0,n0,_,t0) in zip(P,O):
        F=t.reshape(-1,3); a,b,d=x[F[:,0]],x[F[:,1]],x[F[:,2]]; cr=np.cross(b-a,d-a); ar=np.linalg.norm(cr,axis=1)/2; e=np.stack([np.linalg.norm(b-a,axis=1),np.linalg.norm(d-b,axis=1),np.linalg.norm(a-d,axis=1)],1)
        r['v']+=len(x); r['t']+=len(F); r['nan']+=int(~np.isfinite(x).all())+int(~np.isfinite(nn).all()); r['move']=max(r['move'],np.abs(x-x0).max()/size)
        r['zero']+=int((np.linalg.norm(n0,axis=1)<.5).sum())
        ok=ar>1e-9*size*size; u=cr[ok]/(2*ar[ok][:,None]); m=nn[F[ok]].mean(1); m/=np.maximum(np.linalg.norm(m,axis=1,keepdims=True),1e-9); dot=(u*m).sum(1)
        r['flip']+=int((dot<-.2).sum()); r['bent']+=int((dot<.35).sum())
        big=ar[ok]>.00002*size*size; r['bad']+=int(((dot<-.2)&big).sum())
        med=np.median(e.max(1)); r['spike']+=int(((e.max(1)>med*12)&(e.max(1)>.15*size)).sum())
        # loose crumbs: tiny pieces not joined to anything
        par=np.arange(len(x))
        key=np.round(x/size*20000).astype(np.int64); _,inv=np.unique(key,axis=0,return_inverse=True); inv=inv.ravel()
        from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
        E=np.concatenate([F[:,[0,1]],F[:,[1,2]]]); k=inv.max()+1; nc,l=connected_components(coo_matrix((np.ones(len(E)),(inv[E[:,0]],inv[E[:,1]])),shape=(k,k)),directed=False); cnt=np.bincount(l); lo=np.array([np.inf]*nc); 
        r['frag']+=int((cnt<12).sum())
    rows.append(r)
print('models',len(rows),'points',sum(r['v'] for r in rows),'worst move',max(r['move'] for r in rows)*100,'% of its size; nan',sum(r['nan'] for r in rows))
print('name            parts  pts   tris | inside-out  (big ones) | turned away % | spikes | crumbs | no direction')
for r in sorted(rows,key=lambda r:-(r['bad']*50+r['spike']*20+r['frag']*3+r['bent']/r['t']*100)):
    if r['bad'] or r['spike'] or r['frag'] or r['bent']/r['t']>.02 or r['zero']: print(f"{r['n']:16}{r['parts']:4}{r['v']:7}{r['t']:7} | {r['flip']:5} {r['bad']:5} | {r['bent']/r['t']*100:5.1f} | {r['spike']:4} | {r['frag']:4} | {r['zero']}")
