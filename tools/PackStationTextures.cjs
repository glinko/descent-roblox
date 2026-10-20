// Node >=24: package runtime pixels using its built-in Zstandard support.
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const root = path.resolve(__dirname, '..');
const source = path.join(root, 'assets/textures/station');
const target = path.join(root, 'src/server/Assets/StationTextureData');
fs.mkdirSync(target, { recursive: true });
for (const key of ['light', 'dark']) {
  const pixels = fs.readFileSync(path.join(source, `steel-panels-${key}.rgba`));
  if (pixels.length !== 512 * 512 * 4) throw new Error('Invalid RGBA size');
  const packed = zlib.zstdCompressSync(pixels);
  const encoded = packed.toString('base64');
  const folder = path.join(target, key);
  fs.mkdirSync(folder, {recursive:true});
  const legacy = path.join(target, key+'.luau');
  if (fs.existsSync(legacy)) fs.unlinkSync(legacy);
  for (let at=0, index=1; at<encoded.length; at+=180000,index++) {
    fs.writeFileSync(path.join(folder, `Chunk${index}.luau`), '--!strict\n-- Generated station pixel payload; '+key+' / CC0-independent original art.\nreturn [====['+encoded.slice(at,at+180000)+']====]\n');
  }
  process.stdout.write(`${key}: ${packed.length} compressed bytes\n`);
}
