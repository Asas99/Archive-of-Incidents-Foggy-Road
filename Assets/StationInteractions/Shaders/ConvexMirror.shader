Shader "FoggyRoad/Station/Convex Mirror"
{
    Properties
    {
        _MirrorCube("Local reflection", Cube) = "" {}
        _MirrorHDR("HDR decode", Vector) = (1,1,0,0)
        _Tint("Silver tint", Color) = (0.94,0.97,1,1)
        _Curvature("Convex curvature", Range(0.1,1.8)) = 1.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ConvexReflection"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/EntityLighting.hlsl"
            TEXTURECUBE(_MirrorCube); SAMPLER(sampler_MirrorCube);
            CBUFFER_START(UnityPerMaterial)
                float4 _MirrorHDR;
                half4 _Tint;
                float _Curvature;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 positionOS : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = v.positionOS.xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // The original inset is a flattened capsule, whose physical normals
                // are almost planar. Reconstruct a smooth convex optical surface.
                float2 tangent = i.positionOS.xz * _Curvature;
                float axial = sqrt(max(0.02, 1 - dot(tangent,tangent)));
                float3 right = normalize(TransformObjectToWorldDir(float3(1,0,0)));
                float3 up = normalize(TransformObjectToWorldDir(float3(0,1,0)));
                float3 forward = normalize(TransformObjectToWorldDir(float3(0,0,1)));
                float3 normalWS = normalize(right*tangent.x + forward*tangent.y + up*axial);
                float3 viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 direction = reflect(-viewWS, normalWS);
                half4 encoded = SAMPLE_TEXTURECUBE_LOD(_MirrorCube, sampler_MirrorCube, direction, 0);
                half3 colour = DecodeHDREnvironment(encoded, _MirrorHDR) * _Tint.rgb;
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
