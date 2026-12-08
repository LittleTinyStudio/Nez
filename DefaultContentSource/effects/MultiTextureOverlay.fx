#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _secondTexture : register(t1);
#else
texture _secondTexture;
#endif
#ifdef NEZ_NATIVE
SamplerState _secondTextureSampler : register(s1) {
	Texture = <_secondTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
    MagFilter = Point;
    MinFilter = Point;
};
#else
sampler2D _secondTextureSampler = sampler_state
{
	Texture = <_secondTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
    MagFilter = Point;
    MinFilter = Point;
};
#endif


#define BlendOverlayf( color, blend ) ( color < 0.5 ? ( 2.0 * color * blend ) : ( 1.0 - 2.0 * ( 1.0 - color ) * ( 1.0 - blend ) ) )

float4 PixelShaderFunction( float2 coords:TEXCOORD0 ) : NEZ_TARGET0
{
    float4 color = NEZ_SAMPLE(_nezMainTexture, s0, coords );
	float4 mask = NEZ_SAMPLE(_secondTexture, _secondTextureSampler, coords );
	float4 final = float4( 0.0, 0.0, 0.0, 1.0 );

	final.r = BlendOverlayf( color.r, mask.r );
	final.g = BlendOverlayf( color.g, mask.g );
	final.b = BlendOverlayf( color.b, mask.b );

    return final;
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
