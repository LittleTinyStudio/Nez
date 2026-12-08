#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float noise; // 1.0

float rand( float2 co )
{
    return frac( sin( dot( co.xy, float2( 12.9898, 78.233 ) ) ) * 43758.5453 );
}


float4 PixelShaderFunction( float2 coords:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
    float4 color = NEZ_SAMPLE(_nezMainTexture, s0, coords );

    float diff = ( rand( coords ) - 0.5 ) * noise;

    color.r += diff;
    color.g += diff;
    color.b += diff;

    return color;
}


#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord, input.position);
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
