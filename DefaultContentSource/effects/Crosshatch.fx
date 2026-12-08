#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

int crossHatchSize; // 16


float4 PixelShaderFunction( float2 coords:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
    float halfCrossHatchSize = crossHatchSize * 0.5;
    float lum = length( NEZ_SAMPLE(_nezMainTexture, s0, coords ).rgb );
    float4 color = float4( 1.0, 1.0, 1.0, 1.0 );

    if( lum < 1.0 )
    {
        if( ( screenPos.x + screenPos.y ) % crossHatchSize == 0.0 )
            color = float4( 0.0, 0.0, 0.0, 1.0 );
    }

    if( lum < 0.75 )
    {
        if( ( screenPos.x - screenPos.y ) % crossHatchSize == 0.0 )
            color = float4( 0.0, 0.0, 0.0, 1.0 );
    }

    if( lum < 0.5 )
    {
        if( ( screenPos.x + screenPos.y - halfCrossHatchSize ) % crossHatchSize == 0.0 )
            color = float4( 0.0, 0.0, 0.0, 1.0 );
    }

    if( lum < 0.3 )
    {
        if( ( screenPos.x - screenPos.y - halfCrossHatchSize ) % crossHatchSize == 0.0 )
            color = float4( 0.0, 0.0, 0.0, 1.0 );
    }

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
