const fs = require('node:fs'), path = require('node:path'), zlib = require('node:zlib');
const root = path.resolve(__dirname, '..');
for (const [name,w,h] of [['Hangar',1024,576],['PilotBay',576,768]]) {
  const pixels = fs.readFileSync(path.join(root, 'assets/hangar', name+'.rgba'));
  if (pixels.length !== w*h*4) throw Error('Invalid pixel payload');
  const encoded = zlib.zstdCompressSync(pixels).toString('base64');
  const target = path.join(root, 'src/server/Assets/HangarData',name);
  fs.mkdirSync(target,{recursive:true});
  fs.writeFileSync(path.join(target,'Dimensions.luau'),`--!strict\nreturn Vector2.new(${w}, ${h})\n`);
  for(let at=0,i=1;at<encoded.length;at+=180000,i++)
    fs.writeFileSync(path.join(target,`Chunk${String(i).padStart(3,'0')}.luau`), '--!strict\n-- Supplied hangar artwork; generated packed pixels.\nreturn [====['+encoded.slice(at,at+180000)+']====]\n');
  console.log(name, encoded.length);
}
