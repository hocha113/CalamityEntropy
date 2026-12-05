//沙海冥龙的屏幕后处理:战吼的三道空气冲击环与电球周围的透镜,全部是算术,没有分支与循环
//通道强度为 0 时位移为 0,整屏原样透传;长度一律按屏高归一,横向乘 uAspect 换成等距
sampler uImage0 : register(s0);

float uOpacity;
float uAspect;
float4 uRings[3];//xy 是环心 UV,z 是环半径,w 是扭曲强度
float3 uRingWidth;//三道环各自的半宽
float4 uLens;//xy 是透镜中心 UV,z 是半径,w 是强度

//奇函数剖面:环前沿把画面往外推、后沿往里拉,读作一圈被压缩的空气
float2 RingPush(float2 uv, float4 ring, float width)
{
    float2 d = (uv - ring.xy) * float2(uAspect, 1.0);
    float dist = length(d) + 0.00001;
    float x = (dist - ring.z) / max(width, 0.0001);
    float profile = x * exp(-x * x * 1.6);
    float2 n = d / dist;
    return n * (profile * ring.w * width * 0.9) / float2(uAspect, 1.0);
}

//环峰的亮度,只在环带中间一窄条
float RingCrest(float2 uv, float4 ring, float width)
{
    float2 d = (uv - ring.xy) * float2(uAspect, 1.0);
    float x = (length(d) - ring.z) / max(width, 0.0001);
    return exp(-x * x * 3.0) * ring.w;
}

//半径附近最强、圆心与远处为零的径向偏移,朝外取样,周围的画面像被吸向电球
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

    //位移处红蓝轻微错开,没有位移的地方三次取样落在同一点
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
