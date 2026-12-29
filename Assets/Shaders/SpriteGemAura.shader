Shader "Custom/SpriteGemAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0

        [Gamma] _AuraColor ("Aura Outer Color", Color) = (0.533, 0.267, 0.722, 0.9)
        [Gamma] _AuraHighlightColor ("Aura Inner Color", Color) = (0.780, 0.545, 1.0, 1.0)
        _AuraThickness ("Aura Thickness (px)", Range(0, 3)) = 2.0
        _AuraOpacity ("Aura Opacity", Range(0, 1)) = 0.75
        _PulseSpeed ("Pulse Speed", Float) = 2.6
        _PulseMin ("Pulse Min", Range(0, 1)) = 0.55
        _PulseMax ("Pulse Max", Range(0, 1.5)) = 1.0
        _WispStrength ("Pixel Wisp Strength", Range(0, 1)) = 0.65
        _WispSpeed ("Pixel Wisp Speed", Float) = 6.0
        _GemGlowStrength ("Gem Pulse Boost", Range(0, 1)) = 0.25
        _FrameCount ("Horizontal Sheet Frames", Float) = 8.0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="False"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
        CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float4 _MainTex_TexelSize;
            fixed4 _AuraColor;
            fixed4 _AuraHighlightColor;
            float _AuraThickness;
            float _AuraOpacity;
            float _PulseSpeed;
            float _PulseMin;
            float _PulseMax;
            float _WispStrength;
            float _WispSpeed;
            float _GemGlowStrength;
            float _FrameCount;

            float SampleAlphaClamped(float2 uv, float2 offsetPx, float minU, float maxU)
            {
                float2 shifted = uv + offsetPx * _MainTex_TexelSize.xy;
                float inside = (shifted.x >= minU && shifted.x <= maxU && shifted.y >= 0.0 && shifted.y <= 1.0) ? 1.0 : 0.0;
                return SampleSpriteTexture(saturate(shifted)).a * inside;
            }

            // Sin-less Hoskins hash12 for stable precision on mobile GLES3/Vulkan GPUs
            float Hash12(float2 coord)
            {
                float3 p3 = frac(float3(coord.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 texColor = SampleSpriteTexture(IN.texcoord);
                float pulsePhase = fmod(_Time.y * _PulseSpeed, 6.2831853);
                float pulse = lerp(_PulseMin, _PulseMax, 0.5 + 0.5 * sin(pulsePhase));

                // Opaque sprite pixels keep crisp pixel art with a subtle amethyst gem/arc pulse
                if (texColor.a > 0.5)
                {
                    fixed4 spriteOut = texColor * IN.color;
                    float isPurple = saturate((texColor.b - texColor.g - 0.10) * 6.0)
                                   * saturate((texColor.r - texColor.g - 0.06) * 6.0);
                    spriteOut.rgb = saturate(spriteOut.rgb + _AuraHighlightColor.rgb * (isPurple * _GemGlowStrength * pulse));
                    spriteOut.rgb *= spriteOut.a;
                    return spriteOut;
                }

                if (_AuraThickness < 0.5 || _AuraOpacity <= 0.001)
                {
                    return fixed4(0, 0, 0, 0);
                }

                // Auto-detect single-frame sprites vs horizontal sprite sheets and clamp strictly to active cell
                float frameCount = (_MainTex_TexelSize.z > _MainTex_TexelSize.w * 1.5) ? max(1.0, _FrameCount) : 1.0;
                float cellWidth = 1.0 / frameCount;
                float cellIndex = clamp(floor(IN.texcoord.x * frameCount), 0.0, frameCount - 1.0);
                float minU = cellIndex * cellWidth;
                float maxU = (cellIndex + 1.0) * cellWidth;

                // 1px inner ring (4-connected + diagonals)
                float innerHit = 0.0;
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2( 1,  0), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2(-1,  0), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2( 0,  1), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2( 0, -1), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2( 1,  1), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2(-1,  1), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2( 1, -1), minU, maxU));
                innerHit = max(innerHit, SampleAlphaClamped(IN.texcoord, float2(-1, -1), minU, maxU));

                // 2px outer ring (cardinals + knight offsets for crisp rounded pixel silhouette)
                float outerHit = 0.0;
                if (_AuraThickness >= 1.5 && innerHit <= 0.5)
                {
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 2,  0), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2(-2,  0), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 0,  2), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 0, -2), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 2,  1), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2(-2,  1), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 2, -1), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2(-2, -1), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 1,  2), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2(-1,  2), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2( 1, -2), minU, maxU));
                    outerHit = max(outerHit, SampleAlphaClamped(IN.texcoord, float2(-1, -2), minU, maxU));
                }

                // 3px extended ring (sparse dancing pixel embers)
                float extHit = 0.0;
                if (_AuraThickness >= 2.5 && innerHit <= 0.5 && outerHit <= 0.5)
                {
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2( 3,  0), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2(-3,  0), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2( 0,  3), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2( 0, -3), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2( 2,  2), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2(-2,  2), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2( 2, -2), minU, maxU));
                    extHit = max(extHit, SampleAlphaClamped(IN.texcoord, float2(-2, -2), minU, maxU));
                }

                if (innerHit <= 0.5 && outerHit <= 0.5 && extHit <= 0.5)
                {
                    return fixed4(0, 0, 0, 0);
                }

                // Pixel-stepped upward-scrolling hash locked to discrete sprite pixels (bounded period)
                float2 pxCoord = floor(IN.texcoord * _MainTex_TexelSize.zw);
                float stepTime = fmod(floor(_Time.y * _WispSpeed), 256.0);
                float noise = Hash12(pxCoord + float2(0.0, -stepTime));

                fixed4 auraOut = fixed4(0, 0, 0, 0);
                if (innerHit > 0.5)
                {
                    auraOut.rgb = lerp(_AuraColor.rgb, _AuraHighlightColor.rgb, 0.72 + 0.28 * step(0.55, noise));
                    auraOut.a = saturate(_AuraHighlightColor.a * _AuraOpacity * pulse);
                }
                else if (outerHit > 0.5)
                {
                    float wispMask = lerp(1.0, step(0.38, noise), _WispStrength);
                    auraOut.rgb = _AuraColor.rgb;
                    auraOut.a = saturate(_AuraColor.a * _AuraOpacity * 0.65 * pulse * wispMask);
                }
                else
                {
                    float emberMask = lerp(1.0, step(0.68, noise), _WispStrength);
                    auraOut.rgb = _AuraColor.rgb;
                    auraOut.a = saturate(_AuraColor.a * _AuraOpacity * 0.45 * pulse * emberMask);
                }

                auraOut.a *= IN.color.a;
                auraOut.rgb *= auraOut.a;
                return auraOut;
            }
        ENDCG
        }
    }
}
