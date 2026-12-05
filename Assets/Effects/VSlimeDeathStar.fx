//死兆星的果冻躯体,ps-only;SpriteBatch 画 VoidSlime_Pale,源矩形四周各外扩几个像素,外扩那圈的 uv 落在 0..1 之外,按在界掩码当透明
//躯体:珍珠白的底子上映出贴图里那片星海,星云噪声缓缓流动着染一层虹彩,一层散列星点在里面闪
//轮廓:8 个方向取贴图 alpha,内侧一道流动的彩虹边,外侧再取一圈更远的,晕出柔和的彩虹光;白光提亮躯体但让开轮廓
//输出预乘色,躯体是真 alpha,外圈光的 alpha 为 0 等于加色;没有分支与循环
sampler uImage0 : register(s0);//VoidSlime_Pale,批次默认采样器
sampler uImage1 : register(s1);//SageFogNoise:R 大团,G 中频,B 细丝,LinearWrap

float4 uBody;//x 时间(秒),y 白光 0..1,z 一个贴图像素的 u,w 一个贴图像素的 v
float4 uLook;//x 内侧轮廓的取样半径(贴图像素),y 星点网格的列数,z 外圈光的取样半径(贴图像素),w 虹彩流速

float3 Hue(float h)
{
    return saturate(abs(frac(h + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
}

float Inside(float2 t)
{
    return step(0.0, t.x) * step(t.x, 1.0) * step(0.0, t.y) * step(t.y, 1.0);
}

float Alpha(float2 t)
{
    return tex2D(uImage0, t).a * Inside(t);
}

float Hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float4 PixelFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uBody.x;
    float glow = saturate(uBody.y);
    float4 tex = tex2D(uImage0, uv);
    float a = tex.a * Inside(uv);
    float g = dot(tex.rgb, float3(0.3, 0.59, 0.11)) / max(tex.a, 0.004);

    //轮廓:内圈 8 个方向取最小值得到内侧边,外圈 8 个方向取最大值得到外侧光
    float2 r1 = uBody.zw * uLook.x;
    float2 d1 = r1 * 0.7071;
    float amin = min(min(min(Alpha(uv + float2(r1.x, 0.0)), Alpha(uv - float2(r1.x, 0.0))),
                         min(Alpha(uv + float2(0.0, r1.y)), Alpha(uv - float2(0.0, r1.y)))),
                     min(min(Alpha(uv + d1), Alpha(uv - d1)),
                         min(Alpha(uv + float2(d1.x, -d1.y)), Alpha(uv + float2(-d1.x, d1.y)))));
    //外圈光取两圈:近的一圈半径减半,远近相加成两级渐弱,外沿不是一道硬边
    float2 r2 = uBody.zw * uLook.z;
    float2 d2 = r2 * 0.7071;
    float farMax = max(max(max(Alpha(uv + float2(r2.x, 0.0)), Alpha(uv - float2(r2.x, 0.0))),
                           max(Alpha(uv + float2(0.0, r2.y)), Alpha(uv - float2(0.0, r2.y)))),
                       max(max(Alpha(uv + d2), Alpha(uv - d2)),
                           max(Alpha(uv + float2(d2.x, -d2.y)), Alpha(uv + float2(-d2.x, d2.y)))));
    float2 r3 = r2 * 0.5;
    float2 d3 = r3 * 0.7071;
    float nearMax = max(max(max(Alpha(uv + float2(r3.x, 0.0)), Alpha(uv - float2(r3.x, 0.0))),
                            max(Alpha(uv + float2(0.0, r3.y)), Alpha(uv - float2(0.0, r3.y)))),
                        max(max(Alpha(uv + d3), Alpha(uv - d3)),
                            max(Alpha(uv + float2(d3.x, -d3.y)), Alpha(uv + float2(-d3.x, d3.y)))));
    float inner = a * (1.0 - amin);
    float outer = (1.0 - a) * (0.62 * nearMax + 0.38 * farMax);

    //彩虹绕轮廓一圈并顺着时间流动;色相按圈数取整周期,atan2 接缝两侧同色
    float2 c = (uv - 0.5) * float2(1.0, 0.68);
    float around = atan2(c.y, c.x) * 0.15915;
    float3 rim = lerp(Hue(around + t * uLook.w + (uv.x + uv.y) * 0.35), float3(1.0, 1.0, 1.0), 0.22);

    //星海:贴图灰度映到深空紫、淡紫到白,星云噪声上一层流动的虹彩
    float3 deep = float3(0.10, 0.08, 0.22);
    float3 mid = float3(0.58, 0.52, 0.88);
    float3 sea = lerp(deep, mid, smoothstep(0.08, 0.34, g));
    sea = lerp(sea, float3(1.0, 1.0, 1.0), smoothstep(0.36, 0.62, g));
    float n = tex2D(uImage1, uv * float2(1.3, 0.9) + float2(t * 0.015, -t * 0.011)).r;
    float n2 = tex2D(uImage1, uv * float2(2.1, 1.4) - float2(t * 0.009, t * 0.02)).b;
    sea += Hue(n * 0.9 + t * 0.04 + uv.x * 0.3) * (0.22 * smoothstep(0.35, 0.85, n) + 0.12 * n2);

    //散列星点:网格缓缓漂移,三成的格子里有一颗,各自按相位闪
    float grid = max(uLook.y, 1.0);
    float2 cellUv = uv * float2(grid, grid * 0.68) + float2(t * 0.06, t * 0.02);
    float2 cell = floor(cellUv);
    float h = Hash(cell);
    float2 spot = float2(frac(h * 13.7), frac(h * 7.31)) * 0.6 + 0.2;
    float dist = length(frac(cellUv) - spot);
    float twinkle = 0.55 + 0.45 * sin(t * 3.1 + h * 40.0);
    float star = (1.0 - smoothstep(0.0, 0.11, dist)) * step(0.7, h) * twinkle;

    //珍珠白的底子映出星海,白光越强越白,但轮廓那一道不吃白光
    float3 pearl = float3(0.93, 0.93, 1.0);
    float3 body = lerp(sea, pearl, 0.42 + 0.3 * glow);
    body += float3(1.0, 1.0, 1.0) * star * 0.8;
    body = lerp(body, rim * 1.15, saturate(inner * 1.1));
    body += float3(1.0, 1.0, 1.0) * glow * 0.3 * (1.0 - inner);

    float3 halo = rim * outer * (0.75 + 0.25 * sin(t * 2.3 + around * 18.85));
    float4 result = float4(body * a + halo, a);
    return result * color.a;
}

technique Technique1
{
    pass BodyPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
