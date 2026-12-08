#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float4 PixelShaderFunction(float2 coords: TEXCOORD0) : NEZ_TARGET0
{
    float4 color = NEZ_SAMPLE(_nezMainTexture, s0, coords);
	color -= NEZ_SAMPLE(_nezMainTexture, s0, coords - 0.002) * 2.5f;
	color += NEZ_SAMPLE(_nezMainTexture, s0, coords + 0.002) * 2.5f;

    return color;
}

#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord);
}
#endif

technique Technique1
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS NezNative_PixelShaderFunction();
#else
        PixelShader = compile NEZ_PS PixelShaderFunction();
#endif
    }
}
