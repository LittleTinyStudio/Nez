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



float4 ApplyWipe(float4 scene, float threshold)
{
	if (_progress >= 1.0 || (_progress > 0.0 && threshold < _progress))
		return lerp(scene, float4(_color.rgb * _color.a, _color.a), _opacity);

	return scene;
}

float4 mainPixel( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float4 transit = NEZ_SAMPLE(_transitionTex, _transitionTexSampler, texCoord );
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );

	return ApplyWipe(color, transit.b);
}


float4 wipeWithDistortPixel( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float4 transit = NEZ_SAMPLE(_transitionTex, _transitionTexSampler, texCoord );

	// get an offset from the rg channels of the transitionTex. we need it in the -1 - 1 range
	float2 direction = transit.rg * 2.0 - 1.0;
	direction *= rsqrt(max(dot(direction, direction), 0.00001));
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord + saturate(_progress) * direction);
	return ApplyWipe(color, transit.b);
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
