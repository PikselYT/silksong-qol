import sys,os,glob,json,collections,time
from concurrent.futures import ProcessPoolExecutor
import UnityPy, UnityPy.config
sys.stdout.reconfigure(encoding='utf-8'); UnityPy.config.FALLBACK_UNITY_VERSION='6000.0.61f1'
need=None
def init(n):
    global need; need=set(n)
def one(f):
    out={}
    try:
        env=UnityPy.load(f)
        for o in env.objects:
            if o.path_id in need and o.type.name=='MonoBehaviour':
                t=o.read_typetree(); out[o.path_id]={'nazwa':t.get('m_Name'),'plik':os.path.basename(f),'pola':[k for k in t if not k.startswith('m_')][:40]}
    except Exception as e: return {}
    return out
if __name__=='__main__':
    r=json.load(open(sys.argv[1])); ids={(x[5] or {}).get('m_PathID') for n,o,k,e in r for x in o if x[0]=='pickup'}-{0,None}
    fs=[f for f in glob.glob(sys.argv[2]+'/**/*.bundle',recursive=True) if 'scenes_scenes_scenes' not in f and os.path.getsize(f)<60e6]
    t0=time.time(); res={}
    with ProcessPoolExecutor(4,initializer=init,initargs=(list(ids),)) as p:
        for x in p.map(one,fs,chunksize=8): res.update(x)
    json.dump({str(k):v for k,v in res.items()},open(sys.argv[3],'w'))
    print('potrzebne',len(ids),'znalezione',len(res),'z',len(fs),'plików w',round(time.time()-t0),'s'); print(collections.Counter(v['plik'] for v in res.values()).most_common(8))
