Shader "Hidden/LabSorting/SlotRim"
{
    Properties
    {
        _Tint ("Rim", Color) = (1,.83,.38,1)
        _Width ("Edge in screen pixels", Float) = 0
        _Center ("Mesh centre", Vector) = (0,0,0,1)
        _Compare ("Stencil test", Float) = 8
        _Op ("Stencil pass", Float) = 2
        _Channels ("Colour channels", Float) = 0
        _WriteMask ("Stencil write mask", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+180" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            ColorMask [_Channels]
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 2 ReadMask 2 WriteMask [_WriteMask] Comp [_Compare] Pass [_Op] }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Center, _Tint;
            float _Width;
            float4 vert(float4 pos : POSITION) : SV_POSITION
            {
                float4 clip = UnityObjectToClipPos(pos);
                float4 centre = UnityObjectToClipPos(_Center.xyz);
                float2 delta = (clip.xy / clip.w - centre.xy / centre.w) * _ScreenParams.xy;
                float2 dir = delta * rsqrt(max(dot(delta, delta), 0.00001));
                clip.xy += dir * (2 * _Width / _ScreenParams.xy) * clip.w;
                return clip;
            }
            fixed4 frag() : SV_Target { return _Tint; }
            ENDCG
        }
    }
}
