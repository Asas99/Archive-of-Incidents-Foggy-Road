using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using Unity.Profiling;

// Explicit temporary survey. Compiled in memory, outside Assets; no gameplay changes.
public static class CurrentPerformanceSurvey
{
    static readonly string root="Recovery/PerformanceSurvey_20261206";
    static readonly Vector3[] points={new Vector3(452,3,900),new Vector3(465,3,912),new Vector3(434,3,904),new Vector3(538,3,919),new Vector3(509.513f,2.235f,1248.762f),new Vector3(509.513f,2.235f,1248.762f),new Vector3(500,2.235f,1180),new Vector3(440,2.25f,902)};
    static readonly float[] yaw={90,270,90,270,180,0,180,0};
    static readonly string[] labels={"MarketInterior","RearCorridor","Forecourt","Generator","ForestRoadSouth","ForestRoadNorth","ForestBend","ShopFront"};
    static Camera camera; static Vector3 oldPosition; static Quaternion oldRotation;
    static readonly Dictionary<MonoBehaviour,bool> controls=new Dictionary<MonoBehaviour,bool>();
    static ProfilerRecorder gpu,main,render,batch,tri,gc;
    static readonly List<double> times=new List<double>(),gpus=new List<double>();
    static double began,batches,triangles,mains,renders,allocations; static int phase=-1,last=-1,rate,vsync,oldSize;
    static bool background,running,oldProfiler,oldGpuProfiler,captured;static EditorWindow game;static PropertyInfo sizeProperty;
    public static object Main()
    {
        if(!EditorApplication.isPlaying)throw new Exception("Play Mode required");
        camera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.isActiveAndEnabled&&c.GetComponent<PlayerInteraction>());
        oldPosition=camera.transform.position;oldRotation=camera.transform.rotation;
        foreach(var m in camera.GetComponentsInParent<MonoBehaviour>())if(m&&m.GetType().Name=="KarakterHareket"){controls.Add(m,m.enabled);m.enabled=false;}
        rate=Application.targetFrameRate;vsync=QualitySettings.vSyncCount;background=Application.runInBackground;
        Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;Application.runInBackground=true;
        oldProfiler=UnityEditorInternal.ProfilerDriver.enabled;oldGpuProfiler=UnityEditorInternal.ProfilerDriver.profileGPU;
        UnityEditorInternal.ProfilerDriver.enabled=false;UnityEditorInternal.ProfilerDriver.profileGPU=false;
        var gt=typeof(Editor).Assembly.GetType("UnityEditor.GameView");game=EditorWindow.GetWindow(gt);
        sizeProperty=gt.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);oldSize=(int)sizeProperty.GetValue(game);sizeProperty.SetValue(game,3);game.Focus();
        gpu=Start(ProfilerCategory.Render,"GPU Frame Time"); main=Start(ProfilerCategory.Internal,"Main Thread");render=Start(ProfilerCategory.Internal,"Render Thread");
        batch=Start(ProfilerCategory.Render,"Batches Count");tri=Start(ProfilerCategory.Render,"Triangles Count");gc=Start(ProfilerCategory.Memory,"GC Allocated In Frame");
        Directory.CreateDirectory(root);File.WriteAllText(root+"/Survey.csv","view,frames,width,height,mean_ms,median_ms,p95_ms,gpu_median_ms,main_mean_ms,render_mean_ms,batches,triangles,gc_bytes\n");
        File.WriteAllText(root+"/Environment.txt",SystemInfo.processorType+"\n"+SystemInfo.graphicsDeviceName+"\n"+SystemInfo.graphicsDeviceType+"\n"+Application.unityVersion+"\nEditor Play Mode, uncapped, profiler disabled, game view size index 3; GPU time unavailable if -1.\n");
        running=true;EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;AssemblyReloadEvents.beforeAssemblyReload+=Abort;Next();return "STARTED: eight fixed views; 5s warmup + 5s sampling per view; restoration registered";
    }
    static ProfilerRecorder Start(ProfilerCategory c,string n){try{return ProfilerRecorder.StartNew(c,n,1);}catch{return default;}}
    static double Value(ProfilerRecorder r)=>r.Valid?r.LastValue:0;
    static string N(double x)=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture);
    static void Tick()
    {
        if(!running)return;
        try{
            if(!EditorApplication.isPlaying||EditorApplication.isPaused||EditorApplication.timeSinceStartup-began>65){Stop();return;}
            camera.transform.SetPositionAndRotation(points[phase],Quaternion.Euler(0,yaw[phase],0));
            if(last==Time.frameCount)return;last=Time.frameCount;
            double elapsed=EditorApplication.timeSinceStartup-began;if(elapsed<5)return;
            if(!captured){ScreenCapture.CaptureScreenshot(Path.GetFullPath(root+"/"+labels[phase]+".png"));captured=true;}
            times.Add(Time.unscaledDeltaTime*1000);if(gpu.Valid&&gpu.LastValue>0)gpus.Add(gpu.LastValue/1e6);
            batches+=Value(batch);triangles+=Value(tri);mains+=Value(main)/1e6;renders+=Value(render)/1e6;allocations+=Value(gc);
            if(elapsed<10||times.Count<30)return;
            times.Sort();gpus.Sort();int n=times.Count;
            File.AppendAllText(root+"/Survey.csv",string.Join(",",labels[phase],n,Screen.width,Screen.height,N(times.Average()),N(times[n/2]),N(times[Math.Min(n-1,(int)(n*.95))]),N(gpus.Count>0?gpus[gpus.Count/2]:-1),N(mains/n),N(renders/n),N(batches/n),N(triangles/n),N(allocations/n))+"\n");
            Next();
        }catch(Exception e){File.WriteAllText(root+"/error.txt",e.ToString());Stop();}
    }
    static void Next(){if(++phase>=points.Length){Stop();return;}times.Clear();gpus.Clear();captured=false;batches=triangles=mains=renders=allocations=0;began=EditorApplication.timeSinceStartup;camera.transform.SetPositionAndRotation(points[phase],Quaternion.Euler(0,yaw[phase],0));File.WriteAllText(root+"/status.txt",labels[phase]);}
    static void State(PlayModeStateChange s){if(s==PlayModeStateChange.ExitingPlayMode)Stop();}static void Abort(){Stop();}
    public static object Stop()
    {
        if(!running)return "Already stopped";running=false;EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=State;AssemblyReloadEvents.beforeAssemblyReload-=Abort;
        if(camera)camera.transform.SetPositionAndRotation(oldPosition,oldRotation);foreach(var m in controls)if(m.Key)m.Key.enabled=m.Value;
        Application.targetFrameRate=rate;QualitySettings.vSyncCount=vsync;Application.runInBackground=background;if(game)sizeProperty.SetValue(game,oldSize);
        gpu.Dispose();main.Dispose();render.Dispose();batch.Dispose();tri.Dispose();gc.Dispose();UnityEditorInternal.ProfilerDriver.profileGPU=oldGpuProfiler;UnityEditorInternal.ProfilerDriver.enabled=oldProfiler;
        string result=(phase>=points.Length?"COMPLETE":"STOPPED")+"; camera/control/frame settings/profiler/game view restored; no assets saved";File.WriteAllText(root+"/status.txt",result);return result;
    }
}
