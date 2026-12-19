"""Rebake the two coloured display meshes with blender -b garrote.blend -P export.py."""
from pathlib import Path
import struct
import bpy


def export_mesh(stream, obj):
    mesh = obj.data
    mesh.calc_loop_triangles()
    vertices = {}
    indices = []
    for tri in mesh.loop_triangles:
        material = mesh.materials[tri.material_index]
        swatch = bytes.fromhex(material["swatch"])
        for loop_index in tri.loops:
            p = mesh.vertices[mesh.loops[loop_index].vertex_index].co
            n = mesh.corner_normals[loop_index].vector
            # A soft edge highlight keeps the facets readable on flat-lit legacy renderers.
            rim = abs(n.x) ** 4
            shade = 0.92 + 0.48 * rim + 0.32 * max(n.z, 0)
            rgb = bytes(min(255, round(value * shade)) for value in swatch)
            vertex = struct.pack("<3f3b3s", *p, *(round(c * 127) for c in n), rgb)
            indices.append(vertices.setdefault(vertex, len(vertices)))
    stream.write(struct.pack("<HI", len(vertices), len(indices)))
    stream.writelines(vertices)
    stream.write(struct.pack(f"<{len(indices)}H", *indices))
    print(obj.name, len(vertices), "vertices", len(indices) // 3, "triangles")


with Path(bpy.data.filepath).with_suffix(".bin").open("wb") as stream:
    stream.write(b"IGP1")
    stream.write(struct.pack("<f", bpy.data.objects["Arc"].location.z))
    export_mesh(stream, bpy.data.objects["Grip.L"])
    export_mesh(stream, bpy.data.objects["Arc"])
