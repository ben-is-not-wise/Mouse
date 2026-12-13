using UnityEngine;
using HackedDesign.UI;

namespace HackedDesign
{
    public class LevelEndState : AbstractState
    {
        private readonly IGame game; 
        private readonly EndLevelPresenter endLevelMenu;
        private readonly RaidResult result;

        public RaidResult Result => result;

        public override bool PlayerActionAllowed => false;
        public override bool Battle => false;

        public LevelEndState(IGame game, RaidResult result)
        {
            this.game = game;
            this.result = result;
            this.endLevelMenu = UIManager.Instance.EndLevel;
        }

        public override void Begin()
        {
            Debug.Log("Raid result: " + result);
            game.EnemyManager.StopAll();
            game.Player.Stop();
            game.Player.Character.SetStateIdle();

            endLevelMenu.Continue += OnContinue;
            endLevelMenu.Exit += OnExit;
            endLevelMenu.SetResult(result);
            endLevelMenu.SetStats(game.Raid);
            endLevelMenu.Show();

        }

        public override void End()
        {
            endLevelMenu.Continue -= OnContinue;
            endLevelMenu.Exit -= OnExit;
            endLevelMenu.Hide();
        }

        public override void Update()
        {
            //game.Player.UpdateIdleBehaviour();
        }

        private void OnContinue()
        {
            if (result == RaidResult.Dead)
            {
                Retry();
                return;
            }

            if (game.GameData.FinishedTutorial)
            {
                game.SetStateIntermission();
            }
            else
            {
                game.SetStateAct0LoadTutorialLevel();
            }
        }

        // Dead: replay the raid (was DeathState.OnRestart).
        private void Retry()
        {
            if (game.GameData.FinishedTutorial)
            {
                game.SetStateLoadLevel();
            }
            else
            {
                game.SetStateAct0LoadTutorialLevel();
            }
        }

        private void OnExit() => game.SetStateMainMenu();
    }
}
