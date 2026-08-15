using AdminToys;
using Exiled.API.Enums;
using Exiled.API.Features;
using Exiled.API.Features.Toys;
using MEC;
using System;
using System.Collections.Generic;
using UnityEngine;
using ArcaneStrike.API.Audio;
using Light = Exiled.API.Features.Toys.Light;

namespace ArcaneStrike.API
{
    public class Spawn
    {
        private static CoroutineHandle deploymentHandle;
        private static bool isDeploymentRunning;

        public static bool IsDeploymentRunning => isDeploymentRunning;

        public static bool StartDeployment()
        {
            if (isDeploymentRunning || ArcaneStrikeAPI.allPrimitiveModel.Count > 0)
            {
                return false;
            }

            Map.ChangeLightsColor(new Color(1f, 0.02f, 0.02f, 1f));

            
            if (MainClass.Instance.Config.CASSIEEnable)
            {
                AudioManager.PlayAsync(MainClass.Instance.Config.CASSIEAudio);
            }

            if (MainClass.Instance.Config.AudioEnable)
            {
                AudioManager.PlayAsync(MainClass.Instance.Config.AudioFile);
            }

            Map.Broadcast(10, "<color=red>站点恢复失败</color> —— <color=red>终焉协议已启动</color>。\n<color=red>本设施的地下区域将在倒计时 90 秒后自毁</color>。", shouldClearPrevious: true);

            Timing.CallDelayed(5f, () =>
            {
                isDeploymentRunning = true;
                deploymentHandle = Timing.RunCoroutine(DeployMagicArray());
            });
            return true;
        }

        public static void StopDeployment()
        {
            isDeploymentRunning = false;
            Animation.StopPersistentAnimations();
            AudioManager.StopAll();

            if (deploymentHandle.IsValid)
            {
                Timing.KillCoroutines(deploymentHandle);
                deploymentHandle = default(CoroutineHandle);
            }
        }

        private static IEnumerator<float> DeployMagicArray()
        {
            Config config = MainClass.Instance.Config;
            Vector3 arrayCenter = new Vector3(
                config.MagicArrayPositionX,
                config.MagicArrayPositionY,
                config.MagicArrayPositionZ);

            Vector3 chargeCenter = new Vector3(21f, 291f, -42f);

            List<Primitive> chargePentagram = ArcaneStrikeAPI.GenPentagram(
                chargeCenter.x,
                chargeCenter.y,
                chargeCenter.z,
                0.7f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                spawn: false);

            List<Primitive> chargeCircle = ArcaneStrikeAPI.GenCircle(
                chargeCenter.x,
                chargeCenter.y,
                chargeCenter.z,
                0.8f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                64,
                false);

            List<Primitive> chargeSeal = Combine(chargePentagram, chargeCircle);

            Light chargeLight = ArcaneStrikeAPI.GenLight(
                chargeCenter.x,
                chargeCenter.y + 5f,
                chargeCenter.z,
                ArcaneStrikeAPI.GetConfigColor(config.LightsColor),
                config.LightsRange,
                config.LightsIntensity);

            yield return Timing.WaitUntilDone(
                Animation.ScaleInPrimitives(chargeSeal, chargeCenter, 5f, 20f, true));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Animation.RunRotateAnimation(chargeSeal, 20f);

            Primitive sphere = Primitive.Create(
                PrimitiveType.Sphere,
                PrimitiveFlags.Visible,
                chargeCenter,
                Vector3.zero,
                Vector3.one * 0.01f,
                true,
                ArcaneStrikeAPI.GetConfigColor(config.MagicArrayColor));

            ArcaneStrikeAPI.allPrimitiveModel.Add(sphere);

            Vector3 sphereScale = Vector3.one * (1.5f * config.MagicArrayScale);
            yield return Timing.WaitUntilDone(
                Animation.ScalePrimitive(sphere, Vector3.one * 0.01f, sphereScale, 3f));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            yield return Timing.WaitUntilDone(
                Animation.MovePrimitiveWithLight(sphere, chargeLight, arrayCenter, 3f));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            foreach (Player player in Player.List)
            {
                // 白屏
                player.EnableEffect(EffectType.Flashed, 3f, true);

                // 近距离的模糊效果
                player.EnableEffect(EffectType.Blurred, 4f, true);

                // 耳鸣、声音模糊
                player.EnableEffect(EffectType.Deafened, 5f, true);
            }

            yield return Timing.WaitUntilDone(
                Animation.ScalePrimitive(
                    sphere,
                    sphereScale,
                    Vector3.one * (1000f * config.MagicArrayScale),
                    1.5f
                )
            );

            DestroyTemporary(sphere);
            DestroyTemporary(chargeSeal);

            yield return Timing.WaitForSeconds(3f);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            List<Primitive> pentagram = ArcaneStrikeAPI.GenPentagram(
                arrayCenter.x,
                arrayCenter.y,
                arrayCenter.z,
                1.5f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                spawn: false);

            Light downLight = ArcaneStrikeAPI.GenLight(
                arrayCenter.x,
                arrayCenter.y - 5f,
                arrayCenter.z,
                ArcaneStrikeAPI.GetConfigColor(config.LightsColor),
                config.LightsRange,
                config.LightsIntensity);

            Light topLight = ArcaneStrikeAPI.GenLight(
                arrayCenter.x,
                arrayCenter.y + 5f,
                arrayCenter.z,
                ArcaneStrikeAPI.GetConfigColor(config.LightsColor),
                config.LightsRange,
                config.LightsIntensity);

            Animation.RunLightOrbitAnimation(
                new List<Light> { downLight, topLight },
                20f,
                arrayCenter,
                Vector3.forward);

            yield return Timing.WaitUntilDone(
                Animation.ScaleInPrimitives(pentagram, arrayCenter, 5f, 10f, true));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Animation.RunRotateAnimation(pentagram, 10f);

            List<Primitive> outerCircle = ArcaneStrikeAPI.GenCircle(
                arrayCenter.x,
                arrayCenter.y,
                arrayCenter.z,
                7.2f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                100,
                false);

            yield return Timing.WaitUntilDone(
                Animation.ScaleInPrimitives(outerCircle, arrayCenter, 3f, 0f, true));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            List<Primitive> hexagram = ArcaneStrikeAPI.GenHexagram(
                arrayCenter.x,
                arrayCenter.y,
                arrayCenter.z,
                4f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                spawn: false);

            List<Primitive> innerCircle = ArcaneStrikeAPI.GenCircle(
                arrayCenter.x,
                arrayCenter.y,
                arrayCenter.z,
                4.1f * config.MagicArrayScale,
                config.MagicArrayLineWidth,
                config.MagicArrayLineThickness,
                100,
                false);

            yield return Timing.WaitUntilDone(
                Animation.ScaleInPrimitives(
                    Combine(hexagram, innerCircle),
                    arrayCenter,
                    2f,
                    -9f,
                    true));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Animation.RunRotateAnimation(hexagram, -9f);

            List<SatelliteFormation> satellites = CreateSatelliteFormations(arrayCenter, config);
            List<CoroutineHandle> approachHandles = new List<CoroutineHandle>(satellites.Count);

            foreach (SatelliteFormation satellite in satellites)
            {
                approachHandles.Add(Timing.RunCoroutine(Animation.ApproachFormation(
                    satellite.Parts,
                    satellite.Light,
                    arrayCenter,
                    28f,
                    10f,
                    20f,
                    50f)));
            }

            foreach (CoroutineHandle handle in approachHandles)
            {
                yield return Timing.WaitUntilDone(handle);
            }

            if (!isDeploymentRunning)
            {
                yield break;
            }

            List<Light> satelliteLights = new List<Light>(satellites.Count);

            foreach (SatelliteFormation satellite in satellites)
            {
                Animation.RunRotateAnimation(satellite.Parts, 20f, 50f, arrayCenter);
                satelliteLights.Add(satellite.Light);
            }

            Animation.RunLightOrbitAnimation(satelliteLights, 20f, arrayCenter);

            float[] runeScales = { 4f, 5f, 6f, 7f };

            for (int i = 0; i < runeScales.Length; i++)
            {
                List<Primitive> runes = ArcaneStrikeAPI.GenRunes(
                    arrayCenter.x,
                    arrayCenter.y,
                    arrayCenter.z,
                    runeScales[i] * config.MagicArrayScale,
                    (float)Math.Round(config.MagicArrayLineWidth / 2f, 2),
                    config.MagicArrayLineThickness,
                    100,
                    spawn: false);

                yield return Timing.WaitUntilDone(
                    Animation.ScaleInPrimitives(runes, arrayCenter, 1f, 10f, true));

                if (!isDeploymentRunning)
                {
                    yield break;
                }

                Animation.RunRuneAnimation(runes, 10f, arrayCenter, 2f, 100);

                if (i < runeScales.Length - 1)
                {
                    yield return Timing.WaitForSeconds(2f);

                    if (!isDeploymentRunning)
                    {
                        yield break;
                    }
                }
            }

            yield return Timing.WaitForSeconds(5f);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Primitive strikeSphere = CreateSphere(arrayCenter, config);
            Vector3 strikeSphereScale = Vector3.one * (2f * config.MagicArrayScale);
            CoroutineHandle strikeChargeHandle = Timing.RunCoroutine(
                Animation.ScalePrimitive(
                    strikeSphere,
                    Vector3.one * 0.01f,
                    strikeSphereScale,
                    5f));

            yield return Timing.WaitForSeconds(4.5f);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Vector3 groundImpact = new Vector3(arrayCenter.x, 291f, arrayCenter.z);
            Primitive beam = Primitive.Create(
                PrimitiveType.Cylinder,
                PrimitiveFlags.Visible,
                arrayCenter,
                Vector3.zero,
                Vector3.one * 0.01f,
                false,
                ArcaneStrikeAPI.GetConfigColor(config.MagicArrayColor));

            ArcaneStrikeAPI.allPrimitiveModel.Add(beam);

            CoroutineHandle beamHandle = Timing.RunCoroutine(
                Animation.ExtendBeamDown(
                    beam,
                    arrayCenter,
                    groundImpact.y,
                    2.5f * config.MagicArrayScale,
                    2f));

            CoroutineHandle groundLightHandle = Timing.RunCoroutine(
                Animation.MoveLight(chargeLight, groundImpact, 2f));

            yield return Timing.WaitUntilDone(strikeChargeHandle);
            yield return Timing.WaitUntilDone(beamHandle);
            yield return Timing.WaitUntilDone(groundLightHandle);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            yield return Timing.WaitForSeconds(2f);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Primitive groundSphere = CreateSphere(groundImpact, config);
            Vector3 groundSphereScale = Vector3.one * (12.5f * config.MagicArrayScale);

            yield return Timing.WaitUntilDone(
                Animation.ScalePrimitive(
                    groundSphere,
                    Vector3.one * 0.01f,
                    groundSphereScale,
                    10f));

            if (!isDeploymentRunning)
            {
                yield break;
            }

            foreach (Player player in Player.List)
            {
                player.Kill(DamageType.Custom);
            }

            DestroyTemporary(beam);

            yield return Timing.WaitUntilDone(
                Animation.ScalePrimitive(
                    groundSphere,
                    groundSphereScale,
                    Vector3.one * (1000f * config.MagicArrayScale),
                    1.5f));

            DestroyTemporary(groundSphere);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            Animation.StopPersistentAnimations();
            List<Primitive> collapseParts = new List<Primitive>(ArcaneStrikeAPI.allPrimitiveModel);
            List<Light> collapseLights = new List<Light>(ArcaneStrikeAPI.lights);

            CoroutineHandle collapsePrimitivesHandle = Timing.RunCoroutine(
                Animation.CollapsePrimitives(collapseParts, arrayCenter, 5f));
            CoroutineHandle collapseLightsHandle = Timing.RunCoroutine(
                Animation.CollapseLights(collapseLights, arrayCenter, 5f));

            yield return Timing.WaitUntilDone(collapsePrimitivesHandle);
            yield return Timing.WaitUntilDone(collapseLightsHandle);

            if (!isDeploymentRunning)
            {
                yield break;
            }

            ArcaneStrikeAPI.RemoveArcaneStrike();
            isDeploymentRunning = false;
            deploymentHandle = default(CoroutineHandle);
        }

        private static Primitive CreateSphere(Vector3 position, Config config)
        {
            Primitive sphere = Primitive.Create(
                PrimitiveType.Sphere,
                PrimitiveFlags.Visible,
                position,
                Vector3.zero,
                Vector3.one * 0.01f,
                true,
                ArcaneStrikeAPI.GetConfigColor(config.MagicArrayColor));

            ArcaneStrikeAPI.allPrimitiveModel.Add(sphere);
            return sphere;
        }

        private static List<SatelliteFormation> CreateSatelliteFormations(Vector3 center, Config config)
        {
            Vector3[] directions =
            {
                Vector3.right,
                Vector3.left,
                Vector3.forward,
                Vector3.back,
            };

            List<SatelliteFormation> satellites = new List<SatelliteFormation>(directions.Length);

            foreach (Vector3 direction in directions)
            {
                Vector3 startCenter = center + (direction * 40f);

                List<Primitive> pentagram = ArcaneStrikeAPI.GenPentagram(
                    startCenter.x,
                    startCenter.y,
                    startCenter.z,
                    1f * config.MagicArrayScale,
                    config.MagicArrayLineWidth,
                    config.MagicArrayLineThickness);

                List<Primitive> circle = ArcaneStrikeAPI.GenCircle(
                    startCenter.x,
                    startCenter.y,
                    startCenter.z,
                    1.1f * config.MagicArrayScale,
                    config.MagicArrayLineWidth,
                    config.MagicArrayLineThickness,
                    100);

                Light light = ArcaneStrikeAPI.GenLight(
                    startCenter.x,
                    startCenter.y - 5f,
                    startCenter.z,
                    ArcaneStrikeAPI.GetConfigColor(config.LightsColor),
                    50f,
                    config.LightsIntensity);

                satellites.Add(new SatelliteFormation(Combine(pentagram, circle), light));
            }

            return satellites;
        }

        private static List<Primitive> Combine(params List<Primitive>[] groups)
        {
            List<Primitive> result = new List<Primitive>();

            foreach (List<Primitive> group in groups)
            {
                if (group != null)
                {
                    result.AddRange(group);
                }
            }

            return result;
        }

        private static void DestroyTemporary(Primitive primitive)
        {
            if (primitive != null && primitive.AdminToyBase != null)
            {
                primitive.Destroy();
                ArcaneStrikeAPI.allPrimitiveModel.Remove(primitive);
            }
        }

        private static void DestroyTemporary(List<Primitive> primitives)
        {
            if (primitives == null)
            {
                return;
            }

            foreach (Primitive primitive in primitives)
            {
                DestroyTemporary(primitive);
            }
        }

        private sealed class SatelliteFormation
        {
            public SatelliteFormation(List<Primitive> parts, Light light)
            {
                Parts = parts;
                Light = light;
            }

            public List<Primitive> Parts { get; }

            public Light Light { get; }
        }
    }
}
