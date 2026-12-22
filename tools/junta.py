# Bolhas simuladas: nascem na parede, sobem, saem da garrafa e, quando batem, viram uma maior
import math,random,sys
import soda
from soda import L,Fc,Ft,Fk,meia,inv,suave,TOP,N,S,W,H,P,Image,ImageDraw,mix
SI=(math.cos(Ft),-math.sin(Ft)); UP=(math.sin(Ft),math.cos(Ft)); MAX=13.5; VOLTA=720; ATOMO=(500,112); DT=1/60
b0=L(50,5); Q=[b0,(b0[0]+UP[0]*62,b0[1]+UP[1]*62),(40,-78),(470,100)]
def bez(k): u=1-k; return [u**3*Q[0][i]+3*u*u*k*Q[1][i]+3*u*k*k*Q[2][i]+k**3*Q[3][i] for i in(0,1)]
CAM=[bez(k/40) for k in range(41)]
def altura(x):                               # caminho até o átomo: altura em cada x
    for a,b in zip(CAM,CAM[1:]):
        if x<=b[0]: t=max(0,(x-a[0])/(b[0]-a[0])); return a[1]+(b[1]-a[1])*t
    return CAM[-1][1]
ESQ,DIR=[min(((abs(L(50+l*(meia(y/4)-7),y/4)[1]-TOP),L(50+l*(meia(y/4)-7),y/4)[0]) for y in range(120,360)))[1] for l in(-1,1)]          # pontas da superfície do líquido
class B: __slots__='x y vx vy size r vr where spot goal lane slip age into still carga'.split()
class Mundo:
    def __init__(s,seed=1): s.R=random.Random(seed); s.t=0; s.b=[]; s.wait=[s.R.random()*.9 for _ in soda.FONTES]; s.join=0; s.fizz=0; s.raio=132; s.toque=0; s.emite=True; s.nivel=0; s.mostra=0; s.seed=seed; s.k=0; s.alvo=B(); s.alvo.x,s.alvo.y=ATOMO
    def nova(s,x,y,size,where):
        b=B(); R=s.R; b.x,b.y,b.vx,b.vy,b.size,b.r,b.vr,b.where,b.spot,b.goal=x,y,0,0,size,0,0,where,-1,0; b.lane=R.choice((-1,1,1,-1,.3,-.3)); b.slip=R.random()*6; b.age=0; b.into=None; b.still=0; b.carga=s.nivel; s.b.append(b); return b
    def passo(s):
        if s.emite:
            if s.k%VOLTA==0: s.R=random.Random(s.seed); s.wait=[s.R.random()*.9 for _ in soda.FONTES]; s.fizz=0      # loop: a mesma sequência a cada volta
            s.k+=1
        R=s.R; s.t+=DT
        for k,(lado,y) in enumerate(soda.FONTES):                          # 0 = grudada, crescendo
            s.wait[k]-=DT
            if s.wait[k]<=0 and s.emite: s.wait[k]=.3+R.random()*.4; o=L(50+lado*(meia(y)-7),y); b=s.nova(o[0],o[1],.4,0); b.spot=k; b.goal=2.6+R.random()**1.5*3.6
        s.fizz-=DT
        if s.fizz<=0 and s.emite:                                                      # gás que escapa da superfície, mais perto das paredes
            s.fizz=.05+R.random()*.09; e=R.random(); e=e*e*(3-2*e); x=ESQ+(DIR-ESQ)*(e if R.random()<.5 else R.choice((.02,.98))); b=s.nova(x,TOP-2,2+R.random()**2*3.4,2); b.vy=20
        for b in s.b:
            b.age+=DT
            if b.into is not None:                                         # sendo engolida pela maior
                b.x+=(b.into.x-b.x)*.22; b.y+=(b.into.y-b.y)*.22; b.size*=.86; b.r=min(b.r,b.size); continue
            if b.where==0:
                b.size+=(b.goal*1.15-b.size)*1.6*DT
                if b.size>=b.goal: b.where=1
            elif b.where==1:                                               # subindo no líquido
                b.vy+=(34+b.size*5-b.vy)*3*DT; b.vx+=(math.sin(b.age*7+b.slip)*7-b.vx)*3*DT; b.x+=b.vx*DT; b.y+=b.vy*DT
                x,y=inv(b.x,b.y); m=max(0,meia(y)-7-b.size/Fk*.6); d=max(-m,min(m,x-50)); b.x,b.y=L(50+d,y)
                if b.y>=TOP: b.where=2; b.vx*=.3; b.vy*=.5
            else:
                x,y=inv(b.x,b.y)
                if y>8:                                                    # dentro da garrafa, fora do líquido
                    ox,oy=b.x,b.y; grip=.6+.4*max(0,math.sin(b.age*5+b.slip)); m=max(0,meia(y)-3.6-b.size/Fk); d=x-50; near=abs(d)>m-1.2
                    fall=(34+70*suave((60-y)/45))*(grip if near else 1); side=(b.lane*m-d)*Fk*1.5; tx,ty=UP[0]*fall+SI[0]*side,UP[1]*fall+SI[1]*side
                    b.vx+=(tx-b.vx)*5*DT; b.vy+=(ty-b.vy)*5*DT; b.x+=b.vx*DT; b.y+=b.vy*DT; x,y=inv(b.x,b.y); m=max(0,meia(y)-3.6-b.size/Fk); d=max(-m,min(m,x-50)); b.x,b.y=L(50+d,y)
                    b.still=b.still+DT if math.hypot(b.x-ox,b.y-oy)<22*DT else 0             # parou num canto: solta da parede e vai pelo meio
                    if b.still>.25: b.lane=.25 if b.lane>0 else -.25; b.vx+=UP[0]*60; b.vy+=UP[1]*60; b.still=0
                else:
                    f=suave((b.x+440)/120); go=(95+75*f)*(1.18-b.size*.022); h=altura(b.x); ty=(altura(b.x+30)-h)/30*go+(h+b.lane*(30-b.size*.8)+math.sin(b.age*2.1+b.slip)*9-b.y)*1.5*f+(1-f)*60*(b.y<40)
                    if b.x<-150 and b.y+b.size>40: ty-=(b.y+b.size-40)*12
                    b.vx+=(go-b.vx)*3*DT; b.vy+=(ty-b.vy)*3*DT; b.x+=b.vx*DT; b.y+=b.vy*DT
            b.vr+=((b.size-b.r)*260-b.vr*15)*DT; b.r+=b.vr*DT              # tamanho com mola: a que cresceu balança um pouco
        n=len(s.b)
        for i in range(n):
            a=s.b[i]
            if a.into is not None: continue
            for j in range(i+1,n):
                c=s.b[j]
                if c.into is not None or (a.where==2)!=(c.where==2) or a.where+c.where==0: continue
                dx,dy=c.x-a.x,c.y-a.y; q=a.size+c.size; d2=dx*dx+dy*dy
                if d2>(q+9)**2: continue
                d=math.sqrt(d2)+1e-3; big=math.sqrt(a.size**2+c.size**2); junta=big<=MAX
                if not junta:                                              # grande demais: só se empurram
                    if d<q: p=(q-d)*.12; a.vx-=dx/d*p*9; a.vy-=dy/d*p*9; c.vx+=dx/d*p*9; c.vy+=dy/d*p*9
                elif d>q*.97:
                    if a.where==2: p=40*DT; a.vx+=dx/d*p*c.size/q; a.vy+=dy/d*p*c.size/q; c.vx-=dx/d*p*a.size/q; c.vy-=dy/d*p*a.size/q      # de perto, se atraem
                else:
                    g,m=(a,c) if a.size>=c.size else (c,a); w=m.size**2/big**2; g.vx+=(m.vx-g.vx)*w; g.vy+=(m.vy-g.vy)*w; g.size=big; m.into=g; g.carga=max(g.carga,m.carga); s.join+=1
                    if g.where==0: g.where=1
                    if m is a: break
        for b in s.b:                                                      # encostou no átomo: ele puxa a bolha para dentro
            if b.into is None and b.where==2 and math.hypot(b.x-ATOMO[0],b.y-ATOMO[1])<s.raio+b.size*.5: b.into=s.alvo; s.toque+=1; s.mostra=max(s.mostra,b.carga)
        s.b=[b for b in s.b if not(b.into is not None and b.size<.6)]
forca=lambda r:1
if __name__=='__main__':                     # confere: ninguém preso, tamanhos e altura
    for seed in range(3):
        w=Mundo(seed); pior=0; onde=None; mark={}; cont=[]; top=0; ar=[]
        for k in range(60*30):
            w.passo()
            if k<540: continue
            if k%20==0: cont.append(len(w.b)); ar.append(sum(b.where==2 and b.x>-440 for b in w.b))
            for b in w.b:
                if b.where!=2 or b.into is not None: continue
                if b.x<-150: top=max(top,b.y+b.size)
                m=mark.get(b)
                if m is None or math.hypot(b.x-m[0],b.y-m[1])>10: mark[b]=(b.x,b.y,k)
                elif k-m[2]>pior: pior=k-m[2]; onde=inv(b.x,b.y),round(b.size,1)
        print(f'bolhas {min(cont)}-{max(cont)}, fora do frasco {min(ar)}-{max(ar)}, juntadas {w.join}, parada mais longa {pior/60:.2f} s em {onde}, topo {top:.0f}, toques/s {w.toque/30:.1f}')
