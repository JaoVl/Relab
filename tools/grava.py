# Roda a simulação de um trecho (12 s nascendo bolhas, depois só terminando), escolhe a melhor semente e grava para o jogo reproduzir.
# "Grupo" = tudo que acaba virando uma bolha que chega ao átomo. Trechos seguidos se sobrepõem, então o loop não tem emenda.
import math,struct,sys
import junta
L=12*60; ARQ='wip/GameData/Relab/PluginData/bubbles.bin'
def roda(seed):
    junta.VOLTA=10**9; w=junta.Mundo(seed); w.raio=40; tr={}; toque={}; k=0
    while k<60*45:
        if k==L: w.emite=False
        w.passo()
        for b in w.b:
            t=tr.setdefault(b,dict(ini=k,am=[],ar=None,pai=None))
            if b.into is w.alvo: toque.setdefault(b,(k,b.size)); continue
            if b.into is not None: t['pai']=b.into
            if b.where==2 and t['ar'] is None: t['ar']=len(t['am'])//1
            if k%2==0 or not t['am']: t['am'].append((b.x,b.y,max(0,b.r)))
        k+=1
        if k>L and not w.b: break
    def raiz(b):
        while tr[b]['pai'] is not None: b=tr[b]['pai']
        return b
    G={}
    for b in tr: G.setdefault(raiz(b),[]).append(b)
    g=[]
    for r,m in G.items():
        if r not in toque: return None
        m.sort(key=lambda b:(b is not r,tr[b]['ini'])); g.append((min(tr[b]['ini'] for b in m),toque[r][0],toque[r][1],[tr[b] for b in m]))
    g.sort(key=lambda q:q[0]); return g
def nota(seed):
    g=roda(seed)
    if g is None: return (1e9,seed,'')
    t=sorted((q[1],q[2]) for q in g); fim=t[-1][0]; vao=max(b[0]-a[0] for a,b in zip(t,t[1:])); mini=sum(q[1]<4 for q in t)
    return ((fim-L)/60*1.0+max(0,vao/60-1)*1.5+mini*.35+max(0,8-t[-1][1])*1.2+abs(len(g)-26)*.25,seed,f'{len(g)} bolhas chegam, ultima {t[-1][1]:.1f} de raio, {(fim-L)/60:.1f}s para terminar, maior espera {vao/60:.1f}s, miudas {mini}')
def salva(g):
    o=struct.pack('<HH',len(g),L//2)
    for ini,tq,sz,m in g:
        o+=struct.pack('<HH',ini//2,len(m))
        for t in m:
            o+=struct.pack('<HHH',t['ini']//2,len(t['am']),len(t['am']) if t['ar'] is None else t['ar'])
            for x,y,r in t['am']: o+=struct.pack('<hhB',round(x*40),round(y*40),min(255,round(r*14)))
    open(ARQ,'wb').write(o); return len(o)
if __name__=='__main__':
    from multiprocessing import Pool
    with Pool(6) as p: R=sorted(p.map(nota,range(100,196),4))
    for q in R[:4]: print(round(q[0],1),q[1],q[2])
    print('pior aceitavel:',R[-1][2] or R[-1][0]); print('arquivo',salva(roda(R[0][1])),'bytes')
