using Exiled.API.Features.Toys;
using MEC;
using System.Collections.Generic;
using UnityEngine;

using Light = Exiled.API.Features.Toys.Light;

namespace ArcaneStrike.API
{
    public class Animation
    {
        private static readonly List<CoroutineHandle> persistentAnimationHandles = new List<CoroutineHandle>();

        /// <summary>
        /// Stops all persistent rotation, orbit, and rune animations started by this class.
        /// Finite transition coroutines are not registered here.
        /// </summary>
        public static void StopPersistentAnimations()
        {
            if (persistentAnimationHandles.Count == 0)
            {
                return;
            }

            Timing.KillCoroutines(persistentAnimationHandles.ToArray());
            persistentAnimationHandles.Clear();
        }

        private static void RegisterPersistentAnimation(IEnumerator<float> coroutine)
        {
            persistentAnimationHandles.RemoveAll(handle => !handle.IsRunning && !handle.IsAliveAndPaused);
            persistentAnimationHandles.Add(Timing.RunCoroutine(coroutine));
        }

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

            RegisterPersistentAnimation(Rotate(parts, initialOffsets, initialRotations, center, speed));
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

            RegisterPersistentAnimation(Rotate(parts, initialOffsets, initialRotations, pos, speed));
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

            RegisterPersistentAnimation(RotateWithOrbit(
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

            RegisterPersistentAnimation(AnimateRunes(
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

            RegisterPersistentAnimation(OrbitLights(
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

        /// <summary>
        /// Scales a composite primitive model out from a point while optionally rotating it.
        /// </summary>
        public static IEnumerator<float> ScaleInPrimitives(
            List<Primitive> primitives,
            Vector3 center,
            float duration,
            float rotationSpeed = 0f,
            bool spawnAtStart = false)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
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
                yield break;
            }

            Vector3[] finalOffsets = new Vector3[parts.Count];
            Vector3[] finalScales = new Vector3[parts.Count];
            Quaternion[] initialRotations = new Quaternion[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                finalOffsets[i] = parts[i].Position - center;
                finalScales[i] = parts[i].Scale;
                initialRotations[i] = parts[i].Rotation;
                parts[i].Position = center;
                parts[i].Scale = finalScales[i] * 0.001f;
            }

            if (spawnAtStart)
            {
                foreach (Primitive primitive in parts)
                {
                    primitive.Spawn();
                }
            }

            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float progress = SmoothStep01(elapsed / duration);
                Quaternion rotation = Quaternion.AngleAxis(rotationSpeed * elapsed, Vector3.up);
                int activeCount = 0;

                for (int i = 0; i < parts.Count; i++)
                {
                    Primitive primitive = parts[i];

                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    primitive.Position = center + (rotation * (finalOffsets[i] * progress));
                    primitive.Scale = finalScales[i] * Mathf.Max(0.001f, progress);
                    primitive.Rotation = rotation * initialRotations[i];
                    activeCount++;
                }

                if (activeCount == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Scales one primitive between two sizes.
        /// </summary>
        public static IEnumerator<float> ScalePrimitive(
            Primitive primitive,
            Vector3 fromScale,
            Vector3 toScale,
            float duration)
        {
            if (primitive == null || primitive.AdminToyBase == null)
            {
                yield break;
            }

            primitive.MovementSmoothing = 60;
            primitive.Scale = fromScale;
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (primitive == null || primitive.AdminToyBase == null)
                {
                    yield break;
                }

                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                primitive.Scale = Vector3.LerpUnclamped(
                    fromScale,
                    toScale,
                    SmoothStep01(elapsed / duration));

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Moves a primitive and light by the same world-space displacement.
        /// </summary>
        public static IEnumerator<float> MovePrimitiveWithLight(
            Primitive primitive,
            Light light,
            Vector3 targetPosition,
            float duration)
        {
            if (primitive == null || primitive.AdminToyBase == null)
            {
                yield break;
            }

            Vector3 primitiveStart = primitive.Position;
            Vector3 lightStart = light != null && light.AdminToyBase != null
                ? light.Position
                : Vector3.zero;
            Vector3 displacement = targetPosition - primitiveStart;
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            primitive.MovementSmoothing = 60;

            if (light != null && light.AdminToyBase != null)
            {
                light.MovementSmoothing = 60;
            }

            while (elapsed < duration)
            {
                if (primitive == null || primitive.AdminToyBase == null)
                {
                    yield break;
                }

                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float progress = SmoothStep01(elapsed / duration);
                primitive.Position = primitiveStart + (displacement * progress);

                if (light != null && light.AdminToyBase != null)
                {
                    light.Position = lightStart + (displacement * progress);
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Moves a light between two world positions.
        /// </summary>
        public static IEnumerator<float> MoveLight(Light light, Vector3 targetPosition, float duration)
        {
            if (light == null || light.AdminToyBase == null)
            {
                yield break;
            }

            Vector3 startPosition = light.Position;
            light.MovementSmoothing = 60;
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (light == null || light.AdminToyBase == null)
                {
                    yield break;
                }

                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                light.Position = Vector3.LerpUnclamped(
                    startPosition,
                    targetPosition,
                    SmoothStep01(elapsed / duration));

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Extends a vertical cylinder from a fixed top point down to a target Y coordinate.
        /// </summary>
        public static IEnumerator<float> ExtendBeamDown(
            Primitive beam,
            Vector3 topPosition,
            float targetY,
            float width,
            float duration)
        {
            if (beam == null || beam.AdminToyBase == null)
            {
                yield break;
            }

            float beamHeight = Mathf.Max(0.01f, topPosition.y - targetY);
            float startHeight = 0.01f;
            duration = Mathf.Max(0.01f, duration);
            width = Mathf.Max(0.01f, width);
            float elapsed = 0f;

            beam.MovementSmoothing = 60;
            beam.Position = topPosition - (Vector3.up * (startHeight * 0.5f));
            // Unity's built-in cylinder mesh is two units tall, so Y scale is half the desired height.
            beam.Scale = new Vector3(width, startHeight * 0.5f, width);
            beam.Spawn();

            while (elapsed < duration)
            {
                if (beam == null || beam.AdminToyBase == null)
                {
                    yield break;
                }

                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float currentHeight = Mathf.Lerp(
                    startHeight,
                    beamHeight,
                    SmoothStep01(elapsed / duration));

                beam.Position = topPosition - (Vector3.up * (currentHeight * 0.5f));
                beam.Scale = new Vector3(width, currentHeight * 0.5f, width);

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Collapses all primitives toward a point while shrinking them to almost zero.
        /// </summary>
        public static IEnumerator<float> CollapsePrimitives(
            List<Primitive> primitives,
            Vector3 collapseCenter,
            float duration)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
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
                yield break;
            }

            Vector3[] initialPositions = new Vector3[parts.Count];
            Vector3[] initialScales = new Vector3[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                initialPositions[i] = parts[i].Position;
                initialScales[i] = parts[i].Scale;
            }

            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float progress = SmoothStep01(elapsed / duration);
                int activeCount = 0;

                for (int i = 0; i < parts.Count; i++)
                {
                    Primitive primitive = parts[i];

                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    primitive.Position = Vector3.LerpUnclamped(initialPositions[i], collapseCenter, progress);
                    primitive.Scale = Vector3.LerpUnclamped(
                        initialScales[i],
                        initialScales[i] * 0.001f,
                        progress);
                    activeCount++;
                }

                if (activeCount == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Moves lights toward a point while reducing their range and intensity to zero.
        /// </summary>
        public static IEnumerator<float> CollapseLights(
            List<Light> lights,
            Vector3 collapseCenter,
            float duration)
        {
            if (lights == null)
            {
                throw new System.ArgumentNullException(nameof(lights));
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
                yield break;
            }

            Vector3[] initialPositions = new Vector3[activeLights.Count];
            float[] initialRanges = new float[activeLights.Count];
            float[] initialIntensities = new float[activeLights.Count];

            for (int i = 0; i < activeLights.Count; i++)
            {
                initialPositions[i] = activeLights[i].Position;
                initialRanges[i] = activeLights[i].Range;
                initialIntensities[i] = activeLights[i].Intensity;
            }

            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float progress = SmoothStep01(elapsed / duration);
                int activeCount = 0;

                for (int i = 0; i < activeLights.Count; i++)
                {
                    Light light = activeLights[i];

                    if (light == null || light.AdminToyBase == null)
                    {
                        continue;
                    }

                    light.Position = Vector3.LerpUnclamped(initialPositions[i], collapseCenter, progress);
                    light.Range = Mathf.Lerp(initialRanges[i], 0f, progress);
                    light.Intensity = Mathf.Lerp(initialIntensities[i], 0f, progress);
                    activeCount++;
                }

                if (activeCount == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        /// <summary>
        /// Moves a satellite formation from its initial radius to a target radius while orbiting and spinning.
        /// </summary>
        public static IEnumerator<float> ApproachFormation(
            List<Primitive> primitives,
            Light light,
            Vector3 orbitCenter,
            float targetRadius,
            float duration,
            float orbitSpeed,
            float selfRotateSpeed)
        {
            if (primitives == null)
            {
                throw new System.ArgumentNullException(nameof(primitives));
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
                yield break;
            }

            initialCenter /= parts.Count;

            Vector3 initialRadialOffset = initialCenter - orbitCenter;
            initialRadialOffset.y = 0f;

            if (initialRadialOffset.sqrMagnitude < Mathf.Epsilon)
            {
                yield break;
            }

            float initialRadius = initialRadialOffset.magnitude;
            Vector3 radialDirection = initialRadialOffset / initialRadius;
            Vector3[] initialLocalOffsets = new Vector3[parts.Count];
            Quaternion[] initialRotations = new Quaternion[parts.Count];

            for (int i = 0; i < parts.Count; i++)
            {
                initialLocalOffsets[i] = parts[i].Position - initialCenter;
                initialRotations[i] = parts[i].Rotation;
            }

            bool hasLight = light != null && light.AdminToyBase != null;
            Vector3 initialLightOffset = hasLight ? light.Position - initialCenter : Vector3.zero;
            Quaternion initialLightRotation = hasLight ? light.Rotation : Quaternion.identity;

            if (hasLight)
            {
                light.MovementSmoothing = 60;
            }

            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed = Mathf.Min(elapsed + Timing.DeltaTime, duration);
                float progress = SmoothStep01(elapsed / duration);
                float radius = Mathf.Lerp(initialRadius, Mathf.Abs(targetRadius), progress);
                Quaternion orbitRotation = Quaternion.AngleAxis(orbitSpeed * elapsed, Vector3.up);
                Quaternion selfRotation = Quaternion.AngleAxis(selfRotateSpeed * elapsed, Vector3.up);
                Vector3 currentCenter = orbitCenter
                    + (orbitRotation * (radialDirection * radius))
                    + (Vector3.up * (initialCenter.y - orbitCenter.y));
                int activeCount = 0;

                for (int i = 0; i < parts.Count; i++)
                {
                    Primitive primitive = parts[i];

                    if (primitive == null || primitive.AdminToyBase == null)
                    {
                        continue;
                    }

                    primitive.Position = currentCenter + (selfRotation * initialLocalOffsets[i]);
                    primitive.Rotation = selfRotation * initialRotations[i];
                    activeCount++;
                }

                if (hasLight && light != null && light.AdminToyBase != null)
                {
                    light.Position = currentCenter + (orbitRotation * initialLightOffset);
                    light.Rotation = orbitRotation * initialLightRotation;
                }

                if (activeCount == 0)
                {
                    yield break;
                }

                yield return Timing.WaitForOneFrame;
            }
        }

        private static float SmoothStep01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - (2f * value));
        }

        private static bool IsValidSpeed(float speed)
        {
            return !float.IsNaN(speed) && !float.IsInfinity(speed);
        }
    }
}
