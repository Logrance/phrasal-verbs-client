// A dark sky with a faint city glow on the horizon and a few stars.
Shader "Dunes/NightSky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float up = saturate(dir.y);
                float3 top = float3(0.004, 0.010, 0.018), low = float3(0.020, 0.040, 0.042), glow = float3(0.085, 0.070, 0.042);
                float3 colour = lerp(low, top, saturate(up * 2.2));
                // Brightest to the south and west, where the city lights are.
                float towards = 0.55 + 0.45 * saturate(dot(normalize(dir.xz + 0.0001), normalize(float2(-0.5, -0.9))));
                colour += glow * exp(-up * 13) * towards;

                float3 cell = floor(dir * 170);
                float star = frac(sin(dot(cell, float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float3 within = frac(dir * 170) - 0.5;
                colour += step(0.9975, star) * saturate(1 - 5 * dot(within, within)) * 0.16 * smoothstep(0.12, 0.5, up);
                return float4(colour, 1);
            }
            ENDCG
        }
    }
}
