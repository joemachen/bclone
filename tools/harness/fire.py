# D1015's summary for ZzFire (specs/fire-and-blight.md §4): python -X utf8 -I fire.py <dir> <arm>...  — <dir> holds static0.txt
# (ZZ_STATIC=1's log) and arm_<name>.txt (each arm's ZZF lines, arm_base.txt the undisturbed run); prints each arm against base
# by group: no builder at work / a builder / the farming villages / a builder and 15 people or more.
import re,sys,os
S=sys.argv[1]
def kv(line):
    t=line.split(); d={}
    for i in range(len(t)-1):
        if re.fullmatch(r'[A-Za-z0-9]+',t[i]) and re.fullmatch(r'-?\d+',t[i+1]): d.setdefault(t[i],int(t[i+1]))
    return d
def load(n,pre='ZZF'):
    R={}
    f=os.path.join(S,n)
    for l in open(f,encoding='utf-8',errors='replace'):
        l=l.strip()
        if l.startswith(pre): R[l.split()[1]]=kv(l)
    return R
T=load('static0.txt','ZZT')
B=load('arm_base.txt')
def pct(xs,p):
    xs=sorted(xs); return xs[min(len(xs)-1,int(p*len(xs)))] if xs else None
groups={'no builder':lambda t:t['builders']==0,'builder':lambda t:t['builders']>0,'farms':lambda t:t['farms']>0,'builder & pop>=15':lambda t:t['builders']>0 and t['pop']>=15}
for a in sys.argv[2:]:
    R=load(f'arm_{a}.txt')
    for g,f in groups.items():
        ks=[k for k in R if k in B and k in T and f(T[k]) and R[k]['burnt']>0]
        dd=lambda k,x: R[k][x]-B[k][x]
        md=[R[k]['reopenedDay'] for k in ks if R[k]['reopenedDay']>=0]
        print(f"{a:10s} {g:18s} n {len(ks):2d} pop {sum(T[k]['pop'] for k in ks):5d} Δdead {sum(dd(k,'dead') for k in ks):4d} Δcold {sum(dd(k,'cold') for k in ks):4d} Δstarved {sum(dd(k,'starved') for k in ks):4d} villages+dead {sum(1 for k in ks if dd(k,'dead')>0):2d} never {sum(1 for k in ks if R[k]['still']>0):2d} mended med {pct(md,.5)} p90 {pct(md,.9)} winterHomelessDays {sum(R[k]['homelessWinterDays'] for k in ks)}")
