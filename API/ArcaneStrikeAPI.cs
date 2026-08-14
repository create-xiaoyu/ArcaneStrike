using AdminToys;
using Exiled.API.Features.Toys;
using System.Collections.Generic;
using UnityEngine;

using Light = Exiled.API.Features.Toys.Light;

namespace ArcaneStrike.API
{
    public class ArcaneStrikeAPI
    {
        // 存储光源
        private static List<Light> lights = new List<Light>();

        // 存储全部模型
        public static List<Primitive> allPrimitiveModel = new List<Primitive>();

        // 存储五芒星模型
        private static List<Primitive> primitivePentagramList = new List<Primitive>();

        // 存储六芒星模型
        private static List<Primitive> primitiveHexagramList = new List<Primitive>();

        // 存储圆模型
        private static List<Primitive> primitiveCircleList = new List<Primitive>();

        // 星形基础半径（实际半径 = width * scale）
        private static float width = 5f;

        public static void GenPentagram(float x, float y, float z, float scale, float lineWidth, float lineThickness, int tipLevels = 12)
        {
            // 转换坐标类型
            Vector3 position = new Vector3(x, y, z);

            // 颜色
            Color color = GetConfigColor(MainClass.Instance.Config.MagicArrayColor);

            float halfWidth = lineWidth * 0.5f;

            float tan18 = Mathf.Tan(18f * Mathf.Deg2Rad);
            float cot18 = 1f / tan18;
            float cot36 = 1f / Mathf.Tan(36f * Mathf.Deg2Rad);

            float radius = (width * scale) - (halfWidth / Mathf.Sin(18f * Mathf.Deg2Rad));

            Vector3[] points = new Vector3[5];

            for (int i = 0; i < 5; i++)
            {
                float angle = (90f + (i * 72f)) * Mathf.Deg2Rad;

                points[i] = position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            int[] order = { 0, 2, 4, 1, 3 };

            for (int i = 0; i < 5; i++)
            {
                Vector3 start = points[order[i]];
                Vector3 end = points[order[(i + 1) % 5]];

                Vector3 dir = end - start;

                float yaw = (Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) - 90f;

                float extend = halfWidth * tan18;

                Primitive line = Primitive.Create(
                    PrimitiveType.Cube,
                    PrimitiveFlags.Visible,
                    (start + end) * 0.5f,
                    new Vector3(0f, yaw, 0f),
                    new Vector3(dir.magnitude + (extend * 2f), lineThickness, lineWidth),
                    true,
                    color);

                primitivePentagramList.Add(line); // 添加到五芒星专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
            }

            // 平滑尖角
            int levels = Mathf.Clamp(tipLevels, 0, 12);

            if (levels > 0)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector3 vertex = points[i];

                    // 交于该顶点的两条边，分别指向“隔一个”的那两个顶点
                    Vector3[] edgeDirs =
                    {
                        (points[(i + 2) % 5] - vertex).normalized,
                        (points[(i + 3) % 5] - vertex).normalized,
                    };

                    // 两条边的角平分线，指向星形内部，用来判断每条边哪一侧才是“外侧”
                    Vector3 inward = (edgeDirs[0] + edgeDirs[1]).normalized;

                    foreach (Vector3 edgeDir in edgeDirs)
                    {
                        // 该边的外侧法线：水平方向垂直于 edgeDir，且背离角平分线
                        Vector3 normal = Vector3.Cross(Vector3.up, edgeDir);

                        if (Vector3.Dot(normal, inward) > 0f)
                        {
                            normal = -normal;
                        }

                        float yaw = (Mathf.Atan2(edgeDir.x, edgeDir.z) * Mathf.Rad2Deg) - 90f;

                        for (int k = 1; k <= levels; k++)
                        {
                            float hk = halfWidth / (1 << k);
                            float reach = (halfWidth * cot18) - (2f * hk * cot36);

                            Primitive tip = Primitive.Create(
                                PrimitiveType.Cube,
                                PrimitiveFlags.Visible,
                                vertex + (normal * (halfWidth - hk)),
                                new Vector3(0f, yaw, 0f),
                                new Vector3(reach * 2f, lineThickness, hk * 2f),
                                true,
                                color);

                            primitivePentagramList.Add(tip); // 添加到五芒星专属模型列表
                            allPrimitiveModel.Add(tip); // 添加到全局列表
                        }
                    }
                }
            }
        }

        public static void GenHexagram(float x, float y, float z, float scale, float lineWidth, float lineThickness, int tipLevels = 12)
        {
            // 转换坐标类型
            Vector3 position = new Vector3(x, y, z);

            // 颜色
            Color color = GetConfigColor(MainClass.Instance.Config.MagicArrayColor);

            float halfWidth = lineWidth * 0.5f;

            // 六芒星的尖角是 60 度、半角 30 度（五芒星是 36 / 18）
            float tan30 = Mathf.Tan(30f * Mathf.Deg2Rad);
            float cot30 = 1f / tan30;
            float cot60 = 1f / Mathf.Tan(60f * Mathf.Deg2Rad);

            float radius = (width * scale) - (halfWidth / Mathf.Sin(30f * Mathf.Deg2Rad));

            Vector3[] points = new Vector3[6];

            for (int i = 0; i < 6; i++)
            {
                float angle = (90f + (i * 60f)) * Mathf.Deg2Rad;

                points[i] = position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            // 六芒星同样是每次隔一个连，但 6 是偶数，连下来会走成两个正三角形：0→2→4→0 和 1→3→5→1
            for (int i = 0; i < 6; i++)
            {
                Vector3 start = points[i];
                Vector3 end = points[(i + 2) % 6];

                Vector3 dir = end - start;

                float yaw = (Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) - 90f;

                float extend = halfWidth * tan30;

                Primitive line = Primitive.Create(
                    PrimitiveType.Cube,
                    PrimitiveFlags.Visible,
                    (start + end) * 0.5f,
                    new Vector3(0f, yaw, 0f),
                    new Vector3(dir.magnitude + (extend * 2f), lineThickness, lineWidth),
                    true,
                    color);

                primitiveHexagramList.Add(line); // 添加到六芒星专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
            }

            // 平滑尖角
            int levels = Mathf.Clamp(tipLevels, 0, 12);

            if (levels > 0)
            {
                for (int i = 0; i < 6; i++)
                {
                    Vector3 vertex = points[i];

                    // 交于该顶点的两条边，分别指向“隔一个”的那两个顶点（同属一个三角形）
                    Vector3[] edgeDirs =
                    {
                        (points[(i + 2) % 6] - vertex).normalized,
                        (points[(i + 4) % 6] - vertex).normalized,
                    };

                    // 两条边的角平分线，指向星形内部，用来判断每条边哪一侧才是“外侧”
                    Vector3 inward = (edgeDirs[0] + edgeDirs[1]).normalized;

                    foreach (Vector3 edgeDir in edgeDirs)
                    {
                        // 该边的外侧法线：水平方向垂直于 edgeDir，且背离角平分线
                        Vector3 normal = Vector3.Cross(Vector3.up, edgeDir);

                        if (Vector3.Dot(normal, inward) > 0f)
                        {
                            normal = -normal;
                        }

                        float yaw = (Mathf.Atan2(edgeDir.x, edgeDir.z) * Mathf.Rad2Deg) - 90f;

                        for (int k = 1; k <= levels; k++)
                        {
                            float hk = halfWidth / (1 << k);
                            float reach = (halfWidth * cot30) - (2f * hk * cot60);

                            Primitive tip = Primitive.Create(
                                PrimitiveType.Cube,
                                PrimitiveFlags.Visible,
                                vertex + (normal * (halfWidth - hk)),
                                new Vector3(0f, yaw, 0f),
                                new Vector3(reach * 2f, lineThickness, hk * 2f),
                                true,
                                color);

                            primitiveHexagramList.Add(tip); // 添加到六芒星专属模型列表
                            allPrimitiveModel.Add(tip); // 添加到全局列表
                        }
                    }
                }
            }
        }

        public static void GenCircle(float x, float y, float z, float scale, float lineWidth, float lineThickness, int segments = 36)
        {
            // 转换坐标类型
            Vector3 position = new Vector3(x, y, z);

            // 颜色
            Color color = GetConfigColor(MainClass.Instance.Config.MagicArrayColor);

            float halfWidth = lineWidth * 0.5f;

            // 用多少条边来近似这个圆，最少 3 条
            int sides = Mathf.Clamp(segments, 3, 360);

            // 每条边对应的圆心角，也就是相邻两条边在接头处的转折角，它的一半后面反复要用
            float halfTurn = (360f / sides) * 0.5f * Mathf.Deg2Rad;

            // 接头处两条边的夹角是 180 - 转折角，半角 = 90 - 转折角 / 2，只要边数 >= 4 这个半角就 >= 45 度。
            // 这种平缓的接头可以直接延长到完美斜接点而不会出头（星形那种 36 / 60 度的尖角才需要分层补尖），
            // 所以每条边两端各延长 半线宽 * tan(转折角 / 2) 就严丝合缝了。
            // 边数为 3 时接头变成 60 度尖角，此时改用不出头的最大延长量 半线宽 * cot(转折角 / 2)。
            float extend = halfWidth * Mathf.Min(Mathf.Tan(halfTurn), 1f / Mathf.Tan(halfTurn));

            // 斜接点落在顶点外侧 半线宽 / cos(转折角 / 2) 处，扣掉这一截，圆环最外缘才正好落在 width * scale 上
            float radius = (width * scale) - (halfWidth / Mathf.Cos(halfTurn));

            Vector3[] points = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float angle = (90f + (i * (360f / sides))) * Mathf.Deg2Rad;

                points[i] = position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            }

            // 圆就是首尾相接的正多边形，依次连相邻的两个顶点
            for (int i = 0; i < sides; i++)
            {
                Vector3 start = points[i];
                Vector3 end = points[(i + 1) % sides];

                Vector3 dir = end - start;

                float yaw = (Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) - 90f;

                Primitive line = Primitive.Create(
                    PrimitiveType.Cube,
                    PrimitiveFlags.Visible,
                    (start + end) * 0.5f,
                    new Vector3(0f, yaw, 0f),
                    new Vector3(dir.magnitude + (extend * 2f), lineThickness, lineWidth),
                    true,
                    color);

                primitiveCircleList.Add(line); // 添加到圆专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
            }
        }

        public static void GenInternalMagicArray()
        {
            GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.5f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenHexagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                4f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                4.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            // 创建下方光源
            Light PentagramDownLight = Light.Create(
                new Vector3(MainClass.Instance.Config.MagicArrayPositionX, MainClass.Instance.Config.MagicArrayPositionY - 5f, MainClass.Instance.Config.MagicArrayPositionZ),
                Vector3.zero, Vector3.zero,
                true,
                Color.white);

            PentagramDownLight.Color = GetConfigColor(MainClass.Instance.Config.LightsColor);
            PentagramDownLight.Range = MainClass.Instance.Config.LightsRange;
            PentagramDownLight.Intensity = MainClass.Instance.Config.LightsIntensity;

            lights.Add(PentagramDownLight);

            // 创建上方光源
            Light PentagramTopLight = Light.Create(
                new Vector3(MainClass.Instance.Config.MagicArrayPositionX, MainClass.Instance.Config.MagicArrayPositionY + 5f, MainClass.Instance.Config.MagicArrayPositionZ),
                Vector3.zero, Vector3.zero,
                true,
                Color.white);

            PentagramTopLight.Color = GetConfigColor(MainClass.Instance.Config.LightsColor);
            PentagramTopLight.Range = MainClass.Instance.Config.LightsRange;
            PentagramTopLight.Intensity = MainClass.Instance.Config.LightsIntensity;

            lights.Add(PentagramTopLight);
        }

        public static void GenOutsideMagicArray()
        {
            GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX + 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX - 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28f,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ - 28f,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                7.2f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX + 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX - 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ - 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );
        }

        public static void RemoveArcaneStrike()
        {
            foreach (Primitive primitive in allPrimitiveModel)
            {
                primitive.Destroy();
            }

            foreach (Light light in lights)
            {
                light.Destroy();
            }

            allPrimitiveModel.Clear();
            lights.Clear();
        }

        public static Color GetConfigColor(string config)
        {
            // 尝试转换字符串颜色
            if (!(ColorUtility.TryParseHtmlString(config, out Color c)))
            {
                // 转换失败时用白色兜底
                c = Color.white;
            }

            return c;
        }
    }
}
