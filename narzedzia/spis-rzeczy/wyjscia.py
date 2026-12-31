import sys,os,glob,json,time
from concurrent.futures import ProcessPoolExecutor
import UnityPy, UnityPy.config
sys.stdout.reconfigure(encoding='utf-8'); UnityPy.config.FALLBACK_UNITY_VERSION='6000.0.61f1'
def one(f):
    out=[]
    try:
        env=UnityPy.load(f)
        for o in env.objects:
            if o.type.name!='MonoBehaviour': continue
            try: t=o.read_typetree()
            except Exception: continue
            if 'targetScene' in t and 'entryPoint' in t:
                go={}
                try: go=o.assets_file.objects[t['m_GameObject']['m_PathID']].read_typetree()
                except Exception: pass
                out.append({'n':go.get('m_Name',''),'akt':go.get('m_IsActive'),**{k:v for k,v in t.items() if not k.startswith('m_') and isinstance(v,(str,int,float))}})
    except Exception as e: return os.path.basename(f)[:-7],repr(e)[:150]
    return os.path.basename(f)[:-7],out
if __name__=='__main__':
    fs=sorted(glob.glob(os.path.join(sys.argv[1],'*.bundle'))); t0=time.time()
    with ProcessPoolExecutor(4) as p: r=dict(p.map(one,fs,chunksize=4))
    json.dump(r,open(sys.argv[2],'w',encoding='utf-8'),default=str)
    print(len(r),'lokacji,',sum(len(x) for x in r.values() if isinstance(x,list)),'wyjść,',sum(isinstance(x,str) for x in r.values()),'błędów,',round(time.time()-t0),'s')
