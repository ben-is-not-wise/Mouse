#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HackedDesign.UI
{
    public class BoardPresenter : AbstractPresenter
    {
        [Header("Data")]
        [SerializeField] private OperatingSystem? os;

        [Header("Board")]
        [SerializeField] private Image? boardArt;
        [SerializeField] private Text? boardName;
        [SerializeField] private Text? builtInText;
        [Tooltip("Sockets are placed under this, measured from its top-left corner. Line it up with the board art.")]
        [SerializeField] private RectTransform? socketParent;
        [Tooltip("Anchor and pivot top-left. Disabled in the scene; copies are made per socket.")]
        [SerializeField] private BoardSocketView? socketTemplate;

        [Header("Style")]
        [Tooltip("Indexed by OSCategory: Kinetic, Electric, Ghost.")]
        [SerializeField] private Color[] categoryColours =
        {
            new(1f, 1f, 1f, 1f),
            new(1f, 0.2f, 0.2f, 1f),
            new(0.2f, 1f, 0.4f, 1f)
        };
        [SerializeField] private Color emptyColour = new(1f, 1f, 1f, 0.25f);

        private readonly List<BoardSocketView> views = new();

        void OnEnable()
        {
            if (this.os != null)
            {
                this.os.changeActions += Repaint;
            }
            Repaint();
        }

        void OnDisable()
        {
            if (this.os != null)
            {
                this.os.changeActions -= Repaint;
            }
        }

        public override void Repaint()
        {
            if (this.os == null || this.socketParent == null || this.socketTemplate == null)
            {
                return;
            }

            var board = this.os.Board;
            if (this.boardArt != null)
            {
                this.boardArt.sprite = board != null ? board.Art : null;
                this.boardArt.enabled = board != null && board.Art != null;
                if (this.boardArt.enabled)
                {
                    this.boardArt.SetNativeSize();
                }
            }
            if (this.boardName != null)
            {
                this.boardName.text = board != null ? board.displayName : "NO BOARD";
            }
            if (this.builtInText != null)
            {
                this.builtInText.text = board != null && board.BuiltInHack != null ? board.BuiltInHack.displayName : "";
            }

            var sockets = board != null ? board.Sockets : (IReadOnlyList<BoardSocket>)new List<BoardSocket>();
            this.EnsureViews(sockets.Count);

            int chip = 0;
            int upgrade = 0;
            for (int i = 0; i < sockets.Count; i++)
            {
                var socket = sockets[i];
                var view = this.views[i];
                ((RectTransform)view.transform).anchoredPosition = new Vector2(socket.position.x, -socket.position.y);

                switch (socket.kind)
                {
                    case SocketKind.Chip:
                        var chipInstance = chip < this.os.ChipSlots.Count ? this.os.ChipSlots[chip] : null;
                        chip++;
                        var definition = chipInstance?.definition;
                        view.Show(definition, definition != null ? string.Join("\n", definition.Hacks.Cast<Item>().Concat(definition.Upgrades).Where(i => i != null).Select(i => i.displayName)) : "", definition != null ? this.ColourFor(definition.Category) : this.emptyColour);
                        break;
                    case SocketKind.Upgrade:
                        var upgradeInstance = upgrade < this.os.UpgradeSlots.Count ? this.os.UpgradeSlots[upgrade] : null;
                        upgrade++;
                        view.Show(upgradeInstance?.definition, "", upgradeInstance != null ? Color.white : this.emptyColour);
                        break;
                    case SocketKind.Barrier:
                        var barrier = this.os.BarrierSlot?.definition;
                        view.Show(barrier, "", barrier != null ? Color.white : this.emptyColour);
                        break;
                }
            }
        }

        private void EnsureViews(int count)
        {
            while (this.views.Count < count)
            {
                var view = Instantiate(this.socketTemplate!, this.socketParent!);
                view.gameObject.SetActive(true);
                this.views.Add(view);
            }
            for (int i = 0; i < this.views.Count; i++)
            {
                this.views[i].gameObject.SetActive(i < count);
            }
        }

        private Color ColourFor(OSCategory colour)
        {
            int index = (int)colour;
            return index < this.categoryColours.Length ? this.categoryColours[index] : Color.white;
        }
    }
}
