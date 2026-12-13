#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Turns sightings into Alarm points while playing. One point per AlarmCooldown,
    /// however many guards spot Mouse at once.
    /// </summary>
    public class AlarmHandler
    {
        private readonly IGame game;
        private float nextAlarmTime = 0f;

        public AlarmHandler(IGame game) => this.game = game;

        public void Bind()
        {
            nextAlarmTime = 0f;
            Spotting.OnSpotted += HandleSpotted;
        }

        public void Unbind() => Spotting.OnSpotted -= HandleSpotted;

        private void HandleSpotted(Component spotter, Vector3 position)
        {
            if (Time.time < nextAlarmTime) return;
            nextAlarmTime = Time.time + game.GameSettings.AlarmCooldown;
            Debug.Log("Spotted by " + spotter.name + ", alarm +1", spotter);
            game.Raid.AddAlarm();
            Reinforcements.Call(game, game.GameSettings.GuardsPerAlarm, position, "alarm");
        }
    }
}
