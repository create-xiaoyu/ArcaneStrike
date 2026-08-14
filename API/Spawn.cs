using Exiled.API.Features.Toys;
using System;
using System.Collections.Generic;
using UnityEngine;

using Light = Exiled.API.Features.Toys.Light;

namespace ArcaneStrike.API
{
    public class Spawn
    {
        public static void GenInternalMagicArray()
        {
            List<Primitive> pentagram = ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.5f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            List<Primitive> hexagram = ArcaneStrikeAPI.GenHexagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                4f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            List<Primitive> circle = ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                4.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> runes1 = ArcaneStrikeAPI.GenRunes(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                4f * MainClass.Instance.Config.MagicArrayScale,
                ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> runes2 = ArcaneStrikeAPI.GenRunes(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                5f * MainClass.Instance.Config.MagicArrayScale,
                ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> runes3 = ArcaneStrikeAPI.GenRunes(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                6f * MainClass.Instance.Config.MagicArrayScale,
                ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> runes4 = ArcaneStrikeAPI.GenRunes(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                7f * MainClass.Instance.Config.MagicArrayScale,
                ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            // 创建下方光源
            Light DownLight = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY - 5f,
                MainClass.Instance.Config.MagicArrayPositionZ,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                MainClass.Instance.Config.LightsRange,
                MainClass.Instance.Config.LightsIntensity
                );

            // 创建上方光源
            Light TopLight = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY + 5f,
                MainClass.Instance.Config.MagicArrayPositionZ,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                MainClass.Instance.Config.LightsRange,
                MainClass.Instance.Config.LightsIntensity
                );

            Vector3 pos = new Vector3(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ
                );

            Animation.RunRotateAnimation(pentagram, 10f);
            Animation.RunRotateAnimation(hexagram, -9f);
            Animation.RunRuneAnimation(runes1, 10f, pos, 2f, 100);
            Animation.RunRuneAnimation(runes2, 10f, pos, 2f, 100);
            Animation.RunRuneAnimation(runes3, 10f, pos, 2f, 100);
            Animation.RunRuneAnimation(runes4, 10f, pos, 2f, 100);
            Animation.RunLightOrbitAnimation(
                new List<Light> { DownLight, TopLight },
                20f,
                pos,
                Vector3.forward);
        }

        public static void GenOutsideMagicArray()
        {
            List<Primitive> pentagram1 = ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX + 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            List<Primitive> pentagram2 = ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX - 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            List<Primitive> pentagram3 = ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28f,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            List<Primitive> pentagram4 = ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ - 28f,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                7.2f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> circle1 = ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX + 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> circle2 = ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX - 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> circle3 = ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            List<Primitive> circle4 = ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ - 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            Light light1 = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX + 28,
                MainClass.Instance.Config.MagicArrayPositionY - 5f,
                MainClass.Instance.Config.MagicArrayPositionZ,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                50f,
                MainClass.Instance.Config.LightsIntensity
                );

            Light light2 = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX - 28,
                MainClass.Instance.Config.MagicArrayPositionY - 5f,
                MainClass.Instance.Config.MagicArrayPositionZ,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                50f,
                MainClass.Instance.Config.LightsIntensity
                );

            Light light3 = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY - 5f,
                MainClass.Instance.Config.MagicArrayPositionZ + 28,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                50f,
                MainClass.Instance.Config.LightsIntensity
                );

            Light light4 = ArcaneStrikeAPI.GenLight(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY - 5f,
                MainClass.Instance.Config.MagicArrayPositionZ - 28,
                ArcaneStrikeAPI.GetConfigColor(MainClass.Instance.Config.LightsColor),
                50f,
                MainClass.Instance.Config.LightsIntensity
                );

            Vector3 pos = new Vector3(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ
                );

            Animation.RunRotateAnimation(pentagram1, 20f, 50f, pos);
            Animation.RunRotateAnimation(pentagram2, 20f, 50f, pos);
            Animation.RunRotateAnimation(pentagram3, 20f, 50f, pos);
            Animation.RunRotateAnimation(pentagram4, 20f, 50f, pos);
            Animation.RunRotateAnimation(circle1, 20f, 50f, pos);
            Animation.RunRotateAnimation(circle2, 20f, 50f, pos);
            Animation.RunRotateAnimation(circle3, 20f, 50f, pos);
            Animation.RunRotateAnimation(circle4, 20f, 50f, pos);
            Animation.RunLightOrbitAnimation(new List<Light> { light1, light2, light3, light4 }, 20f, pos);
        }
    }
}
