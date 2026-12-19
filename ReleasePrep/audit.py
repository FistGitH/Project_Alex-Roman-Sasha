"""Run from the Unity project root. Evidence index only, not a rights determination."""
import re, csv
from collections import defaultdict
from pathlib import Path
out = Path(__file__).resolve().parent
assets = out.parent / 'Assets'
groups = defaultdict(list)
for path in assets.rglob('*'):
    if path.suffix == '.meta' or not path.is_file():
        continue
    rel = path.relative_to(assets)
    depth = 3 if rel.parts[0]=='Game' else 1
    group = '/'.join(rel.parts[:min(depth,len(rel.parts)-1)]) or '(root)'
    groups[group].append(path)
with (out/'assets.csv').open('w', encoding='utf-8-sig', newline='') as f:
    w = csv.writer(f)
    w.writerow(['Folder in Assets','Files','MiB on disk','Local evidence to review','Review'])
    for group, paths in sorted(groups.items()):
        docs = [p.relative_to(assets).as_posix() for p in paths
                if p.suffix.lower() in ('.md','.pdf','.txt','.rtf','.html','') and
                re.search('licen[cs]e|readme|copyright|attribution|credits|eula',p.name,re.I)]
        w.writerow([group,len(paths),round(sum(p.stat().st_size for p in paths)/1048576,2),
                    ' | '.join(sorted(docs)), 'read terms' if docs else 'verify origin'])
rows = (assets/'Everywhere/Resources/CampaignLexicon.txt').read_text(encoding='utf-8-sig').splitlines()
keys = set()
for n, row in enumerate(rows,1):
    if not row.strip(): continue
    cells = row.split('|')
    assert len(cells)==3 and all(c.strip() for c in cells) and cells[0] not in keys,(n,row)
    keys.add(cells[0])
print(len(groups),'groups',sum(map(len,groups.values())),'files',len(keys),'EN/RU/DE entries')


