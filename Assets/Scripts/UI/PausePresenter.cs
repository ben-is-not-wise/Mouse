using HackedDesign.UI;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace HackedDesign.UI
{
    public class PausePresenter : AbstractPresenter
    {
        [SerializeField] private OperatingSystem os;
        [SerializeField] private RectTransform contentsTasks;
        [SerializeField] private RectTransform contentsInterface;
        [SerializeField] private RectTransform contentsStash;
        [SerializeField] private RectTransform contentsMemory;
        [SerializeField] private RectTransform contentsMusic;
        [SerializeField] private RectTransform contentsShutdown;

        [SerializeField] private Button declineButton;

        public event Action Continue;
        public event Action Exit;

        void OnEnable()
        {
            os.changeActions += Repaint;
        }

        void OnDisable()
        {
            os.changeActions -= Repaint;
        }

        public override void Repaint()
        {
            RepaintContents();
        }

        public void RepaintContents()
        {
            Debug.Log("repaint contents");
            declineButton.interactable = Game.Instance.GameData.HasFlag(GameFlags.AcceptBossMission);
            contentsTasks.gameObject.SetActive(os.CurrentTab == OSTab.Tasks);
            contentsInterface.gameObject.SetActive(os.CurrentTab == OSTab.Body);
            contentsStash.gameObject.SetActive(os.CurrentTab == OSTab.Stash);
            contentsMemory.gameObject.SetActive(os.CurrentTab == OSTab.Data);
            contentsMusic.gameObject.SetActive(os.CurrentTab == OSTab.Music);
            contentsShutdown.gameObject.SetActive(os.CurrentTab == OSTab.Shutdown);
        }

        public void OnDecline()
        {
            OnContinue();
        }

        public void OnAccept()
        {
            if (!Game.Instance.GameData.HasFlag(GameFlags.AcceptBossMission))
            {
                Game.Instance.GameData.AddFlag(GameFlags.AcceptBossMission);
            }
            OnContinue();
        }

        public void OnContinue() => Continue?.Invoke();

        public void OnExit() => Exit?.Invoke();

    }
}
