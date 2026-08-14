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

            //List<Primitive> runes1 = ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    3.6f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //List<Primitive> runes2 = ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    3.7f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //List<Primitive> runes3 = ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    3.8f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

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

            Animation.RunRotateAnimation(pentagram, 10f);
            Animation.RunRotateAnimation(hexagram, -9f);
        }

        public static void GenOutsideMagicArray()
        {
            ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX + 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX - 28f,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            ArcaneStrikeAPI.GenPentagram(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28f,
                1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness
                );

            ArcaneStrikeAPI.GenPentagram(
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

            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX + 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX - 28,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ + 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ - 28,
                1.1f * MainClass.Instance.Config.MagicArrayScale,
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                100
                );

            //ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX + 20,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    3.6f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX - 20,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    3.7f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ + 20,
            //    3.8f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ - 20,
            //    3.9f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );

            //ArcaneStrikeAPI.GenRunes(
            //    MainClass.Instance.Config.MagicArrayPositionX,
            //    MainClass.Instance.Config.MagicArrayPositionY,
            //    MainClass.Instance.Config.MagicArrayPositionZ,
            //    7.5f * MainClass.Instance.Config.MagicArrayScale,
            //    ((float)Math.Round(MainClass.Instance.Config.MagicArrayLineWidth / 2f, 2)),
            //    MainClass.Instance.Config.MagicArrayLineThickness,
            //    100
            //    );
        }
    }
}
