#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch

float _verticalSize; // vertical size in pixels or each row. default 5.0
float _horizontalOffset; // horizontal shift in pixels. default 10.0
float2 _screenSize; // screen width/height


struct VertexShaderOutput
{
	float4 Position : NEZ_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};



float hash11( float p )
{
	float3 p3  = frac( float3( p, p, p ) * 0.1031 );
    p3 += dot( p3, p3.yzx + 19.19 );
    return frac( ( p3.x + p3.y ) * p3.z );
}


float4 MainPS( float2 coords:TEXCOORD0 ) : NEZ_TARGET0
{
    // convert verticalSize and horizontalOffset from pixels
    float _pixels = _screenSize.x / _verticalSize;
    float offset = _horizontalOffset / _screenSize.y;

    // get a number between -1 and 1 to offset the row of pixels by that is dependent on the y position
    float r = hash11( floor( coords.y * _pixels ) ) * 2.0 - 1.0;
	return NEZ_SAMPLE(_nezMainTexture, s0, float2( coords.x + r * offset, coords.y ) );
}


#ifdef NEZ_NATIVE
float4 NezNative_MainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return MainPS(input.texCoord);
}
#endif

technique SpriteDrawing
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_MainPS();
#else
        PixelShader = compile NEZ_PS3 MainPS();
#endif
	}
};
