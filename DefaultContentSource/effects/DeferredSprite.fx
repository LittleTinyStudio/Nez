#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _normalMap : register(t1);
#else
texture _normalMap;
#endif
#ifdef NEZ_NATIVE
SamplerState _normalMapSampler : register(s1) { Texture = <_normalMap>; };
#else
sampler _normalMapSampler = sampler_state { Texture = <_normalMap>; };
#endif

float _alphaCutoff;
float _alphaAsSelfIllumination;
float _selfIlluminationPower;


struct PixelMultiTextureOut
{
    float4 color  : NEZ_TARGET0;
    float4 normal : NEZ_TARGET1;
};


PixelMultiTextureOut deferredSpritePixel( float2 texCoords:TEXCOORD0, float4 color:COLOR0 )
{
    PixelMultiTextureOut output;

    // output our diffuse into the color texture
    output.color = NEZ_SAMPLE(_nezMainTexture, s0, texCoords ) * color;

    // get out of here if we fail the alpha test
	clip( ( output.color.a < _alphaCutoff ) ? -1 : 1 );


    // output our normal map into the normal texture. the alpha channel is used for self illumination with 1 being fully self illuminated
    // and 0 having no self illumination
    output.normal = NEZ_SAMPLE(_normalMap, _normalMapSampler, texCoords );
    output.normal.a *= _alphaAsSelfIllumination * _selfIlluminationPower;

    return output;
}


#ifdef NEZ_NATIVE
PixelMultiTextureOut NezNative_deferredSpritePixel(NezSpriteVertexOutput input)
{
    return deferredSpritePixel(input.texCoord, input.color);
}
#endif

technique DeferredSpriteTechnique
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS NezNative_deferredSpritePixel();
#else
        PixelShader = compile NEZ_PS deferredSpritePixel();
#endif
    }
}
