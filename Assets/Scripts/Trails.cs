#if CAMPUS_QA
using UnityEngine;

// Feet are in Unity world metres. Capsule movement samples the path in both directions.
public static class Trails {
    public static readonly string[] Names = {
        "A3 · 行政楼来向左转中段外廊",
        "A3 · 直行短廊后右转东段",
        "A3 · 左上半层过连桥到 B3",
        "A3 · 右下半层过连桥到 B2",
        "鹿鸣湖 · 折桥西端至东端",
        "紫藤廊 · 通口跨路东西接合",
        "紫藤廊 · 砖缝及侧向沥青",
        "宣德亭 · 南阶到湖面观景口",
        "宣德亭 · 转过藤椅和石凳",
        "亭前 · 白桥",
        "实验楼 · 南门地面梯",
        "实验楼 · 1 层南北纵廊 -135.53",
        "实验楼 · 1 层南北纵廊 -89",
        "实验楼 · 北排 1 层横廊",
        "实验楼 · 北排 1 层 南1 门与桌后",
        "实验楼 · 北排 1 层 南2 门与桌后",
        "实验楼 · 北排 1 层 南3 门与桌后",
        "实验楼 · 北排 1 层 南4 门与桌后",
        "实验楼 · 北排 1 层 北1 门与桌后",
        "实验楼 · 北排 1 层 北2 门与桌后",
        "实验楼 · 北排 1 层 北3 门与桌后",
        "实验楼 · 北排 1 层 北4 门与桌后",
        "实验楼 · 中排 1 层横廊",
        "实验楼 · 中排 1 层 南1 门与桌后",
        "实验楼 · 中排 1 层 南2 门与桌后",
        "实验楼 · 中排 1 层 南3 门与桌后",
        "实验楼 · 中排 1 层 南4 门与桌后",
        "实验楼 · 中排 1 层 北1 门与桌后",
        "实验楼 · 中排 1 层 北2 门与桌后",
        "实验楼 · 中排 1 层 北3 门与桌后",
        "实验楼 · 中排 1 层 北4 门与桌后",
        "实验楼 · 南排 1 层横廊",
        "实验楼 · 南排 1 层 南1 门与桌后",
        "实验楼 · 南排 1 层 南2 门与桌后",
        "实验楼 · 南排 1 层 南3 门与桌后",
        "实验楼 · 南排 1 层 南4 门与桌后",
        "实验楼 · 南排 1 层 北1 门与桌后",
        "实验楼 · 南排 1 层 北2 门与桌后",
        "实验楼 · 南排 1 层 北3 门与桌后",
        "实验楼 · 南排 1 层 北4 门与桌后",
        "实验楼 · 2 层南北纵廊 -135.53",
        "实验楼 · 2 层南北纵廊 -89",
        "实验楼 · 北排 2 层横廊",
        "实验楼 · 北排 2 层 南1 门与桌后",
        "实验楼 · 北排 2 层 南2 门与桌后",
        "实验楼 · 北排 2 层 南3 门与桌后",
        "实验楼 · 北排 2 层 南4 门与桌后",
        "实验楼 · 北排 2 层 北1 门与桌后",
        "实验楼 · 北排 2 层 北2 门与桌后",
        "实验楼 · 北排 2 层 北3 门与桌后",
        "实验楼 · 北排 2 层 北4 门与桌后",
        "实验楼 · 中排 2 层横廊",
        "实验楼 · 中排 2 层 南1 门与桌后",
        "实验楼 · 中排 2 层 南2 门与桌后",
        "实验楼 · 中排 2 层 南3 门与桌后",
        "实验楼 · 中排 2 层 南4 门与桌后",
        "实验楼 · 中排 2 层 北1 门与桌后",
        "实验楼 · 中排 2 层 北2 门与桌后",
        "实验楼 · 中排 2 层 北3 门与桌后",
        "实验楼 · 中排 2 层 北4 门与桌后",
        "实验楼 · 南排 2 层横廊",
        "实验楼 · 南排 2 层 南1 门与桌后",
        "实验楼 · 南排 2 层 南2 门与桌后",
        "实验楼 · 南排 2 层 南3 门与桌后",
        "实验楼 · 南排 2 层 南4 门与桌后",
        "实验楼 · 南排 2 层 北1 门与桌后",
        "实验楼 · 南排 2 层 北2 门与桌后",
        "实验楼 · 南排 2 层 北3 门与桌后",
        "实验楼 · 南排 2 层 北4 门与桌后",
        "实验楼 · 3 层南北纵廊 -135.53",
        "实验楼 · 3 层南北纵廊 -89",
        "实验楼 · 北排 3 层横廊",
        "实验楼 · 北排 3 层 南1 门与桌后",
        "实验楼 · 北排 3 层 南2 门与桌后",
        "实验楼 · 北排 3 层 南3 门与桌后",
        "实验楼 · 北排 3 层 南4 门与桌后",
        "实验楼 · 北排 3 层 北1 门与桌后",
        "实验楼 · 北排 3 层 北2 门与桌后",
        "实验楼 · 北排 3 层 北3 门与桌后",
        "实验楼 · 北排 3 层 北4 门与桌后",
        "实验楼 · 中排 3 层横廊",
        "实验楼 · 中排 3 层 南1 门与桌后",
        "实验楼 · 中排 3 层 南2 门与桌后",
        "实验楼 · 中排 3 层 南3 门与桌后",
        "实验楼 · 中排 3 层 南4 门与桌后",
        "实验楼 · 中排 3 层 北1 门与桌后",
        "实验楼 · 中排 3 层 北2 门与桌后",
        "实验楼 · 中排 3 层 北3 门与桌后",
        "实验楼 · 中排 3 层 北4 门与桌后",
        "实验楼 · 南排 3 层横廊",
        "实验楼 · 南排 3 层 南1 门与桌后",
        "实验楼 · 南排 3 层 南2 门与桌后",
        "实验楼 · 南排 3 层 南3 门与桌后",
        "实验楼 · 南排 3 层 南4 门与桌后",
        "实验楼 · 南排 3 层 北1 门与桌后",
        "实验楼 · 南排 3 层 北2 门与桌后",
        "实验楼 · 南排 3 层 北3 门与桌后",
        "实验楼 · 南排 3 层 北4 门与桌后",
        "实验楼 · 4 层南北纵廊 -135.53",
        "实验楼 · 4 层南北纵廊 -89",
        "实验楼 · 北排 4 层横廊",
        "实验楼 · 北排 4 层 南1 门与桌后",
        "实验楼 · 北排 4 层 南2 门与桌后",
        "实验楼 · 北排 4 层 南3 门与桌后",
        "实验楼 · 北排 4 层 南4 门与桌后",
        "实验楼 · 北排 4 层 北1 门与桌后",
        "实验楼 · 北排 4 层 北2 门与桌后",
        "实验楼 · 北排 4 层 北3 门与桌后",
        "实验楼 · 北排 4 层 北4 门与桌后",
        "实验楼 · 中排 4 层横廊",
        "实验楼 · 中排 4 层 南1 门与桌后",
        "实验楼 · 中排 4 层 南2 门与桌后",
        "实验楼 · 中排 4 层 南3 门与桌后",
        "实验楼 · 中排 4 层 南4 门与桌后",
        "实验楼 · 中排 4 层 北1 门与桌后",
        "实验楼 · 中排 4 层 北2 门与桌后",
        "实验楼 · 中排 4 层 北3 门与桌后",
        "实验楼 · 中排 4 层 北4 门与桌后",
        "实验楼 · 南排 4 层横廊",
        "实验楼 · 南排 4 层 南1 门与桌后",
        "实验楼 · 南排 4 层 南2 门与桌后",
        "实验楼 · 南排 4 层 南3 门与桌后",
        "实验楼 · 南排 4 层 南4 门与桌后",
        "实验楼 · 南排 4 层 北1 门与桌后",
        "实验楼 · 南排 4 层 北2 门与桌后",
        "实验楼 · 南排 4 层 北3 门与桌后",
        "实验楼 · 南排 4 层 北4 门与桌后",
        "实验楼 · 北排 西梯一至四层",
        "实验楼 · 北排 东梯一至四层",
        "实验楼 · 中排 西梯一至四层",
        "实验楼 · 中排 东梯一至四层",
        "实验楼 · 南排 西梯一至四层",
        "实验楼 · 南排 东梯一至四层",
        "白塔 · 旋梯至蓝门天桥",
        "白塔 · 一楼两门互通",
        "艺术中心 · 西侧台阶上场",
        "艺术中心 · 西侧台门经幕后上场",
        "艺术中心 · 东侧台阶上场",
        "艺术中心 · 东侧台门经幕后上场",
    };
    public static readonly Vector3[][] Paths = {
        // A3 · 行政楼来向左转中段外廊
        new Vector3[] {
            new Vector3(17.143f, 7.6f, -14.55f),
            new Vector3(17.143f, 7.6f, -3.882f),
            new Vector3(-13.112f, 7.6f, -3.882f),
        },
        // A3 · 直行短廊后右转东段
        new Vector3[] {
            new Vector3(16.875f, 7.6f, -9.352f),
            new Vector3(16.875f, 7.6f, 3.918f),
            new Vector3(34.433f, 7.6f, 3.918f),
        },
        // A3 · 左上半层过连桥到 B3
        new Vector3[] {
            new Vector3(16.875f, 7.6f, -3.648f),
            new Vector3(16.875f, 7.6f, 3.34f),
            new Vector3(15.9f, 7.6f, 4.24f),
            new Vector3(15.9f, 7.6f, 5.36f),
            new Vector3(15.9f, 7.7727f, 5.74f),
            new Vector3(15.9f, 7.9455f, 6.02f),
            new Vector3(15.9f, 8.1182f, 6.3f),
            new Vector3(15.9f, 8.2909f, 6.58f),
            new Vector3(15.9f, 8.4636f, 6.86f),
            new Vector3(15.9f, 8.6364f, 7.14f),
            new Vector3(15.9f, 8.8091f, 7.42f),
            new Vector3(15.9f, 8.9818f, 7.7f),
            new Vector3(15.9f, 9.1545f, 7.98f),
            new Vector3(15.9f, 9.3273f, 8.26f),
            new Vector3(15.9f, 9.5f, 8.54f),
            new Vector3(15.9f, 9.5f, 9.26f),
            new Vector3(16.86f, 9.5f, 9.86f),
            new Vector3(16.86f, 9.5f, 10.959f),
            new Vector3(16.86f, 9.5f, 38.153f),
            new Vector3(24.77f, 9.5f, 38.153f),
        },
        // A3 · 右下半层过连桥到 B2
        new Vector3[] {
            new Vector3(16.875f, 7.6f, -3.648f),
            new Vector3(16.875f, 7.6f, 3.34f),
            new Vector3(17.82f, 7.6f, 4.24f),
            new Vector3(17.82f, 7.6f, 5.36f),
            new Vector3(17.82f, 7.6f, 5.74f),
            new Vector3(17.82f, 7.4273f, 6.02f),
            new Vector3(17.82f, 7.2545f, 6.3f),
            new Vector3(17.82f, 7.0818f, 6.58f),
            new Vector3(17.82f, 6.9091f, 6.86f),
            new Vector3(17.82f, 6.7364f, 7.14f),
            new Vector3(17.82f, 6.5636f, 7.42f),
            new Vector3(17.82f, 6.3909f, 7.7f),
            new Vector3(17.82f, 6.2182f, 7.98f),
            new Vector3(17.82f, 6.0455f, 8.26f),
            new Vector3(17.82f, 5.8727f, 8.54f),
            new Vector3(17.82f, 5.7f, 9.26f),
            new Vector3(16.86f, 5.7f, 9.86f),
            new Vector3(16.86f, 5.7f, 10.959f),
            new Vector3(16.86f, 5.7f, 38.153f),
            new Vector3(24.77f, 5.7f, 38.153f),
        },
        // 鹿鸣湖 · 折桥西端至东端
        new Vector3[] {
            new Vector3(24.07f, -0.119f, -213.07f),
            new Vector3(27.6f, -0.119f, -213.31f),
            new Vector3(31.51f, -0.119f, -213.31f),
            new Vector3(33.82f, -0.119f, -213.07f),
            new Vector3(33.82f, -0.119f, -218.14f),
            new Vector3(38.56f, -0.119f, -218.14f),
            new Vector3(38.56f, -0.119f, -220.83f),
            new Vector3(41.35f, -0.119f, -223.62f),
            new Vector3(52.67f, -0.119f, -223.62f),
            new Vector3(52.67f, -0.119f, -227.36f),
            new Vector3(56.32f, -0.119f, -227.36f),
            new Vector3(56.32f, -0.119f, -230.33f),
            new Vector3(58.71f, -0.119f, -232.72f),
            new Vector3(64.33f, -0.119f, -232.72f),
            new Vector3(64.33f, -0.119f, -236.63f),
            new Vector3(71.12f, -0.119f, -236.63f),
        },
        // 紫藤廊 · 通口跨路东西接合
        new Vector3[] {
            new Vector3(107.42f, -0.295f, 20.21f),
            new Vector3(111.9f, -0.295f, 20.21f),
            new Vector3(116.397f, -0.42f, 20.21f),
            new Vector3(118.51f, -0.42f, 20.21f),
            new Vector3(120.49f, -0.406f, 20.21f),
        },
        // 紫藤廊 · 砖缝及侧向沥青
        new Vector3[] {
            new Vector3(116.47f, -0.42f, 10.311f),
            new Vector3(116.47f, -0.42f, 23.266f),
        },
        // 宣德亭 · 南阶到湖面观景口
        new Vector3[] {
            new Vector3(42.5f, -0.105f, -236.68f),
            new Vector3(42.5f, -0.105f, -234.96f),
            new Vector3(42.5f, 0.881f, -233.026f),
            new Vector3(42.5f, 0.881f, -231.377f),
            new Vector3(42.994f, 0.881f, -231.377f),
            new Vector3(42.994f, 0.881f, -226.835f),
        },
        // 宣德亭 · 转过藤椅和石凳
        new Vector3[] {
            new Vector3(39.525f, 0.881f, -231.377f),
            new Vector3(45.421f, 0.881f, -231.377f),
            new Vector3(45.421f, 0.881f, -227.907f),
            new Vector3(39.525f, 0.881f, -227.907f),
            new Vector3(39.525f, 0.881f, -231.377f),
        },
        // 亭前 · 白桥
        new Vector3[] {
            new Vector3(41.437f, -0.119f, -223.62f),
            new Vector3(51.94f, -0.119f, -223.62f),
        },
        // 实验楼 · 南门地面梯
        new Vector3[] {
            new Vector3(-89f, -0.45f, -129.5f),
            new Vector3(-89f, -0.45f, -128.6f),
            new Vector3(-89f, 1.9f, -123.9f),
            new Vector3(-89f, 1.9f, -116f),
        },
        // 实验楼 · 1 层南北纵廊 -135.53
        new Vector3[] {
            new Vector3(-135.53f, 1.9f, -46f),
            new Vector3(-135.53f, 1.9f, -116f),
        },
        // 实验楼 · 1 层南北纵廊 -89
        new Vector3[] {
            new Vector3(-89f, 1.9f, -46f),
            new Vector3(-89f, 1.9f, -116f),
        },
        // 实验楼 · 北排 1 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 1.9f, -46f),
            new Vector3(-77.82f, 1.9f, -46f),
        },
        // 实验楼 · 北排 1 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 1.9f, -46f),
            new Vector3(-132.495f, 1.9f, -50.766f),
            new Vector3(-123.915f, 1.9f, -50.766f),
        },
        // 实验楼 · 北排 1 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -46f),
            new Vector3(-121.773f, 1.9f, -50.766f),
            new Vector3(-113.193f, 1.9f, -50.766f),
        },
        // 实验楼 · 北排 1 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -46f),
            new Vector3(-111.051f, 1.9f, -50.766f),
            new Vector3(-102.471f, 1.9f, -50.766f),
        },
        // 实验楼 · 北排 1 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -46f),
            new Vector3(-100.329f, 1.9f, -50.766f),
            new Vector3(-91.749f, 1.9f, -50.766f),
        },
        // 实验楼 · 北排 1 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 1.9f, -46f),
            new Vector3(-127.134f, 1.9f, -41.234f),
        },
        // 实验楼 · 北排 1 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -46f),
            new Vector3(-121.773f, 1.9f, -41.234f),
            new Vector3(-113.193f, 1.9f, -41.234f),
        },
        // 实验楼 · 北排 1 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -46f),
            new Vector3(-111.051f, 1.9f, -41.234f),
            new Vector3(-102.471f, 1.9f, -41.234f),
        },
        // 实验楼 · 北排 1 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -46f),
            new Vector3(-100.329f, 1.9f, -41.234f),
            new Vector3(-91.749f, 1.9f, -41.234f),
        },
        // 实验楼 · 中排 1 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 1.9f, -81f),
            new Vector3(-77.82f, 1.9f, -81f),
        },
        // 实验楼 · 中排 1 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 1.9f, -81f),
            new Vector3(-132.495f, 1.9f, -85.766f),
            new Vector3(-123.915f, 1.9f, -85.766f),
        },
        // 实验楼 · 中排 1 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -81f),
            new Vector3(-121.773f, 1.9f, -85.766f),
            new Vector3(-113.193f, 1.9f, -85.766f),
        },
        // 实验楼 · 中排 1 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -81f),
            new Vector3(-111.051f, 1.9f, -85.766f),
            new Vector3(-102.471f, 1.9f, -85.766f),
        },
        // 实验楼 · 中排 1 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -81f),
            new Vector3(-100.329f, 1.9f, -85.766f),
            new Vector3(-91.749f, 1.9f, -85.766f),
        },
        // 实验楼 · 中排 1 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 1.9f, -81f),
            new Vector3(-127.134f, 1.9f, -76.234f),
        },
        // 实验楼 · 中排 1 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -81f),
            new Vector3(-121.773f, 1.9f, -76.234f),
            new Vector3(-113.193f, 1.9f, -76.234f),
        },
        // 实验楼 · 中排 1 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -81f),
            new Vector3(-111.051f, 1.9f, -76.234f),
            new Vector3(-102.471f, 1.9f, -76.234f),
        },
        // 实验楼 · 中排 1 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -81f),
            new Vector3(-100.329f, 1.9f, -76.234f),
            new Vector3(-91.749f, 1.9f, -76.234f),
        },
        // 实验楼 · 南排 1 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 1.9f, -116f),
            new Vector3(-77.82f, 1.9f, -116f),
        },
        // 实验楼 · 南排 1 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 1.9f, -116f),
            new Vector3(-132.495f, 1.9f, -120.766f),
            new Vector3(-123.915f, 1.9f, -120.766f),
        },
        // 实验楼 · 南排 1 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -116f),
            new Vector3(-121.773f, 1.9f, -120.766f),
            new Vector3(-113.193f, 1.9f, -120.766f),
        },
        // 实验楼 · 南排 1 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -116f),
            new Vector3(-111.051f, 1.9f, -120.766f),
            new Vector3(-102.471f, 1.9f, -120.766f),
        },
        // 实验楼 · 南排 1 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -116f),
            new Vector3(-100.329f, 1.9f, -120.766f),
            new Vector3(-91.749f, 1.9f, -120.766f),
        },
        // 实验楼 · 南排 1 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 1.9f, -116f),
            new Vector3(-127.134f, 1.9f, -111.234f),
        },
        // 实验楼 · 南排 1 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 1.9f, -116f),
            new Vector3(-121.773f, 1.9f, -111.234f),
            new Vector3(-113.193f, 1.9f, -111.234f),
        },
        // 实验楼 · 南排 1 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 1.9f, -116f),
            new Vector3(-111.051f, 1.9f, -111.234f),
            new Vector3(-102.471f, 1.9f, -111.234f),
        },
        // 实验楼 · 南排 1 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 1.9f, -116f),
            new Vector3(-100.329f, 1.9f, -111.234f),
            new Vector3(-91.749f, 1.9f, -111.234f),
        },
        // 实验楼 · 2 层南北纵廊 -135.53
        new Vector3[] {
            new Vector3(-135.53f, 5.7f, -46f),
            new Vector3(-135.53f, 5.7f, -116f),
        },
        // 实验楼 · 2 层南北纵廊 -89
        new Vector3[] {
            new Vector3(-89f, 5.7f, -46f),
            new Vector3(-89f, 5.7f, -116f),
        },
        // 实验楼 · 北排 2 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 5.7f, -46f),
            new Vector3(-77.82f, 5.7f, -46f),
        },
        // 实验楼 · 北排 2 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 5.7f, -46f),
            new Vector3(-132.495f, 5.7f, -50.766f),
            new Vector3(-123.915f, 5.7f, -50.766f),
        },
        // 实验楼 · 北排 2 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -46f),
            new Vector3(-121.773f, 5.7f, -50.766f),
            new Vector3(-113.193f, 5.7f, -50.766f),
        },
        // 实验楼 · 北排 2 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -46f),
            new Vector3(-111.051f, 5.7f, -50.766f),
            new Vector3(-102.471f, 5.7f, -50.766f),
        },
        // 实验楼 · 北排 2 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -46f),
            new Vector3(-100.329f, 5.7f, -50.766f),
            new Vector3(-91.749f, 5.7f, -50.766f),
        },
        // 实验楼 · 北排 2 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 5.7f, -46f),
            new Vector3(-127.134f, 5.7f, -41.234f),
        },
        // 实验楼 · 北排 2 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -46f),
            new Vector3(-121.773f, 5.7f, -41.234f),
            new Vector3(-113.193f, 5.7f, -41.234f),
        },
        // 实验楼 · 北排 2 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -46f),
            new Vector3(-111.051f, 5.7f, -41.234f),
            new Vector3(-102.471f, 5.7f, -41.234f),
        },
        // 实验楼 · 北排 2 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -46f),
            new Vector3(-100.329f, 5.7f, -41.234f),
            new Vector3(-91.749f, 5.7f, -41.234f),
        },
        // 实验楼 · 中排 2 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 5.7f, -81f),
            new Vector3(-77.82f, 5.7f, -81f),
        },
        // 实验楼 · 中排 2 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 5.7f, -81f),
            new Vector3(-132.495f, 5.7f, -85.766f),
            new Vector3(-123.915f, 5.7f, -85.766f),
        },
        // 实验楼 · 中排 2 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -81f),
            new Vector3(-121.773f, 5.7f, -85.766f),
            new Vector3(-113.193f, 5.7f, -85.766f),
        },
        // 实验楼 · 中排 2 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -81f),
            new Vector3(-111.051f, 5.7f, -85.766f),
            new Vector3(-102.471f, 5.7f, -85.766f),
        },
        // 实验楼 · 中排 2 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -81f),
            new Vector3(-100.329f, 5.7f, -85.766f),
            new Vector3(-91.749f, 5.7f, -85.766f),
        },
        // 实验楼 · 中排 2 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 5.7f, -81f),
            new Vector3(-127.134f, 5.7f, -76.234f),
        },
        // 实验楼 · 中排 2 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -81f),
            new Vector3(-121.773f, 5.7f, -76.234f),
            new Vector3(-113.193f, 5.7f, -76.234f),
        },
        // 实验楼 · 中排 2 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -81f),
            new Vector3(-111.051f, 5.7f, -76.234f),
            new Vector3(-102.471f, 5.7f, -76.234f),
        },
        // 实验楼 · 中排 2 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -81f),
            new Vector3(-100.329f, 5.7f, -76.234f),
            new Vector3(-91.749f, 5.7f, -76.234f),
        },
        // 实验楼 · 南排 2 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 5.7f, -116f),
            new Vector3(-77.82f, 5.7f, -116f),
        },
        // 实验楼 · 南排 2 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 5.7f, -116f),
            new Vector3(-132.495f, 5.7f, -120.766f),
            new Vector3(-123.915f, 5.7f, -120.766f),
        },
        // 实验楼 · 南排 2 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -116f),
            new Vector3(-121.773f, 5.7f, -120.766f),
            new Vector3(-113.193f, 5.7f, -120.766f),
        },
        // 实验楼 · 南排 2 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -116f),
            new Vector3(-111.051f, 5.7f, -120.766f),
            new Vector3(-102.471f, 5.7f, -120.766f),
        },
        // 实验楼 · 南排 2 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -116f),
            new Vector3(-100.329f, 5.7f, -120.766f),
            new Vector3(-91.749f, 5.7f, -120.766f),
        },
        // 实验楼 · 南排 2 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 5.7f, -116f),
            new Vector3(-127.134f, 5.7f, -111.234f),
        },
        // 实验楼 · 南排 2 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 5.7f, -116f),
            new Vector3(-121.773f, 5.7f, -111.234f),
            new Vector3(-113.193f, 5.7f, -111.234f),
        },
        // 实验楼 · 南排 2 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 5.7f, -116f),
            new Vector3(-111.051f, 5.7f, -111.234f),
            new Vector3(-102.471f, 5.7f, -111.234f),
        },
        // 实验楼 · 南排 2 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 5.7f, -116f),
            new Vector3(-100.329f, 5.7f, -111.234f),
            new Vector3(-91.749f, 5.7f, -111.234f),
        },
        // 实验楼 · 3 层南北纵廊 -135.53
        new Vector3[] {
            new Vector3(-135.53f, 9.5f, -46f),
            new Vector3(-135.53f, 9.5f, -116f),
        },
        // 实验楼 · 3 层南北纵廊 -89
        new Vector3[] {
            new Vector3(-89f, 9.5f, -46f),
            new Vector3(-89f, 9.5f, -116f),
        },
        // 实验楼 · 北排 3 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 9.5f, -46f),
            new Vector3(-77.82f, 9.5f, -46f),
        },
        // 实验楼 · 北排 3 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 9.5f, -46f),
            new Vector3(-132.495f, 9.5f, -50.766f),
            new Vector3(-123.915f, 9.5f, -50.766f),
        },
        // 实验楼 · 北排 3 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -46f),
            new Vector3(-121.773f, 9.5f, -50.766f),
            new Vector3(-113.193f, 9.5f, -50.766f),
        },
        // 实验楼 · 北排 3 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -46f),
            new Vector3(-111.051f, 9.5f, -50.766f),
            new Vector3(-102.471f, 9.5f, -50.766f),
        },
        // 实验楼 · 北排 3 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -46f),
            new Vector3(-100.329f, 9.5f, -50.766f),
            new Vector3(-91.749f, 9.5f, -50.766f),
        },
        // 实验楼 · 北排 3 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 9.5f, -46f),
            new Vector3(-127.134f, 9.5f, -41.234f),
        },
        // 实验楼 · 北排 3 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -46f),
            new Vector3(-121.773f, 9.5f, -41.234f),
            new Vector3(-113.193f, 9.5f, -41.234f),
        },
        // 实验楼 · 北排 3 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -46f),
            new Vector3(-111.051f, 9.5f, -41.234f),
            new Vector3(-102.471f, 9.5f, -41.234f),
        },
        // 实验楼 · 北排 3 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -46f),
            new Vector3(-100.329f, 9.5f, -41.234f),
            new Vector3(-91.749f, 9.5f, -41.234f),
        },
        // 实验楼 · 中排 3 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 9.5f, -81f),
            new Vector3(-77.82f, 9.5f, -81f),
        },
        // 实验楼 · 中排 3 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 9.5f, -81f),
            new Vector3(-132.495f, 9.5f, -85.766f),
            new Vector3(-123.915f, 9.5f, -85.766f),
        },
        // 实验楼 · 中排 3 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -81f),
            new Vector3(-121.773f, 9.5f, -85.766f),
            new Vector3(-113.193f, 9.5f, -85.766f),
        },
        // 实验楼 · 中排 3 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -81f),
            new Vector3(-111.051f, 9.5f, -85.766f),
            new Vector3(-102.471f, 9.5f, -85.766f),
        },
        // 实验楼 · 中排 3 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -81f),
            new Vector3(-100.329f, 9.5f, -85.766f),
            new Vector3(-91.749f, 9.5f, -85.766f),
        },
        // 实验楼 · 中排 3 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 9.5f, -81f),
            new Vector3(-127.134f, 9.5f, -76.234f),
        },
        // 实验楼 · 中排 3 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -81f),
            new Vector3(-121.773f, 9.5f, -76.234f),
            new Vector3(-113.193f, 9.5f, -76.234f),
        },
        // 实验楼 · 中排 3 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -81f),
            new Vector3(-111.051f, 9.5f, -76.234f),
            new Vector3(-102.471f, 9.5f, -76.234f),
        },
        // 实验楼 · 中排 3 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -81f),
            new Vector3(-100.329f, 9.5f, -76.234f),
            new Vector3(-91.749f, 9.5f, -76.234f),
        },
        // 实验楼 · 南排 3 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 9.5f, -116f),
            new Vector3(-77.82f, 9.5f, -116f),
        },
        // 实验楼 · 南排 3 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 9.5f, -116f),
            new Vector3(-132.495f, 9.5f, -120.766f),
            new Vector3(-123.915f, 9.5f, -120.766f),
        },
        // 实验楼 · 南排 3 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -116f),
            new Vector3(-121.773f, 9.5f, -120.766f),
            new Vector3(-113.193f, 9.5f, -120.766f),
        },
        // 实验楼 · 南排 3 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -116f),
            new Vector3(-111.051f, 9.5f, -120.766f),
            new Vector3(-102.471f, 9.5f, -120.766f),
        },
        // 实验楼 · 南排 3 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -116f),
            new Vector3(-100.329f, 9.5f, -120.766f),
            new Vector3(-91.749f, 9.5f, -120.766f),
        },
        // 实验楼 · 南排 3 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 9.5f, -116f),
            new Vector3(-127.134f, 9.5f, -111.234f),
        },
        // 实验楼 · 南排 3 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 9.5f, -116f),
            new Vector3(-121.773f, 9.5f, -111.234f),
            new Vector3(-113.193f, 9.5f, -111.234f),
        },
        // 实验楼 · 南排 3 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 9.5f, -116f),
            new Vector3(-111.051f, 9.5f, -111.234f),
            new Vector3(-102.471f, 9.5f, -111.234f),
        },
        // 实验楼 · 南排 3 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 9.5f, -116f),
            new Vector3(-100.329f, 9.5f, -111.234f),
            new Vector3(-91.749f, 9.5f, -111.234f),
        },
        // 实验楼 · 4 层南北纵廊 -135.53
        new Vector3[] {
            new Vector3(-135.53f, 13.3f, -46f),
            new Vector3(-135.53f, 13.3f, -116f),
        },
        // 实验楼 · 4 层南北纵廊 -89
        new Vector3[] {
            new Vector3(-89f, 13.3f, -46f),
            new Vector3(-89f, 13.3f, -116f),
        },
        // 实验楼 · 北排 4 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 13.3f, -46f),
            new Vector3(-77.82f, 13.3f, -46f),
        },
        // 实验楼 · 北排 4 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 13.3f, -46f),
            new Vector3(-132.495f, 13.3f, -50.766f),
            new Vector3(-123.915f, 13.3f, -50.766f),
        },
        // 实验楼 · 北排 4 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -46f),
            new Vector3(-121.773f, 13.3f, -50.766f),
            new Vector3(-113.193f, 13.3f, -50.766f),
        },
        // 实验楼 · 北排 4 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -46f),
            new Vector3(-111.051f, 13.3f, -50.766f),
            new Vector3(-102.471f, 13.3f, -50.766f),
        },
        // 实验楼 · 北排 4 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -46f),
            new Vector3(-100.329f, 13.3f, -50.766f),
            new Vector3(-91.749f, 13.3f, -50.766f),
        },
        // 实验楼 · 北排 4 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 13.3f, -46f),
            new Vector3(-127.134f, 13.3f, -41.234f),
        },
        // 实验楼 · 北排 4 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -46f),
            new Vector3(-121.773f, 13.3f, -41.234f),
            new Vector3(-113.193f, 13.3f, -41.234f),
        },
        // 实验楼 · 北排 4 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -46f),
            new Vector3(-111.051f, 13.3f, -41.234f),
            new Vector3(-102.471f, 13.3f, -41.234f),
        },
        // 实验楼 · 北排 4 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -46f),
            new Vector3(-100.329f, 13.3f, -41.234f),
            new Vector3(-91.749f, 13.3f, -41.234f),
        },
        // 实验楼 · 中排 4 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 13.3f, -81f),
            new Vector3(-77.82f, 13.3f, -81f),
        },
        // 实验楼 · 中排 4 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 13.3f, -81f),
            new Vector3(-132.495f, 13.3f, -85.766f),
            new Vector3(-123.915f, 13.3f, -85.766f),
        },
        // 实验楼 · 中排 4 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -81f),
            new Vector3(-121.773f, 13.3f, -85.766f),
            new Vector3(-113.193f, 13.3f, -85.766f),
        },
        // 实验楼 · 中排 4 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -81f),
            new Vector3(-111.051f, 13.3f, -85.766f),
            new Vector3(-102.471f, 13.3f, -85.766f),
        },
        // 实验楼 · 中排 4 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -81f),
            new Vector3(-100.329f, 13.3f, -85.766f),
            new Vector3(-91.749f, 13.3f, -85.766f),
        },
        // 实验楼 · 中排 4 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 13.3f, -81f),
            new Vector3(-127.134f, 13.3f, -76.234f),
        },
        // 实验楼 · 中排 4 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -81f),
            new Vector3(-121.773f, 13.3f, -76.234f),
            new Vector3(-113.193f, 13.3f, -76.234f),
        },
        // 实验楼 · 中排 4 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -81f),
            new Vector3(-111.051f, 13.3f, -76.234f),
            new Vector3(-102.471f, 13.3f, -76.234f),
        },
        // 实验楼 · 中排 4 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -81f),
            new Vector3(-100.329f, 13.3f, -76.234f),
            new Vector3(-91.749f, 13.3f, -76.234f),
        },
        // 实验楼 · 南排 4 层横廊
        new Vector3[] {
            new Vector3(-138.65f, 13.3f, -116f),
            new Vector3(-77.82f, 13.3f, -116f),
        },
        // 实验楼 · 南排 4 层 南1 门与桌后
        new Vector3[] {
            new Vector3(-132.495f, 13.3f, -116f),
            new Vector3(-132.495f, 13.3f, -120.766f),
            new Vector3(-123.915f, 13.3f, -120.766f),
        },
        // 实验楼 · 南排 4 层 南2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -116f),
            new Vector3(-121.773f, 13.3f, -120.766f),
            new Vector3(-113.193f, 13.3f, -120.766f),
        },
        // 实验楼 · 南排 4 层 南3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -116f),
            new Vector3(-111.051f, 13.3f, -120.766f),
            new Vector3(-102.471f, 13.3f, -120.766f),
        },
        // 实验楼 · 南排 4 层 南4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -116f),
            new Vector3(-100.329f, 13.3f, -120.766f),
            new Vector3(-91.749f, 13.3f, -120.766f),
        },
        // 实验楼 · 南排 4 层 北1 门与桌后
        new Vector3[] {
            new Vector3(-127.134f, 13.3f, -116f),
            new Vector3(-127.134f, 13.3f, -111.234f),
        },
        // 实验楼 · 南排 4 层 北2 门与桌后
        new Vector3[] {
            new Vector3(-121.773f, 13.3f, -116f),
            new Vector3(-121.773f, 13.3f, -111.234f),
            new Vector3(-113.193f, 13.3f, -111.234f),
        },
        // 实验楼 · 南排 4 层 北3 门与桌后
        new Vector3[] {
            new Vector3(-111.051f, 13.3f, -116f),
            new Vector3(-111.051f, 13.3f, -111.234f),
            new Vector3(-102.471f, 13.3f, -111.234f),
        },
        // 实验楼 · 南排 4 层 北4 门与桌后
        new Vector3[] {
            new Vector3(-100.329f, 13.3f, -116f),
            new Vector3(-100.329f, 13.3f, -111.234f),
            new Vector3(-91.749f, 13.3f, -111.234f),
        },
        // 实验楼 · 北排 西梯一至四层
        new Vector3[] {
            new Vector3(-134.67f, 1.9f, -41.09525f),
            new Vector3(-133.742f, 1.9f, -41.09525f),
            new Vector3(-130.434f, 3.8f, -41.09525f),
            new Vector3(-129.495f, 3.8f, -41.09525f),
            new Vector3(-129.495f, 3.8f, -43.10475f),
            new Vector3(-130.434f, 3.8f, -43.10475f),
            new Vector3(-133.734f, 5.7f, -43.10475f),
            new Vector3(-134.67f, 5.7f, -43.10475f),
            new Vector3(-134.67f, 5.7f, -41.09525f),
            new Vector3(-133.742f, 5.7f, -41.09525f),
            new Vector3(-130.434f, 7.6f, -41.09525f),
            new Vector3(-129.495f, 7.6f, -41.09525f),
            new Vector3(-129.495f, 7.6f, -43.10475f),
            new Vector3(-130.434f, 7.6f, -43.10475f),
            new Vector3(-133.734f, 9.5f, -43.10475f),
            new Vector3(-134.67f, 9.5f, -43.10475f),
            new Vector3(-134.67f, 9.5f, -41.09525f),
            new Vector3(-133.742f, 9.5f, -41.09525f),
            new Vector3(-130.434f, 11.4f, -41.09525f),
            new Vector3(-129.495f, 11.4f, -41.09525f),
            new Vector3(-129.495f, 11.4f, -43.10475f),
            new Vector3(-130.434f, 11.4f, -43.10475f),
            new Vector3(-133.734f, 13.3f, -43.10475f),
            new Vector3(-134.67f, 13.3f, -43.10475f),
        },
        // 实验楼 · 北排 东梯一至四层
        new Vector3[] {
            new Vector3(-82.96125f, 1.9f, -46.944f),
            new Vector3(-82.96125f, 1.9f, -47.872f),
            new Vector3(-82.96125f, 3.8f, -51.45f),
            new Vector3(-82.96125f, 3.8f, -52.44f),
            new Vector3(-80.75875f, 3.8f, -52.44f),
            new Vector3(-80.75875f, 3.8f, -51.45f),
            new Vector3(-80.75875f, 5.7f, -47.88f),
            new Vector3(-80.75875f, 5.7f, -46.944f),
            new Vector3(-82.96125f, 5.7f, -46.944f),
            new Vector3(-82.96125f, 5.7f, -47.872f),
            new Vector3(-82.96125f, 7.6f, -51.45f),
            new Vector3(-82.96125f, 7.6f, -52.44f),
            new Vector3(-80.75875f, 7.6f, -52.44f),
            new Vector3(-80.75875f, 7.6f, -51.45f),
            new Vector3(-80.75875f, 9.5f, -47.88f),
            new Vector3(-80.75875f, 9.5f, -46.944f),
            new Vector3(-82.96125f, 9.5f, -46.944f),
            new Vector3(-82.96125f, 9.5f, -47.872f),
            new Vector3(-82.96125f, 11.4f, -51.45f),
            new Vector3(-82.96125f, 11.4f, -52.44f),
            new Vector3(-80.75875f, 11.4f, -52.44f),
            new Vector3(-80.75875f, 11.4f, -51.45f),
            new Vector3(-80.75875f, 13.3f, -47.88f),
            new Vector3(-80.75875f, 13.3f, -46.944f),
        },
        // 实验楼 · 中排 西梯一至四层
        new Vector3[] {
            new Vector3(-134.67f, 1.9f, -76.09525f),
            new Vector3(-133.742f, 1.9f, -76.09525f),
            new Vector3(-130.434f, 3.8f, -76.09525f),
            new Vector3(-129.495f, 3.8f, -76.09525f),
            new Vector3(-129.495f, 3.8f, -78.10475f),
            new Vector3(-130.434f, 3.8f, -78.10475f),
            new Vector3(-133.734f, 5.7f, -78.10475f),
            new Vector3(-134.67f, 5.7f, -78.10475f),
            new Vector3(-134.67f, 5.7f, -76.09525f),
            new Vector3(-133.742f, 5.7f, -76.09525f),
            new Vector3(-130.434f, 7.6f, -76.09525f),
            new Vector3(-129.495f, 7.6f, -76.09525f),
            new Vector3(-129.495f, 7.6f, -78.10475f),
            new Vector3(-130.434f, 7.6f, -78.10475f),
            new Vector3(-133.734f, 9.5f, -78.10475f),
            new Vector3(-134.67f, 9.5f, -78.10475f),
            new Vector3(-134.67f, 9.5f, -76.09525f),
            new Vector3(-133.742f, 9.5f, -76.09525f),
            new Vector3(-130.434f, 11.4f, -76.09525f),
            new Vector3(-129.495f, 11.4f, -76.09525f),
            new Vector3(-129.495f, 11.4f, -78.10475f),
            new Vector3(-130.434f, 11.4f, -78.10475f),
            new Vector3(-133.734f, 13.3f, -78.10475f),
            new Vector3(-134.67f, 13.3f, -78.10475f),
        },
        // 实验楼 · 中排 东梯一至四层
        new Vector3[] {
            new Vector3(-82.96125f, 1.9f, -81.944f),
            new Vector3(-82.96125f, 1.9f, -82.872f),
            new Vector3(-82.96125f, 3.8f, -86.45f),
            new Vector3(-82.96125f, 3.8f, -87.44f),
            new Vector3(-80.75875f, 3.8f, -87.44f),
            new Vector3(-80.75875f, 3.8f, -86.45f),
            new Vector3(-80.75875f, 5.7f, -82.88f),
            new Vector3(-80.75875f, 5.7f, -81.944f),
            new Vector3(-82.96125f, 5.7f, -81.944f),
            new Vector3(-82.96125f, 5.7f, -82.872f),
            new Vector3(-82.96125f, 7.6f, -86.45f),
            new Vector3(-82.96125f, 7.6f, -87.44f),
            new Vector3(-80.75875f, 7.6f, -87.44f),
            new Vector3(-80.75875f, 7.6f, -86.45f),
            new Vector3(-80.75875f, 9.5f, -82.88f),
            new Vector3(-80.75875f, 9.5f, -81.944f),
            new Vector3(-82.96125f, 9.5f, -81.944f),
            new Vector3(-82.96125f, 9.5f, -82.872f),
            new Vector3(-82.96125f, 11.4f, -86.45f),
            new Vector3(-82.96125f, 11.4f, -87.44f),
            new Vector3(-80.75875f, 11.4f, -87.44f),
            new Vector3(-80.75875f, 11.4f, -86.45f),
            new Vector3(-80.75875f, 13.3f, -82.88f),
            new Vector3(-80.75875f, 13.3f, -81.944f),
        },
        // 实验楼 · 南排 西梯一至四层
        new Vector3[] {
            new Vector3(-134.67f, 1.9f, -111.09525f),
            new Vector3(-133.742f, 1.9f, -111.09525f),
            new Vector3(-130.434f, 3.8f, -111.09525f),
            new Vector3(-129.495f, 3.8f, -111.09525f),
            new Vector3(-129.495f, 3.8f, -113.10475f),
            new Vector3(-130.434f, 3.8f, -113.10475f),
            new Vector3(-133.734f, 5.7f, -113.10475f),
            new Vector3(-134.67f, 5.7f, -113.10475f),
            new Vector3(-134.67f, 5.7f, -111.09525f),
            new Vector3(-133.742f, 5.7f, -111.09525f),
            new Vector3(-130.434f, 7.6f, -111.09525f),
            new Vector3(-129.495f, 7.6f, -111.09525f),
            new Vector3(-129.495f, 7.6f, -113.10475f),
            new Vector3(-130.434f, 7.6f, -113.10475f),
            new Vector3(-133.734f, 9.5f, -113.10475f),
            new Vector3(-134.67f, 9.5f, -113.10475f),
            new Vector3(-134.67f, 9.5f, -111.09525f),
            new Vector3(-133.742f, 9.5f, -111.09525f),
            new Vector3(-130.434f, 11.4f, -111.09525f),
            new Vector3(-129.495f, 11.4f, -111.09525f),
            new Vector3(-129.495f, 11.4f, -113.10475f),
            new Vector3(-130.434f, 11.4f, -113.10475f),
            new Vector3(-133.734f, 13.3f, -113.10475f),
            new Vector3(-134.67f, 13.3f, -113.10475f),
        },
        // 实验楼 · 南排 东梯一至四层
        new Vector3[] {
            new Vector3(-82.96125f, 1.9f, -116.944f),
            new Vector3(-82.96125f, 1.9f, -117.872f),
            new Vector3(-82.96125f, 3.8f, -121.45f),
            new Vector3(-82.96125f, 3.8f, -122.44f),
            new Vector3(-80.75875f, 3.8f, -122.44f),
            new Vector3(-80.75875f, 3.8f, -121.45f),
            new Vector3(-80.75875f, 5.7f, -117.88f),
            new Vector3(-80.75875f, 5.7f, -116.944f),
            new Vector3(-82.96125f, 5.7f, -116.944f),
            new Vector3(-82.96125f, 5.7f, -117.872f),
            new Vector3(-82.96125f, 7.6f, -121.45f),
            new Vector3(-82.96125f, 7.6f, -122.44f),
            new Vector3(-80.75875f, 7.6f, -122.44f),
            new Vector3(-80.75875f, 7.6f, -121.45f),
            new Vector3(-80.75875f, 9.5f, -117.88f),
            new Vector3(-80.75875f, 9.5f, -116.944f),
            new Vector3(-82.96125f, 9.5f, -116.944f),
            new Vector3(-82.96125f, 9.5f, -117.872f),
            new Vector3(-82.96125f, 11.4f, -121.45f),
            new Vector3(-82.96125f, 11.4f, -122.44f),
            new Vector3(-80.75875f, 11.4f, -122.44f),
            new Vector3(-80.75875f, 11.4f, -121.45f),
            new Vector3(-80.75875f, 13.3f, -117.88f),
            new Vector3(-80.75875f, 13.3f, -116.944f),
        },
        // 白塔 · 旋梯至蓝门天桥
        new Vector3[] {
            new Vector3(62.98771f, 0.67f, -155.54202f),
            new Vector3(61.44693f, 0.67f, -154.00124f),
            new Vector3(60.3099f, 0.67f, -153.99417f),
            new Vector3(59.39702f, 0.67f, -153.08129f),
            new Vector3(59.15692f, 0.81725f, -152.89574f),
            new Vector3(58.8839f, 0.9645f, -152.78265f),
            new Vector3(58.59092f, 1.11175f, -152.74408f),
            new Vector3(58.29794f, 1.259f, -152.78265f),
            new Vector3(58.02492f, 1.40625f, -152.89574f),
            new Vector3(57.79048f, 1.5535f, -153.07563f),
            new Vector3(57.61058f, 1.70075f, -153.31008f),
            new Vector3(57.49749f, 1.848f, -153.5831f),
            new Vector3(57.45892f, 1.99525f, -153.87608f),
            new Vector3(57.49749f, 2.1425f, -154.16906f),
            new Vector3(57.61058f, 2.28975f, -154.44208f),
            new Vector3(57.79048f, 2.437f, -154.67652f),
            new Vector3(58.02492f, 2.58425f, -154.85642f),
            new Vector3(58.29794f, 2.7315f, -154.96951f),
            new Vector3(58.59092f, 2.87875f, -155.00808f),
            new Vector3(58.8839f, 3.026f, -154.96951f),
            new Vector3(59.15692f, 3.17325f, -154.85642f),
            new Vector3(59.39137f, 3.3205f, -154.67652f),
            new Vector3(59.57126f, 3.46775f, -154.44208f),
            new Vector3(59.68435f, 3.615f, -154.16906f),
            new Vector3(59.72292f, 3.76225f, -153.87608f),
            new Vector3(59.68435f, 3.9095f, -153.5831f),
            new Vector3(59.57126f, 4.05675f, -153.31008f),
            new Vector3(59.39137f, 4.204f, -153.07563f),
            new Vector3(58.94801f, 4.204f, -152.63228f),
            new Vector3(59.96766f, 4.204f, -151.61263f),
            new Vector3(60.96326f, 4.204f, -151.50374f),
            new Vector3(64.72861f, 4.204f, -147.73839f),
        },
        // 白塔 · 一楼两门互通
        new Vector3[] {
            new Vector3(56.92498f, 0.67f, -149.47929f),
            new Vector3(58.46435f, 0.67f, -151.01866f),
            new Vector3(59.56885f, 0.67f, -151.00452f),
            new Vector3(61.32742f, 0.67f, -152.76309f),
            new Vector3(60.20312f, 0.67f, -153.88739f),
            new Vector3(60.3099f, 0.67f, -153.99417f),
            new Vector3(61.44693f, 0.67f, -154.00124f),
            new Vector3(62.98771f, 0.67f, -155.54202f),
        },
        // 艺术中心 · 西侧台阶上场
        new Vector3[] {
            new Vector3(-102.756f, 0.39f, -221.254f),
            new Vector3(-107.765f, 0.39f, -221.254f),
            new Vector3(-107.765f, 0.39f, -221.868f),
            new Vector3(-107.765f, 1.606f, -224.479f),
            new Vector3(-107.765f, 1.606f, -225.439f),
            new Vector3(-107.765f, 1.606f, -225.682f),
            new Vector3(-96.475f, 1.606f, -225.682f),
        },
        // 艺术中心 · 西侧台门经幕后上场
        new Vector3[] {
            new Vector3(-102.756f, 0.39f, -221.254f),
            new Vector3(-107.765f, 0.39f, -221.254f),
            new Vector3(-107.765f, 0.39f, -221.868f),
            new Vector3(-107.765f, 1.606f, -224.479f),
            new Vector3(-107.765f, 1.606f, -225.439f),
            new Vector3(-109.605f, 1.606f, -225.439f),
            new Vector3(-109.605f, 1.606f, -230.423f),
            new Vector3(-101.902f, 1.606f, -230.423f),
            new Vector3(-101.902f, 1.606f, -225.682f),
        },
        // 艺术中心 · 东侧台阶上场
        new Vector3[] {
            new Vector3(-90.194f, 0.39f, -221.254f),
            new Vector3(-85.185f, 0.39f, -221.254f),
            new Vector3(-85.185f, 0.39f, -221.868f),
            new Vector3(-85.185f, 1.606f, -224.479f),
            new Vector3(-85.185f, 1.606f, -225.439f),
            new Vector3(-85.185f, 1.606f, -225.682f),
            new Vector3(-96.475f, 1.606f, -225.682f),
        },
        // 艺术中心 · 东侧台门经幕后上场
        new Vector3[] {
            new Vector3(-90.194f, 0.39f, -221.254f),
            new Vector3(-85.185f, 0.39f, -221.254f),
            new Vector3(-85.185f, 0.39f, -221.868f),
            new Vector3(-85.185f, 1.606f, -224.479f),
            new Vector3(-85.185f, 1.606f, -225.439f),
            new Vector3(-83.345f, 1.606f, -225.439f),
            new Vector3(-83.345f, 1.606f, -230.423f),
            new Vector3(-91.048f, 1.606f, -230.423f),
            new Vector3(-91.048f, 1.606f, -225.682f),
        },
    };
}
#endif
