const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib');
const root=path.resolve(__dirname,'..');
const source=path.join(root,'assets/ship'),target=path.join(root,'src/server/Assets/DefaultShipData');
fs.mkdirSync(target,{recursive:true});
const values={Geometry:Buffer.from(fs.readFileSync(path.join(source,'geometry.json'),'utf8')),Albedo:fs.readFileSync(path.join(source,'albedo.rgba'))};
for(const [key,bytes] of Object.entries(values)){
 const encoded=zlib.zstdCompressSync(bytes).toString('base64');
 const folder=path.join(target,key);fs.mkdirSync(folder,{recursive:true});
 for(let at=0,index=1;at<encoded.length;at+=180000,index++)fs.writeFileSync(path.join(folder,`Chunk${index}.luau`),'--!strict\n-- Generated from supplied Spaceship, Darren McNerney 3D, CC BY 4.0.\nreturn [====['+encoded.slice(at,at+180000)+']====]\n');
 process.stdout.write(`${key}: ${encoded.length} packed characters\n`);
}
