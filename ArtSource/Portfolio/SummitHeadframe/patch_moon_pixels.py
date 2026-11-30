# Whitens the few black pixels HDRP leaves inside the moon disc of a night render, in place.
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ni

path = sys.argv[1]
a = np.array(Image.open(path).convert('RGB'))
g = a.sum(2)
holes = ni.binary_closing(g >= 740, iterations=6) & (g < 740)
a[holes] = (255, 255, 255)
Image.fromarray(a).save(path)
print('patched', int(holes.sum()))
