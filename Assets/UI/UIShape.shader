// UIShape's shader: the shape's distance field, evaluated per pixel, so edges are smooth
// at any size (anti-aliased over one screen pixel). Supports UI masks and RectMask2D like
// the default UI shader.
//   uv0.xy  pixel offset from the shape's center      uv0.zw  half size
//   uv1.x   corner radius   uv1.y  border width        uv1.z   shape (0 Box, 1 Circle, 2 Diamond, 3 Ellipse)
//   uv1.w   softness (edge blur width; 0 = sharp)
//   uv2     fill color (linear rgb, alpha)            uv3     border color
//   color   overall tint (Graphic color x CanvasRenderer color)
//   tangent corner radii (top left, top right, bottom right, bottom left; all uv1.x unless per corner)
Shader "UI/UIShape"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float4 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
                float4 uv2 : TEXCOORD2;
                float4 uv3 : TEXCOORD3;
                float4 tangent : TANGENT;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float4 shape : TEXCOORD0;
                float4 info : TEXCOORD1;
                float4 fill : TEXCOORD2;
                float4 border : TEXCOORD3;
                float4 world : TEXCOORD4;
                float4 radii : TEXCOORD5;
            };

            float4 _ClipRect;

            v2f vert (appdata v)
            {
                v2f o;
                o.world = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.shape = v.uv0;
                o.info = v.uv1;
                o.fill = v.uv2;
                o.border = v.uv3;
                o.radii = v.tangent;
                return o;
            }

            // Signed distance to a rounded box (negative inside).
            float BoxDist(float2 p, float2 b, float r)
            {
                r = min(r, min(b.x, b.y));
                float2 q = abs(p) - b + r;
                return length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 p = i.shape.xy;
                float2 b = i.shape.zw;
                // The radius of the corner this pixel is nearest (y is up).
                float4 rr = i.radii;
                float r = p.x > 0 ? (p.y > 0 ? rr.y : rr.z) : (p.y > 0 ? rr.x : rr.w);
                float bw = i.info.y;
                float kind = i.info.z;

                float d;
                if (kind < 0.5) d = BoxDist(p, b, r);
                else if (kind < 1.5) d = length(p) - min(b.x, b.y);
                else if (kind < 2.5)
                {
                    // A square turned 45 degrees, corners touching the rect's edges.
                    float2 q = float2(p.x + p.y, p.y - p.x) * 0.70710678;
                    float s = min(b.x, b.y) * 0.70710678;
                    d = BoxDist(q, float2(s, s), r);
                }
                else
                {
                    // An ellipse filling the rect (a close distance estimate, good for its edge).
                    float k0 = length(p / b);
                    float k1 = length(p / (b * b));
                    d = k0 * (k0 - 1.0) / max(k1, 1e-5);
                }

                float aa = max(fwidth(d), 1e-4);
                float soft = i.info.w;
                float outer = saturate(0.5 - d / aa);          // inside the shape
                float inner = saturate(0.5 - (d + bw) / aa);   // inside the border's inner edge
                float ring = bw > 0 ? outer - inner : 0;
                float core = bw > 0 ? inner : outer;
                // A soft shape (shadow, glow): like CSS box-shadow blur B (a Gaussian of sigma B/2),
                // the edge fades from B inside to B outside, half strength on the edge itself.
                if (soft > aa) { core = 1 - smoothstep(-soft, soft, d); ring = 0; }

                // Premultiplied: border over fill in the ring, fill alone inside.
                float3 F = i.fill.rgb * i.fill.a;
                float3 B = i.border.rgb * i.border.a;
                float3 rgb = core * F + ring * (B + F * (1 - i.border.a));
                float a = core * i.fill.a + ring * (i.border.a + i.fill.a * (1 - i.border.a));
                float4 col = float4(rgb, a) * i.color.a;
                col.rgb *= i.color.rgb;

                #ifdef UNITY_UI_CLIP_RECT
                col *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
