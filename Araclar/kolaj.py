"""Birkac goruntuyu tek sayfada toplar. Kullanim: kolaj.py cikti.png kolon genislik girdi..."""
import sys
from PIL import Image
c, kol, w, g = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4:]
im = [Image.open(p).convert('RGB') for p in g]
im = [i.resize((w, int(i.height * w / i.width)), Image.LANCZOS) for i in im]
h = max(i.height for i in im)
s = Image.new('RGB', (kol * w, -(-len(im) // kol) * h), (40, 40, 40))
for k, i in enumerate(im): s.paste(i, (k % kol * w, k // kol * h))
s.save(c)
