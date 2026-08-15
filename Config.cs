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
        public float LightsRange { get; set; } = 100f;

        [Description("光源强度")]
        public float LightsIntensity { get; set; } = 90000f;

        [Description("播放的音频")]
        public string AudioFile { get; set; } = "music.mp3";

        [Description("播放的 CASSIE 播报")]
        public string CASSIEAudio { get; set; } = "CASSIE.mp3";

        [Description("是否播放 CASSIE 音频")]
        public bool CASSIEEnable { get; set; } = true;

        [Description("是否播放音频")]
        public bool AudioEnable { get; set; } = true;
    }
}
