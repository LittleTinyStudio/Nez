#include "NezCompat.fxh"

// ##### ##### ##### ##### ##### ##### #####
// ##### ##### Common Uniforms   ##### #####
// ##### ##### ##### ##### ##### ##### #####
#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch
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
float4x4 _matrixTransform;

static const float3 _ambientColor = float3( 0.1, 0.1, 0.1 );
static const float3 _lightPosition = float3( -340, 360, 100 );
static const float _lightRadius = 700;
static const float3 _lightColor = float3( 1, 1, 1 );


struct VSOutput
{
	float4 position : NEZ_POSITION;
	float4 color 	: COLOR0;
	float2 texCoord	: TEXCOORD0;
	float4 world	: TEXCOORD3;
};


VSOutput mainVS( float4 position : POSITION0, float4 color : COLOR0, float2 texCoord : TEXCOORD0 )
{
	VSOutput output;
    output.position = mul( position, _matrixTransform );
	output.color = color;
	output.texCoord = texCoord;
	output.world = output.position;

	return output;
}


float4 mainPS( VSOutput input ) : NEZ_TARGET0
{
    // get normal data from the normalMap
    float4 normalData = NEZ_SAMPLE(_normalMap, _normalMapSampler, input.texCoord );

    // tranform normal back into [-1,1] range
    float3 normal = 2.0f * normalData.xyz - 1.0;
    //normal.y *= -1.0;

	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, input.texCoord );

    // get out of here if we fail the alpha test
	clip( ( color.a < 0.2 ) ? -1 : 1 );



    // surface-to-light vector
    float3 lightVector = _lightPosition - input.world.xyz;
	float attenuation = saturate( 1.0f - length( lightVector ) / _lightRadius );

    // normalize light vector
    lightVector = normalize( lightVector );

    // compute diffuse light
    float NdL = max( 0, dot( normal, lightVector ) );

	float3 diffuse = NdL * _lightColor.rgb;


	// Combine all of these values into one (including the ambient light)
	color.rgb = saturate( color.rgb * diffuse + _ambientColor );

	//return color * 0.00001 + float4( color.rgb * diffuse, 1 );
	return color;
}


// ##### ##### ##### ##### ##### ##### ##### ##### ##### ##### ##### #####
// ##### ##### Techniques        ##### ##### ##### ##### ##### ##### #####
// ##### ##### ##### ##### ##### ##### ##### ##### ##### ##### ##### #####

technique Diffuse
{
	pass P0
	{
		VertexShader = compile NEZ_VS mainVS();
		PixelShader = compile NEZ_PS mainPS();
	}
}
