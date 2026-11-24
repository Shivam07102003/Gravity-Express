Shader "Gravity Express/Space Background"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float hash(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float band = exp(-pow((direction.y + 0.3 * direction.x) * 4.0, 2.0));
                float clouds = 0.5 + 0.5 * sin(direction.x * 12.0 + sin(direction.z * 9.0));
                float3 color = float3(0.003, 0.005, 0.018);
                color += band * clouds * float3(0.022, 0.012, 0.055);

                // A three-dimensional grid keeps the star field continuous across the skybox faces.
                float3 grid = direction * 180.0;
                float3 cell = floor(grid);
                float seed = hash(cell);
                float distanceToStar = length(frac(grid) - 0.5);
                float star = (1.0 - smoothstep(0.16, 0.34, distanceToStar)) * step(0.975, seed);
                float3 tint = lerp(float3(0.62, 0.78, 1.0), float3(1.0, 0.88, 0.7), hash(cell + 17.0));
                color += star * tint * 1.8;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
