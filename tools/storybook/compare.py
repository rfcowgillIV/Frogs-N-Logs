# before | after, from two sides
import json,subprocess,sys,cv2,numpy as np
N=sys.argv[2:]; pi=3.14159
V={'f':[.55,.38,1.1],'b':[-.75,.5,.6]}
J={f'v_{o}{n}_{v}':{'items':[{'m':o+n,'ry':pi}],'cam':{'p':[0,0,1],'t':[0,0,0],'fov':30,'d':d}} for n in N for v,d in V.items() for o in('O_','')}
json.dump(J,open('jobs_v.json','w')); subprocess.run(['node','stick.js','jobs_v.json'],stdout=subprocess.DEVNULL)
S=430; R=[]
def cut(p):
    i=cv2.imread(p,-1); a=i[...,3:]/255.; o=(i[...,:3]*a+np.array((205,190,150))*(1-a)).astype(np.uint8); y,x=np.where(i[...,3]>8)
    y0,y1,x0,x1=y.min(),y.max(),x.min(),x.max(); h=max(y1-y0,x1-x0)//2+10; cy,cx=(y0+y1)//2,(x0+x1)//2; o=cv2.copyMakeBorder(o,h,h,h,h,cv2.BORDER_CONSTANT,value=(205,190,150))[cy:cy+2*h,cx:cx+2*h]
    return cv2.resize(o,(S,S),interpolation=cv2.INTER_AREA)
for n in N:
    c=np.hstack([cut(f'crit/s_v_{o}{n}_{v}.png') for v in V for o in('O_','')])
    for i,t in enumerate(('before','after','before','after')): cv2.putText(c,f'{n} {t}',(8+i*S,22),0,.6,(40,30,20) if i%2==0 else (30,110,20),2,cv2.LINE_AA)
    c[-2:]=(120,110,90); c[:,2*S-1:2*S+1]=(120,110,90); R.append(c)
cv2.imwrite(sys.argv[1],np.vstack(R),[1,88])
