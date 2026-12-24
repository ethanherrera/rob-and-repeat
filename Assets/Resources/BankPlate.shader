Shader "Hidden/RobAndRepeat/BankPlate"
{
    Properties { _MainTex ("Plate", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            ZTest Always Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 frag(v2f_img input) : SV_Target
            {
                float4 c=tex2D(_MainTex,input.uv);
                // Account for the extra sRGB encode in the linear IMGUI pass.
                c.rgb=lerp(c.rgb/12.92,pow((c.rgb+0.055)/1.055,2.4),step(0.04045,c.rgb));
                return c;
            }
            ENDCG
        }
    }
}
