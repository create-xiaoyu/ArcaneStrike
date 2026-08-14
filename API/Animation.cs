using Exiled.API.Features.Toys;
using MEC;
using System.Collections.Generic;
using UnityEngine;

using Light = Exiled.API.Features.Toys.Light;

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

        /// <summary>
        /// Runs the rune-ring effect with orbiting and random vertical drifting.
        /// All updates stay on the game thread; concurrency means multiple rune states, not OS threads.
        /// </summary>
        /// <param name="primitives">The strokes returned by GenRunes.</param>
        /// <param name="orbitSpeed">Orbit speed in degrees per second.</param>
        /// <param name="orbitCenter">The orbit center in world coordinates.</param>
        /// <param name="maxFloatHeight">Maximum positive and negative Y offset.</param>
        /// <param name="concurrentFloating">Target number of simultaneously floating runes; zero selects automatically.</param>
        public static void RunRuneAnimation(List<Primitive> primitives, float orbitSpeed, Vector3 orbitCenter, float maxFloatHeight = 1f, int concurrentFloating = 0)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
            }

            if (!IsValidSpeed(orbitSpeed) || float.IsNaN(maxFloatHeight) || float.IsInfinity(maxFloatHeight))
            {
                return;
            }

            List<List<Primitive>> runeGroups = ArcaneStrikeAPI.GetRuneGroups(primitives);
            List<RuneAnimationState> runes = new List<RuneAnimationState>(runeGroups.Count);

            foreach (List<Primitive> runeGroup in runeGroups)
            {
                List<Primitive> parts = new List<Primitive>(runeGroup.Count);

                foreach (Primitive primitive in runeGroup)
                {
                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    parts.Add(primitive);
                    primitive.MovementSmoothing = 60;
                }

                if (parts.Count > 0)
                {
                    runes.Add(new RuneAnimationState(parts, orbitCenter));
                }
            }

            if (runes.Count == 0)
            {
                return;
            }

            maxFloatHeight = Mathf.Abs(maxFloatHeight);

            if (concurrentFloating <= 0)
            {
                concurrentFloating = Mathf.Clamp(
                    Mathf.CeilToInt(runes.Count * 0.25f),
                    1,
                    Mathf.Min(16, runes.Count));
            }

            concurrentFloating = Mathf.Clamp(concurrentFloating, 0, runes.Count);

            if (Mathf.Approximately(maxFloatHeight, 0f))
            {
                concurrentFloating = 0;
            }

            Timing.RunCoroutine(AnimateRunes(
                runes,
                orbitSpeed,
                orbitCenter,
                maxFloatHeight,
                concurrentFloating));
        }

        private static IEnumerator<float> AnimateRunes(
            List<RuneAnimationState> runes,
            float orbitSpeed,
            Vector3 orbitCenter,
            float maxFloatHeight,
            int concurrentFloating)
        {
            const float updateInterval = 0.05f;

            float orbitAngle = 0f;
            float lastUpdateTime = Timing.LocalTime;

            while (true)
            {
                float now = Timing.LocalTime;
                float deltaTime = Mathf.Max(0f, now - lastUpdateTime);
                lastUpdateTime = now;
                orbitAngle = Mathf.Repeat(orbitAngle + (orbitSpeed * deltaTime), 360f);

                int floatingCount = 0;
                int activeParts = 0;

                foreach (RuneAnimationState rune in runes)
                {
                    UpdateRuneFloat(rune, now);

                    if (rune.FloatPhase != 0)
                    {
                        floatingCount++;
                    }
                }

                // Fill every available slot immediately. The old scheduler started only one rune every
                // 0.12-0.4 seconds, so this parameter acted merely as a ceiling and was rarely reached.
                while (floatingCount < concurrentFloating)
                {
                    RuneAnimationState rune = PickRandomRune(runes);

                    if (rune == null)
                    {
                        break;
                    }

                    StartRuneFloat(rune, now, maxFloatHeight);
                    floatingCount++;
                }

                Quaternion orbitRotation = Quaternion.AngleAxis(orbitAngle, Vector3.up);

                foreach (RuneAnimationState rune in runes)
                {
                    for (int i = 0; i < rune.Parts.Count; i++)
                    {
                        Primitive primitive = rune.Parts[i];

                        if (primitive == null || primitive.AdminToyBase == null)
                        {
                            continue;
                        }

                        primitive.Position = orbitCenter
                            + (orbitRotation * rune.InitialOrbitOffsets[i])
                            + (Vector3.up * rune.FloatOffset);
                        primitive.Rotation = orbitRotation * rune.InitialRotations[i];
                        activeParts++;
                    }
                }

                if (activeParts == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForSeconds(updateInterval);
            }
        }

        private static void StartRuneFloat(RuneAnimationState rune, float now, float maxFloatHeight)
        {
            float magnitude = Random.Range(maxFloatHeight * 0.35f, maxFloatHeight);

            rune.FloatPhase = 1;
            rune.FloatFrom = rune.FloatOffset;
            rune.FloatTo = Random.value < 0.5f ? -magnitude : magnitude;
            rune.FloatStartedAt = now;
            rune.FloatDuration = Random.Range(0.7f, 1.8f);
        }

        private static void UpdateRuneFloat(RuneAnimationState rune, float now)
        {
            if (rune.FloatPhase == 0)
            {
                return;
            }

            float progress = Mathf.Clamp01((now - rune.FloatStartedAt) / rune.FloatDuration);
            float smoothProgress = progress * progress * (3f - (2f * progress));
            rune.FloatOffset = Mathf.Lerp(rune.FloatFrom, rune.FloatTo, smoothProgress);

            if (progress < 1f)
            {
                return;
            }

            if (rune.FloatPhase == 1)
            {
                rune.FloatPhase = 2;
                rune.FloatFrom = rune.FloatOffset;
                rune.FloatTo = 0f;
                rune.FloatStartedAt = now;
                rune.FloatDuration = Random.Range(0.7f, 1.8f);
                return;
            }

            rune.FloatPhase = 0;
            rune.FloatOffset = 0f;
        }

        private static RuneAnimationState PickRandomRune(List<RuneAnimationState> runes)
        {
            RuneAnimationState selected = null;
            int candidateCount = 0;

            foreach (RuneAnimationState rune in runes)
            {
                if (rune.FloatPhase == 0 && rune.HasActivePart())
                {
                    candidateCount++;

                    // Reservoir sampling: uniformly choose without allocating a temporary list.
                    if (Random.Range(0, candidateCount) == 0)
                    {
                        selected = rune;
                    }
                }
            }

            return selected;
        }

        private sealed class RuneAnimationState
        {
            public RuneAnimationState(List<Primitive> parts, Vector3 orbitCenter)
            {
                Parts = parts;
                InitialOrbitOffsets = new Vector3[parts.Count];
                InitialRotations = new Quaternion[parts.Count];

                for (int i = 0; i < parts.Count; i++)
                {
                    InitialOrbitOffsets[i] = parts[i].Position - orbitCenter;
                    InitialRotations[i] = parts[i].Rotation;
                }
            }

            public List<Primitive> Parts { get; }

            public Vector3[] InitialOrbitOffsets { get; }

            public Quaternion[] InitialRotations { get; }

            public int FloatPhase { get; set; }

            public float FloatOffset { get; set; }

            public float FloatFrom { get; set; }

            public float FloatTo { get; set; }

            public float FloatStartedAt { get; set; }

            public float FloatDuration { get; set; }

            public bool HasActivePart()
            {
                foreach (Primitive primitive in Parts)
                {
                    if (primitive != null && primitive.AdminToyBase != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Makes a group of lights orbit around a world-space point.
        /// </summary>
        /// <param name="lights">The lights to animate.</param>
        /// <param name="speed">Orbit speed in degrees per second.</param>
        /// <param name="orbitCenter">The orbit center in world coordinates.</param>
        /// <param name="axis">The world-space rotation axis.</param>
        public static void RunLightOrbitAnimation(
            List<Light> lights,
            float speed,
            Vector3 orbitCenter,
            Vector3 axis)
        {
            if (lights == null)
            {
                throw new System.ArgumentNullException(nameof(lights));
            }

            if (!IsValidSpeed(speed)
                || Mathf.Approximately(speed, 0f)
                || axis.sqrMagnitude < Mathf.Epsilon)
            {
                return;
            }

            List<Light> activeLights = new List<Light>(lights.Count);

            foreach (Light light in lights)
            {
                if (light == null || light.AdminToyBase == null)
                {
                    continue;
                }

                activeLights.Add(light);
                light.MovementSmoothing = 60;
            }

            if (activeLights.Count == 0)
            {
                return;
            }

            Vector3[] initialOffsets = new Vector3[activeLights.Count];
            Quaternion[] initialRotations = new Quaternion[activeLights.Count];

            for (int i = 0; i < activeLights.Count; i++)
            {
                initialOffsets[i] = activeLights[i].Position - orbitCenter;
                initialRotations[i] = activeLights[i].Rotation;
            }

            Timing.RunCoroutine(OrbitLights(
                activeLights,
                initialOffsets,
                initialRotations,
                speed,
                orbitCenter,
                axis.normalized));
        }

        /// <summary>
        /// Makes lights orbit around the Y axis of a world-space point.
        /// </summary>
        public static void RunLightOrbitAnimation(List<Light> lights, float speed, Vector3 orbitCenter)
        {
            RunLightOrbitAnimation(lights, speed, orbitCenter, Vector3.up);
        }

        private static IEnumerator<float> OrbitLights(
            List<Light> lights,
            Vector3[] initialOffsets,
            Quaternion[] initialRotations,
            float speed,
            Vector3 orbitCenter,
            Vector3 axis)
        {
            float angle = 0f;

            while (true)
            {
                angle = Mathf.Repeat(angle + (speed * Timing.DeltaTime), 360f);
                Quaternion rotation = Quaternion.AngleAxis(angle, axis);
                int activeCount = 0;

                for (int i = 0; i < lights.Count; i++)
                {
                    Light light = lights[i];

                    if (light == null || light.AdminToyBase == null)
                    {
                        continue;
                    }

                    light.Position = orbitCenter + (rotation * initialOffsets[i]);
                    light.Rotation = rotation * initialRotations[i];
                    activeCount++;
                }

                if (activeCount == 0)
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
