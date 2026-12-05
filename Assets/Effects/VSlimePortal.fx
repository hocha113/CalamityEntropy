//虚空史莱姆的星门,SpriteBatch 画一个方块,UV 0..1 对应门心两侧各 1.25 个门半径
//门内是旋进深处的星海:三条对数螺旋臂、往里收的隧道环、稀疏的星点、门心一点亮光;门缘一圈亮环带流动的刻痕,门外溢出几缕旋丝
//输出预乘色:门内几乎不透明,是一个通往深空的洞;亮缘与旋丝 alpha 为 0,只加光;顶点色的 alpha 是整体可见度
//没有分支与循环;旋臂与刻痕都用角度的整数倍,跨 atan2 的接缝连续;噪声用方向向量绕圈取样;只含 uniform 的运算在 C# 里算好
sampler uImage1 : register(s1);//SageFogNoise,LinearWrap;s0 是批次的白图,不取样

float4 uLook;//x 时间(秒),y 开度 0..1,z 旋转方向 ±1,w 门缘抗锯齿系数(门半径像素 / 1.5)
float4 uTurn;//x 是 1 / 开度,yz 是星点层旋转的 cos / sin,w 未用

float4 PixelFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = (uv - 0.5) * 2.5;
    float r = length(p) + 0.0001;
    float2 dir = p / r;
    float theta = atan2(p.y, p.x);
    float t = uLook.x;
    float open = uLook.y;
    float spin = uLook.z;

    //门内:半径按开度缩放,lr 是对数半径,越往里越小
    float rr = r * uTurn.x;
    float inside = saturate((1.0 - rr) * uLook.w);
    float lr = log(rr + 0.02);
    float arms = 0.5 + 0.5 * sin(theta * 3.0 * spin + lr * 6.0 - t * 2.2);
    arms = arms * arms;
    float tunnel = frac(lr * 1.6 + t * 0.7);
    tunnel = smoothstep(0.0, 0.08, tunnel) * (1.0 - smoothstep(0.08, 0.5, tunnel));
    //星点:随门转的网格,每格掷一次是否有星和星在格内的位置,哈希的输入是逐像素的格号
    float2 q = float2(p.x * uTurn.y - p.y * uTurn.z, p.x * uTurn.z + p.y * uTurn.y) * 9.0 * uTurn.x;
    float2 cell = floor(q);
    float2 f = q - cell;
    float h = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
    float2 at = float2(frac(h * 7.13), frac(h * 13.7)) * 0.7 + 0.15;
    float2 dq = (f - at) * 6.0;
    float stars = step(0.82, h) * exp2(-dot(dq, dq) * 1.5) * (0.55 + 0.45 * sin(t * 3.0 + h * 40.0)) * saturate(rr * 1.6);
    float depth = saturate(1.0 - rr);
    float3 deep = float3(0.035, 0.012, 0.085);
    float3 armCol = float3(0.42, 0.2, 0.78) * (arms * (0.35 + 0.65 * rr));
    float3 ringCol = float3(0.55, 0.42, 0.95) * (tunnel * 0.45 * rr);
    float3 coreCol = float3(0.9, 0.82, 1.0) * pow(depth, 6.0) * 0.9;
    float3 starCol = float3(1.0, 0.96, 0.9) * stars;
    float3 hole = (deep + armCol + ringCol + coreCol + starCol) * inside;

    //门缘:一圈亮环,带 24 道沿环流动的刻痕;门外 0.25 个半径内溢出五缕旋丝
    float edge = (rr - 1.0) * 14.0;
    float rim = exp2(-edge * edge * 1.2);
    float halo = exp2(-edge * edge * 0.12);
    float flow = 0.82 + 0.18 * sin(theta * 7.0 - t * 2.5 * spin) * sin(theta * 3.0 + t * 1.3 * spin);
    float3 rimCol = float3(1.0, 0.94, 1.0) * (rim * flow * 0.85) + float3(0.55, 0.3, 0.95) * (halo * 0.35);
    float outside = max(rr - 1.0, 0.0);
    float wisp = 0.5 + 0.5 * sin(theta * 5.0 * spin + log(rr + 0.02) * 10.0 - t * 3.0);
    float wispFade = exp2(-outside * 11.0) * saturate(outside * 30.0);
    float3 wispCol = float3(0.5, 0.28, 0.9) * (wisp * wisp * wispFade * 0.7);

    //方块边缘之前收到零,外晕与旋丝不被方块截出直边
    float window = saturate((1.22 - r) * 6.0);
    float3 rgb = hole + (rimCol + wispCol) * (open * window);
    return float4(rgb, inside * 0.96) * color.a;
}

technique Technique1
{
    pass PortalPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
