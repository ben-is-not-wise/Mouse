#nullable enable
using UnityEngine;

namespace HackedDesign
{
    // Shared by any state Mouse raids in (PlayingState, LoadTestingState):
    // listens for LevelExit.Reached and ends the level as Success or Bailed.
    public class RaidExitHandler
    {
        private const float BailConfirmWindow = 3f;

        private readonly IGame game;
        private float bailArmedAt = float.NegativeInfinity;
        private LevelExit? armedExit;

        public RaidExitHandler(IGame game) => this.game = game;

        public void Bind() => LevelExit.Reached += OnExitReached;

        public void Unbind() => LevelExit.Reached -= OnExitReached;

        public void Update()
        {
            if (armedExit != null && Time.time > bailArmedAt + BailConfirmWindow)
            {
                armedExit.ResetLabel();
                armedExit = null;
            }
        }

        private void OnExitReached(LevelExit exit)
        {
            if (game.Raid.ObjectiveDone)
            {
                game.SetStateLevelEnd(RaidResult.Success);
                return;
            }

            if (armedExit == exit && Time.time <= bailArmedAt + BailConfirmWindow)
            {
                game.SetStateLevelEnd(RaidResult.Bailed);
                return;
            }

            armedExit = exit;
            bailArmedAt = Time.time;
            exit.ShowBailPrompt();
        }
    }
}
