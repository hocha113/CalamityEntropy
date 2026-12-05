//尾杀的星系,ps-only,一个 Deferred 批次画完全部星系;SpriteBatch 画一张白方块,倾角靠非等比缩放加旋转
//顶点色:r 类型((类型 + 0.5) / 5),g 种子,b 色相,a 不透明度
//类型 0 双臂旋涡,1 四臂旋涡,2 棒旋,3 椭圆,4 环状;五种都算出来按独热权重混合,不写分支
//旋臂用对数螺线 cos(m(θ - k ln r)),m 取整数,atan2 接缝两侧同值;尘埃带落在旋臂内侧,是真 alpha 的暗带
//输出预乘色:发光的部分 rgb 叠亮,尘埃带挡住身后的东西;没有分支与循环
sampler uImage0 : register(s0);//白方块,不取样
sampler uImage1 : register(s1);//SageFogNoise:R 大团,G 中频,B 细丝,LinearWrap

float4 uGalaxy;//x 时间(秒),yzw 未用

float3 Hue(float h)
{
    return saturate(abs(frac(h + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
}

float Hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float4 PixelFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float type = color.r * 5.0;
    float w0 = saturate(1.0 - abs(type - 0.5));
    float w1 = saturate(1.0 - abs(type - 1.5));
    float w2 = saturate(1.0 - abs(type - 2.5));
    float w3 = saturate(1.0 - abs(type - 3.5));
    float w4 = saturate(1.0 - abs(type - 4.5));
    float seed = color.g;
    float hue = color.b;

    //星系自己的旋转系,臂、棒、团块都跟着转;转速与初相按种子错开
    float2 p = uv * 2.0 - 1.0;
    float r = length(p);
    float spin = uGalaxy.x * (0.1 + 0.16 * seed) + seed * 6.2832;
    float cs = cos(spin);
    float sn = sin(spin);
    float2 q = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
    float theta = atan2(q.y, q.x);
    float lr = log(max(r, 0.02));
    float warp = tex2D(uImage1, q * 0.45 + seed * 3.7).g - 0.5;
    //星团取大团通道的高频,出来是一颗颗团块;细丝通道会画成电纹
    float clumpNoise = tex2D(uImage1, q * 2.6 + seed * 5.3).r;
    float edge = 1.0 - smoothstep(0.7, 1.0, r);
    float away = smoothstep(0.05, 0.2, r);

    //公用的星核、指数盘与外晕
    float bulge = exp(-r * r / 0.01);
    float disk = exp(-r * 3.4);
    float halo = exp(-r * 2.2);

    //旋涡:k 是螺距,臂的相位里掺一点噪声,臂不是死板的螺线
    float k = 2.0 + 1.4 * seed;
    float ph = theta - k * lr + warp * 0.7;
    float arm2 = pow(0.5 + 0.5 * cos(2.0 * ph), 3.0);
    float arm4 = pow(0.5 + 0.5 * cos(4.0 * (theta - k * 0.75 * lr + warp * 0.5)), 4.0);
    float dust2 = pow(0.5 + 0.5 * cos(2.0 * ph - 0.85), 8.0);
    float dust4 = pow(0.5 + 0.5 * cos(4.0 * (theta - k * 0.75 * lr + warp * 0.5) - 0.9), 9.0);

    //棒旋:一根沿 x 的棒,两条臂从棒的两端甩出去
    float bar = exp(-(q.x * q.x / 0.075 + q.y * q.y / 0.0035));
    float phb = theta - k * (lr - log(0.3)) + warp * 0.5;
    float armB = pow(0.5 + 0.5 * cos(2.0 * phb), 3.5) * smoothstep(0.2, 0.36, r);
    float dustB = pow(0.5 + 0.5 * cos(2.0 * phb - 0.8), 8.0) * smoothstep(0.24, 0.4, r);

    //椭圆:平滑的光度剖面加一层宽的包层,几乎没有结构,零星几颗球状星团
    float ell = exp(-pow(r / 0.55, 0.8) * 2.6) + 0.35 * exp(-r * 2.4);

    //环状:略微扭曲的亮环,环上有团块,中间一个小星核,环内几道淡淡的辐条
    float ringR = 0.56 + 0.035 * sin(theta * 3.0 + seed * 6.2832) + 0.02 * warp;
    float ring = exp(-(r - ringR) * (r - ringR) / 0.0035);
    float spokes = pow(0.5 + 0.5 * cos(theta * 8.0 + warp), 10.0) * smoothstep(0.08, 0.3, r) * (1.0 - smoothstep(0.42, 0.54, r));

    float armMask = w0 * arm2 + w1 * arm4 + w2 * armB;
    //尘埃带压在内盘最亮的那一段上才看得出来
    float dustMask = (w0 * dust2 + w1 * dust4 + w2 * dustB) * (disk * 1.7 + halo * 0.3) * away;
    float clumps = smoothstep(0.58, 0.8, clumpNoise) * (armMask * armMask * disk * away * 2.6 + w4 * ring);

    float3 tint = lerp(Hue(hue), float3(1.0, 1.0, 1.0), 0.45);
    float3 young = lerp(Hue(hue + 0.08), float3(0.82, 0.9, 1.0), 0.55);
    float3 warm = float3(1.0, 0.9, 0.74);
    float3 gold = lerp(float3(1.0, 0.82, 0.55), Hue(hue), 0.22);

    float spiralLight = disk * (0.3 + 1.5 * armMask * away) * (w0 + w1 + w2);
    float barLight = bar * 1.3 * w2;
    float ellLight = ell * 1.25 * w3;
    float ringLight = (ring * 1.2 + spokes * 0.25 + exp(-r * r / 0.006) * 0.9 + halo * 0.12) * w4;

    float3 emit = tint * spiralLight + warm * (barLight + bulge * (1.1 - 0.4 * w4)) + gold * ellLight + tint * ringLight;
    emit += young * clumps * 1.2;
    emit += tint * halo * 0.22 * (1.0 - w4);

    //盘面里散着的细碎星点
    float2 cellUv = q * 15.0 + seed * 17.0;
    float h = Hash(floor(cellUv));
    float2 spot = float2(frac(h * 13.7), frac(h * 7.31)) * 0.6 + 0.2;
    float speck = (1.0 - smoothstep(0.0, 0.16, length(frac(cellUv) - spot))) * step(0.8, h) * (halo + ell * w3);
    emit += float3(1.0, 1.0, 1.0) * speck * (0.5 + 0.5 * sin(uGalaxy.x * 2.7 + h * 30.0));

    float dust = saturate(dustMask * 1.5);
    emit *= 1.0 - dust * 0.9;
    float lum = dot(emit, float3(0.3, 0.59, 0.11));
    float alpha = saturate(dust * 0.8 + lum * 0.3);
    return float4(emit, alpha) * (edge * color.a);
}

technique Technique1
{
    pass GalaxyPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
