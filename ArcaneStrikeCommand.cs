using CommandSystem;
using System;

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
            if (arguments.Count < 1)
            {
                response = "用法: as run";
                return false;
            }


            response = "奇术打击已启动";
            return true;
        }
    }
}
