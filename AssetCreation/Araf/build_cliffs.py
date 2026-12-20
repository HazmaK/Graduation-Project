"""Run from the repository root with Blender 5 in background mode."""
import math
from pathlib import Path
import random

import bpy
import bmesh

OUTPUT = Path("Graduation Project/Assets/_Project/Art/Models/Araf/Cliffs")
# Depth below the flat crown, mean radius, local fracture amplitude.
LAYERS = [
    (0, 1, 0), (.045, 1.035, .045), (.14, .98, .075),
    (.22, .89, .09), (.25, .95, .09), (.39, .82, .13),
    (.52, .69, .14), (.57, .72, .12), (.71, .51, .12),
    (.81, .38, .11), (.93, .16, .055), (.98, .075, .025),
]


def build(size, half, depth, count, seed):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rng = random.Random(seed)
    name = "Araf_Cliff_" + size
    points, faces = [], []
    # Each edge stays beyond one side of the guaranteed square. The short
    # diagonal across a corner must also clear the square's corner.
    outline = []
    for side in range(4):
        for j in range(count):
            u = j / (count - 1)
            x = rng.uniform(1.04, 1.16) if 0 < j < count - 1 else rng.uniform(1.10, 1.15)
            y = .94 * (2 * u - 1)
            if 0 < j < count - 1:
                y += rng.uniform(-.45, .45) / count
            for _ in range(side):
                x, y = -y, x
            outline.append((x, y, rng.uniform(-1, 1), rng.uniform(-1, 1)))

    n = len(outline)
    for row, (t, radius, noise) in enumerate(LAYERS):
        for i, (x, y, ridge, drop) in enumerate(outline):
            # Keep vertical ribs across ledges, breaking into uneven lower spurs.
            r = radius + noise * (.8 * ridge + rng.uniform(-.6, .6))
            z = t + min(t * .3, (1 - t) * .5, .065) * drop
            points.append((half * (x * r + .21 * t*t), half * (y * r - .13 * t*t), -.5 - depth * z))
            if row:
                a = (row - 1) * n + i
                b = (row - 1) * n + (i + 1) % n
                faces.extend([(a, a+n, b), (b, a+n, b+n)] if rng.randrange(2)
                             else [(a, a+n, b+n), (a, b+n, b)])
    top = len(points)
    points.extend([(0, 0, -.5), (.21 * half, -.13 * half, -.5 - depth)])
    for i in range(n):
        j = (i + 1) % n
        faces.extend([(top, i, j), (top+1, top-n+j, top-n+i)])

    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for face in mesh.polygons:
        axis = max(range(3), key=lambda k: abs(face.normal[k]))
        for loop in face.loop_indices:
            x, y, z = points[mesh.loops[loop].vertex_index]
            s, v = ((y, z), (-x, z), (x, y))[axis]
            uv.data[loop].uv = (s / 4, v / 4)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    path = str((OUTPUT / (name + ".fbx")).resolve())
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, bake_anim=False,
                             apply_scale_options='FBX_SCALE_UNITS', bake_space_transform=True,
                             axis_forward='-Z', axis_up='Y', use_tspace=True)

    # The prefab references the raw mesh directly, without the FBX transform.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    data = bpy.context.selected_objects[0].data
    assert data.name == name and len(data.uv_layers) == 1
    bm = bmesh.new()
    bm.from_mesh(data)
    assert all(e.is_contiguous for e in bm.edges) and bm.calc_volume(signed=True) > 0
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromBMesh(bm)
    bm.faces.ensure_lookup_table()
    assert all(set(bm.faces[i].verts) & set(bm.faces[j].verts) for i, j in tree.overlap(tree))
    assert abs(max(v.co.y for v in bm.verts) + .5) < 1e-5
    rim = [e for e in bm.edges if all(abs(v.co.y + .5) < 1e-5 for v in e.verts)
           and any(f.normal.y < .999 for f in e.link_faces)]
    assert len(rim) == n
    for edge in rim:
        a, b = [v.co for v in edge.verts]
        if any(min(sign * a[k], sign * b[k]) >= half for k in (0, 2) for sign in (-1, 1)):
            continue
        dx, dz = b.x - a.x, b.z - a.z
        assert abs(a.x * dz - a.z * dx) >= half * (abs(dx) + abs(dz))
    print(name, len(data.polygons), "triangles, verified square half-width", half)
    bm.free()


build("Small", 4.2, 7, 7, 103)
build("Medium", 7.8, 13.5, 10, 207)
build("Large", 15, 20.5, 14, 311)

