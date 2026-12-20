// Phase 59 performance: flat matte materials are baked into vertex
// colours and merged into one mesh per chunk/actor (StaticCombiner /
// CityGenerator.CombineChunk), so hundreds of per-colour draw calls
// collapse into one. This shader is the shared material for those
// merges: Standard lighting at the matte finish the source materials
// already used (smoothness 0.16, no metal), albedo from vertex colour.
// Textured / glossy / emissive materials are never baked, they keep
// their own merged-per-material renderer exactly as before.
Shader "Ojol/VertexLit" {
 Properties { _Smoothness ("Smoothness", Range(0,1)) = 0.16 }
 SubShader {
  Tags { "RenderType" = "Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  struct Input { float4 color : COLOR; };
  half _Smoothness;
  void surf (Input IN, inout SurfaceOutputStandard o) {
   o.Albedo = IN.color.rgb;
   o.Smoothness = _Smoothness;
   o.Metallic = 0;
   o.Alpha = 1;
  }
  ENDCG
 }
 FallBack "Standard"
}
