import json,sys
r={s.lower():x for s,x in json.load(open(sys.argv[1],encoding='utf-8')).items()}
with open(sys.argv[2],'w',encoding='utf-8',newline='\n') as f:
    for s in sorted(r):
        # cele nadawane w trakcie gry („[dynamic]”) i lokacje, których nie ma w plikach, nie są odnogami
        f.write(s+'\t'+';'.join(sorted({(e['targetScene'] or '').lower() for e in r[s]}&set(r)-{s}))+'\n')
