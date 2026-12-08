#ifndef NEZ_EFFECT_COMPAT
#define NEZ_EFFECT_COMPAT

#ifdef NEZ_NATIVE
#define NEZ_VS vs_6_0
#define NEZ_VS3 vs_6_0
#define NEZ_PS ps_6_0
#define NEZ_PS3 ps_6_0
#define NEZ_POSITION SV_Position
#define NEZ_TARGET0 SV_Target0
#define NEZ_TARGET1 SV_Target1
#define NEZ_SCREEN_POSITION in float4 screenPos : SV_Position
#define NEZ_SAMPLE(textureName, samplerName, uv) textureName.Sample(samplerName, uv)
#define NEZ_SAMPLE_1D(textureName, samplerName, u) textureName.Sample(samplerName, float2(u, 0.5))

// Native pipelines require matching vertex/pixel signatures and resource layouts.
// Legacy OpenGL effects can inherit the sprite vertex shader from the previous pass.
float4x4 _nezMatrixTransform;
struct NezSpriteVertexOutput
{
    float4 position : SV_Position;
    float4 color : COLOR0;
    float2 texCoord : TEXCOORD0;
};
NezSpriteVertexOutput NezSpriteVertex(float4 position : POSITION0, float4 color : COLOR0, float2 uv : TEXCOORD0)
{
    NezSpriteVertexOutput output;
    output.position = mul(position, _nezMatrixTransform);
    output.color = color;
    output.texCoord = uv;
    return output;
}
#define NEZ_SPRITE_VERTEX_SHADER VertexShader = compile vs_6_0 NezSpriteVertex();
#else
#define NEZ_VS vs_2_0
#define NEZ_VS3 vs_3_0
#define NEZ_PS ps_2_0
#define NEZ_PS3 ps_3_0
#define NEZ_POSITION POSITION0
#define NEZ_TARGET0 COLOR0
#define NEZ_TARGET1 COLOR1
#define NEZ_SCREEN_POSITION in float2 screenPos : VPOS
#define NEZ_SAMPLE(textureName, samplerName, uv) tex2D(samplerName, uv)
#define NEZ_SAMPLE_1D(textureName, samplerName, u) tex1D(samplerName, u)
#define NEZ_SPRITE_VERTEX_SHADER
#endif
#endif
