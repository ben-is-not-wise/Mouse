using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "OS Board", menuName = "Mouse/OS/OS Board")]
    public class OSBoard : Item
    {
        [SerializeField] private OSCategory category = OSCategory.Ghost;
        [SerializeField] private Hack builtInHack;
        [SerializeField] private Sprite art;
        [SerializeField] private List<BoardSocket> sockets = new();

        public OSCategory Category => this.category;
        public Hack BuiltInHack => this.builtInHack;
        public Sprite Art => this.art;
        public IReadOnlyList<BoardSocket> Sockets => this.sockets;
        public int ChipSlots => this.sockets.Count(s => s.kind == SocketKind.Chip);
        public int UpgradeSlots => this.sockets.Count(s => s.kind == SocketKind.Upgrade);
    }

    [Serializable]
    public class BoardSocket
    {
        public SocketKind kind = SocketKind.Chip;
        [Tooltip("Pixels from the top-left corner of the board art.")]
        public Vector2Int position;
    }

    public enum SocketKind
    {
        Chip,
        Upgrade,
        Barrier
    }
}
