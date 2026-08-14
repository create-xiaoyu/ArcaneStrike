using Exiled.API.Interfaces;
using System.ComponentModel;

namespace ArcaneStrike
{
    public class Config : IConfig
    {
        [Description("是否启用插件")]
        public bool IsEnabled { get; set; } = true;
        [Description("是否启用调试模式")]
        public bool Debug { get; set; } = false;

        [Description("法阵规模")]
        public float MagicArrayScale { get; set; } = 1.0f;

        [Description("法阵 X 坐标")]
        public float MagicArrayPositionX { get; set; } = 21f;

        [Description("法阵 Y 坐标")]
        public float MagicArrayPositionY { get; set; } = 325f;

        [Description("法阵 Z 坐标")]
        public float MagicArrayPositionZ { get; set; } = -42f;

        [Description("法阵线条宽度")]
        public float MagicArrayLineWidth { get; set; } = 0.5f;

        [Description("法阵线条厚度")]
        public float MagicArrayLineThickness { get; set; } = 0.1f;

        [Description("法阵颜色")]
        public string MagicArrayColor { get; set; } = "#FFFFFFFF";

        [Description("光源颜色")]
        public string LightsColor { get; set; } = "#ECA8FFFF";

        [Description("光源范围")]
        public float LightsRange { get; set; } = 10000f;

        [Description("光源强度")]
        public float LightsIntensity { get; set; } = 90000f;
    }
}
