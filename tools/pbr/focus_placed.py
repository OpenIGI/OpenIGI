"""Only construct matching Blender cameras where both recorded game views hit the target."""
from survey import *
def paired():
    for run in ('pair','retry','angle','extra'):
        folder=art/f'pbr-focus-{run}01'
        for file in sorted(folder.glob('M*-live.csv')):
            m=file.stem.split('-')[0]
            for a,b in zip(records(folder/f'{m}-hd.csv'),records(file),strict=True):
                if a['Matched']!='True' or b['Matched']!='True':continue
                for field in ('Mission','Pose','Key','Width','Height','Instance','Geometry','Slot','Model','Side'):
                    assert a[field]==b[field],(a,b)
                assert a['Hit']==b['Key']==b['Hit'] and float(a['Depth'])>0 and abs(float(a['Depth'])-float(b['Depth']))<.002,(a,b)
                yield a,b

def batch(r):
    m,k=r['Mission'],r['Key']
    if k.startswith(('208_','316_','324_','455_')):
        if m=='1' or (m=='3' and k.startswith('455_')):return 'fixtures'
        return 'placed'+str((int(m)-1)//4+1)
    return 'placedM'+m

if __name__=='__main__':
    from collections import Counter
    rows=[dict(**b,Batch=batch(b)) for a,b in paired()]
    assert len(set((v['Mission'],v['Key'],v['Side']) for v in rows))==len(rows)
    print(Counter(r['Batch'] for r in rows))
    write(here/'focus-placed.csv',rows)
