using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Local cubemap for the shop's convex security mirror. Never influences room materials.</summary>
[DisallowMultipleComponent]
public sealed class StationConvexMirror : MonoBehaviour
{
    public Renderer mirrorSurface;
    public Cubemap bakedReflection;
    public Vector4 bakedHDRDecode = new Vector4(1, 1, 0, 0);
    public Camera viewer;
    public Vector3 capturePosition;
    public LayerMask captureLayers = ~(1 << 31);
    [Range(64, 512)] public int resolution = 256;
    [Min(0.15f)] public float refreshInterval = 0.35f;
    [Min(1)] public float liveDistance = 22;
    [Min(1)] public float captureDistance = 32;

    public int CompletedCaptures { get; private set; }
    public bool CapturePending => renderId >= 0;
    ReflectionProbe probe;
    MaterialPropertyBlock properties;
    readonly Plane[] planes = new Plane[6];
    int renderId = -1;
    double nextCapture;
    static readonly int Reflection = Shader.PropertyToID("_MirrorCube");
    static readonly int Decode = Shader.PropertyToID("_MirrorHDR");

    void OnEnable()
    {
        properties = new MaterialPropertyBlock();
        Apply(bakedReflection, bakedHDRDecode);
    }

    void Update()
    {
        if (!mirrorSurface) return;
        if (probe && renderId >= 0 && probe.IsFinishedRendering(renderId))
        {
            Apply(probe.texture, probe.textureHDRDecodeValues);
            renderId = -1;
            CompletedCaptures++;
        }
        if (renderId >= 0 || Time.unscaledTimeAsDouble < nextCapture) return;
        nextCapture = Time.unscaledTimeAsDouble + refreshInterval;
        if (!viewer) viewer = Camera.main;
        if (!viewer || !viewer.isActiveAndEnabled ||
            (viewer.transform.position - mirrorSurface.bounds.center).sqrMagnitude > liveDistance * liveDistance)
            return;
        GeometryUtility.CalculateFrustumPlanes(viewer, planes);
        if (!GeometryUtility.TestPlanesAABB(planes, mirrorSurface.bounds)) return;
        // Do not update from the back of the mirror.
        if (Vector3.Dot(mirrorSurface.transform.up, viewer.transform.position - mirrorSurface.bounds.center) <= 0) return;
        if (!probe) CreateProbe();
        renderId = probe.RenderProbe();
    }

    void CreateProbe()
    {
        var host = new GameObject("Convex mirror live capture");
        host.hideFlags = HideFlags.HideAndDontSave;
        host.transform.position = capturePosition;
        probe = host.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        probe.resolution = resolution;
        probe.hdr = true;
        probe.nearClipPlane = 0.08f;
        probe.farClipPlane = captureDistance;
        probe.cullingMask = captureLayers;
        probe.clearFlags = ReflectionProbeClearFlags.Skybox;
        probe.size = Vector3.one * 0.001f;
        probe.blendDistance = 0;
        probe.intensity = 1;
        probe.shadowDistance = 22;
    }

    void Apply(Texture texture, Vector4 hdr)
    {
        if (!mirrorSurface || !texture) return;
        if (properties == null) properties = new MaterialPropertyBlock();
        mirrorSurface.GetPropertyBlock(properties);
        properties.SetTexture(Reflection, texture);
        properties.SetVector(Decode, hdr);
        mirrorSurface.SetPropertyBlock(properties);
    }

    void OnDisable()
    {
        Apply(bakedReflection, bakedHDRDecode);
        if (probe)
        {
            if (Application.isPlaying) Destroy(probe.gameObject);
            else DestroyImmediate(probe.gameObject);
        }
        probe = null;
        renderId = -1;
    }
}
