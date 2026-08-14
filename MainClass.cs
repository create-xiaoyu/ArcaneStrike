using Exiled.API.Features;

using System.Reflection;

namespace ArcaneStrike
{
    public class MainClass : Plugin<Config>
    {
        public override string Name => "ArcaneStrike"; // 插件名称
        public override string Author => "create_xiaoyu"; // 插件作者
        public override System.Version Version => Assembly.GetExecutingAssembly().GetName().Version; // 插件版本

        private static readonly MainClass Singleton = new MainClass(); // 创建插件单例对象
        public static MainClass Instance => Singleton; // 获取插件单例对象

        public override void OnEnabled() // 插件启用
        {
            Log.Info("插件已加载");
            base.OnEnabled();
        }

        public override void OnDisabled() // 插件禁用
        {
            API.Spawn.StopDeployment();
            API.ArcaneStrikeAPI.RemoveArcaneStrike();
            Log.Info("插件已卸载");
            base.OnDisabled();
        }
    }
}
