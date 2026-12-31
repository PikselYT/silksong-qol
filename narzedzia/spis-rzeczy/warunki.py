import sys,os,json,re,warnings,time; warnings.filterwarnings('ignore')
from concurrent.futures import ProcessPoolExecutor
import UnityPy,UnityPy.config
UnityPy.config.FALLBACK_UNITY_VERSION='6000.0.61f1'
AA=sys.argv[1]
def one(s):
    warnings.filterwarnings('ignore'); out=[]
    for sf in UnityPy.load(os.path.join(AA,s+'.bundle')).assets:
        G={};T={};go2t={};M=[]
        for o in sf.objects.values():
            n=o.type.name
            if n=='GameObject': G[o.path_id]=o.read_typetree()
            elif n in('Transform','RectTransform'): t=o.read_typetree(); T[o.path_id]=t; go2t[t['m_GameObject']['m_PathID']]=t
            elif n=='MonoBehaviour':
                try: M.append(o.read_typetree())
                except Exception: pass
        targets=[(t['m_GameObject']['m_PathID'],t) for t in M if 'playerDataBool' in t and 'item' in t and 'OnPickedUp' in t or isinstance(t.get('itemData'),dict) and re.match(r'(Heart Piece|Silk Spool)( \(\d+\))?$',G.get(t['m_GameObject']['m_PathID'],{}).get('m_Name',''))]
        for g,x in targets:
            chain=[];t=go2t.get(g)
            while t: chain.append(t['m_GameObject']['m_PathID']); t=T.get(t['m_Father']['m_PathID'])
            C=[]
            for m in M:
                if 'activateGameObject' in m and 'deactivateGameObject' in m and 'questTests' in m:
                    a,d=m['activateGameObject']['m_PathID'],m['deactivateGameObject']['m_PathID']
                    for h,k in((a,'WŁĄCZA'),(d,'WYŁĄCZA')):
                        if h and h in chain: C.append((k,G[h]['m_Name'],[[ (z['FieldName'],z['Type'],z['BoolValue'],z['NumType'],z['IntValue'],z['StringValue']) for z in q['Tests']] for q in m['playerDataTest']['TestGroups']],[(sf.externals[q['Quest']['m_FileID']-1].path.split('/')[-1] if q['Quest']['m_FileID'] else '',q['Quest']['m_PathID'],{k:v for k,v in q.items() if k.startswith('Is') or k=='WasEverCompleted' if q.get('Check'+(k[2:] if k.startswith('Is') else k))}) for q in m['questTests']],len(m['equipTests'])))
                elif m['m_GameObject']['m_PathID'] in chain and m['m_GameObject']['m_PathID']!=g and re.search(r'"(playerDataTest|questTests|boolName|Quest|quest)"',json.dumps(m,default=str)):
                    C.append(('INNE',G[m['m_GameObject']['m_PathID']]['m_Name'],json.dumps({k:v for k,v in m.items() if not k.startswith('m_')},default=str)[:260]))
            out.append((G[g]['m_Name'],(x.get('item')or{}).get('m_PathID'),[G[c]['m_Name']+('' if G[c]['m_IsActive'] else '(-)') for c in chain],C))
    return s,out
if __name__=='__main__':
    L=sorted({l.split('\t')[0] for l in open(sys.argv[2],encoding='utf-8')}); t0=time.time()
    with ProcessPoolExecutor(4) as p: r=list(p.map(one,L,chunksize=4))
    json.dump(r,open('warunki.json','w'),default=str); nm=json.load(open('nazwy.json'))
    print(len(L),'lokacji',round(time.time()-t0),'s')
    for s,o in r:
        for n,i,ch,c in o:
            if c and not re.match('Rosary|Shard|Great Shard',nm.get(str(i),{}).get('nazwa') or ''): print('#',s,n,'|',nm.get(str(i),{}).get('nazwa'),'|',' < '.join(ch[1:5])); [print('     ',*q) for q in c]
