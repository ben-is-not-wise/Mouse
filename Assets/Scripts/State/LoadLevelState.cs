using UnityEngine;

namespace HackedDesign
{
    [TransitionsTo(typeof(PlayingState))]
    public class LoadLevelState : AbstractState
    {
        private readonly IGame game;

        public override bool PlayerActionAllowed => true;
        public override bool Battle => true;

        public LoadLevelState(IGame game)
        {
            this.game = game;
        }

        public override void Begin()
        {
            game.Raid.Reset();
            LoadLevel();
            game.Player.Reset();
            ApplyDebugLoadout();
            game.Player.Teleport(game.Level.GetLevelPlayerSpawnLocation() + Vector3.up);

            game.Level.SpawnSecurity(10);
        }
            

        private void ApplyDebugLoadout()
        {
            var settings = game.GameSettings;
            if (!settings.UseDebugLoadout || settings.DebugLoadout == null)
            {
                return;
            }
            Debug.Log($"Applying debug loadout: {settings.DebugLoadout.name}");
            game.Player.Character.OperatingSystem.Reset(settings.DebugLoadout);
        }

        private void LoadLevel()
        {
            game.Level.Clear();
            game.Level.Generate(Random.Range(1, 1000));
            game.Level.RainOn();
        }

        public override void Update()
        {
            game.SetStatePlaying();
        }
    }
}
