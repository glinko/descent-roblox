using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RiftRun.EditorTools
{
    public static class BuildFlight
    {
        [MenuItem("Rift Run/Build Windows x64")]
        public static void Windows()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".."));
            var content=Path.Combine(Application.streamingAssetsPath,"RiftRun");
            foreach(var ship in Hull.All)
                if(!File.Exists(Path.Combine(content,ship.Key+".rfm")))
                    throw new FileNotFoundException("Run python tools/StageFlight.py first",ship.Key);
            string target=Path.Combine(root,"Builds","Windows","RiftRun.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/RiftRun/Flight.unity"},target=BuildTarget.StandaloneWindows64,
                locationPathName=target, options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Unity build failed: "+result.summary.result);
            Debug.Log("Rift Run: "+target);
        }
    }
}
