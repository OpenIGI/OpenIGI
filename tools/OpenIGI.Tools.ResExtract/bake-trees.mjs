// Offline bake from the repository root, before pack-materials:
// git clone https://github.com/SamG-Coder/ProcThreeTree.git artifacts/ProcThreeTree
// git -C artifacts/ProcThreeTree checkout 478bc102ddba6151a5f59dba212fcb350ad288f1
// npm install --prefix artifacts --ignore-scripts --no-save --no-package-lock three@0.187.0
// node tools/OpenIGI.Tools.ResExtract/bake-trees.mjs artifacts/ProcThreeTree apps/OpenIGI.Composition/Assets
import { readFileSync, mkdirSync, writeFileSync } from 'node:fs'
import { resolve, join } from 'node:path'
import { pathToFileURL } from 'node:url'

const [root, assets] = process.argv.slice(2)
if (!root || !assets) throw Error('Usage: node bake-trees.mjs ProcThreeTree composition-assets')
const pkg = JSON.parse(readFileSync(join(root, 'package.json')))
if (pkg.name !== 'threejs-tree-gen' || pkg.version !== '2.28.0') throw Error('Expected ProcThreeTree 2.28.0')
const { createTree, createMeshLOD } = await import(pathToFileURL(resolve(root, 'src/index.js')))
const out = resolve(assets, 'Vegetation')
mkdirSync(out, { recursive: true })
writeFileSync(join(out, 'LICENSE.txt'), readFileSync(join(root, 'LICENSE')))

const byte = x => Math.max(0, Math.min(255, Math.round(x)))
const srgb = x => byte(255 * (x < 0.0031308 ? 12.92 * x : 1.055 * x ** (1 / 2.4) - 0.055))

function maps(prefix, atlas, leaf) {
  const {data: colour, width} = atlas.albedo.image
  const normal = atlas.normal.image.data
  const orm = atlas.orm.image.data
  const buffer = Buffer.alloc(8 * width ** 2)
  // The atlas uses DataTexture coordinates. Keep its rows and the matching UVs.
  for (let i = 0; i < colour.length; i += 4) {
    // Leave room for the original linear vertex tints brighter than one.
    const gain = Math.sqrt(1.40 * (0.6 + 0.4 * orm[i] / 255))
    const offset = i * 2
    for (let c = 0; c < 3; c++) buffer[offset+c] = byte(colour[i+c] * gain)
    buffer[offset+3] = leaf ? byte(colour[i+3] * (0.5 / 0.43)) : 255
    buffer[offset+4] = normal[i]
    buffer[offset+5] = normal[i+1]
    buffer[offset+6] = orm[i+1]
    buffer[offset+7] = 0
  }
  writeFileSync(join(out, prefix + '.rgba'), buffer)
}

// Separate whole triangles into 16-bit batches, retaining the indexed vertices
// shared inside each batch. Normals and colours are the generator's own.
function mesh(name, tree, height) {
  const parts = []
  for (const [material, child] of tree.children.entries()) {
    const {attributes: a, index} = child.geometry
    const lookup = new Map(), indices = []
    function flush() {
      const buf = Buffer.alloc(12 + lookup.size * 16 + indices.length * 2)
      buf.writeUInt32LE(material)
      buf.writeUInt32LE(lookup.size, 4)
      buf.writeUInt32LE(indices.length, 8)
      let p = 12
      for (const id of lookup.keys()) {
        // Y up to Z up. Rotate both axes without changing face winding.
        for (const attr of [a.position, a.normal]) {
          for (const value of [attr.getX(id), -attr.getZ(id), attr.getY(id)]) {
            if (!Number.isFinite(value)) throw Error('Invalid vector')
            if (attr === a.position) {
              buf.writeInt16LE(Math.round(value * 24576 / height), p)
              p += 2
            } else buf.writeInt8(Math.round(value * 127), p++)
          }
        }
        for (let c = 0; c < 3; c++) buf[p++] = srgb(a.color.array[3 * id + c] / 1.4)
        for (const v of [a.uv.getX(id),a.uv.getY(id)]) {
          if (!Number.isFinite(v)) throw Error('Invalid UV')
          buf.writeInt16LE(Math.round(v * (material ? 30000 : 1024)),p)
          p += 2
        }
      }
      for (const n of indices) { buf.writeUInt16LE(n,p); p += 2 }
      parts.push(buf)
      lookup.clear()
      indices.length = 0
    }
    for (let i = 0; i < index.count; i += 3) {
      if (lookup.size > 65532) flush()
      for (let j = 0; j < 3; j++) {
        const id = index.array[i+j]
        if (!lookup.has(id)) lookup.set(id,lookup.size)
        indices.push(lookup.get(id))
      }
    }
    flush()
  }
  const header = Buffer.from('TRE1    ')
  header.writeUInt32LE(parts.length,4)
  writeFileSync(join(out, name + '.tree'), Buffer.concat([header,...parts]))
  console.log(name, parts.length, 'batches', tree.stats.triangles, 'triangles')
}

for (const [id,species,seeds] of [['oak','English Oak',[334,539]], ['spruce','Blue Spruce',[755,758]]]) {
  for (const [variant,seed] of seeds.entries()) {
    const tree = createTree({species, seed, resolution:1024, barkResolution:1024})
    if (variant === 0) {
      maps(id+'-bark',tree.maps.bark,false)
      maps(id+'-leaf',tree.maps.leaf,true)
    }
    const height = tree.bounds.max.y
    for (const [level,factor] of [1,0.12,0.012,0.0025].entries()) {
      const lod = level ? createMeshLOD(tree,factor) : tree
      mesh(id+'-'+variant+'-'+level,lod,height)
      if (level) lod.dispose()
    }
    tree.dispose()
  }
}
