// Draws every lamp in the level as a disc that grows when it is out of focus, as a fast lens does.
// Each quad carries the lamp's centre in all four corners; the vertex shader spreads them out.
Shader "Dunes/BokehLights"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _LensFocus, _LensBlur;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 corner : TEXCOORD0;
                float2 lamp : TEXCOORD1;   // x = radius in metres, y = flashes per second
                float4 colour : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 corner : TEXCOORD0;
                float blurred : TEXCOORD1;
                float3 colour : TEXCOORD2;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 clipPos = UnityObjectToClipPos(v.vertex);
                float away = clipPos.w;
                o.corner = v.corner;
                o.blurred = 0;
                o.colour = 0;
                o.pos = float4(2, 2, 2, 1);
                if (away < 0.2) return o;

                // The lamp is hidden or shown as a whole, so that nothing slices through its disc.
                float4 screen = ComputeScreenPos(clipPos);
                float2 uv = screen.xy / screen.w;
                float seen = 0;
                for (int i = 0; i < 4; i++)
                {
                    float2 offset = float2(i % 2 == 0 ? -1 : 1, i < 2 ? -1 : 1) * 0.0015;
                    float depth = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv + offset, 0, 0)));
                    seen += depth > away - 0.6 ? 0.25 : 0;
                }

                // Radii are in units of half the screen height.
                float blur = 2 * _LensBlur * abs(away - _LensFocus) / away;
                float size = v.lamp.x * abs(UNITY_MATRIX_P._m11) / away;
                float radius = max(sqrt(size * size + blur * blur), 3.0 / _ScreenParams.y);
                o.blurred = saturate(blur / radius);

                float flash = v.lamp.y > 0 ? smoothstep(0.5, 0.7, abs(frac(_Time.y * v.lamp.y) * 2 - 1)) + 0.08 : 1;
                float spread = 1 / (1 + 900 * blur * blur);
                o.colour = v.colour.rgb * v.colour.a * 8 * seen * flash * lerp(0.22, 1, spread);

                clipPos.xy += v.corner * radius * float2(_ScreenParams.y / _ScreenParams.x, 1) * away;
                o.pos = clipPos;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = length(i.corner);
                float edge = max(fwidth(d) * 1.5, 0.06);
                float disc = (1 - smoothstep(1 - edge, 1, d)) * (0.7 + 0.45 * d * d * d);
                float glow = saturate(1 - d);
                glow = glow * glow * glow * 1.6;
                return float4(i.colour * lerp(glow, disc, smoothstep(0.35, 0.8, i.blurred)), 0);
            }
            ENDCG
        }
    }
}
