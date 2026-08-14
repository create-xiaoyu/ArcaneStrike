using Exiled.Events.EventArgs.Server;

namespace ArcaneStrike.Events
{
    public class ServerEvents
    {

        public void OnRoundEnded(RoundEndedEventArgs eventArgs)
        {
            API.Spawn.StopDeployment();
            API.ArcaneStrikeAPI.RemoveArcaneStrike();
        }

        public void OnRoundRestart()
        {
            API.Spawn.StopDeployment();
            API.ArcaneStrikeAPI.RemoveArcaneStrike();
        }
    }
}
