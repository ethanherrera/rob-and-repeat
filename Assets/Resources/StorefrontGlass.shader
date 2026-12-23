Shader "RobAndRepeat/StorefrontGlass"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 localEye : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(world);
                o.localEye = mul(transpose((float3x3)GetObjectToWorldMatrix()), GetWorldSpaceViewDir(world));
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // A cool sky gradient and paired glints move slightly with the viewer.
                float3 eye = normalize(i.localEye);
                float grazing = 1 - abs(eye.z);
                float x = frac(i.uv.x * 1.4 - i.uv.y * .29 + eye.x * .10 + .20);
                float w = max(.002, fwidth(i.uv.x) * 1.4);
                float glint = 1 - smoothstep(.042-w,.042+w,abs(x-.44));
                glint += 1 - smoothstep(.009-w,.009+w,abs(x-.515));
                float3 tint = lerp(float3(.045,.22,.27),float3(.32,.65,.72),i.uv.y);
                return half4(lerp(tint,float3(.77,.96,1),glint*.72),
                    .22 + .16*grazing*grazing + .14*glint);
            }
            ENDHLSL
        }
    }
}
