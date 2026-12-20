// Phase 32: single-pass filmic grade for the built-in RP (gamma colour
// space, LDR). The ungraded frame was flat/pastel: this adds exposure +
// soft highlight shoulder, an S-curve, saturation+vibrance, warm-
// highlights / teal-shadows split tone, white-balance warmth, vignette,
// optional sharpen/grain (keyword-gated by quality tier in PostGrade)
// and a 1/255 dither so the sky gradient does not band. One fullscreen
// pass, no depth/normals, cheap enough for mid Android at 0.85 res.
Shader "Hidden/Ojol/Grade" {
 Properties { _MainTex ("", 2D) = "white" {} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma shader_feature_local _SHARPEN_ON
   #pragma shader_feature_local _GRAIN_ON
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_TexelSize;
   float _Exposure, _Contrast, _Saturation, _Vibrance, _Warmth;
   float _Split, _Vignette, _Sharpen, _Grain, _GrainSeed;
   float _Glow, _Clarity;
   float3 _ShadowTint, _HighlightTint;
   struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
   v2f vert(appdata_base v) {
    v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord;
    return o;
   }
   float hash12(float2 p) {
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
   }
   fixed4 frag(v2f i) : SV_Target {
    float3 c = tex2D(_MainTex, i.uv).rgb;
    #ifdef _SHARPEN_ON
     float2 t = _MainTex_TexelSize.xy;
     float3 blur = (tex2D(_MainTex, i.uv + float2(t.x, 0)).rgb
                  + tex2D(_MainTex, i.uv - float2(t.x, 0)).rgb
                  + tex2D(_MainTex, i.uv + float2(0, t.y)).rgb
                  + tex2D(_MainTex, i.uv - float2(0, t.y)).rgb) * 0.25;
     c += (c - blur) * _Sharpen;
     // p194 clarity: wider-radius local contrast on midtones only
     float2 t2 = t * 3.0;
     float3 blur2 = (tex2D(_MainTex, i.uv + float2(t2.x, 0)).rgb
                  + tex2D(_MainTex, i.uv - float2(t2.x, 0)).rgb
                  + tex2D(_MainTex, i.uv + float2(0, t2.y)).rgb
                  + tex2D(_MainTex, i.uv - float2(0, t2.y)).rgb) * 0.25;
     float lum0 = dot(c, float3(0.299, 0.587, 0.114));
     c += (c - blur2) * _Clarity * (1.0 - abs(lum0 - 0.5) * 1.6);
     // p194 cheap highlight glow (sunlit paint, lamps, water glitter)
     float3 glow = max(blur2 - 0.72, 0.0);
     c += glow * glow * _Glow * 2.2;
    #endif
    // Exposure, then a filmic soft shoulder so sun/sky/headlight
    // highlights roll off instead of clipping to flat white.
    c *= _Exposure;
    c = c / (1.0 + max(c - 0.98, 0.0) * 0.7);
    // S-curve: deeper shadows, brighter highlights, mids stay put.
    float3 x = saturate(c);
    c = x + _Contrast * 4.0 * x * (1.0 - x) * (x - 0.5);
    // Saturation + vibrance (vibrance pushes dull colours hardest,
    // which is exactly the pastel-facade problem; already-saturated
    // paint/signs move less and do not blow out).
    float luma = dot(c, float3(0.299, 0.587, 0.114));
    float sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
    float f = _Saturation + _Vibrance * (1.0 - sat) * 0.5;
    c = luma + (c - luma) * f;
    // Split tone: teal shadows, warm highlights (Egyptian noon ->
    // apricot at golden hour, driven from PostGrade via _Warmth/_Split).
    float sh = (1.0 - luma) * (1.0 - luma);
    float hi = luma * luma;
    c += (_ShadowTint * sh + _HighlightTint * hi) * _Split;
    c.r *= 1.0 + _Warmth;
    c.b *= 1.0 - _Warmth;
    // Vignette, aspect-corrected so it is round on 19.5:9 phones.
    float2 d = i.uv - 0.5;
    d.x *= _MainTex_TexelSize.z / max(_MainTex_TexelSize.w, 1.0);
    c *= 1.0 - _Vignette * smoothstep(0.45, 1.05, length(d));
    #ifdef _GRAIN_ON
     c += (hash12(i.uv * _MainTex_TexelSize.zw + _GrainSeed) - 0.5) * _Grain;
    #endif
    // Dither: breaks sky/fog gradient banding on 8-bit panels.
    c += (hash12(i.uv * _MainTex_TexelSize.zw * 0.5) - 0.5) * (1.0 / 255.0);
    return fixed4(saturate(c), 1.0);
   }
   ENDCG
  }
 }
 Fallback Off
}
