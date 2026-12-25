# Squeezes the models for shipping (FNL1 -> FNL2, read by Scripts/StoryPack.cs), or back again for the tools.
#   pack.py out/HatTop.bytes ... Assets/Resources/Storybook     packs them into that folder
#   pack.py --unpack Assets/Resources/Storybook/Frog.bytes ... out
import numpy as np, struct, sys, os
def zz(d): d=d.astype(np.int64); return np.where(d<0,-2*d-1,2*d).astype(np.uint32)
def split(u): assert u.max(initial=0)<65536; return (u&255).astype('u1').tobytes()+(u>>8).astype('u1').tobytes()
def steps(q): return split(zz(np.diff(q.astype(np.int64),prepend=0)))
def octa(n):
    n=n.astype(np.float64); n=n/np.maximum(np.abs(n).sum(1,keepdims=True),1e-9); xy=n[:,:2].copy(); m=n[:,2]<0; s=np.where(xy>=0,1.,-1.); xy[m]=(1-np.abs(xy[m][:,::-1]))*s[m]; return xy
def unocta(q): xy=q/1023*2-1; z=1-np.abs(xy).sum(1); m=z<0; s=np.where(xy>=0,1.,-1.); xy[m]=(1-np.abs(xy[m][:,::-1]))*s[m]; n=np.concatenate([xy,z[:,None]],1); return n/np.linalg.norm(n,axis=1,keepdims=True)
def read(path):   # [(name, pivot, points, normals, colours, corners)]
    b=open(path,'rb').read(); two=b[:4]==b'FNL2'; assert two or b[:4]==b'FNL1',path; n=struct.unpack_from('<i',b,4)[0]; o=8; P=[]
    for _ in range(n):
        l=b[o]; nm=b[o+1:o+1+l]; o+=1+l; pv=struct.unpack_from('<3f',b,o); v,i=struct.unpack_from('<ii',b,o+12); o+=20
        def un(k): nonlocal o; a=np.frombuffer(b,'u1',k*2,o).astype(np.int64); o+=k*2; s=a[:k]|(a[k:]<<8); return (s>>1)^-(s&1)
        if two:
            lo=np.array(struct.unpack_from('<3f',b,o)); e=struct.unpack_from('<f',b,o+12)[0]; o+=16
            pos=np.stack([np.cumsum(un(v)) for _ in range(3)],-1)*e/16383+lo; nor=unocta(np.stack([np.cumsum(un(v)) for _ in range(2)],-1).astype(float))
        else: pos=np.frombuffer(b,'<f4',v*3,o).reshape(-1,3); o+=v*12; nor=np.frombuffer(b,'<f4',v*3,o).reshape(-1,3); o+=v*12
        col=np.frombuffer(b,'u1',v*4,o).reshape(-1,4); o+=v*4
        if two:
            w=un(i); t=np.zeros(i,np.int64); nx=0
            for k,x in enumerate(w.tolist()): c=(nx-x)&65535; t[k]=c; nx=max(nx,c+1)
        else: t=np.frombuffer(b,'<u2',i,o).astype(np.int64); o+=i*2
        P.append((nm,pv,pos,nor,col,t))
    assert o==len(b); return P
def write(path,P,two=True):
    o=[(b'FNL2' if two else b'FNL1')+struct.pack('<i',len(P))]
    for nm,pv,pos,nor,col,t in P:
        assert len(pos)<65536; o.append(struct.pack('<B',len(nm))+nm+struct.pack('<3f',*pv)+struct.pack('<ii',len(pos),len(t)))
        if two:
            lo=pos.min(0); e=max(float((pos.max(0)-lo).max()),1e-6); q=np.round((pos-lo)/e*16383); u=np.round((octa(nor)+1)/2*1023); o.append(struct.pack('<4f',*lo,e)); o+=[steps(q[:,k]) for k in range(3)]+[steps(u[:,k]) for k in range(2)]+[col.tobytes()]
            nx=np.maximum.accumulate(np.concatenate([[-1],t[:-1]]))+1; w=(nx-t); w=((w+32768)&65535)-32768; o.append(split(zz(w)))
        else: o+=[pos.astype('<f4').tobytes(),nor.astype('<f4').tobytes(),col.tobytes(),t.astype('<u2').tobytes()]
    open(path,'wb').write(b''.join(o))
if __name__=='__main__':
    a=sys.argv[1:]; un=a[0]=='--unpack'; a=a[un:]; d=a.pop(); os.makedirs(d,exist_ok=True); b0=b1=0
    for f in a: P=read(f); b0+=os.path.getsize(f); g=os.path.join(d,os.path.basename(f)); write(g,P,not un); b1+=os.path.getsize(g)
    print(len(a),'models',round(b0/1e6,2),'MB ->',round(b1/1e6,2),'MB')
