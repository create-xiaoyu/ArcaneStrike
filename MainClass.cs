using Exiled.API.Features;
using ServerHandler = Exiled.Events.Handlers.Server;

using System.Reflection;
using ArcaneStrike.API.Audio;
using ArcaneStrike.Events;


namespace ArcaneStrike
{
    public class MainClass : Plugin<Config>
    {
        public override string Name => "ArcaneStrike"; // 插件名称
        public override string Author => "create_xiaoyu"; // 插件作者
        public override System.Version Version => Assembly.GetExecutingAssembly().GetName().Version; // 插件版本

        /// <summary>
        /// Gets the plugin instance created and configured by EXILED.
        /// </summary>
        public static MainClass Instance { get; private set; }

        private ServerEvents ServerEventHandler; // 服务器事件处理器

        public override void OnEnabled() // 插件启用
        {
            Instance = this;
            ServerEventHandler = new ServerEvents();

            EmbeddedDependencyLoader.Initialize();
            AudioManager.Initialize();
            PreloadConfiguredAudio();

            ServerHandler.RoundEnded += ServerEventHandler.OnRoundEnded; // 注册回合结束事件
            ServerHandler.RestartingRound += ServerEventHandler.OnRoundRestart; // 注册回合重启事件

            Log.Info("插件已加载");
            base.OnEnabled();
        }

        public override void OnDisabled() // 插件禁用
        {
            ServerHandler.RoundEnded -= ServerEventHandler.OnRoundEnded; // 注册回合结束事件
            ServerHandler.RestartingRound -= ServerEventHandler.OnRoundRestart; // 注销回合重启事件

            ServerEventHandler = null;

            API.Spawn.StopDeployment();
            API.ArcaneStrikeAPI.RemoveArcaneStrike();
            AudioManager.Shutdown();
            EmbeddedDependencyLoader.Shutdown();
            if (ReferenceEquals(Instance, this))
                Instance = null;
            Log.Info("插件已卸载");
            base.OnDisabled();
        }

        private void PreloadConfiguredAudio()
        {
            if (Config.CASSIEEnable)
                AudioManager.Preload(Config.CASSIEAudio);

            if (Config.AudioEnable)
                AudioManager.Preload(Config.AudioFile);
        }
    }
}
