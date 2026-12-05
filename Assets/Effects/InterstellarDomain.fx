//北斗星域:方形白图 coords 0..1,中心 0.5,领域边缘落在归一半径 1,四边形比领域大 uScale 倍,余量画外缘逸光
//只用笛卡尔坐标取噪声与星点,刻度环的 atan2 只喂整数倍频的 cos;输出预乘 alpha,用 AlphaBlend 混合,透明度走顶点色
sampler uImage0 : register(s0);
sampler uCloud : register(s1);//GradientNoise,可平铺,取值约 0.28-0.68
sampler uWisp : register(s2);//Noise_10,可平铺,取值约 0.02-0.59
float uScale;//四边形半宽除以领域半径,大于 1
float uPixel;//一个屏幕像素折成的归一半径
float uTime;//秒
float2 uSpin;//刻度环转角的 cos 与 sin
float uWave;//脉冲环所在归一半径 0-1
float uWaveAlpha;//脉冲环强度 0-1
float uGlow;//整体提亮 0-1,伤害跳点时闪一下
float3 uFieldColor;//场域主色
float3 uRimColor;//边缘亮色
float3 uStarColor;//星点颜色

float Hash(float2 c)
{
    return frac(sin(dot(c, float2(12.9898, 78.233))) * 43758.5453);
}

float4 PixelFunc(float4 baseColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float2 p = (coords - 0.5) * 2.0 * uScale;
    float r = length(p);
    float aa = uPixel * 1.5;
    float inside = 1.0 - smoothstep(1.0 - aa, 1.0 + aa, r);

    //星云两层加一层游丝,一个纹素至少盖一个屏幕像素
    float c1 = tex2D(uCloud, p * 0.8 + float2(uTime * 0.012, -uTime * 0.008)).r;
    float c2 = tex2D(uCloud, p.yx * 1.1 + float2(0.37 - uTime * 0.007, 0.61 + uTime * 0.01)).r;
    float w = tex2D(uWisp, p + float2(0.13 + uTime * 0.005, uTime * 0.009)).r;
    float cloud = saturate((c1 * 0.6 + c2 * 0.4 - 0.36) * 3.5);
    float wisp = saturate((w - 0.1) * 2.4);

    //外实内淡
    float radial = pow(saturate(r), 2.4);
    float field = ((0.04 + 0.25 * radial) * (0.5 + 0.5 * cloud) + 0.12 * wisp * radial * radial) * inside;

    //边缘细亮线、内侧柔光、外侧逸光(到四边形边上正好归零)
    float d = r - 1.0;
    float rim = saturate(1.0 - abs(d) / (aa + uPixel * 1.2));
    rim *= rim;
    float rimIn = exp(max(-d, 0.0) * -14.0) * inside;
    float rimOut = exp(max(d, 0.0) * -38.0) * (1.0 - inside) * saturate(1.0 - d / (uScale - 1.0));

    //刻度环:细线加 60 道短刻度、7 道长刻度,随 uSpin 慢转
    float2 q = float2(p.x * uSpin.x - p.y * uSpin.y, p.x * uSpin.y + p.y * uSpin.x);
    float ang = atan2(q.y, q.x);
    float ring = saturate(1.0 - abs(r - 0.94) / (uPixel * 1.4));
    float band = 1.0 - smoothstep(0.94, 0.94 + aa, r);
    float minor = pow(saturate(cos(ang * 60.0)), 40.0) * smoothstep(0.92 - aa, 0.92, r) * band;
    float major = pow(saturate(cos(ang * 7.0)), 900.0) * smoothstep(0.895 - aa, 0.895, r) * band;
    float dial = (ring * 0.5 + minor * 0.55 + major * 0.9) * inside;

    //星点:每格至多一颗,离格边留 0.2 格;光晕按归一半径算,领域还小的时候也不会被格边切开
    float2 g = p * 8.0;
    float2 cell = floor(g);
    float2 f = g - cell;
    float h1 = Hash(cell);
    float h2 = Hash(cell + 17.31);
    float h3 = Hash(cell + 41.7);
    float sd = length(f - (0.2 + 0.6 * float2(h1, h2))) * 0.125;
    float twinkle = 0.55 + 0.45 * sin(uTime * (1.3 + 2.4 * h1) + h2 * 6.2831853);
    float core = saturate(1.0 - sd / max(0.0021, uPixel * 1.3));
    float star = step(0.56, h3) * (core * 0.85 + exp(-sd / 0.0042) * 0.3);
    star *= twinkle * (0.45 + 0.55 * frac(h1 * 7.13)) * (0.4 + 0.7 * radial + 0.4 * cloud) * inside;

    //脉冲环
    float dw = (r - uWave) * 22.0;
    float wave = exp(-dw * dw) * uWaveAlpha * inside;

    float lift = 1.0 + uGlow * 0.6;
    float3 col = uFieldColor * field * lift
        + uRimColor * (rim * 0.95 + rimIn * 0.2 + rimOut * 0.32 + dial * 0.5 + wave * 0.4) * lift
        + uStarColor * star;
    float a = field * 0.85 + rim * 0.5 + rimIn * 0.1 + rimOut * 0.12 + dial * 0.22 + star * 0.25 + wave * 0.12;
    return float4(col, saturate(a)) * baseColor;
}

technique Technique1
{
    pass DomainPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
