# contact sheets: every model from the front, the back and above
import json,glob,os,subprocess,sys,cv2,numpy as np
N=sorted(os.path.basename(f)[:-6] for f in glob.glob('full/*.bytes')) if len(sys.argv)<2 else sys.argv[1:]
V={'f':[.55,.38,1.1],'b':[-.6,.42,-1.05],'t':[1.1,.95,-.15]}; pi=3.14159
J={f'v_{n}_{v}':{'items':[{'m':n,'ry':pi}],'cam':{'p':[0,0,1],'t':[0,0,0],'fov':30,'d':d}} for n in N for v,d in V.items()}
json.dump(J,open('jobs_v.json','w')); subprocess.run(['node','stick.js','jobs_v.json'])
S=300; cells=[]
for n in N:
    row=[]
    for v in V:
        i=cv2.imread(f'crit/s_v_{n}_{v}.png',-1); a=i[...,3:]/255.; o=(i[...,:3]*a+np.array((205,190,150))*(1-a)).astype(np.uint8)
        y,x=np.where(i[...,3]>8); 
        if len(y): y0,y1,x0,x1=y.min(),y.max(),x.min(),x.max(); h=max(y1-y0,x1-x0)//2+14; cy,cx=(y0+y1)//2,(x0+x1)//2; o=cv2.copyMakeBorder(o,h,h,h,h,cv2.BORDER_CONSTANT,value=(205,190,150))[cy:cy+2*h,cx:cx+2*h]
        row.append(cv2.resize(o,(S,S),interpolation=cv2.INTER_AREA))
    c=np.hstack(row); cv2.putText(c,n,(6,18),0,.55,(40,30,20),2,cv2.LINE_AA); c[:, -2:]=(120,110,90); c[-2:]=(120,110,90); cells.append(c)
C=2
for k in range(0,len(cells),C*6):
    p=cells[k:k+C*6]
    while len(p)%C: p.append(np.full_like(cells[0],200))
    cv2.imwrite(f'v{k//(C*6):02d}.jpg',np.vstack([np.hstack(p[i:i+C]) for i in range(0,len(p),C)]),[1,90])
print(len(N),'models',(len(cells)+C*6-1)//(C*6),'sheets')
