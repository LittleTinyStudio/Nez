#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float4 mainPS(float2 coords: TEXCOORD0) : NEZ_TARGET0
{
    float4 color = NEZ_SAMPLE(_nezMainTexture, s0, coords);

	if (!any(color)) return color;

	color.rgb = 1 - color.rgb;

    return color;
}

#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord);
}
#endif

technique Technique1
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS NezNative_mainPS();
#else
        PixelShader = compile NEZ_PS mainPS();
#endif
    }
}
