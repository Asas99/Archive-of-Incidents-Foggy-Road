using System;using System.IO;using System.Linq;using System.Collections.Generic;
using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;
public static class InstallStationRoofSunOcclusion
{
 public static object Main()
 {
  if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new Exception("Edit Mode required");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.isDirty)throw new Exception("Existing unsaved scene edits; installation stopped");
  var shader=AssetDatabase.LoadAssetAtPath<Shader>("Assets/SceneOptimization/Shaders/StationRoofProtectedLit.shader");
  if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Protected Lit shader unavailable");
  var roof=GameObject.Find("benzinlik");if(!roof)throw new Exception("Station missing");
  var ceilings=new[]{"Cube (1)","Cube (2)","Cube (3)","Cube (4)","Cube (5)"}.Select(n=>roof.transform.Find(n)?.GetComponent<MeshFilter>()).ToArray();
  if(ceilings.Any(c=>!c||!c.sharedMesh||c.sharedMesh.vertexCount!=24))throw new Exception("Expected five solid unit-cube ceiling meshes");
  var bounds=new Bounds(new Vector3(463,4,904),new Vector3(52,10,44));
  var sourceMaterials=UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)
   .Where(r=>r.gameObject.scene==scene&&(r is MeshRenderer||r is SkinnedMeshRenderer)&&r.bounds.Intersects(bounds))
   .SelectMany(r=>r.sharedMaterials).Where(m=>m&&m.shader&&m.shader.name=="Universal Render Pipeline/Lit").Distinct().ToArray();
  const string backup="Recovery/StationRoofSunOcclusion_20261206";Directory.CreateDirectory(backup);
  if(!File.Exists(backup+"/OriginalScene.unity"))File.Copy(scene.path,backup+"/OriginalScene.unity");
  const string directory="Assets/SceneOptimization/StationRoof/Materials";Directory.CreateDirectory(directory);AssetDatabase.Refresh();
  var pairs=new List<StationRoofSunOcclusion.MaterialPair>();
  foreach(var source in sourceMaterials){string originalPath=AssetDatabase.GetAssetPath(source);string guid=AssetDatabase.AssetPathToGUID(originalPath);if(string.IsNullOrEmpty(guid))throw new Exception("Non-asset receiver material "+source.name);
   string path=directory+"/"+guid+".mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);if(!copy){copy=new Material(source){name=source.name+" (roof protected)"};copy.shader=shader;AssetDatabase.CreateAsset(copy,path);}pairs.Add(new StationRoofSunOcclusion.MaterialPair{original=source,protectedMaterial=copy});}
  var host=GameObject.Find("Station Roof Sun Occlusion");if(!host)host=new GameObject("Station Roof Sun Occlusion");
  var component=host.GetComponent<StationRoofSunOcclusion>();if(!component)component=host.AddComponent<StationRoofSunOcclusion>();component.enabled=false;
  component.solidCeilings=ceilings;component.sun=GameObject.Find("Directional Light").GetComponent<Light>();component.receiverBounds=bounds;component.materials=pairs.ToArray();component.enabled=true;
  EditorUtility.SetDirty(component);EditorSceneManager.MarkSceneDirty(scene);AssetDatabase.SaveAssets();if(!EditorSceneManager.SaveScene(scene))throw new Exception("Scene save failed");
  File.WriteAllText(backup+"/Installation.txt","Scene="+scene.path+"\nCeiling blockers=5 existing solid cubes; source meshes/transforms unchanged\nProtected material variants="+pairs.Count+"\nOriginal material assets unchanged\nGlobal URP shadow distance unchanged\nDisable Station Roof Sun Occlusion to restore original receiver materials\n");
  return "INSTALLED AND SAVED: "+pairs.Count+" protected material variants; five existing ceiling blockers; original scene backed up; world shadow distance unchanged";
 }
}
