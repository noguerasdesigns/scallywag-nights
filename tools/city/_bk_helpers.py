def walls(m, x0, x1, z0, z1, y0, y1, su=12.0, sv=12.0, voff=0.0):
    def uv(a, b): return [(a / su, (y0 - voff) / sv), (b / su, (y0 - voff) / sv), (b / su, (y1 - voff) / sv), (a / su, (y1 - voff) / sv)]
    quad(m, (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), uv(x0, x1))
    quad(m, (x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0), uv(-x1, -x0))
    quad(m, (x1, y0, z1), (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), uv(-z1, -z0))
    quad(m, (x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0), uv(z0, z1))


def ring_box(m, x0, x1, z0, z1, y0, y1, out, inn=0.0):
    """Hollow band hugging the walls (ledge, LED strip, parapet): outer faces, top and bottom rims, inner faces if inn > 0."""
    X0, X1, Z0, Z1 = x0 - out, x1 + out, z0 - out, z1 + out
    box(m, X0, X1, y0, y1, Z0, Z1, top=False)
    ix0, ix1, iz0, iz1 = x0 + inn, x1 - inn, z0 + inn, z1 - inn
    for yy, up in ((y1, True), (y0, False)):
        rims = [((X0, yy, Z1), (X1, yy, Z1), (ix1, yy, iz1), (ix0, yy, iz1)), ((X1, yy, Z1), (X1, yy, Z0), (ix1, yy, iz0), (ix1, yy, iz1)),
                ((X1, yy, Z0), (X0, yy, Z0), (ix0, yy, iz0), (ix1, yy, iz0)), ((X0, yy, Z0), (X0, yy, Z1), (ix0, yy, iz1), (ix0, yy, iz0))]
        for r in rims: quad(m, *(r if up else r[::-1]))
    if inn > 0:                                              # inner faces of a parapet, facing the roof
        quad(m, (ix1, y0, iz1), (ix0, y0, iz1), (ix0, y1, iz1), (ix1, y1, iz1)); quad(m, (ix0, y0, iz0), (ix1, y0, iz0), (ix1, y1, iz0), (ix0, y1, iz0))
        quad(m, (ix1, y0, iz0), (ix1, y0, iz1), (ix1, y1, iz1), (ix1, y1, iz0)); quad(m, (ix0, y0, iz1), (ix0, y0, iz0), (ix0, y1, iz0), (ix0, y1, iz1))


