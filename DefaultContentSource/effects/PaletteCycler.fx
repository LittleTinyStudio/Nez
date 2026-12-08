#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch

#ifdef NEZ_NATIVE
Texture2D _paletteTexture : register(t1);
#else
texture _paletteTexture;
#endif
#ifdef NEZ_NATIVE
SamplerState _paletteTextureSampler : register(s1) {
    Texture = <_paletteTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
};
#else
sampler1D _paletteTextureSampler = sampler_state
{
    Texture = <_paletteTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
};
#endif

float _time; // time in seconds
float _cycleSpeed; // defaults to 0


float4 mainPixel( float2 coords:TEXCOORD0 ) : NEZ_TARGET0
{
	// first grab the main texture pixel
	float4 baseTex = NEZ_SAMPLE(_nezMainTexture, s0, coords );

	// use one of the components of the grayscale color to calculate an index into the paletteTexture
	float index = baseTex.r + _time * _cycleSpeed;

	// return the mapped color from the paletteTexture
	return NEZ_SAMPLE_1D(_paletteTexture, _paletteTextureSampler, index );
}


#ifdef NEZ_NATIVE
float4 NezNative_mainPixel(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPixel(input.texCoord);
}
#endif

technique PaletteCycler
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_mainPixel();
#else
        PixelShader = compile NEZ_PS3 mainPixel();
#endif
	}
};
