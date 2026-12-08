#include "../NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float _progress; // 0
float4 _color; // Color.Black
float2 _size; // 30, 30 / aspectRatio
float _smoothness; // 0.5



float rand( float2 co )
{
	float x = sin( dot( co.xy, float2( 12.9898, 78.233 ) ) ) * 43758.5453;
	return x - floor( x );
}


float4 mainPS( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float r = rand( floor( _size.xy * texCoord ) );
	float m = smoothstep( 0.0, -_smoothness, r - ( _progress * ( 1.0 + _smoothness ) ) );

	return lerp( NEZ_SAMPLE(_nezMainTexture, s0, texCoord ), _color, m );
}



#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord);
}
#endif

technique Squares
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_mainPS();
#else
        PixelShader = compile NEZ_PS3 mainPS();
#endif
	}
};
