using Exiled.API.Features.Toys;
using MEC;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneStrike.API
{
    public class Animation
    {
        /// <summary>
        /// 使一组 Primitive 围绕其共同中心在水平面上持续自转。
        /// </summary>
        /// <param name="primitives">组成同一个图形的 Primitive。</param>
        /// <param name="speed">旋转速度，单位为度/秒；负值表示反向旋转。</param>
        public static void RunRotateAnimation(List<Primitive> primitives, float speed)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
            }

            if (float.IsNaN(speed) || float.IsInfinity(speed) || Mathf.Approximately(speed, 0f))
            {
                return;
            }

            // 对列表做快照，避免调用方之后增删元素时破坏正在运行的动画。
            List<Primitive> parts = new List<Primitive>(primitives.Count);
            Vector3 center = Vector3.zero;

            foreach (Primitive primitive in primitives)
            {
                if (primitive == null || primitive.AdminToyBase == null)
                {
                    continue;
                }

                parts.Add(primitive);
                center += primitive.Position;

                // EXILED 建议动态 AdminToy 使用较高的平滑值。
                primitive.MovementSmoothing = 60;
            }

            if (parts.Count == 0)
            {
                return;
            }

            center /= parts.Count;

            Vector3[] initialOffsets = new Vector3[parts.Count];
            Quaternion[] initialRotations = new Quaternion[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                initialOffsets[i] = parts[i].Position - center;
                initialRotations[i] = parts[i].Rotation;
            }

            Timing.RunCoroutine(Rotate(parts, initialOffsets, initialRotations, center, speed));
        }

        private static IEnumerator<float> Rotate(
            List<Primitive> parts,
            Vector3[] initialOffsets,
            Quaternion[] initialRotations,
            Vector3 center,
            float speed)
        {
            float angle = 0f;

            while (true)
            {
                angle = Mathf.Repeat(angle + (speed * Timing.DeltaTime), 360f);
                Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.up);
                int activeParts = 0;

                for (int i = 0; i < parts.Count; i++)
                {
                    Primitive primitive = parts[i];

                    // 图形被销毁后跳过对应部分；全部销毁时自动结束协程。
                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    primitive.Position = center + (rotation * initialOffsets[i]);
                    primitive.Rotation = rotation * initialRotations[i];
                    activeParts++;
                }

                if (activeParts == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        public static void RunRotateAnimation(List<Primitive> primitives, float speed, Vector3 pos)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
            }

            if (float.IsNaN(speed) || float.IsInfinity(speed) || Mathf.Approximately(speed, 0f))
            {
                return;
            }

            List<Primitive> parts = new List<Primitive>(primitives.Count);

            foreach (Primitive primitive in primitives)
            {
                if (primitive == null || primitive.AdminToyBase == null)
                {
                    continue;
                }

                parts.Add(primitive);
                primitive.MovementSmoothing = 60;
            }

            if (parts.Count == 0)
            {
                return;
            }

            Vector3[] initialOffsets = new Vector3[parts.Count];
            Quaternion[] initialRotations = new Quaternion[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                initialOffsets[i] = parts[i].Position - pos;
                initialRotations[i] = parts[i].Rotation;
            }

            Timing.RunCoroutine(Rotate(parts, initialOffsets, initialRotations, pos, speed));
        }

        /// <summary>
        /// 使一组 Primitive 在自转的同时围绕指定坐标公转。
        /// </summary>
        /// <param name="primitives">组成同一个图形的 Primitive。</param>
        /// <param name="orbitSpeed">公转速度，单位为度/秒。</param>
        /// <param name="selfRotateSpeed">自转速度，单位为度/秒。</param>
        /// <param name="pos">公转中心的世界坐标。</param>
        public static void RunRotateAnimation(
            List<Primitive> primitives,
            float orbitSpeed,
            float selfRotateSpeed,
            Vector3 pos)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
            }

            if (!IsValidSpeed(orbitSpeed) || !IsValidSpeed(selfRotateSpeed))
            {
                return;
            }

            if (Mathf.Approximately(orbitSpeed, 0f) && Mathf.Approximately(selfRotateSpeed, 0f))
            {
                return;
            }

            List<Primitive> parts = new List<Primitive>(primitives.Count);
            Vector3 initialCenter = Vector3.zero;

            foreach (Primitive primitive in primitives)
            {
                if (primitive == null || primitive.AdminToyBase == null)
                {
                    continue;
                }

                parts.Add(primitive);
                initialCenter += primitive.Position;
                primitive.MovementSmoothing = 60;
            }

            if (parts.Count == 0)
            {
                return;
            }

            initialCenter /= parts.Count;

            Vector3[] initialLocalOffsets = new Vector3[parts.Count];
            Quaternion[] initialRotations = new Quaternion[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                initialLocalOffsets[i] = parts[i].Position - initialCenter;
                initialRotations[i] = parts[i].Rotation;
            }

            Timing.RunCoroutine(RotateWithOrbit(
                parts,
                initialLocalOffsets,
                initialRotations,
                initialCenter,
                pos,
                orbitSpeed,
                selfRotateSpeed));
        }

        private static IEnumerator<float> RotateWithOrbit(
            List<Primitive> parts,
            Vector3[] initialLocalOffsets,
            Quaternion[] initialRotations,
            Vector3 initialCenter,
            Vector3 orbitCenter,
            float orbitSpeed,
            float selfRotateSpeed)
        {
            Vector3 initialOrbitOffset = initialCenter - orbitCenter;
            float orbitAngle = 0f;
            float selfRotateAngle = 0f;

            while (true)
            {
                orbitAngle = Mathf.Repeat(orbitAngle + (orbitSpeed * Timing.DeltaTime), 360f);
                selfRotateAngle = Mathf.Repeat(selfRotateAngle + (selfRotateSpeed * Timing.DeltaTime), 360f);

                Quaternion orbitRotation = Quaternion.AngleAxis(orbitAngle, Vector3.up);
                Quaternion selfRotation = Quaternion.AngleAxis(selfRotateAngle, Vector3.up);
                Vector3 currentCenter = orbitCenter + (orbitRotation * initialOrbitOffset);
                int activeParts = 0;

                for (int i = 0; i < parts.Count; i++)
                {
                    Primitive primitive = parts[i];

                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    // 公转只改变图形中心的位置；自转独立改变图形内部各部分的位置和朝向。
                    primitive.Position = currentCenter + (selfRotation * initialLocalOffsets[i]);
                    primitive.Rotation = selfRotation * initialRotations[i];
                    activeParts++;
                }

                if (activeParts == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        private static bool IsValidSpeed(float speed)
        {
            return !float.IsNaN(speed) && !float.IsInfinity(speed);
        }
    }
}
