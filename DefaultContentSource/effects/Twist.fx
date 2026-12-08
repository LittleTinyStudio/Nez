#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float radius; // 0.5
float angle; // 5.0
float2 offset; // 0.5, 0.5


float4 PixelShaderFunction( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
    float2 coord = texCoord - offset;
    float dist = length( coord );

    if( dist < radius )
    {
        float ratio = ( radius - dist ) / radius;
        float angleMod = ratio * ratio * angle;
        float s = sin( angleMod );
        float c = cos( angleMod );
        coord = float2( coord.x * c - coord.y * s, coord.x * s + coord.y * c );
    }

    return NEZ_SAMPLE(_nezMainTexture, s0, coord + offset );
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
        PixelShader = compile NEZ_PS3 NezNative_PixelShaderFunction();
#else
        PixelShader = compile NEZ_PS3 PixelShaderFunction();
#endif
    }
}
