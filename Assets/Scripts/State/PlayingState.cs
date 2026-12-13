#nullable enable
using HackedDesign.UI;
using UnityEngine;

namespace HackedDesign
{
    [TransitionsTo(typeof(PausedState), typeof(OSState), typeof(LevelEndState))]
    public class PlayingState : AbstractState
    {
        private readonly IGame game;

        private readonly RaidExitHandler exitHandler;
        private readonly AlarmHandler alarmHandler;

        public override bool PlayerActionAllowed => true;
        public override bool Battle => true;
        public override bool LevelComplete => game.Raid.ObjectiveDone;

        public PlayingState(IGame game)
        {
            this.game = game;
            this.exitHandler = new RaidExitHandler(game);
            this.alarmHandler = new AlarmHandler(game);
        }

        public override void Begin()
        {
            Debug.Log("Set start battle");
            game.Player.Character.SetOutfit("Street");
            game.Player.Character.ExecuteCommand(new RollToggleCommand(false));
            game.Player.Character.SetStateBattle();
            game.UI.ActionBar.Show();
            game.UI.Trace.Show();
            exitHandler.Bind();
            alarmHandler.Bind();
        }

        public override void End()
        {
            exitHandler.Unbind();
            alarmHandler.Unbind();
            game.Player.Stop();
            game.EnemyManager.StopAll();
            game.UI.ActionBar.Hide();
            game.UI.Trace.Hide();
            
        }

        public override void Update()
        {
            exitHandler.Update();

            game.Player.UpdateBattleBehaviour();
            game.EnemyManager.UpdateAllBehaviour();
        }

        public override void FixedUpdate()
        {
            game.Player.FixedUpdateBehaviour();
            game.EnemyManager.UpdateAllFixedBehaviour(game.Player);
        }

        public override void LateUpdate()
        {
            game.Player.LateUpdateBehaviour();
            game.EnemyManager.UpdateAllLateBehaviour();
            game.UI.Trace.Repaint(game.Raid.Alarm, game.Raid.MaxAlarm);
            game.UI.Trace.RepaintGhosts(game.Raid.GhostsSaved, game.Raid.MaxGhosts);
        }

        public override void Pause() => game.SetStatePaused();

        public override void Select() => game.SetStateOS();
    }
}