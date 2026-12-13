using System;
using UnityEngine;
using UnityEngine.UI;

namespace HackedDesign.UI
{
    public class EndLevelPresenter : AbstractPresenter
    {
        [SerializeField] private Text resultText;
        [SerializeField] private string successText = "Success";
        [SerializeField] private string bailedText = "Bailed";
        [SerializeField] private string deadText = "Dead";
        [Tooltip("Optional: ghosts saved, guards faced and alarm.")]
        [SerializeField] private Text statsText;
        [Header("Continue button")]
        [SerializeField] private Text continueButtonText;
        [SerializeField] private string continueLabel = "Continue";
        [SerializeField] private string retryLabel = "Retry";

        public event Action Continue;
        public event Action Exit;

        public void SetResult(RaidResult result)
        {
            if (continueButtonText != null)
            {
                continueButtonText.text = result == RaidResult.Dead ? retryLabel : continueLabel;
            }

            if (resultText == null)
            {
                return;
            }

            resultText.text = result switch
            {
                RaidResult.Success => successText,
                RaidResult.Bailed => bailedText,
                RaidResult.Dead => deadText,
                _ => result.ToString()
            };
        }

        public void SetStats(RaidState raid)
        {
            if (statsText == null) return;
            statsText.text = $"Ghosts saved  {raid.GhostsSaved}\nGuards faced  {raid.GuardsSpawned}\nAlarm  {raid.Alarm}/{raid.MaxAlarm}";
        }

        public void ContinueClick() => Continue?.Invoke();

        public void ExitClick() => Exit?.Invoke();
    }
}
