using System;
using System.IO;
using System.Linq;
using Deathsend;

partial class Run
{
    static void CheckResources()
    {
        const string root="Unity/Assets/StreamingAssets/Deathsend";
        string index=File.ReadAllText("Unity/Assets/Deathsend/Resources/DeathsendFiles.txt");
        Require(FlightFiles.Verify(root,index)==50,"staged resource set");
        string dir=Path.Combine(Path.GetTempPath(),"ds-resources-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string name=File.ReadLines("Unity/Assets/Deathsend/Resources/DeathsendFiles.txt").First().Substring(66);
        string path=Path.Combine(dir,name);
        try
        {
            bool Rejects(string listing,string description)
            {
                try { FlightFiles.Verify(dir,listing);return false; }
                catch(FileNotFoundException e){ return e.Message.Contains(description); }
                catch(InvalidDataException e){ return e.Message.Contains(description); }
            }
            Require(Rejects(index,name),"missing model");
            File.WriteAllText(path,"incomplete asset");
            Require(Rejects(index,"damaged DEATHSEND asset: "+name),"detect partial copy");
            File.Copy(Path.Combine(root,name),path,true);
            string first=index.Split((char)10)[0].TrimEnd((char)13);
            Require(Rejects(first,"Incomplete DEATHSEND resource index"),"reject partial listing");
            Require(Rejects(first+Environment.NewLine+first,"Invalid resource name"),"reject repeated file");
            Require(Rejects(first.Substring(0,66)+"../outside","Invalid resource name"),"reject invalid index paths");
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(dir);
        }
        Console.WriteLine("PASS • 50 runtime files verified, missing and damaged models and invalid indexes rejected");
    }
}
