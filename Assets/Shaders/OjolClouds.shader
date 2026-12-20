// Phase 32: puffy billboard clouds in ONE combined mesh / one draw
// call. The old flattened-sphere mesh sat at y=120-175 spread over
// +-410m, far past the camera far plane (cull+35 = 185-275) and the
// layer-cull distance, so it never rendered. Now each puff is a
// camera-facing quad whose centre/size/alpha ride in uv2/uv3/uv4:
//   uv2 = centre xyz (local, object follows the camera in DayCycle),
//         half-height
//   uv3 = corner xy (-1..1), per-puff alpha, aspect (sign = x-flip)
//   uv4 = atlas u offset (two puff variants in one texture)
// Fog is off (fog would wash them into the horizon colour); instead
// alpha fades with horizontal distance so puffs melt before the far
// plane can clip a quad edge. DayCycle drives _TopColor/_BaseColor
// (white day, apricot golden hour, dark blue night, grey rain) and
// _Drift, wrapped per-puff over _Tile so the layer drifts forever
// without the mesh ever leaving the camera.
Shader "Ojol/Clouds" {
 Properties {
  _MainTex ("Puff atlas", 2D) = "white" {}
  _TopColor ("Top", Color) = (1, 0.98, 0.94, 0.92)
  _BaseColor ("Base", Color) = (0.72, 0.78, 0.88, 1)
  _Drift ("Drift", Float) = 0
  _Tile ("Tile", Float) = 380
 }
 SubShader {
  Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent"
         "IgnoreProjector" = "True" }
  Cull Off ZWrite Off
  Blend SrcAlpha OneMinusSrcAlpha
  Fog { Mode Off }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _TopColor, _BaseColor;
   float _Drift, _Tile;
   struct appdata {
    float4 vertex : POSITION;
    float4 uv2 : TEXCOORD1;
    float4 uv3 : TEXCOORD2;
    float4 uv4 : TEXCOORD3;
   };
   struct v2f {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float4 col : TEXCOORD1; // rgb shaded tint, a = per-puff alpha
    float fade : TEXCOORD2;
   };
   v2f vert(appdata v) {
    v2f o;
    float3 centre = v.uv2.xyz;
    // Wrap drift over the tile; centre.x in [-tile/2, tile/2] and
    // _Drift in [0, tile] (wrapped in DayCycle) keeps fmod positive.
    centre.x = fmod(centre.x + _Drift + _Tile * 0.5, _Tile) - _Tile * 0.5;
    float3 wc = mul(unity_ObjectToWorld, float4(centre, 1.0)).xyz;
    // Cylindrical billboard: puffs stay upright when looking up/down.
    float3 toCam = _WorldSpaceCameraPos - wc;
    float dist = length(toCam.xz);
    float3 fwd = normalize(float3(toCam.x, 0.0, toCam.z)
                             + float3(0.0001, 0.0, 0.0));
    float3 right = float3(-fwd.z, 0.0, fwd.x);
    float halfH = v.uv2.w;
    float halfW = halfH * abs(v.uv3.w);
    float3 wp = wc + right * (v.uv3.x * halfW)
              + float3(0.0, 1.0, 0.0) * (v.uv3.y * halfH);
    o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1.0));
    float u = v.uv3.x * sign(v.uv3.w) * 0.5 + 0.5;
    o.uv = float2(v.uv4.x + u * 0.5, v.uv3.y * 0.5 + 0.5);
    // Vertical shading: sunlit top, blue-grey base (tints from DayCycle).
    o.col = float4(lerp(_BaseColor.rgb, _TopColor.rgb,
                        smoothstep(0.05, 0.78, o.uv.y)), v.uv3.z);
    o.fade = 1.0 - smoothstep(150.0, 225.0, dist); // p33 puffs seeded to ~170m were faded out entirely
    return o;
   }
   fixed4 frag(v2f i) : SV_Target {
    float4 tex = tex2D(_MainTex, i.uv);
    float a = tex.a * i.col.a * i.fade * _TopColor.a;
    clip(a - 0.004);
    // p35: atlas R = internal density; cores bright, edges shaded
    return fixed4(i.col.rgb * (0.55 + 0.58 * tex.r), a); // p198 shaded base, bright core
   }
   ENDCG
  }
 }
 Fallback Off
}
