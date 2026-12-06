using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using Unity.Profiling;
public static class StationRoofPermanentTrial
{
 static readonly string root="Recovery/StationRoofSunOcclusion_20261206/Validation";
 static readonly Vector3[] points={new Vector3(413,3,879),new Vector3(390,3,862),new Vector3(509.513f,2.235f,1248.762f)};
 static readonly string[] names={"Near","Middle","ForestRoad"};static readonly string[] modes={"Original68","Protected68","Extended140","OriginalRepeat","ProtectedRepeat","Extended140Repeat"};
 static readonly Vector3 target=new Vector3(449,4,904);
 static Camera camera;static Vector3 oldPosition;static Quaternion oldRotation;static UniversalRenderPipelineAsset pipeline;
 static StationRoofSunOcclusion protection; static bool originalProtection; static float distance,timeScale;static int rate,vsync,oldSize,phase=-1,last=-1;static bool background,profiler,gpuProfiler,running,captured;
 static PropertyInfo sizeProperty;static EditorWindow game;static Dictionary<MonoBehaviour,bool> controls=new Dictionary<MonoBehaviour,bool>();
 static ProfilerRecorder gpu,batch,tri;static List<double> times=new List<double>(),gpus=new List<double>();static double began,batches,triangles;
 public static object Main(){
  if(!EditorApplication.isPlaying)throw new Exception("Play Mode required");
  camera=UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c=>c.isActiveAndEnabled&&c.GetComponent<PlayerInteraction>());
  pipeline=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;distance=pipeline.shadowDistance;protection=UnityEngine.Object.FindFirstObjectByType<StationRoofSunOcclusion>();if(!protection)throw new Exception("Protection missing");originalProtection=protection.enabled;
  oldPosition=camera.transform.position;oldRotation=camera.transform.rotation;
  foreach(var m in camera.GetComponentsInParent<MonoBehaviour>())if(m&&m.GetType().Name=="KarakterHareket"){controls[m]=m.enabled;m.enabled=false;}
  rate=Application.targetFrameRate;vsync=QualitySettings.vSyncCount;background=Application.runInBackground;timeScale=Time.timeScale;
  profiler=UnityEditorInternal.ProfilerDriver.enabled;gpuProfiler=UnityEditorInternal.ProfilerDriver.profileGPU;UnityEditorInternal.ProfilerDriver.enabled=false;UnityEditorInternal.ProfilerDriver.profileGPU=false;
  Application.targetFrameRate=-1;QualitySettings.vSyncCount=0;Application.runInBackground=true;Time.timeScale=0;
  var gt=typeof(Editor).Assembly.GetType("UnityEditor.GameView");game=EditorWindow.GetWindow(gt);sizeProperty=gt.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);oldSize=(int)sizeProperty.GetValue(game);sizeProperty.SetValue(game,3);game.Focus();
  gpu=Start(ProfilerCategory.Render,"GPU Frame Time");batch=Start(ProfilerCategory.Render,"Batches Count");tri=Start(ProfilerCategory.Render,"Triangles Count");
  Directory.CreateDirectory(root);File.WriteAllText(root+"/Timing.csv","view,mode,shadow_distance,frames,width,height,mean_ms,median_ms,p95_ms,gpu_median_ms,batches,triangles\n");
  File.WriteAllText(root+"/Setup.txt","Original shadow distance="+distance+"\nExtended=140\nTarget="+target+"\nCamera points="+string.Join(";",points.Select(p=>p.ToString("F3")))+"\nTime scale=0 to hold simulation constant; uncapped 1080p editor; 5s warmup + 5s timing; original and extended repeated.\n");
  running=true;EditorApplication.update+=Tick;RenderPipelineManager.beginFrameRendering+=Before;EditorApplication.playModeStateChanged+=State;AssemblyReloadEvents.beforeAssemblyReload+=Abort;Next();return "STARTED: near, middle and forest; original68/protected68/extended140 repeated; automatic restoration";
 }
 static ProfilerRecorder Start(ProfilerCategory c,string n){try{return ProfilerRecorder.StartNew(c,n,1);}catch{return default;}}
 static string N(double x)=>x.ToString("F4",System.Globalization.CultureInfo.InvariantCulture);
 static void Pose(){camera.transform.SetPositionAndRotation(points[phase/6],phase/6==2?Quaternion.Euler(0,180,0):Quaternion.LookRotation(target-points[phase/6]));}
 static void Before(ScriptableRenderContext c,Camera[] cameras){if(running)Pose();}
 static void Tick(){if(!running)return;try{
  if(!EditorApplication.isPlaying||EditorApplication.isPaused||EditorApplication.timeSinceStartup-began>65){Stop();return;}Pose();if(last==Time.frameCount)return;last=Time.frameCount;
  double elapsed=EditorApplication.timeSinceStartup-began;if(elapsed<5)return;
  if(!captured){ScreenCapture.CaptureScreenshot(Path.GetFullPath(root+"/"+names[phase/6]+"_"+modes[phase%6]+".png"));captured=true;return;}
  // Ignore the screenshot readback's first few frames in the timing sample.
  if(elapsed<5.5)return;
  times.Add(Time.unscaledDeltaTime*1000);if(gpu.Valid&&gpu.LastValue>0.1e6)gpus.Add(gpu.LastValue/1e6);if(batch.Valid)batches+=batch.LastValue;if(tri.Valid)triangles+=tri.LastValue;
  if(elapsed<10.5||times.Count<30)return;times.Sort();gpus.Sort();int n=times.Count;
  File.AppendAllText(root+"/Timing.csv",string.Join(",",names[phase/6],modes[phase%6],N(pipeline.shadowDistance),n,Screen.width,Screen.height,N(times.Average()),N(times[n/2]),N(times[Math.Min(n-1,(int)(n*.95))]),N(gpus.Count>0?gpus[gpus.Count/2]:-1),N(batches/n),N(triangles/n))+"\n");Next();
 }catch(Exception e){File.WriteAllText(root+"/error.txt",e.ToString());Stop();}}
 static void Next(){if(++phase>=points.Length*6){Stop();return;}protection.enabled=modes[phase%6].StartsWith("Protected");pipeline.shadowDistance=modes[phase%6].StartsWith("Extended")?140:distance;times.Clear();gpus.Clear();batches=triangles=0;captured=false;began=EditorApplication.timeSinceStartup;Pose();File.WriteAllText(root+"/status.txt",names[phase/6]+" "+modes[phase%6]);}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.ExitingPlayMode)Stop();}static void Abort(){Stop();}
 public static object Stop(){if(!running)return "Already stopped";running=false;EditorApplication.update-=Tick;RenderPipelineManager.beginFrameRendering-=Before;EditorApplication.playModeStateChanged-=State;AssemblyReloadEvents.beforeAssemblyReload-=Abort;
  if(protection)protection.enabled=originalProtection;if(pipeline)pipeline.shadowDistance=distance;if(camera)camera.transform.SetPositionAndRotation(oldPosition,oldRotation);foreach(var m in controls)if(m.Key)m.Key.enabled=m.Value;
  Application.targetFrameRate=rate;QualitySettings.vSyncCount=vsync;Application.runInBackground=background;Time.timeScale=timeScale;if(game)sizeProperty.SetValue(game,oldSize);gpu.Dispose();batch.Dispose();tri.Dispose();UnityEditorInternal.ProfilerDriver.profileGPU=gpuProfiler;UnityEditorInternal.ProfilerDriver.enabled=profiler;
  string result=(phase>=points.Length*6?"COMPLETE":"STOPPED")+"; shadow distance/camera/control/time scale/game view/frame limits/profiler restored; no assets saved";File.WriteAllText(root+"/status.txt",result);return result;
 }
}
