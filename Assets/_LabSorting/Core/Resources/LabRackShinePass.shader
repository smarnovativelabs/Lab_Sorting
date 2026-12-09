Shader "Hidden/LabSorting/RackCompletionShine"
{
    Properties { _ShinePhase ("Sweep phase", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off ZTest LEqual Offset -1,-1
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _ShineBounds;
            UNITY_INSTANCING_BUFFER_START(Shine)
                UNITY_DEFINE_INSTANCED_PROP(float, _ShinePhase)
            UNITY_INSTANCING_BUFFER_END(Shine)

            struct Input { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output { float4 pos : SV_POSITION; half distanceToBand : TEXCOORD0; };
            Output vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float phase = UNITY_ACCESS_INSTANCED_PROP(Shine, _ShinePhase);
                o.distanceToBand = dot(v.vertex, _ShineBounds) - lerp(-.25, 1.25, phase);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half band = saturate(1 - abs(i.distanceToBand) * 4);
                return fixed4(1, .78 + .20*band, .28 + .56*band, band);
            }
            ENDCG
        }
    }
}
