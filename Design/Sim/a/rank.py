"""Rank a sweep's variants by deck parity (spread = (max - min) / mean of the three starters)."""
import json, sys
rows = json.load(open(sys.argv[1]))
rows.sort(key=lambda r: r['spread3'] + r['spread10'])
for r in rows[:int(sys.argv[2]) if len(sys.argv) > 2 else 25]:
    print(f"{r['name']:40s} 3t {' '.join(f'{x:5.0f}' for x in r['w3'])} sp {r['spread3']*100:3.0f}% | 10t {' '.join(f'{x:5.0f}' for x in r['w10'])} sp {r['spread10']*100:3.0f}% | red3 {' '.join(f'{x*100:3.0f}' for x in r['red3'])} | red10 {' '.join(f'{x*100:3.0f}' for x in r['red10'])}")
