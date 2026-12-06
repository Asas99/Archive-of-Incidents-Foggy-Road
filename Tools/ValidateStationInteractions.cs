using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;
public static class ValidateStationInteractions
{
 static readonly string root="Recovery/StationInteractions_20261206";
 static readonly string[] names={"Drawer","CoolerLeft","RollingSide","RollingFront","SeparateHatch"};
 static TwoSidedDoor[] doors;static Vector3[] cameraPositions;static PlayerInteraction input;static Camera camera;static MonoBehaviour movement;static bool moving,background,running;static Vector3 oldPosition;static Quaternion oldRotation;static int item,stage;static double deadline;static Vector3 closedPosition;static Quaternion closedRotation;static StationAnalogClock clock;static Quaternion oldMinute;static double clockBefore;
 public static object Main(){
  if(!EditorApplication.isPlaying)throw new Exception("Play Mode required");
  var all=UnityEngine.Object.FindObjectsByType<TwoSidedDoor>(FindObjectsSortMode.None);
  doors=new[]{all.First(x=>x.name=="Drawer slide"),all.First(x=>x.name=="Cold Drinks left door hinge"),all.First(x=>x.name=="Rolling dumpster lid hinge"&&x.transform.position.x>480),all.First(x=>x.name=="Rolling dumpster lid hinge"&&x.transform.position.x<480),all.First(x=>x.name=="Çöp konteyner kapağı holder")};
  cameraPositions=new[]{new Vector3(442.7f,3.1f,917.5f),new Vector3(456.2f,3.7f,909.8f),new Vector3(491.9f,3.6f,913.5f),new Vector3(438.4f,3.3f,847.5f),new Vector3(491.9f,3.5f,907.4f)};
  input=UnityEngine.Object.FindFirstObjectByType<PlayerInteraction>();camera=input.GetComponent<Camera>();oldPosition=camera.transform.position;oldRotation=camera.transform.rotation;
  movement=camera.GetComponentInParent<CharacterController>()?.GetComponents<MonoBehaviour>().FirstOrDefault(x=>x&&x.GetType().Name=="KarakterHareket");moving=movement&&movement.enabled;if(movement)movement.enabled=false;
  background=Application.runInBackground;Application.runInBackground=true;clock=UnityEngine.Object.FindFirstObjectByType<StationAnalogClock>();
  File.WriteAllText(root+"/PlayValidation.txt","Runtime interaction checks via PlayerInteraction.ProcessInteraction; E opens, left click closes.\n");
  running=true;item=0;stage=0;deadline=0;EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=State;return "STARTED: five actual scene interactions, animation travel and clock rollover / movement";
 }
 static Bounds PanelBounds(TwoSidedDoor door){var coll=door.GetComponentsInChildren<BoxCollider>().First();return coll.bounds;}
 static void Aim(Vector3 position,Vector3 target){camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));Physics.SyncTransforms();}
 static void Tick(){if(!running)return;try{
  if(!EditorApplication.isPlaying){Stop();return;}if(EditorApplication.timeSinceStartup<deadline)return;
  if(item<doors.Length){var d=doors[item];
   if(stage==0){closedPosition=d.transform.position;closedRotation=d.transform.rotation;Aim(cameraPositions[item],PanelBounds(d).center);deadline=EditorApplication.timeSinceStartup+.35;stage=1;return;}
   if(stage==1){input.TryGetTarget(out var hit);input.ProcessInteraction(true,false);if(!d.IsOpen)throw new Exception(names[item]+" did not open; nearest collider="+(hit.collider?hit.collider.name:"none")+" distance="+hit.distance+" camera="+camera.transform.position);deadline=EditorApplication.timeSinceStartup+1.25;stage=2;return;}
   if(stage==2){float travel=item==0?Vector3.Distance(d.transform.position,closedPosition):Quaternion.Angle(d.transform.rotation,closedRotation);if(travel<(item==0?.75f:80))throw new Exception(names[item]+" animation did not reach open pose: "+travel);File.AppendAllText(root+"/PlayValidation.txt","PASS "+names[item]+" opened via E; travel="+travel+"\n");var b=PanelBounds(d);var closest=b.ClosestPoint(cameraPositions[item]);Aim(cameraPositions[item],Vector3.Lerp(closest,b.center,.02f));ScreenCapture.CaptureScreenshot(Path.GetFullPath(root+"/"+names[item]+"OpenPlay.png"));deadline=EditorApplication.timeSinceStartup+.35;stage=3;return;}
   if(stage==3){input.TryGetTarget(out var hit);input.ProcessInteraction(false,true);if(d.IsOpen)throw new Exception(names[item]+" did not close via left click; collider="+(hit.collider?hit.collider.name:"none")+" range="+hit.distance);deadline=EditorApplication.timeSinceStartup+1.25;stage=4;return;}
   float remaining=item==0?Vector3.Distance(d.transform.position,closedPosition):Quaternion.Angle(d.transform.rotation,closedRotation);if(remaining>.01f)throw new Exception(names[item]+" failed to return to closed pose: "+remaining);File.AppendAllText(root+"/PlayValidation.txt","PASS "+names[item]+" closed via left click and returned to original pose\n");item++;stage=0;return;
  }
  if(stage==0){clock.enabled=false;clock.SetTime(11,59,30);clock.AdvanceSeconds(60);if(Math.Abs(clock.TimeOfDaySeconds-43230)>.001)throw new Exception("Clock noon rollover failed");clock.SetTime(10,10);oldMinute=clock.minuteHand.localRotation;clockBefore=clock.TimeOfDaySeconds;clock.enabled=true;Aim(new Vector3(449.39f,6.94f,918.1f),new Vector3(449.39f,6.94f,920.44f));deadline=EditorApplication.timeSinceStartup+1.1;stage=5;return;}
  if(clock.TimeOfDaySeconds<=clockBefore||Quaternion.Angle(clock.minuteHand.localRotation,oldMinute)<1)throw new Exception("Clock hands did not advance during gameplay");File.AppendAllText(root+"/PlayValidation.txt","PASS clock noon rollover; both hands configured; game time and minute hand advanced during real Update\n");ScreenCapture.CaptureScreenshot(Path.GetFullPath(root+"/ClockRunningPlay.png"));File.WriteAllText(root+"/PlayValidation.status","PASS: all five interactions opened/closed; clock advanced and rolled over correctly");Stop();
 }catch(Exception e){File.WriteAllText(root+"/PlayValidation.status","FAIL "+e);Stop();}}
 static void State(PlayModeStateChange s){if(s==PlayModeStateChange.ExitingPlayMode)Stop();}
 public static object Stop(){running=false;EditorApplication.update-=Tick;EditorApplication.playModeStateChanged-=State;if(camera)camera.transform.SetPositionAndRotation(oldPosition,oldRotation);if(movement)movement.enabled=moving;Application.runInBackground=background;return "Validation stopped; camera/control settings restored";}
}
