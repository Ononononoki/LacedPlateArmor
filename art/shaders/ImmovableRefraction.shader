Shader "SamuraiArmorPrototype/ImmovableRefraction"
{
    Properties
    {
        _Tint ("Shield tint", Color) = (0.48, 0.65, 0.73, 0.14)
        _Visibility ("Visibility", Range(0, 1)) = 1
        _Refraction ("Screen displacement", Range(0, 0.08)) = 0.034
    }
    SubShader
    {
        Tags { "Queue"="Transparent+25" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_SamuraiShieldScene" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _SamuraiShieldScene;
            float4 _Tint;
            float _Visibility;
            float _Refraction;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 grab : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 surface : TEXCOORD2;
                float opacity : TEXCOORD3;
            };

            v2f vert(appdata input)
            {
                v2f output;
                output.pos = UnityObjectToClipPos(input.vertex);
                output.grab = ComputeGrabScreenPos(output.pos);
                output.normal = mul((float3x3)UNITY_MATRIX_IT_MV, input.normal);
                output.surface = input.vertex.xyz;
                output.opacity = input.color.a;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float fade = saturate(input.opacity * _Visibility);
                float3 normal = normalize(input.normal);
                float2 uv = input.grab.xy / input.grab.w;
                float2 ripple = sin(float2(input.surface.y * 12.0 + input.surface.z * 7.0,
                                            input.surface.x * 13.0 - input.surface.z * 8.0) + _Time.y * float2(1.7, -1.3));
                float2 displacement = (normal.xy * 0.82 + ripple * 0.18) * _Refraction * fade;
                half3 scene = tex2D(_SamuraiShieldScene, saturate(uv + displacement)).rgb;
                half rim = 1.0 - abs(normal.z);
                half tint = _Tint.a * (0.2 + 0.8 * rim * rim) * fade;
                return fixed4(lerp(scene, _Tint.rgb, tint), fade);
            }
            ENDCG
        }
    }
    Fallback Off
}
