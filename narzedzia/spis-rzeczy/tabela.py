import json,sys,re,collections
r=json.load(open(sys.argv[1])); nm=json.load(open(sys.argv[2])); pdb=json.load(open(sys.argv[3])); src=open(sys.argv[4],encoding='utf-8').read()
SKIP=re.compile(r'^(Rosary_Set|Shard Pouch|Great Shard|Shiny Bell Goomba|Memento Garmond|Grey Memento|Trobbio Quill|Dock Demo Key|Mansion Locket|Giant Gull Remains|Bay Wayfinder Stone|Hunter Heart|None$)')
# Rzeczy, które gra usuwa z lokacji: po ukończonym zadaniu (Q), w trzecim akcie albo po wydarzeniu (B). Lista z warunki.py.
GONE={('bone_10','Crest Socket Unlocker'):'Q:Rock Rollers',('bone_east_18b','Ant Trapper Item'):'Q:Ant Trapper',('coral_33','Magnetite Dice'):'B:blackThreadWorld',('song_enclave','Ward Key'):'B:blackThreadWorld',('bay_ship_08','BayGalleonMap'):'B:destroyedBayGalleonEngine',('bay_ship_01','BayGalleonMap'):'B:destroyedBayGalleonEngine',('bone_east_07','Weighted Anklet'):'B:mortKeptWeightedAnklet'}
rows=[];sk=collections.Counter();names=collections.Counter()
for n,o,k,e in r:
    s=n[:-7]
    if re.search(r'test|demo',s): continue
    per={x[1]:x for x in o if x[0]=='persist'}
    for x in o:
        pid=''
        if x[1] in per:
            i=per[x[1]][4]; pid=i['SceneName']+'/'+(i['ID'] or x[2])
        if x[0]=='pickup':
            q=nm.get(str((x[5] or {}).get('m_PathID')),{}); it=q.get('nazwa') or 'None'; pl=q.get('plik','')
            if SKIP.match(it): sk[it]+=1; continue
            own='T:'+it if pl.startswith('toolitems') else 'R:'+it if pl.startswith('relics') else 'B:'+pdb[it] if it in pdb else ''
            if x[3]: own=(own+';' if own else '')+'B:'+x[3]
            if not own and not pid: sk['bez niczego '+it]+=1; continue
            if (s,it) in GONE: own=(own+';' if own else '')+GONE[s,it]
            always='1' if it.endswith('Map') and not pid else ''
            rows.append((s,own,pid,always)); names[it+' ['+pl.split('.')[0][:6]+']']+=1
        elif re.match(r'(Heart Piece|Silk Spool)( \(\d+\))?$',x[2]): rows.append((s,'',pid,'')); names[x[2][:10]]+=1
for f in sorted(set(re.findall(r'bool (SavedFlea_\w+)',src))): rows.append((f[10:].lower(),'B:'+f,'','1')); names['pchła']+=1
rows=sorted({(a,'T:Shell Satchel;T:Dead Mans Purse' if b in('T:Shell Satchel','T:Dead Mans Purse') else b,'' if b in('T:Shell Satchel','T:Dead Mans Purse') else c,d) for a,b,c,d in rows}); open(sys.argv[5],'w',encoding='utf-8',newline='\n').write(''.join('\t'.join(x)+'\n' for x in rows))
print(len(rows),'rzeczy w',len({x[0] for x in rows}),'lokacjach'); print('POMINIĘTE',dict(sk)); print('LICZONE',dict(names))
