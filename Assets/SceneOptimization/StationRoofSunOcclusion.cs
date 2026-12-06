using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Keeps the station's solid ceiling blocking directional sunlight outside URP's
/// camera-relative shadow atlas. Uses the actual ceiling cube transforms; never
/// expands the world's shadow distance or adds a camera/shadow-map render.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class StationRoofSunOcclusion : MonoBehaviour
{
    [Serializable] public struct MaterialPair { public Material original, protectedMaterial; }
    public MeshFilter[] solidCeilings = Array.Empty<MeshFilter>();
    public MaterialPair[] materials = Array.Empty<MaterialPair>();
    public Light sun;
    public Bounds receiverBounds = new Bounds(new Vector3(463, 4, 904), new Vector3(52, 10, 44));

    const int MaxCeilings = 8;
    static readonly int CountId = Shader.PropertyToID("_StationRoofCount");
    static readonly int MatricesId = Shader.PropertyToID("_StationRoofWorldToUnitBox");
    static readonly int MinId = Shader.PropertyToID("_StationRoofReceiverMin");
    static readonly int MaxId = Shader.PropertyToID("_StationRoofReceiverMax");
    static readonly int SunId = Shader.PropertyToID("_StationRoofSunDirectionStrength");
    readonly Matrix4x4[] matrices = new Matrix4x4[MaxCeilings];
    readonly Dictionary<Material, Material> replacements = new Dictionary<Material, Material>();
    readonly List<Renderer> changed = new List<Renderer>();

    void OnEnable()
    {
        RefreshReceivers();
        SceneManager.sceneLoaded += SceneLoaded;
        Publish();
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode) { RefreshReceivers(); }

    /// <summary>Call after spawning new station renderers that use original materials.</summary>
    [ContextMenu("Refresh sunlight receivers")]
    public void RefreshReceivers()
    {
        replacements.Clear();
        foreach (var pair in materials)
            if (pair.original && pair.protectedMaterial) replacements[pair.original] = pair.protectedMaterial;
        foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (renderer.gameObject.scene != gameObject.scene ||
                (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))) continue;
            RegisterReceiver(renderer);
        }
    }

    public void RegisterReceiver(Renderer renderer)
    {
        if (!renderer) return;
        var slots = renderer.sharedMaterials;
        bool replaced = false, alreadyProtected = false;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] && replacements.TryGetValue(slots[i], out var material))
            { slots[i] = material; replaced = true; }
            else foreach (var pair in materials)
                if (slots[i] && slots[i] == pair.protectedMaterial) { alreadyProtected = true; break; }
        }
        if (replaced) renderer.sharedMaterials = slots;
        if ((replaced || alreadyProtected) && !changed.Contains(renderer)) changed.Add(renderer);
    }

    void LateUpdate() { Publish(); }

    void Publish()
    {
        int count = 0;
        foreach (var ceiling in solidCeilings)
        {
            if (!ceiling || !ceiling.sharedMesh || !ceiling.gameObject.activeInHierarchy || count == MaxCeilings) continue;
            var renderer = ceiling.GetComponent<Renderer>();
            if (renderer && !renderer.enabled) continue;
            var bounds = ceiling.sharedMesh.bounds;
            if (bounds.size.x <= .0001f || bounds.size.y <= .0001f || bounds.size.z <= .0001f) continue;
            // Normalize the source mesh bounds to [-.5,.5], retaining its actual rotation and scale.
            matrices[count++] = Matrix4x4.Scale(new Vector3(1 / bounds.size.x, 1 / bounds.size.y, 1 / bounds.size.z)) *
                                Matrix4x4.Translate(-bounds.center) * ceiling.transform.worldToLocalMatrix;
        }
        Shader.SetGlobalInt(CountId, count);
        Shader.SetGlobalMatrixArray(MatricesId, matrices);
        Shader.SetGlobalVector(MinId, receiverBounds.min);
        Shader.SetGlobalVector(MaxId, receiverBounds.max);
        var direction = sun ? -sun.transform.forward : Vector3.up;
        float strength = sun && sun.isActiveAndEnabled && sun.type == LightType.Directional &&
                         sun.shadows != LightShadows.None ? sun.shadowStrength : 0;
        Shader.SetGlobalVector(SunId, new Vector4(direction.x, direction.y, direction.z, strength));
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        Shader.SetGlobalInt(CountId, 0);
        foreach (var renderer in changed)
        {
            if (!renderer) continue;
            var slots = renderer.sharedMaterials;
            bool restored = false;
            for (int i = 0; i < slots.Length; i++)
                foreach (var pair in materials)
                    if (slots[i] && slots[i] == pair.protectedMaterial)
                    { slots[i] = pair.original; restored = true; break; }
            // Respect unrelated material changes made after the component was enabled.
            if (restored) renderer.sharedMaterials = slots;
        }
        changed.Clear();
    }
}
