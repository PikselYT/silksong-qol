import sys,os,glob,json,random,time,collections
from concurrent.futures import ProcessPoolExecutor
import UnityPy
import UnityPy.config
UnityPy.config.FALLBACK_UNITY_VERSION='6000.0.61f1'
sys.stdout.reconfigure(encoding='utf-8')
def one(f):
    out=[];kinds=collections.Counter();err=0
    try:
        env=UnityPy.load(f)
        for o in env.objects:
            if o.type.name!='MonoBehaviour': continue
            try:
                t=o.read_typetree()
            except Exception: err+=1; continue
            if 'playerDataBool' in t and 'item' in t and 'OnPickedUp' in t: k='pickup'
            elif 'itemData' in t and isinstance(t['itemData'],dict) and 'ID' in t['itemData']: k='persist'
            else: continue
            kinds[k]+=1
            go=t['m_GameObject']['m_PathID']
            name=''
            try: name=o.assets_file.objects[go].read_typetree()['m_Name']
            except Exception: pass
            out.append((k,go,name,t.get('playerDataBool'),t.get('itemData'),t.get('item')))
    except Exception as e: return os.path.basename(f),[],{},repr(e)[:150]
    return os.path.basename(f),out,dict(kinds),err
if __name__=='__main__':
    fs=sorted(glob.glob(os.path.join(sys.argv[1],'*.bundle'))); random.seed(1); s=random.sample(fs,min(len(fs),int(sys.argv[2])))
    t0=time.time()
    with ProcessPoolExecutor(4) as p: r=list(p.map(one,s))
    json.dump(r,open(sys.argv[3],'w'),default=str)
    print(len(fs),'plików, próbka',len(s),'czas',round(time.time()-t0),'s')
    tot=collections.Counter()
    for n,o,k,e in r:
        tot.update(k)
        pk=[x for x in o if x[0]=='pickup']; per={x[1]:x for x in o if x[0]=='persist'}
        for x in pk: tot['z PD bool' if x[3] else 'z zapisem lokacji' if x[1] in per else 'bez zapisu na obiekcie']+=1
        if isinstance(e,str) or e: tot['pliki z błędem']+=1
    print(dict(tot))
    for n,o,k,e in r[:14]: print(n,k,e,[(x[2],x[3],(x[4] or {}).get('ID') if x[4] else '') for x in o if x[0]=='pickup'][:4])
