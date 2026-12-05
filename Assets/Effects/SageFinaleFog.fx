//星月贤者尾杀的白雾,屏幕后处理:可见圆以外是流动的浓雾,圆内只飘细碎雾絮
//雾墙上会撕开预警暗痕(影子出发前),影子穿雾时拖出通道并在头部挤起雾浪;本地玩家身处雾中时屏幕边缘重影并随脉动明暗
//全部是算术与无条件取样,没有分支与循环;世界坐标由 uWorldMap 从 UV 线性换算,噪声锚在世界上,不随镜头游动
//只含 uniform 的运算一律在 C# 里算好再传,着色器里 uniform 只和逐像素的量相乘相加
sampler uImage0 : register(s0);//捕获下来的画面
sampler uImage1 : register(s1);//SageFogNoise:R 大团,G 中频,B 细丝,三个通道都均衡到 0..1,LinearWrap

float4 uWorldMap;//xy 是 UV(0,0) 处的世界坐标,zw 是整屏 UV 跨过的世界尺寸(重力翻转时 w 为负)
float4 uFog;//xy 圆心世界坐标,z 当前雾墙半径(涌入与消散时由 C# 推远),w 雾浓度 0..1
float4 uFogAux;//x 是 1 / 半径,yzw 未用
float4 uDrift1;//xy 大团层的漂移,zw 中频层的漂移,方向相反
float4 uDrift2;//xy 细丝层的漂移,zw 未用
float4 uFeel;//x 雾中反馈 0..1,y 脉动 0..1,z 屏幕宽高比,w 未用
float4 uPlayer;//xy 本地玩家中心的世界坐标,z 是 1 / 身边薄雾半径,w 薄雾的通透度,玩家走进雾里也看得见自己

//暗痕四槽,按槽打包成 float4 一次算完:起点、单位方向、已撕开的长度、半宽、强度
float4 uTearX;
float4 uTearY;
float4 uTearDX;
float4 uTearDY;
float4 uTearLen;
float4 uTearW;
float4 uTearS;

//雾浪四槽:影子头部、单位航向、身后通道长度(不超过 420)、强度
float4 uWakeX;
float4 uWakeY;
float4 uWakeDX;
float4 uWakeDY;
float4 uWakeLen;
float4 uWakeS;

//底雾:x 浓度,y 受光 0..1,z 雾墙存在度(墙外为 1),w 中频噪声(给暗痕撕边用)
float4 BaseFog(float2 world)
{
    //大团 1700 像素一张图、中频 950、细丝 520,一个纹素都不小于一个屏幕像素
    float2 p1 = world * 0.000588 + uDrift1.xy;
    float2 p2 = world * 0.001053 + uDrift1.zw;
    float n1 = tex2D(uImage1, p1).r;
    float n2 = tex2D(uImage1, p2).g;
    //朝月亮的方向(上方)挪 68 像素再取一次大团:上方更浓,自己就在背光面
    float n1up = tex2D(uImage1, p1 + float2(0.0, -0.04)).r;
    //细丝横向拉长约三倍,再顺着两层大团扭曲,读作被风扯长的雾缕;纵向一个纹素正好一个屏幕像素
    float2 warp = float2(n1 - 0.5, n2 - 0.5) * float2(0.12, 0.3);
    float n3 = tex2D(uImage1, world * float2(0.000667, 0.001923) + uDrift2.xy + warp).b;

    //雾墙:到圆心的距离减半径,外正内负;两层噪声把墙根推得进进出出
    float dist = length(world - uFog.xy);
    float edge = dist - uFog.z + (n1 - 0.5) * 170.0 + (n2 - 0.5) * 60.0;
    float wall = smoothstep(-70.0, 100.0, edge);
    //越往外越浓:墙根团块分明、团与团之间露缝,四百像素以外几乎不透
    float deep = saturate(edge * 0.0025);
    float body = lerp(0.7 + 0.28 * n2, 0.95 + 0.05 * n1, deep);
    float clump = smoothstep(0.18, 0.72, n1 + deep * 0.7);
    float density = wall * body * lerp(0.5, 1.0, clump);

    //圆内:靠墙一侧飘着成片的薄雾,其中只有大团偏浓处才拖出几缕细丝,圆心附近几乎干净
    float zone = saturate(dist * uFogAux.x);
    zone = zone * zone * zone;
    float haze = smoothstep(0.42, 0.9, n1 * 0.65 + n2 * 0.35) * 0.13 * zone;
    float strand = smoothstep(0.8, 0.97, n3) * smoothstep(0.45, 0.8, n1) * 0.12 * zone;
    float inner = haze + strand;
    density = density + inner * (1.0 - density);

    //受光:背光面压暗,深处趋于平均;墙根正对可见区的那一面被月光照亮一点
    float lit = lerp(0.45, 1.0, saturate(0.5 + (n1 - n1up) * 2.6));
    lit = lerp(lit, 0.8, deep * 0.5);
    float face = edge * 0.022 + 0.4;
    lit = saturate(lit + exp2(-face * face) * 0.15);
    return float4(density, lit, wall, n2);
}

//背光面是带蓝的灰,受光面是冷白;薄处也偏亮,不让墙根读成脏烟
float3 FogColor(float lit)
{
    return lerp(float3(0.6, 0.64, 0.74), float3(0.93, 0.945, 0.975), lit);
}

float4 PixelFunc(float2 coords : TEXCOORD0) : COLOR0
{
    float2 world = uWorldMap.xy + coords * uWorldMap.zw;

    //雾浪的几何先算:头部身后是一条越往后越宽、慢慢合拢的通道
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
    //影子把雾往航线两侧推开:取样点朝航线回缩,雾团看上去被挤向外面;只在头部身后推,头部前方推成整圈会读成漩涡
    float4 sidePush = saturate(1.0 - side / (width0 * 2.4)) * refill * saturate(-fwd * 0.02) * uWakeS * 46.0;
    float2 push = float2(dot(qx / side * sidePush, 1.0), dot(qy / side * sidePush, 1.0));

    float4 fog = BaseFog(world - push);
    float density = fog.x;
    float lit = fog.y;

    //暗痕:到线段的距离,两端收尖,宽度被中频噪声撕得参差;外圈一道淤青似的暗晕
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

    //通道的边被中频噪声撕得参差,头部前沿与两壁是被挤压的亮雾
    float4 width = width0 * (0.7 + 0.6 * fog.w);
    float4 chan = saturate(1.0 - side / width);
    chan = chan * chan * (3.0 - 2.0 * chan) * refill * uWakeS;
    //头部前方顶起一团更浓更亮的雾,两壁的亮雾只在头部身后,合起来是一个 V 形的船首浪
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

    //雾中反馈:屏幕边缘再叠一层沿径向错开的画面与底雾,随脉动轻轻明暗;反馈为 0 时这一层权重为 0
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
