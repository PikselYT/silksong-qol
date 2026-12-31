"""Dopisuje do listy rzeczy ich miejsce w lokacji: ułamek szerokości i wysokości od lewego dolnego rogu.
Użycie: python miejsca.py wszystko.json nazwy.json pozycje.json ../../src/MapItems.txt"""
import collections, json, re, sys

everything, names, positions = (json.load(open(f)) for f in sys.argv[1:4])
place = {x[0]: x for x in positions}
size = {k: v[2][0] for k, v in place.items() if v[2]}
found = collections.defaultdict(list)
for bundle, objects, _, _ in everything:
    scene = bundle[:-7]
    at = {i[1]: i[4] for i in place[scene][1]}
    saved = {x[1]: x for x in objects if x[0] == 'persist'}
    for x in objects:
        item = names.get(str((x[5] or {}).get('m_PathID')), {}).get('nazwa') or '' if x[0] == 'pickup' else ''
        if x[0] != 'pickup' and not re.match(r'(Heart Piece|Silk Spool)( \(\d+\))?$', x[2]): continue
        pid = saved[x[1]][4]['SceneName'] + '/' + (saved[x[1]][4]['ID'] or x[2]) if x[1] in saved else ''
        found[scene].append((pid, {'T:' + item, 'R:' + item, 'B:' + (x[3] or '-')}, item.endswith('Map'), at[x[1]]))


def spot(scene, own, pid):
    own = set(own.split(';')) - {''}
    if any('SavedFlea' in o for o in own):
        c = [i[4] for i in place[scene][1] if re.match('Flea (Rescue|Slab)', i[2]) and 'Activation' not in i[2]] or [i[4] for i in place[scene][1] if i[3]]
    else:
        c = [q for p, o, m, q in found[scene] if o & own] or [q for p, o, m, q in found[scene] if (p == pid if pid else m)]
    s = size.get(scene) or next((size[k] for k in sorted(size, key=len, reverse=True) if scene.startswith(k + '_')), None)
    if not c or not s: return None
    # Ta sama rzecz bywa w pliku kilka razy, np. przed walką i po niej. Bierzemy środek między tymi miejscami.
    return tuple(min(1, max(0, (min(q[i] for q in c) + max(q[i] for q in c)) / 2 / s[i])) for i in (0, 1))


rows = [l.rstrip('\n').split('\t')[:4] for l in open(sys.argv[4], encoding='utf-8')]
spots = [spot(*r[:3]) for r in rows]
open(sys.argv[4], 'w', encoding='utf-8', newline='\n').write(''.join('\t'.join(r + ['%.3f' % v for v in p or ()] + ([] if p else ['', ''])) + '\n' for r, p in zip(rows, spots)))
print(len(rows), 'rzeczy, bez miejsca:', [r[0] for r, p in zip(rows, spots) if not p])
