//虚空史莱姆的全屏滤镜,四条通道强度为 0 时原样透传;没有分支与循环,只含 uniform 的运算在 C# 里算好
//波纹:终极黑洞视界外一圈圈往外推的水波,沿径向折射,波峰带一点亮光
//吸暗:最终闪光蓄力与尾杀收光时画面朝中心收拢,四周压暗、褪色
//反色:最终闪光爆发那几帧,死兆星周围一团局部反色
//白光:尾杀结局从中心往外推的放射状过曝
//长度单位都是屏高,x 方向乘宽高比后再算距离
sampler uImage0 : register(s0);

float uOpacity;//原版喂进来,关掉像素效果时是 0
float4 uRipple;//xy 视界圆心 UV,z 视界半径,w 强度 0..1
float4 uRippleWave;//x 波的相位(弧度),y 波长,z 波纹外扩的带宽,w 宽高比
float4 uRippleAux;//x 5 瓣起伏的相位,y 9 瓣起伏的相位,z 第二道波的相位,各自在 C# 里按 2π 取模;w 未用
float4 uVacuum;//xy 中心 UV,z 强度 0..1,w 未用
float4 uInvert;//xy 中心 UV,z 强度 0..1,w 半径
float4 uWhite;//xy 中心 UV,z 强度 0..1,w 过曝前沿的半径(这一次白光里到过的最大值,褪去时不往回缩)

float4 PixelFunc(float2 uv : TEXCOORD0) : COLOR0
{
    float4 orig = tex2D(uImage0, uv);
    float2 asp = float2(max(uRippleWave.w, 0.1), 1.0);

    float2 d = (uv - uRipple.xy) * asp;
    float r = length(d);
    float2 dir = d / max(r, 0.0005);
    float outside = r - uRipple.z;
    float reach = max(uRippleWave.z, 0.001);
    //贴着视界的一小段收掉,往外越来越弱
    float band = smoothstep(0.0, 0.02, outside) * (1.0 - smoothstep(0.0, reach, outside));
    //圆周上 5 瓣与 9 瓣的起伏,倍数取整,atan2 的接缝两侧取值相同
    float theta = atan2(d.y, d.x);
    float lobes = 0.78 + 0.14 * sin(theta * 5.0 + uRippleAux.x) + 0.08 * sin(theta * 9.0 - uRippleAux.y);
    float phase = outside / max(uRippleWave.y, 0.001) * 6.2832;
    float phaseA = phase - uRippleWave.x;
    float phaseB = phase * 1.83 - uRippleAux.z + 1.7;
    float wave = 0.7 * sin(phaseA) + 0.3 * sin(phaseB);
    float slope = 0.7 * cos(phaseA) + 0.55 * cos(phaseB);
    float amp = saturate(uRipple.w) * band * lobes;
    float2 rippleOff = dir / asp * (slope * amp * 0.012);

    float2 v = uv - uVacuum.xy;
    float vr = length(v * asp);
    float suckAmt = saturate(uVacuum.z);
    //往外取样,画面看着朝中心收拢;离屏幕边 8% 以内收回到 0,不把屏外的边缘像素拉进来
    float edge = saturate(min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) * 12.0);
    float2 suck = v * (suckAmt * 0.03 * edge);

    float2 finalUv = uv + rippleOff + suck;
    float4 col;
    col.r = tex2D(uImage0, finalUv + rippleOff * 0.25).r;
    col.g = tex2D(uImage0, finalUv).g;
    col.b = tex2D(uImage0, finalUv - rippleOff * 0.25).b;
    col.a = 1.0;

    float crest = pow(saturate(wave), 4.0) * amp;
    col.rgb += float3(0.82, 0.8, 1.0) * crest * 0.16;

    float dim = suckAmt * 0.5 * smoothstep(0.05, 0.85, vr);
    col.rgb *= 1.0 - dim;
    float lum = dot(col.rgb, float3(0.3, 0.59, 0.11));
    col.rgb = lerp(col.rgb, float3(lum, lum, lum), suckAmt * 0.35);

    float2 iv = (uv - uInvert.xy) * asp;
    float ir = length(iv) / max(uInvert.w, 0.001);
    float inv = saturate(uInvert.z) * (1.0 - smoothstep(0.55, 1.0, ir));
    col.rgb = lerp(col.rgb, 1.0 - col.rgb, inv);

    //结局白光:一团从中心往外推的光,中心最亮、向前沿按高斯衰减,沿圆周带放射状的光芒;光量按 1 - e^-L 叠上去,亮处先饱和
    //强度到 1 时前沿盖过整屏,整屏吞白;褪去时前沿不缩,整屏一起慢慢暗回去
    float2 wv = (uv - uWhite.xy) * asp;
    float wr = length(wv);
    float white = saturate(uWhite.z);
    float front = max(uWhite.w, 0.001);
    float wtheta = atan2(wv.y, wv.x);
    float rays = 0.84 + 0.1 * sin(wtheta * 23.0 + 1.3) + 0.06 * sin(wtheta * 41.0 - 0.7);
    float reachW = wr * rays / front;
    float prof = exp(-reachW * reachW * 2.5);
    float light = white * (8.0 * prof + 4.5 * white * white);
    float3 lit = 1.0 - (1.0 - saturate(col.rgb)) * exp(-light * float3(1.0, 0.97, 1.0));
    lit = lerp(lit, float3(1.0, 1.0, 1.0), smoothstep(0.65, 0.98, white));
    col.rgb = lerp(col.rgb, lit, saturate(white * 4.0));

    return lerp(orig, col, saturate(uOpacity));
}

technique Technique1
{
    pass ScreenFxPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
