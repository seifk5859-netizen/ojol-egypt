// Phase 33: distant skyline silhouette ring for open areas (corniche,
// canal, city edge) so the horizon is hazy rooftops/minarets/dunes
// instead of a hard ground-plane edge against solid sky. Unlit vertex
// colours (two haze tones baked per box), scene fog does the blending,
// _Tint is driven by DayCycle (warm day / apricot dusk / dark night).
Shader "Ojol/Horizon" {
 Properties { _Tint ("Tint", Color) = (1,1,1,1) }
 SubShader {
  Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" }
  Fog { Mode Global }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   float4 _Tint;
   struct appdata { float4 vertex : POSITION; float4 color : COLOR; };
   struct v2f { float4 pos : SV_POSITION; float4 col : COLOR; UNITY_FOG_COORDS(0) };
   v2f vert(appdata v) {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex);
    o.col = v.color * _Tint;
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
   }
   fixed4 frag(v2f i) : SV_Target {
    fixed4 c = i.col;
    UNITY_APPLY_FOG(i.fogCoord, c);
    return c;
   }
   ENDCG
  }
 }
 Fallback Off
}
