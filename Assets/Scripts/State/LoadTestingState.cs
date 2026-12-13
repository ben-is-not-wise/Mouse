using UnityEngine;

namespace HackedDesign
{
    // Sets up the testing skyline, then hands over to PlayingState like LoadLevelState does.
    [TransitionsTo(typeof(PlayingState))]
    public class LoadTestingState : AbstractState
    {
        private readonly IGame game;

        public override bool PlayerActionAllowed => true;
        public override bool Battle => true;

        public LoadTestingState(IGame game)
        {
            this.game = game;
        }

        public override void Begin()
        {
            Debug.Log("Load Testing State");
            game.Raid.Reset();
            game.Level.RainOn();
            game.Player.Reset();
            game.Player.Character.OperatingSystem.Enabled = true;
            game.Level.Reset();
            game.Player.Teleport(game.Level.GetLevelPlayerSpawnLocation() + Vector3.up);
            game.Level.SpawnEnemies(3);
        }

        public override void Update()
        {
            game.SetStatePlaying();
        }
    }
}
