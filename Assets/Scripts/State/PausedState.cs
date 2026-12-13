using HackedDesign.UI;
using UnityEngine;

namespace HackedDesign
{
    [TransitionsTo(typeof(MainMenuState))]
    public class PausedState : AbstractState
    {
        private readonly IGame game;
        private readonly PausePresenter pauseMenu;

        public override bool PlayerActionAllowed => false;
        public override bool Battle => false;

        private float prevTimeScale = 0;

        public PausedState(IGame game, PausePresenter pauseMenu)
        {
            this.game = game;
            this.pauseMenu = pauseMenu;
        }

        public override void Begin()
        {
            pauseMenu.Continue += OnContinue;
            pauseMenu.Exit += OnExit;
            pauseMenu.Show();
            pauseMenu.Repaint();
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        public override void End()
        {
            pauseMenu.Continue -= OnContinue;
            pauseMenu.Exit -= OnExit;
            pauseMenu.Hide();
            Time.timeScale = prevTimeScale;
        }

        public override void Pause() => game.ResumeFromPause();

        private void OnContinue() => game.ResumeFromPause();

        private void OnExit() => game.SetStateMainMenu();
    }
}