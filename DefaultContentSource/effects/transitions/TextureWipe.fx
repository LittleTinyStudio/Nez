#include "../NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _transitionTex : register(t1);
#else
texture _transitionTex;
#endif
#ifdef NEZ_NATIVE
SamplerState _transitionTexSampler : register(s1) { Texture = <_transitionTex>; };
#else
sampler _transitionTexSampler = sampler_state { Texture = <_transitionTex>; };
#endif


float _progress;
float4 _color; // Color.Black
float _opacity; // 0 - 1



float4 mainPixel( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float4 transit = NEZ_SAMPLE(_transitionTex, _transitionTexSampler, texCoord );
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );

	// when our transition texture.b is less than progress we just return the color blended based on the opacity
	if( transit.b < _progress )
		return lerp( color, _color, _opacity );

	// transition texture.b is > progress so return the texture
	return color;
}


float4 wipeWithDistortPixel( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float4 transit = NEZ_SAMPLE(_transitionTex, _transitionTexSampler, texCoord );

	// get an offset from the rg channels of the transitionTex. we need it in the -1 - 1 range
	float2 direction = normalize( ( transit.rg - 0.5 ) * 2 );
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord + _progress * direction );

	if( transit.b < _progress )
		return lerp( color, _color, _opacity );

	return color;
}



#ifdef NEZ_NATIVE
float4 NezNative_mainPixel(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPixel(input.texCoord);
}

float4 NezNative_wipeWithDistortPixel(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return wipeWithDistortPixel(input.texCoord);
}
#endif

technique TextureWipe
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

technique TextureWipeWithDistort
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_wipeWithDistortPixel();
#else
        PixelShader = compile NEZ_PS3 wipeWithDistortPixel();
#endif
	}
};
