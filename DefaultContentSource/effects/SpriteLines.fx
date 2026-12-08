#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch

float _lineSize; // width of the line in pixels
float4 _lineColor;


float4 horizontalLinesPS( float2 texCoord:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
	// we only need the alpha value of the original sprite
	float4 alpha = NEZ_SAMPLE(_nezMainTexture, s0, texCoord ).a;

	// floor the screenPosition / lineSize. This gives us blocks with height lineSize. We mod that by 2 to take only the even blocks
	float flooredAlternate = floor( screenPos.y / _lineSize ) % 2.0;

	// lerp transparent to lineColor. This will always be either transparent or lineColor since flooredAlternate will be 0 or 1.
	float4 finalColor = lerp( float4( 0, 0, 0, 0 ), _lineColor, flooredAlternate );

	return finalColor *= alpha;
}


float4 verticalLinesPS( float2 texCoord:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
	float4 alpha = NEZ_SAMPLE(_nezMainTexture, s0, texCoord ).a;
	float flooredAlternate = floor( screenPos.x / _lineSize ) % 2.0;
	float4 finalColor = lerp( float4( 0, 0, 0, 0 ), _lineColor, flooredAlternate );

	return finalColor *= alpha;
}



#ifdef NEZ_NATIVE
float4 NezNative_verticalLinesPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return verticalLinesPS(input.texCoord, input.position);
}

float4 NezNative_horizontalLinesPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return horizontalLinesPS(input.texCoord, input.position);
}
#endif

technique VerticalLines
{
	pass Pass1
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_verticalLinesPS();
#else
        PixelShader = compile NEZ_PS3 verticalLinesPS();
#endif
	}
}

technique HorizontalLines
{
	pass Pass1
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_horizontalLinesPS();
#else
        PixelShader = compile NEZ_PS3 horizontalLinesPS();
#endif
	}
}
