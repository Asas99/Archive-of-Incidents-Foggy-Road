using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class ValidateStationMirror
{
    const string Root = "Recovery/StationMirror_20261206/";
    static StationConvexMirror mirror;
    static Camera camera;
    static GameObject marker;
    static Material markerMaterial;
    static int stage, captures;
    static double deadline;
    static bool background;
    static Vector3 oldPosition;
    static Quaternion oldRotation;
    static MonoBehaviour movement;
    static bool movementEnabled;
    public static object Main()
    {
        if (!Application.isPlaying) throw new Exception("Play Mode required");
        mirror = UnityEngine.Object.FindFirstObjectByType<StationConvexMirror>();
        camera = mirror.viewer;
        if (!camera || camera.name != "Camera") throw new Exception("Gameplay camera missing");
        oldPosition = camera.transform.position; oldRotation = camera.transform.rotation;
        movement = camera.GetComponentsInParent<MonoBehaviour>().FirstOrDefault(x => x.GetType().Name == "KarakterHareket");
        if (movement) { movementEnabled = movement.enabled; movement.enabled = false; }
        background = Application.runInBackground; Application.runInBackground = true;
        Aim(new Vector3(456,5.7f,901), mirror.transform.position);
        marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        marker.name = "Temporary mirror validation marker";
        marker.transform.position = new Vector3(451,4.2f,907);
        marker.transform.localScale = Vector3.one * 2;
        markerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        markerMaterial.SetColor("_BaseColor", new Color(0,2,0,1));
        marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        File.WriteAllText(Root+"Validation.txt", "Gameplay camera assigned; temporary green marker created.\n");
        stage = 0; deadline = EditorApplication.timeSinceStartup + 3;
        EditorApplication.update += Tick;
        return "Started dynamic-reflection, view and distance checks";
    }
    static void Aim(Vector3 position, Vector3 target) =>
        camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target-position));
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < deadline) return;
        try
        {
            if (!Application.isPlaying) throw new Exception("Play Mode interrupted");
            if (stage == 0)
            {
                if (mirror.CompletedCaptures < 1) throw new Exception("No live capture");
                int green = CountGreen();
                if (green < 30) throw new Exception("Dynamic marker absent: green pixels="+green);
                File.AppendAllText(Root+"Validation.txt","PASS moving scene object entered live cubemap; green pixels="+green+"\n");
                marker.SetActive(false);
                deadline = EditorApplication.timeSinceStartup + 2; stage++; return;
            }
            if (stage == 1)
            {
                int green = CountGreen();
                if (green >= 30) throw new Exception("Removed marker remained in live reflection: "+green);
                File.AppendAllText(Root+"Validation.txt","PASS removed object disappeared from live cubemap; green pixels="+green+"\n");
                camera.transform.rotation = Quaternion.LookRotation(camera.transform.position-mirror.transform.position);
                deadline = EditorApplication.timeSinceStartup + 1.5; stage++; return;
            }
            if (stage == 2)
            {
                captures = mirror.CompletedCaptures;
                deadline = EditorApplication.timeSinceStartup + 1.5; stage++; return;
            }
            if (stage == 3)
            {
                if (mirror.CompletedCaptures != captures || mirror.CapturePending) throw new Exception("Capture continued out of view");
                File.AppendAllText(Root+"Validation.txt","PASS out-of-view captures stopped\n");
                Aim(new Vector3(430,5,930), mirror.transform.position);
                deadline = EditorApplication.timeSinceStartup + 1.5; stage++; return;
            }
            if (stage == 4)
            {
                if (mirror.CompletedCaptures != captures || mirror.CapturePending) throw new Exception("Capture continued outside range");
                File.AppendAllText(Root+"Validation.txt","PASS outside 22m range captures stopped\n");
                Aim(new Vector3(456,5.7f,901),mirror.transform.position);
                deadline = EditorApplication.timeSinceStartup + 2; stage++; return;
            }
            if (mirror.CompletedCaptures <= captures) throw new Exception("Capture did not resume");
            File.AppendAllText(Root+"Validation.txt","PASS approaching mirror resumed live captures\n");
            File.WriteAllText(Root+"Validation.status","PASS: dynamic additions/removals reflected; view/distance gating and resume verified");
            Stop();
        }
        catch (Exception e) { File.WriteAllText(Root+"Validation.status","FAIL "+e); Stop(); }
    }
    static int CountGreen()
    {
        var block = new MaterialPropertyBlock(); mirror.mirrorSurface.GetPropertyBlock(block);
        var rt = block.GetTexture("_MirrorCube") as RenderTexture;
        if (!rt) throw new Exception("Mirror is not sampling its live cubemap");
        var old = RenderTexture.active;
        var pixels = new Texture2D(rt.width,rt.height,TextureFormat.RGBAFloat,false,true);
        int green=0;
        try
        {
            for(int face=0;face<6;face++)
            {
                Graphics.SetRenderTarget(rt,0,(CubemapFace)face);
                pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0); pixels.Apply();
                green += pixels.GetPixels().Count(c=>c.g>.7f && c.g>c.r*3 && c.g>c.b*3);
            }
        }
        finally { RenderTexture.active=old; UnityEngine.Object.Destroy(pixels); }
        return green;
    }
    public static object Stop()
    {
        EditorApplication.update -= Tick;
        if (camera) camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
        if (movement) movement.enabled=movementEnabled;
        Application.runInBackground=background;
        if(marker)UnityEngine.Object.Destroy(marker);
        if(markerMaterial)UnityEngine.Object.Destroy(markerMaterial);
        return "Stopped; temporary marker and camera overrides removed";
    }
}
