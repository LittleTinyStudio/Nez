#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif
float4x4 MatrixTransform;


struct VertexShaderOutput
{
	float4 position : NEZ_POSITION;
	float4 color : COLOR0;
	float2 texCoord : TEXCOORD0;
};


VertexShaderOutput spriteVert( float4 position: POSITION0, float4 color: COLOR0, float2 texCoord: TEXCOORD0 )
{
	VertexShaderOutput output;
    output.position = mul( position, MatrixTransform );
	output.color = color;
	output.texCoord = texCoord;

	return output;
}


float4 spritePixel( VertexShaderOutput input ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, input.texCoord ) * input.color;
	color.rgb *= input.color.a;

	return color;
}


technique SpriteDrawing
{
	pass P0
	{
		VertexShader = compile NEZ_VS spriteVert();
		PixelShader = compile NEZ_PS spritePixel();
	}
};
