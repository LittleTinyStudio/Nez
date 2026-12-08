#include "NezCompat.fxh"

// Pixel shader extracts the brighter areas of an image.. This is the first step in applying a bloom postprocess.

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch

float _bloomThreshold;


float4 PixelShaderFunction( float2 texCoord : TEXCOORD0 ) : NEZ_TARGET0
{
    // Look up the original image color.
    float4 c = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );

    // Adjust it to keep only values brighter than the specified threshold.
    return saturate( ( c - _bloomThreshold ) / ( 1 - _bloomThreshold ) );
}


#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord);
}
#endif

technique BloomExtract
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
