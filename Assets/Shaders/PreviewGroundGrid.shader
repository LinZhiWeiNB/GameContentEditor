Shader "GameContentEditor/PreviewGroundGrid"
{
    Properties
    {
        _Dark ("Dark", Color) = (0.075, 0.082, 0.098, 1)
        _Light ("Light", Color) = (0.165, 0.176, 0.204, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Dark;
            float4 _Light;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // 1×1 的格子，边界在整数坐标上。和 SpellPreviewStage.Cell 用的是同一套格子。
            float4 frag(v2f i) : SV_Target
            {
                float2 cell = floor(i.world.xz);
                float odd = step(0.5, frac((cell.x + cell.y) * 0.5));
                return float4(lerp(_Dark.rgb, _Light.rgb, odd), 1);
            }
            ENDHLSL
        }
    }
}
