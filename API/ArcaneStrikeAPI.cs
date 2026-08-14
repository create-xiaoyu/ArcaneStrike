using AdminToys;
using Exiled.API.Features.Toys;
using System.Collections.Generic;
using UnityEngine;

using Light = Exiled.API.Features.Toys.Light;
using Random = UnityEngine.Random;

namespace ArcaneStrike.API
{
    public class ArcaneStrikeAPI
    {
        // 存储光源
        public static List<Light> lights = new List<Light>();

        // 存储全部模型
        public static List<Primitive> allPrimitiveModel = new List<Primitive>();

        // 存储五芒星模型
        private static List<Primitive> primitivePentagramList = new List<Primitive>();

        // 存储六芒星模型
        private static List<Primitive> primitiveHexagramList = new List<Primitive>();

        // 存储圆模型
        private static List<Primitive> primitiveCircleList = new List<Primitive>();

        // 存储符文模型
        private static List<Primitive> primitiveRuneList = new List<Primitive>();

        // 记录每根笔画所属的完整符文，供符文动画按字符而不是按单根线段工作
        private static Dictionary<Primitive, List<Primitive>> runeGroupByPrimitive = new Dictionary<Primitive, List<Primitive>>();

        // 星形基础半径（实际半径 = width * scale）
        private static float width = 5f;

        public static List<Primitive> GenPentagram(float x, float y, float z, float scale, float lineWidth, float lineThickness, int tipLevels = 12, bool spawn = true)
        {
            List<Primitive> primitives = new List<Primitive>();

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
                    spawn,
                    color);

                primitivePentagramList.Add(line); // 添加到五芒星专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
                primitives.Add(line); // 添加到临时列表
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
                                spawn,
                                color);

                            primitivePentagramList.Add(tip); // 添加到五芒星专属模型列表
                            allPrimitiveModel.Add(tip); // 添加到全局列表
                            primitives.Add(tip); // 添加到临时列表
                        }
                    }
                }
            }

            return primitives;
        }

        public static List<Primitive> GenHexagram(float x, float y, float z, float scale, float lineWidth, float lineThickness, int tipLevels = 12, bool spawn = true)
        {
            List<Primitive> primitives = new List<Primitive>();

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
                    spawn,
                    color);

                primitiveHexagramList.Add(line); // 添加到六芒星专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
                primitives.Add(line); // 添加到临时列表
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
                                spawn,
                                color);

                            primitiveHexagramList.Add(tip); // 添加到六芒星专属模型列表
                            allPrimitiveModel.Add(tip); // 添加到全局列表
                            primitives.Add(tip); // 添加到临时列表
                        }
                    }
                }
            }

            return primitives;
        }

        public static List<Primitive> GenCircle(float x, float y, float z, float scale, float lineWidth, float lineThickness, int segments = 36, bool spawn = true)
        {
            List<Primitive> primitives = new List<Primitive>();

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
                    spawn,
                    color);

                primitiveCircleList.Add(line); // 添加到圆专属模型列表
                allPrimitiveModel.Add(line); // 添加到全局列表
                primitives.Add(line); // 添加到临时列表
            }

            return primitives;
        }

        public static List<Primitive> GenRunes(float x, float y, float z, float scale, float lineWidth, float lineThickness, int count = 16, float ringInner = 1.08f, float ringOuter = 1.28f, float runeSize = 0.12f, bool spawn = true)
        {
            List<Primitive> primitives = new List<Primitive>();

            // 转换坐标类型
            Vector3 position = new Vector3(x, y, z);

            // 颜色
            Color color = GetConfigColor(MainClass.Instance.Config.MagicArrayColor);

            // 法阵最外缘半径，环带位置和字号都以它为基准（ringInner / ringOuter / runeSize 都是它的倍率）
            float radius = width * scale;

            // 符文字形表：每 4 个数字是一条线段 (x1, y1, x2, y2)，坐标归一化在 [-0.5, 0.5] 的方框里，
            // y 是字的“高”方向、x 是“宽”方向。卢恩风格：一根主竖笔 + 若干斜笔，一个字 1~6 条线段
            float[][] runes =
            {
                new float[] { 0f, -0.5f, 0f, 0.5f }, // ᛁ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.35f, 0.2f, 0f, 0.15f, 0.35f, -0.15f }, // ᚠ
                new float[] { -0.3f, -0.5f, -0.3f, 0.5f, -0.3f, 0.5f, 0.3f, 0.2f, 0.3f, 0.2f, 0.3f, -0.5f }, // ᚢ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.25f, 0.3f, 0f, 0.3f, 0f, 0f, -0.25f }, // ᚦ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.35f, 0.25f, 0f, 0.2f, 0.35f, -0.05f }, // ᚨ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.32f, 0.25f, 0.32f, 0.25f, 0f, 0.05f, 0f, 0.05f, 0.32f, -0.5f }, // ᚱ
                new float[] { -0.15f, 0.5f, 0.3f, 0f, 0.3f, 0f, -0.15f, -0.5f }, // ᚲ
                new float[] { -0.35f, 0.5f, 0.35f, -0.5f, 0.35f, 0.5f, -0.35f, -0.5f }, // ᚷ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.3f, 0.2f, 0.3f, 0.2f, 0f, 0.05f }, // ᚹ
                new float[] { -0.3f, -0.5f, -0.3f, 0.5f, 0.3f, -0.5f, 0.3f, 0.5f, -0.3f, 0.12f, 0.3f, -0.12f }, // ᚺ
                new float[] { 0f, -0.5f, 0f, 0.5f, -0.28f, -0.15f, 0.28f, 0.15f }, // ᚾ
                new float[] { -0.05f, 0.5f, 0.3f, 0.15f, 0.3f, 0.15f, -0.05f, -0.1f, 0.05f, -0.5f, -0.3f, -0.15f, -0.3f, -0.15f, 0.05f, 0.1f }, // ᛃ
                new float[] { 0.3f, 0.5f, -0.15f, 0.15f, -0.15f, 0.15f, 0.3f, -0.15f, 0.3f, -0.15f, -0.2f, -0.5f }, // ᛊ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, -0.3f, 0.15f, 0f, 0.5f, 0.3f, 0.15f }, // ᛏ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.3f, 0.25f, 0.3f, 0.25f, 0f, 0.02f, 0f, 0.02f, 0.3f, -0.2f, 0.3f, -0.2f, 0f, -0.42f }, // ᛒ
                new float[] { 0f, -0.5f, 0f, 0.5f, 0f, 0.5f, 0.3f, 0.18f }, // ᛚ
                new float[] { 0f, 0.35f, 0.3f, 0f, 0.3f, 0f, 0f, -0.35f, 0f, -0.35f, -0.3f, 0f, -0.3f, 0f, 0f, 0.35f }, // ᛜ
                new float[] { -0.3f, -0.5f, -0.3f, 0.5f, 0.3f, -0.5f, 0.3f, 0.5f, -0.3f, 0.5f, 0.3f, -0.5f, -0.3f, -0.5f, 0.3f, 0.5f }, // ᛞ
                new float[] { 0f, 0.5f, 0.28f, 0.1f, 0.28f, 0.1f, 0f, -0.1f, 0f, -0.1f, -0.28f, 0.1f, -0.28f, 0.1f, 0f, 0.5f, 0f, -0.1f, 0.3f, -0.5f, 0f, -0.1f, -0.3f, -0.5f }, // ᛟ
                new float[] { -0.3f, -0.5f, -0.3f, 0.5f, 0.3f, -0.5f, 0.3f, 0.5f, -0.3f, 0.5f, 0f, 0.2f, 0f, 0.2f, 0.3f, 0.5f }, // ᛖ
            };

            int total = Mathf.Clamp(count, 0, 64);

            // 角度先均分再抖动，比纯随机角度更均匀，也不容易挤成一坨
            float stepAngle = 360f / Mathf.Max(total, 1);

            for (int i = 0; i < total; i++)
            {
                List<Primitive> runeParts = new List<Primitive>();

                // 角度在自己的均分点附近抖动，半径在环带内随机
                float angle = ((90f + (i * stepAngle)) + Random.Range(-stepAngle * 0.3f, stepAngle * 0.3f)) * Mathf.Deg2Rad;
                float ringRadius = radius * Random.Range(ringInner, ringOuter);

                Vector3 runeCenter = position + new Vector3(Mathf.Cos(angle) * ringRadius, 0f, Mathf.Sin(angle) * ringRadius);

                // 随机抽字形、随机字号，再让整个字在自己平面里随机歪一点
                float[] rune = runes[Random.Range(0, runes.Length)];
                float size = radius * runeSize * Random.Range(0.8f, 1.2f);
                float tilt = Random.Range(-12f, 12f) * Mathf.Deg2Rad;

                // 字的两个轴：runeUp（字的“上”）朝圆外，runeRight（字的“宽”）沿切线，再一起转 tilt
                Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));

                Vector3 runeUp = (outward * Mathf.Cos(tilt)) - (tangent * Mathf.Sin(tilt));
                Vector3 runeRight = (tangent * Mathf.Cos(tilt)) + (outward * Mathf.Sin(tilt));

                // 按 4 个数字一组取出线段，把归一化坐标映射到这两个轴上
                for (int j = 0; j + 3 < rune.Length; j += 4)
                {
                    Vector3 start = runeCenter + (runeRight * (rune[j] * size)) + (runeUp * (rune[j + 1] * size));
                    Vector3 end = runeCenter + (runeRight * (rune[j + 2] * size)) + (runeUp * (rune[j + 3] * size));

                    Vector3 dir = end - start;

                    float yaw = (Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg) - 90f;

                    // 每条笔画两端各延长半个线宽（相当于 lineCap = square），笔画交汇处就不会露缝。
                    // 符文笔画短、拐角也不锐，不需要星形那种分层补尖
                    Primitive line = Primitive.Create(
                        PrimitiveType.Cube,
                        PrimitiveFlags.Visible,
                        (start + end) * 0.5f,
                        new Vector3(0f, yaw, 0f),
                        new Vector3(dir.magnitude + lineWidth, lineThickness, lineWidth),
                        spawn,
                        color);

                    primitiveRuneList.Add(line); // 添加到符文专属模型列表
                    allPrimitiveModel.Add(line); // 添加到全局列表
                    primitives.Add(line); // 添加到临时列表
                    runeParts.Add(line); // 添加到当前完整符文
                }

                foreach (Primitive runePart in runeParts)
                {
                    runeGroupByPrimitive[runePart] = runeParts;
                }
            }

            return primitives;
        }

        public static Light GenLight(float x, float y, float z, Color color, float range, float intensity)
        {
            Light light = Light.Create(
                new Vector3(x, y, z),
                Vector3.zero, Vector3.zero,
                true,
                Color.white);

            light.Color = color;
            light.Range = range;
            light.Intensity = intensity;

            lights.Add(light);

            return light;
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
            runeGroupByPrimitive.Clear();
        }

        internal static List<List<Primitive>> GetRuneGroups(List<Primitive> primitives)
        {
            List<List<Primitive>> groups = new List<List<Primitive>>();
            HashSet<List<Primitive>> addedGroups = new HashSet<List<Primitive>>();
            HashSet<Primitive> requestedPrimitives = new HashSet<Primitive>(primitives);

            foreach (Primitive primitive in primitives)
            {
                if (primitive == null)
                {
                    continue;
                }

                if (runeGroupByPrimitive.TryGetValue(primitive, out List<Primitive> registeredGroup))
                {
                    if (!addedGroups.Add(registeredGroup))
                    {
                        continue;
                    }

                    List<Primitive> selectedParts = new List<Primitive>();

                    foreach (Primitive part in registeredGroup)
                    {
                        if (requestedPrimitives.Contains(part))
                        {
                            selectedParts.Add(part);
                        }
                    }

                    if (selectedParts.Count > 0)
                    {
                        groups.Add(selectedParts);
                    }

                    continue;
                }

                // 兼容不是由 GenRunes 创建的 Primitive：将它作为单笔画符文处理。
                groups.Add(new List<Primitive> { primitive });
            }

            return groups;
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
