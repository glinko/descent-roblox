using System;
using System.IO;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace Deathsend
{
    // A fixed input set lets a checkout, the Editor and the packaged game
    // validate the same files, independently of a local asset cache.
    public static class FlightFiles
    {
        public static int Verify(string directory,string manifest)
        {
            var files=new HashSet<string>(StringComparer.Ordinal);
            using var sha=SHA256.Create();
            using var lines=new StringReader(manifest);
            string line;
            while((line=lines.ReadLine())!=null)
            {
                if(line.Length<67 || line[64]!=' ' || line[65]!=' ')
                    throw new InvalidDataException("Malformed DEATHSEND resource index");
                string name=line.Substring(66);
                if(Path.GetFileName(name)!=name || name.Contains("..") ||
                    name.IndexOfAny(new[]{'/',(char)92,':'})>=0 || !files.Add(name))
                    throw new InvalidDataException("Invalid resource name: "+name);
                string path=Path.Combine(directory,name);
                if(!File.Exists(path))throw new FileNotFoundException("Missing DEATHSEND asset: "+name,path);
                using var input=File.OpenRead(path);
                var hash=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
                if(!string.Equals(hash,line.Substring(0,64),StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Wrong or damaged DEATHSEND asset: "+name);
            }
            if(files.Count!=50)throw new InvalidDataException("Incomplete DEATHSEND resource index");
            foreach(var path in Directory.EnumerateFileSystemEntries(directory))
            {
                string name=Path.GetFileName(path);
                if(!files.Contains(name) && !name.EndsWith(".meta",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Unexpected entry in StreamingAssets/Deathsend: "+name);
            }
            return files.Count;
        }
    }
}
