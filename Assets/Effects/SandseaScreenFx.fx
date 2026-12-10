//屏幕后处理:三道冲击环与电球透镜,长度按屏高归一并乘 uAspect
sampler uImage0 : register(s0);

float uOpacity;
float uAspect;
float4 uRings[3];//xy 环心 UV,z 半径,w 扭曲强度
float3 uRingWidth;//三道环半宽
float4 uLens;//xy 透镜中心 UV,z 半径,w 强度

//奇函数剖面:前沿外推,后沿内拉
float2 RingPush(float2 uv, float4 ring, float width)
{
    float2 d = (uv - ring.xy) * float2(uAspect, 1.0);
    float dist = length(d) + 0.00001;
    float x = (dist - ring.z) / max(width, 0.0001);
    float profile = x * exp(-x * x * 1.6);
    float2 n = d / dist;
    return n * (profile * ring.w * width * 0.9) / float2(uAspect, 1.0);
}

//环峰高光
float RingCrest(float2 uv, float4 ring, float width)
{
    float2 d = (uv - ring.xy) * float2(uAspect, 1.0);
    float x = (length(d) - ring.z) / max(width, 0.0001);
    return exp(-x * x * 3.0) * ring.w;
}

//电球径向透镜偏移
float2 LensPull(float2 uv)
{
    float2 d = (uv - uLens.xy) * float2(uAspect, 1.0);
    float dist = length(d) + 0.00001;
    float r = dist / max(uLens.z, 0.0001);
    float k = r * exp(-r * r * 1.4);
    return (d / dist) * (k * uLens.w * uLens.z) / float2(uAspect, 1.0);
}

float4 PixelFunc(float2 coords : TEXCOORD0) : COLOR0
{
    float2 off = RingPush(coords, uRings[0], uRingWidth.x) + RingPush(coords, uRings[1], uRingWidth.y) + RingPush(coords, uRings[2], uRingWidth.z);
    off += LensPull(coords);
    off *= uOpacity;
    float crest = (RingCrest(coords, uRings[0], uRingWidth.x) + RingCrest(coords, uRings[1], uRingWidth.y) + RingCrest(coords, uRings[2], uRingWidth.z)) * uOpacity;

    //位移处红蓝微错色
    float2 split = off * 0.35;
    float4 c = tex2D(uImage0, coords - off);
    float r = tex2D(uImage0, coords - off - split).r;
    float b = tex2D(uImage0, coords - off + split).b;
    float3 col = float3(r, c.g, b) + crest * 0.06;
    return float4(col, c.a);
}

technique Technique1
{
    pass RoarPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
