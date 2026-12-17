"""Portable directional shadow bake for machines without a C++ compiler."""
import numpy as np


def bake(vertices, indices, height):
    edge = 2944
    sun = np.array([.76, -.52], dtype=np.float32)
    xy = (vertices[:, :2] + vertices[:, 2:] * sun) * 24 + 320
    shadow = np.full(edge * edge, -20, dtype=np.float32)
    for start in range(0, len(indices), 4096):
        batch = indices[start:start + 4096]
        pts = xy[batch]
        lo = np.maximum(0, pts.min(axis=1).astype(int))
        hi = np.minimum(edge - 1, pts.max(axis=1).astype(int))
        width, rows = (hi - lo + 1).clip(min=0).T
        a, b, c = pts.transpose(1, 0, 2)
        x, y = (b - a).T
        z, w = (c - a).T
        det = x * w - y * z
        lengths = np.where(abs(det) >= .01, rows * width, 0)
        ids = np.repeat(np.arange(len(batch)), lengths)
        step = np.arange(len(ids)) - (lengths.cumsum() - lengths)[ids]
        j, i = np.divmod(step, width[ids])
        i += lo[ids, 0]
        j += lo[ids, 1]
        dx = i.astype('f') + .5 - a[ids, 0]
        dy = j.astype('f') + .5 - a[ids, 1]
        u = (dx * w[ids] - dy * z[ids]) / det[ids]
        v = (dy * x[ids] - dx * y[ids]) / det[ids]
        inside = (u >= 0) & (v >= 0) & (u + v <= 1)
        h0, h1, h2 = vertices[batch, 2].T
        levels = h0[ids] + u * (h1 - h0)[ids] + v * (h2 - h0)[ids]
        np.maximum.at(shadow, (j * edge + i)[inside], levels[inside])
    y, x = np.ogrid[:height.shape[0], :height.shape[1]]
    sx = (x.astype('f') + 320.5 + sun[0] * height * 24).astype(int)
    sy = (y.astype('f') + 320.5 + sun[1] * height * 24).astype(int)
    return (shadow[sy * edge + sx] > height + .115).astype('f')
