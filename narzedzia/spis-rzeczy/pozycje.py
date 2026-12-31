"""Położenie rzeczy w lokacjach i rozmiar lokacji. Użycie: python pozycje.py AA/scenes_scenes_scenes pozycje.json"""
import sys, os, glob, json, re, time
from concurrent.futures import ProcessPoolExecutor
import UnityPy
import UnityPy.config
UnityPy.config.FALLBACK_UNITY_VERSION = '6000.0.61f1'


def mul(q, v):
    x, y, z, w = q; a, b, c = v
    tx, ty, tz = 2*(y*c - z*b), 2*(z*a - x*c), 2*(x*b - y*a)
    return a + w*tx + y*tz - z*ty, b + w*ty + z*tx - x*tz, c + w*tz + x*ty - y*tx


def one(f):
    items, sizes, errors = [], [], 0
    for sf in UnityPy.load(f).assets:
        tr = {}
        for o in sf.objects.values():
            if o.type.name in ('Transform', 'RectTransform'):
                t = o.read_typetree(); tr[o.path_id] = t; tr['go', t['m_GameObject']['m_PathID']] = t
        def world(go):
            t = tr.get(('go', go)); p = (0, 0, 0)
            while t:
                s, q, l = t['m_LocalScale'], t['m_LocalRotation'], t['m_LocalPosition']
                p = mul((q['x'], q['y'], q['z'], q['w']), (p[0]*s['x'], p[1]*s['y'], p[2]*s['z']))
                p = (p[0]+l['x'], p[1]+l['y'], p[2]+l['z']); t = tr.get(t['m_Father']['m_PathID'])
            return round(p[0], 1), round(p[1], 1)
        for o in sf.objects.values():
            if o.type.name != 'MonoBehaviour': continue
            try: t = o.read_typetree()
            except Exception: errors += 1; continue
            go = t['m_GameObject']['m_PathID']
            if 'partitionSizeX' in t and 'width' in t: sizes.append((t['width'], t['height'])); continue
            flea = re.findall(r'SavedFlea_\w+', json.dumps(t, default=str))
            if 'playerDataBool' in t and 'item' in t and 'OnPickedUp' in t: kind = 'pickup'
            elif isinstance(t.get('itemData'), dict) and 'ID' in t['itemData']: kind = 'persist'
            elif flea: kind = 'flea'
            else: continue
            name = sf.objects[go].read_typetree()['m_Name'] if go in sf.objects else ''
            items.append((kind, go, name, sorted(set(flea)), world(go)))
        for o in sf.objects.values():
            if o.type.name == 'GameObject' and ('go', o.path_id) in tr:
                name = o.read_typetree()['m_Name']
                if re.match('Flea (Rescue|Slab)', name): items.append(('flea', o.path_id, name, [], world(o.path_id)))
    return os.path.basename(f)[:-7], items, sizes, errors


if __name__ == '__main__':
    fs = sorted(glob.glob(os.path.join(sys.argv[1], '*.bundle'))); t0 = time.time()
    with ProcessPoolExecutor(4) as p: r = list(p.map(one, fs, chunksize=8))
    json.dump(r, open(sys.argv[2], 'w'))
    print(len(r), 'lokacji,', round(time.time()-t0), 's; bez rozmiaru:', sum(not x[2] for x in r), '; kilka rozmiarów:', sum(len(set(map(tuple, x[2]))) > 1 for x in r), '; błędy:', sum(x[3] for x in r))
