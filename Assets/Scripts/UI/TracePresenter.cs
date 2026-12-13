using UnityEngine;

namespace HackedDesign.UI
{
    public class TracePresenter : AbstractPresenter
    {
        [SerializeField] private UnityEngine.UI.Text traceLabel;
        [SerializeField] private UnityEngine.UI.Slider traceSlider;
        [Tooltip("Optional: ghosts saved / max, shown beside the Alarm. Hidden until a server is implanted.")]
        [SerializeField] private UnityEngine.UI.Text ghostsLabel;

        // Shows the raid Alarm level (was the level countdown timer).
        public void Repaint(int alarm, int maxAlarm)
        {
            traceLabel.text = alarm.ToString();
            traceSlider.maxValue = maxAlarm;
            traceSlider.value = alarm;
        }

        public void RepaintGhosts(int saved, int max)
        {
            if (ghostsLabel == null) return;
            ghostsLabel.enabled = max > 0;
            ghostsLabel.text = $"GHOSTS {saved}/{max}";
        }
    }
}
