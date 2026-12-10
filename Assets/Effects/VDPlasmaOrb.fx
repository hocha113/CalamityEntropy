//方形 UV 0-1,中心 0.5,球壳半径 uRadius,输出预乘色配 AlphaBlend
//s1 SwirlNoise 流丝,s2 GradientNoise 团块
sampler uImage0 : register(s0);
sampler uImage1 : register(s1);
sampler uImage2 : register(s2);

float uTime;
float uCharge;//蓄力比 0-1
float uOpacity;
float uRadius;//球壳半径(按半边长归一,0.4-0.7)
float uSeed;
float3 uColorMain;//等离子主色
float3 uColorCore;//白热芯色
float3 uColorDeep;//球内暗色

float4 PixelFunc(float4 baseColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float2 p = (coords - 0.5) * 2.0;
    float r = length(p);
    float rad = max(uRadius, 0.05);
    float x = r / rad;
    float inside = 1.0 - smoothstep(0.96, 1.0, x);
    float z = sqrt(saturate(1.0 - x * x));

    //球面压缩取样,两层流丝反向绕行
    float2 sp = (p / rad) / (0.35 + 0.65 * z);
    float spin = uTime * (0.22 + 0.55 * uCharge);
    float2 seedOff = float2(uSeed * 0.37, uSeed * 0.61);
    float fil1 = tex2D(uImage1, frac(sp * 0.34 + float2(spin * 0.4, spin * 0.13) + seedOff)).r;
    float fil2 = tex2D(uImage1, frac(sp * float2(-0.46, 0.46) + float2(-spin * 0.31, spin * 0.22) + seedOff + 0.5)).r;
    float fil = max(fil1, fil2 * 0.9);
    float clump = tex2D(uImage2, frac(sp * 0.28 + float2(spin * 0.18, -spin * 0.14) + seedOff * 1.3)).r;

    //球内暗底、团块、流丝与白热芯
    float filGain = smoothstep(0.1 + 0.16 * (1.0 - uCharge), 0.62, fil);
    float coreGlow = exp(-x * x / (0.12 + 0.18 * uCharge));
    float3 body = uColorDeep * (0.55 + 0.6 * clump)
        + uColorMain * (clump * 0.3 + filGain * (0.75 + 0.85 * uCharge)) * (0.35 + 0.65 * z)
        + uColorCore * (coreGlow * (0.55 + 0.75 * uCharge) + filGain * filGain * 0.55 * z);

    //菲涅尔壳与一道贴边细线
    float fres = pow(1.0 - z, 3.0);
    float lineD = (x - 0.975) / 0.022;
    float shellLine = exp(-lineD * lineD);
    body += uColorMain * fres * 1.1 + uColorCore * shellLine * (0.45 + 0.35 * uCharge);
    float bodyA = inside * (0.8 + 0.2 * filGain);

    //壳外辉光
    float halo = exp(-max(x - 1.0, 0.0) * 3.5) * (1.0 - inside) * (0.3 + 0.45 * uCharge);
    float guard = 1.0 - smoothstep(0.88, 1.0, r);

    float3 col = body * inside + uColorMain * halo;
    float k = uOpacity * guard;
    return float4(col * k, bodyA * k) * baseColor;
}

technique Technique1
{
    pass OrbPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
