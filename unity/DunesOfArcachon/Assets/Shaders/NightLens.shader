// The camera's look. Pass 0 gathers the out-of-focus blur at half size, pass 1 mixes it with the
// sharp picture and adds haze, and pass 2 is the colour grade.
Shader "Hidden/Dunes/NightLens"
{
    Properties { _MainTex ("", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"
    #pragma target 3.0

    sampler2D _MainTex, _BlurTex;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float _LensFocus, _LensBlur, _LensNear;

    float Eye(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
        #endif
        return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
    }

    // Blur radius as a fraction of the screen height. Walking (near = 0), everything close is sharp
    // and the distance softens slowly; talking (near = 1), the blur sets in on both sides at once.
    float LensBlurAt(float depth)
    {
        float off = depth - _LensFocus;
        off = off < 0 ? -off * _LensNear * 1.5 : off;
        return _LensBlur * saturate((off - 0.35) / (_LensFocus * lerp(4, 0.45, _LensNear)));
    }

    float3 Haze(float3 colour, float depth)
    {
        float amount = depth > _ProjectionParams.z * 0.95 ? 0 : 1 - exp(-max(depth - 40, 0) * 0.0018);
        return lerp(colour, float3(0.055, 0.057, 0.060), amount);
    }
    ENDCG

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float aspect = _ScreenParams.y / _ScreenParams.x;
                float3 total = 0;
                float weights = 0;
                // A different start angle for each pixel turns the pattern of samples into fine grain.
                float angle = 6.2832 * frac(52.9829 * frac(dot(floor(i.uv * _ScreenParams.xy * 0.5), float2(0.06711, 0.00584))));
                for (int k = 0; k < 64; k++)
                {
                    float r = sqrt((k + 0.5) / 64) * _LensBlur;
                    float2 uv = i.uv + float2(cos(angle) * aspect, sin(angle)) * r;
                    float depth = Eye(uv);
                    // A sample only spreads as far as its own blur, so sharp people don't smear.
                    float weight = saturate((LensBlurAt(depth) - r) * 400 + 1) + 0.0001;
                    total += min(Haze(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb, depth), 6) * weight;
                    weights += weight;
                    angle += 2.39996;
                }
                return float4(total / weights, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float depth = Eye(i.uv);
                float3 sharp = Haze(tex2D(_MainTex, i.uv).rgb, depth);
                float pixels = LensBlurAt(depth) * _ScreenParams.y;
                return float4(lerp(sharp, tex2D(_BlurTex, i.uv).rgb, smoothstep(0.7, 2.5, pixels)), 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float _Exposure;
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb * _Exposure;
                c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
                float light = dot(c, float3(0.3, 0.59, 0.11));
                // Cool shadows against warm lamps.
                c = lerp(c * float3(0.90, 0.97, 1.08), c * float3(1.05, 1.0, 0.92), smoothstep(0.02, 0.45, light));
                float2 centre = i.uv - 0.5;
                c *= 1 - 0.75 * dot(centre, centre);
                float grain = frac(sin(dot(i.uv + frac(_Time.y), float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                c += grain * 0.022 * sqrt(light + 0.01);
                return float4(saturate(c), 1);
            }
            ENDCG
        }
    }
}
