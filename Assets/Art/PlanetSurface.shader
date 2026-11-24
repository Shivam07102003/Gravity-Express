Shader "Gravity Express/Planet Surface"
{
    Properties
    {
        _LowColor ("Low terrain / ocean", Color) = (0.02,0.07,0.15,1)
        _HighColor ("High terrain / rock", Color) = (0.18,0.3,0.1,1)
        _SurfaceKind ("Surface: Rock 0, Ocean 1, Desert 2, Ice 3", Float) = 0
        _Seed ("Terrain variation", Float) = 0
        _Relief ("Surface relief", Range(0,1)) = 0.35
        _BaseColor ("Shadow color", Color) = (1,1,1,1)
        _BaseMap ("Shadow texture", 2D) = "white" {}
        _Cutoff ("Cutoff", Float) = 0.5
        _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Terrain"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _LowColor, _HighColor;
                float _SurfaceKind, _Seed, _Relief;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.positionOS = input.positionOS.xyz;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            float hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }
            float valueNoise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i), hash(i+float3(1,0,0)), f.x),
                                 lerp(hash(i+float3(0,1,0)), hash(i+float3(1,1,0)), f.x), f.y),
                            lerp(lerp(hash(i+float3(0,0,1)), hash(i+float3(1,0,1)), f.x),
                                 lerp(hash(i+float3(0,1,1)), hash(i+1.0), f.x), f.y), f.z);
            }
            float terrain(float3 p)
            {
                return valueNoise(p)*0.53 + valueNoise(p*2.03)*0.27 + valueNoise(p*4.11)*0.13 + valueNoise(p*8.21)*0.07;
            }
            half4 frag(Varyings input) : SV_Target
            {
                // Object-space noise wraps continuously around spheres without texture seams.
                float3 sphere = normalize(input.positionOS);
                float3 p = sphere * 5.5 + _Seed;
                float elevation = terrain(p);
                float grain = valueNoise(p * 40.0);
                float detail = terrain(p * 8.0);
                float3 albedo = lerp(_LowColor.rgb, _HighColor.rgb, smoothstep(0.25,0.75,elevation));
                float ocean = 0.0;
                if (_SurfaceKind > 0.5 && _SurfaceKind < 1.5)
                {
                    float land = smoothstep(0.47,0.5,elevation);
                    ocean = 1.0-land;
                    float3 ground = lerp(float3(0.14,0.23,0.065), _HighColor.rgb, detail);
                    ground = lerp(ground,float3(0.38,0.32,0.2),smoothstep(0.6,0.72,elevation));
                    float beach = smoothstep(0.47,0.48,elevation)*(1.0-smoothstep(0.49,0.51,elevation));
                    ground = lerp(ground,float3(0.52,0.43,0.27),beach);
                    albedo = lerp(lerp(_LowColor.rgb,float3(0.025,0.2,0.24),smoothstep(0.36,0.48,elevation)),ground,land);
                    float ice = smoothstep(0.84,0.97,abs(sphere.y)+(elevation-0.5)*0.2);
                    albedo = lerp(albedo,float3(0.78,0.85,0.87),ice);
                }
                if (_SurfaceKind > 2.5)
                {
                    float fissures = 1.0-smoothstep(0.018,0.045,abs(detail-0.5));
                    albedo *= 1.0-fissures*0.45;
                    albedo = lerp(albedo,float3(0.84,0.9,0.93),smoothstep(0.55,0.7,elevation));
                }
                albedo *= lerp(0.78,1.15,grain);
                float height = (detail*0.75+grain*0.08+elevation*0.17)*_Relief*(1.0-ocean*0.94);
                float3 normal = normalize(input.normalWS);
                // Derivative bump mapping adds relief without changing the walkable sphere.
                float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS);
                float3 r1 = cross(dy,normal), r2 = cross(normal,dx);
                float determinant = dot(dx,r1);
                float3 gradient = sign(determinant)*(ddx(height)*r1+ddy(height)*r2);
                normal = normalize(abs(determinant)*normal-gradient + normal*0.000001);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(input.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                Light light = GetMainLight(shadowCoord);
                float diffuse = saturate(dot(normal,light.direction));
                float3 color = albedo*(max(SampleSH(normal),float3(0.025,0.03,0.045)) + light.color*diffuse*light.shadowAttenuation*light.distanceAttenuation);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 halfDirection = SafeNormalize(light.direction+view);
                float shine = pow(saturate(dot(normal,halfDirection)),lerp(18.0,100.0,ocean));
                color += light.color*shine*lerp(0.025,0.55,ocean)*diffuse*light.shadowAttenuation;
                return half4(color,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
