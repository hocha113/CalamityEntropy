//屏幕后处理白雾:世界坐标由 uWorldMap 从 UV 线性换算,噪声锚定世界坐标
sampler uImage0 : register(s0);//捕获画面
sampler uImage1 : register(s1);//SageFogNoise(R大团 G中频 B细丝,LinearWrap)

float4 uWorldMap;//xy UV(0,0)世界坐标,zw 整屏世界尺寸(反重力 w 为负)
float4 uFog;//xy 圆心世界坐标,z 雾墙半径,w 雾浓度 0-1
float4 uFogAux;//x 1/半径,yzw 未用
float4 uDrift1;//xy 大团漂移,zw 中频漂移
float4 uDrift2;//xy 细丝漂移,zw 未用
float4 uFeel;//x 雾中反馈 0-1,y 脉动 0-1,z 屏幕宽高比,w 未用
float4 uPlayer;//xy 本地玩家世界坐标,z 1/薄雾半径,w 薄雾通透度

//暗痕四槽(起点、单位方向、撕开长度、半宽、强度)
float4 uTearX;
float4 uTearY;
float4 uTearDX;
float4 uTearDY;
float4 uTearLen;
float4 uTearW;
float4 uTearS;

//雾浪四槽(头部、航向、通道长度上限 420、强度)
float4 uWakeX;
float4 uWakeY;
float4 uWakeDX;
float4 uWakeDY;
float4 uWakeLen;
float4 uWakeS;

//底雾:x 浓度,y 受光 0-1,z 雾墙权重,w 中频噪声
float4 BaseFog(float2 world)
{
    //大团 1700px、中频 950px、细丝 520px
    float2 p1 = world * 0.000588 + uDrift1.xy;
    float2 p2 = world * 0.001053 + uDrift1.zw;
    float n1 = tex2D(uImage1, p1).r;
    float n2 = tex2D(uImage1, p2).g;
    //上方偏移 68px 采样计算受光差
    float n1up = tex2D(uImage1, p1 + float2(0.0, -0.04)).r;
    //细丝横向拉长并沿大团扭曲
    float2 warp = float2(n1 - 0.5, n2 - 0.5) * float2(0.12, 0.3);
    float n3 = tex2D(uImage1, world * float2(0.000667, 0.001923) + uDrift2.xy + warp).b;

    //雾墙边界与外深区浓度
    float dist = length(world - uFog.xy);
    float edge = dist - uFog.z + (n1 - 0.5) * 170.0 + (n2 - 0.5) * 60.0;
    float wall = smoothstep(-70.0, 100.0, edge);
    float deep = saturate(edge * 0.0025);
    float body = lerp(0.7 + 0.28 * n2, 0.95 + 0.05 * n1, deep);
    float clump = smoothstep(0.18, 0.72, n1 + deep * 0.7);
    float density = wall * body * lerp(0.5, 1.0, clump);

    //圆内靠墙薄雾
    float zone = saturate(dist * uFogAux.x);
    zone = zone * zone * zone;
    float haze = smoothstep(0.42, 0.9, n1 * 0.65 + n2 * 0.35) * 0.13 * zone;
    float strand = smoothstep(0.8, 0.97, n3) * smoothstep(0.45, 0.8, n1) * 0.12 * zone;
    float inner = haze + strand;
    density = density + inner * (1.0 - density);

    //背光压暗与墙根月光提亮
    float lit = lerp(0.45, 1.0, saturate(0.5 + (n1 - n1up) * 2.6));
    lit = lerp(lit, 0.8, deep * 0.5);
    float face = edge * 0.022 + 0.4;
    lit = saturate(lit + exp2(-face * face) * 0.15);
    return float4(density, lit, wall, n2);
}

//背光冷灰到受光冷白
float3 FogColor(float lit)
{
    return lerp(float3(0.6, 0.64, 0.74), float3(0.93, 0.945, 0.975), lit);
}

float4 PixelFunc(float2 coords : TEXCOORD0) : COLOR0
{
    float2 world = uWorldMap.xy + coords * uWorldMap.zw;

    //雾浪通道几何
    float4 hx = world.x - uWakeX;
    float4 hy = world.y - uWakeY;
    float4 fwd = hx * uWakeDX + hy * uWakeDY;
    float4 back = clamp(-fwd, 0.0, uWakeLen);
    float4 qx = hx + uWakeDX * back;
    float4 qy = hy + uWakeDY * back;
    float4 side = sqrt(qx * qx + qy * qy) + 0.001;
    float4 dh = sqrt(hx * hx + hy * hy) + 0.001;
    float4 width0 = 44.0 + back * 0.24;
    float4 refill = saturate(1.0 - back * 0.00238);
    //航线两侧推雾(仅头部后方)
    float4 sidePush = saturate(1.0 - side / (width0 * 2.4)) * refill * saturate(-fwd * 0.02) * uWakeS * 46.0;
    float2 push = float2(dot(qx / side * sidePush, 1.0), dot(qy / side * sidePush, 1.0));

    float4 fog = BaseFog(world - push);
    float density = fog.x;
    float lit = fog.y;

    //预警暗痕与暗晕
    float4 ax = world.x - uTearX;
    float4 ay = world.y - uTearY;
    float4 along = ax * uTearDX + ay * uTearDY;
    float4 h = clamp(along, 0.0, uTearLen);
    float4 px = ax - uTearDX * h;
    float4 py = ay - uTearDY * h;
    float4 d = sqrt(px * px + py * py);
    float4 taper = saturate(along * 0.011) * saturate((uTearLen - along) * 0.011);
    float4 w = max(uTearW * taper * (0.5 + fog.w), 0.5);
    float4 tear = saturate(1.0 - d / w);
    tear = tear * tear * (3.0 - 2.0 * tear) * uTearS;
    float4 halo = saturate(1.0 - d / (w * 4.0 + 26.0)) * uTearS;
    float tearSum = saturate(dot(tear, 1.0));
    float haloSum = saturate(dot(halo, 1.0));

    //雾浪通道与船首浪
    float4 width = width0 * (0.7 + 0.6 * fog.w);
    float4 chan = saturate(1.0 - side / width);
    chan = chan * chan * (3.0 - 2.0 * chan) * refill * uWakeS;
    float4 bow = exp2(-dh * dh * 0.00035) * saturate(fwd * 0.025) * uWakeS;
    float4 band = (side - width) * 0.05;
    float4 wallWave = exp2(-band * band) * refill * saturate(-fwd * 0.03) * uWakeS * 0.6;
    float chanSum = saturate(dot(chan, 1.0));
    float bowSum = saturate(dot(bow + wallWave, 1.0)) * fog.z;

    float bubble = saturate(1.0 - length(world - uPlayer.xy) * uPlayer.z);
    bubble = bubble * bubble * (3.0 - 2.0 * bubble) * uPlayer.w;
    density = density * (1.0 - 0.9 * tearSum) * (1.0 - 0.92 * chanSum) * (1.0 - bubble);
    density = density + bowSum * 0.4 * (1.0 - density);
    density = saturate(density * uFog.w);
    lit = saturate(lit * (1.0 - 0.5 * haloSum) + bowSum * 0.22);

    float4 scene = tex2D(uImage0, coords);
    float3 col = lerp(scene.rgb, FogColor(lit), density);

    //雾中边缘重影与脉动压暗
    float2 fromCenter = coords - 0.5;
    float2 ghostUv = coords + fromCenter * (0.012 + 0.014 * uFeel.y) * uFeel.x;
    float4 ghostFog = BaseFog(uWorldMap.xy + ghostUv * uWorldMap.zw);
    float3 ghostScene = tex2D(uImage0, ghostUv).rgb;
    float3 ghost = lerp(ghostScene, FogColor(ghostFog.y), saturate(ghostFog.x * uFog.w));
    float rim = saturate((length(fromCenter * float2(uFeel.z, 1.0)) - 0.3) * 2.2);
    float feel = uFeel.x * rim;
    col = lerp(col, ghost, 0.5 * feel);
    col = col * (1.0 - 0.12 * feel * uFeel.y);
    return float4(col, scene.a);
}

technique Technique1
{
    pass FogPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
