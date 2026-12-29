using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deathsend.EditorTools
{
    public static class BuildFlight
    {
        public static void PlayTest()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-dsVerify")<0)
                throw new ArgumentException("Expected -dsVerify");
            EditorSceneManager.OpenScene("Assets/Deathsend/Deathsend.unity");
            EditorApplication.EnterPlaymode();
        }
        [MenuItem("DEATHSEND/Build Windows x64")]
        public static void Windows()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".."));
            var content=Path.Combine(Application.streamingAssetsPath,"Deathsend");
            foreach(var ship in Hull.All)
                if(!File.Exists(Path.Combine(content,ship.Key+".rfm")))
                    throw new FileNotFoundException("Run python tools/StageFlight.py first",ship.Key);
            var surface=Shader.Find("Deathsend/FlightSurface");
            if(surface==null || ShaderUtil.ShaderHasError(surface))throw new InvalidOperationException("FlightSurface import error");
            string target=Path.Combine(root,"Builds","Windows","DEATHSEND.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Deathsend/Deathsend.unity"},target=BuildTarget.StandaloneWindows64,
                locationPathName=target, options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Unity build failed: "+result.summary.result);
            Debug.Log("DEATHSEND: "+target);
        }
    }
}
