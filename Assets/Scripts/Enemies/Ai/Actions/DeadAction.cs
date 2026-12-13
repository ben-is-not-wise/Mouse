#nullable enable

namespace HackedDesign
{
    /// <summary>
    /// Terminal action. Never chosen by score; EnemyController forces it forever on death,
    /// so the brain stops picking anything else.
    /// </summary>
    public class DeadAction : IUtilityAction
    {
        public float Score(IAi ai, AiContext ctx) => 0f;

        public void Begin(IAi ai)
        {
            ai.Character.ExecuteCommand(new AimCommand(false));
            ai.Character.ExecuteCommand(new MoveCommand(0, 0));
            ai.Icon.Hide();
        }

        public void End(IAi ai) { }

        public void Perform(IAi ai, AiContext ctx) => ai.Character.ExecuteCommand(new MoveCommand(0, 0));
    }
}
