// 从封面低分辨率 Mip 取样，保持原图比例并对歌词区域压暗。
Shader "SleepSanctuary/GPU/MusicAmbientBackdrop"
{
    Properties
    {
        _MainTex ("解码封面纹理", 2D) = "black" {}
        _HasCover ("封面淡入权重", Range(0, 1)) = 0
        _BaseTint ("暗炭底色", Color) = (0.065, 0.068, 0.085, 1)
        _WarmGlow ("暖琥珀点缀色", Color) = (0.92, 0.64, 0.36, 1)
        _BlurRadius ("封面柔焦半径", Range(0.05, 0.35)) = 0.24
        _MipLevel ("背景采样 Mip 层级", Range(3.0, 7.0)) = 5.0
        _StageAspect ("画布宽高比", Float) = 1.777778
        _DimFactor ("护眼压暗系数", Range(0.1, 0.7)) = 0.36
        _CurveAngle ("曲面屏总弧度 (rad)", Range(-1.58, 1.58)) = 0.0
        _StageWidth ("舞台画布宽度 (px)", Float) = 1920.0
        _MeshRect ("细分网格映射 (cx,cy,w,h)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue"="Transparent-2" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float _HasCover;
            float4 _BaseTint;
            float4 _WarmGlow;
            float _BlurRadius;
            float _MipLevel;
            float _DimFactor;
            float _CurveAngle;
            float _StageWidth;
            float _StageAspect;
            float4 _MeshRect;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.vertex.xyz;
                if (_MeshRect.z > 1.0)
                {
                    p.x = _MeshRect.x + v.vertex.x * _MeshRect.z;
                    p.y = _MeshRect.y + v.vertex.y * _MeshRect.w;
                }
                if (abs(_CurveAngle) > 0.001)
                {
                    float halfW = max(100.0, _StageWidth * 0.5);
                    float halfAng = abs(_CurveAngle) * 0.5;
                    float radius = halfW / max(0.001, halfAng);
                    float sgn = _CurveAngle >= 0.0 ? 1.0 : -1.0;
                    float theta = (p.x / halfW) * halfAng;
                    p.x = radius * sin(theta);
                    p.z -= sgn * radius * (1.0 - cos(theta));
                }
                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.uv = v.uv;
                return o;
            }

            float3 CoverSample(float2 uv)
            {
                return tex2Dlod(_MainTex, float4(saturate(uv), 0.0, _MipLevel)).rgb;
            }

            // 五阶二项式核 [1,4,6,4,1]，双线性过滤合并相邻样本。
            float3 SoftCover(float2 uv)
            {
                float2 crop = min(1.0, float2(_StageAspect, rcp(max(_StageAspect, 0.01))));
                float2 p = 0.5 + (uv - 0.5) * crop * 0.92;
                float2 dx = float2(_BlurRadius * 0.3125, 0);
                float2 dy = dx.yx;
                float3 center = CoverSample(p);
                float3 sides = CoverSample(p - dx) + CoverSample(p + dx)
                             + CoverSample(p - dy) + CoverSample(p + dy);
                float3 corners = CoverSample(p - dx - dy) + CoverSample(p - dx + dy)
                               + CoverSample(p + dx - dy) + CoverSample(p + dx + dy);
                return (center * 36.0 + sides * 30.0 + corners * 25.0) / 256.0;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 p = (uv - float2(0.23, 0.62)) * float2(1.65, 1.15);
                float halo = exp2(-4.0 * dot(p, p));
                float3 idle = _BaseTint.rgb + _WarmGlow.rgb * (0.018 + 0.115 * halo);
                float3 art = SoftCover(uv);
                float luma = dot(art, float3(0.2126, 0.7152, 0.0722));
                art = max(0.0, lerp(luma.xxx, art, 1.24));
                art *= _DimFactor * (1.0 + 0.28 * halo) / (1.0 + 1.45 * luma);
                float3 col = lerp(idle, _BaseTint.rgb + art, saturate(_HasCover));
                float2 edge = (uv - 0.5) * float2(1.12, 1.36);
                col *= 1.0 - 0.42 * smoothstep(0.08, 0.74, dot(edge, edge));
                col *= 1.0 - 0.54 * smoothstep(0.16, 0.51, uv.x);
                col *= 0.74 + 0.26 * smoothstep(0.1, 0.52, uv.y);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }
}
