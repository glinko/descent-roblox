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
        static void VerifyContent(string directory)
        {
            var index=Resources.Load<TextAsset>("DeathsendFiles");
            if(index==null)throw new FileNotFoundException("Missing DeathsendFiles.txt");
            int count=FlightFiles.Verify(directory,index.text);
            Debug.Log("DEATHSEND ASSETS "+count+" • "+directory);
        }
        public static void PlayTest()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-dsVerify")<0)
                throw new ArgumentException("Expected -dsVerify");
            VerifyContent(Path.Combine(Application.streamingAssetsPath,"Deathsend"));
            EditorSceneManager.OpenScene("Assets/Deathsend/Deathsend.unity");
            EditorApplication.EnterPlaymode();
        }
        [MenuItem("DEATHSEND/Build Windows x64")]
        public static void Windows()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..",".."));
            var content=Path.Combine(Application.streamingAssetsPath,"Deathsend");
            VerifyContent(content);
            foreach(string name in new[]{"Deathsend/FlightSurface","Deathsend/FleetSurface","Deathsend/Vitreous","Deathsend/Cornea","Deathsend/Sonar","Deathsend/Partition"})
            {
                var surface=Shader.Find(name);
                if(surface==null)throw new InvalidOperationException("Missing "+name);
                if(!ShaderUtil.ShaderHasError(surface))continue;
                foreach(var msg in ShaderUtil.GetShaderMessages(surface))
                    Debug.LogError($"{name} line {msg.line}: {msg.message}");
                throw new InvalidOperationException(name+" import error");
            }
            string target=Path.Combine(root,"Builds","Windows","DEATHSEND.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{"Assets/Deathsend/Deathsend.unity"},target=BuildTarget.StandaloneWindows64,
                locationPathName=target, options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new Exception("Unity build failed: "+result.summary.result);
            VerifyContent(Path.Combine(Path.GetDirectoryName(target),"DEATHSEND_Data","StreamingAssets","Deathsend"));
            Debug.Log("DEATHSEND: "+target);
        }
    }
}
