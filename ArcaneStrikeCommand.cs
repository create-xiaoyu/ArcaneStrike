using ArcaneStrike.API;
using CommandSystem;
using System;
using UnityEngine;

namespace ArcaneStrike
{
    [CommandHandler(typeof(RemoteAdminCommandHandler))]
    public class ArcaneStrikeCommand : ParentCommand
    {
        public ArcaneStrikeCommand() {
            LoadGeneratedCommands();
        }

        public override string Command { get; } = "arcanestrike";
        public override string[] Aliases { get; } = { "as" };
        public override string Description { get; } = "ArcaneStrike 插件管理命令";

        public override void LoadGeneratedCommands()
        {
            RegisterCommand(new RunFeature());
            RegisterCommand(new RemoveFeature());
            RegisterCommand(new TestFeature());
        }

        protected override bool ExecuteParent(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            response = "ArcaneStrike命令:\n" +
                "as run\n";

            return true;
        }
    }

    public class RunFeature : ICommand
    {
        public string Command { get; } = "run";
        public string[] Aliases { get; } = { "add" };
        public string Description { get; } = "开启一次奇术打击";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count >= 1)
            {
                response = "用法: as run";
                return false;
            }

            if (Spawn.IsDeploymentRunning || ArcaneStrikeAPI.allPrimitiveModel.Count >= 1)
            {
                response = "奇术打击正在进行中";
                return false;
            }

            if (!Spawn.StartDeployment())
            {
                response = "奇术打击启动失败";
                return false;
            }
            
            response = "奇术打击已启动";
            return true;
        }
    }

    public class RemoveFeature : ICommand
    {
        public string Command { get; } = "remove";
        public string[] Aliases { get; } = { "del", "delete" };
        public string Description { get; } = "中止正在进行的奇书打击";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            if (arguments.Count >= 1)
            {
                response = "用法: as remove";
                return false;
            }

            if (!Spawn.IsDeploymentRunning && ArcaneStrikeAPI.allPrimitiveModel.Count == 0)
            {
                response = "当前没有正在进行的奇术打击";
                return false;
            }

            Spawn.StopDeployment();
            ArcaneStrikeAPI.RemoveArcaneStrike();

            response = "奇术打击已中止";
            return true;
        }
    }

    public class TestFeature : ICommand
    {
        public string Command { get; } = "test";
        public string[] Aliases { get; } = { "ttt" };
        public string Description { get; } = "开启一次奇术打击";

        public bool Execute(ArraySegment<string> arguments, ICommandSender sender, out string response)
        {
            ArcaneStrikeAPI.GenCircle(
                MainClass.Instance.Config.MagicArrayPositionX,
                MainClass.Instance.Config.MagicArrayPositionY,
                MainClass.Instance.Config.MagicArrayPositionZ,
                float.Parse(arguments.At(0)),
                MainClass.Instance.Config.MagicArrayLineWidth,
                MainClass.Instance.Config.MagicArrayLineThickness,
                int.Parse(arguments.At(1))
                );

            response = "奇术打击已启动";
            return true;
        }
    }
}
