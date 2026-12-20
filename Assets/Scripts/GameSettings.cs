using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace HackedDesign
{
    public enum SkipStage
    {
        None,
        SkipIntro,
        SkipTutLevel,
        SkipAct0
    }

    [Serializable]
    public class NeonDepthEntry
    {
        [SortingLayer] public string layer;
        [Range(0, 1)] public float tubeBrightness = 1f;
        [Tooltip("Multiplies the halo's alpha (NeonEdge / NeonGlow renderers).")]
        [Range(0, 1)] public float haloStrength = 1f;
    }

    [CreateAssetMenu(fileName = "GameSettings", menuName = "Mouse/Settings/Game")]
    public class GameSettings : ScriptableObject
    {
        // FIXME: Make these serialized properties
        [SerializeField] private SkipStage skipStage = SkipStage.None;
        [SerializeField] private bool infiniteMomentum = false;
        [SerializeField] private bool showDamageNumbers = false;
        [SerializeField] private float shatterMagnitude = 10.1f;
        [SerializeField] private float interactDistance = 2.0f;
        //[SerializeField] private float knockbackAmount = 1f;
        //[SerializeField] private float knockbackTime = 0.2f;
        //[SerializeField] private float knockbackFreezeTime = 0.2f;
        [SerializeField] private bool spawnEnemies = true;
        [SerializeField] private bool spawnChaser = true;

        [SerializeField] private bool skipTypewriter = false;

        [Header("Alarm")]
        [Tooltip("Guards that come through a door for each Alarm point.")]
        [SerializeField] private int guardsPerAlarm = 2;
        [Tooltip("Seconds after an Alarm point before another sighting can add one.")]
        [SerializeField] private float alarmCooldown = 3f;

        [Header("Guard caps")]
        [Tooltip("Reinforcements stop while this many guards are alive in the level.")]
        [SerializeField] private int maxActiveGuards = 8;
        [Tooltip("Most reinforcements one level can send in total, so there's always a way out.")]
        [SerializeField] private int maxGuardsPerLevel = 20;

        [Header("Server hold")]
        [Tooltip("Alarm added the moment Mouse implants the server.")]
        [SerializeField] private int implantAlarm = 2;
        [Tooltip("Seconds to upload one ghost.")]
        [SerializeField] private float ghostUploadSeconds = 8f;
        [Tooltip("Most ghosts one server can upload.")]
        [SerializeField] private int maxGhosts = 5;
        [Tooltip("While uploading, a wave of guards every this many seconds. 0 turns the timer off.")]
        [SerializeField] private float holdGuardInterval = 10f;
        [Tooltip("Guards in each timed wave during the hold.")]
        [SerializeField] private int guardsPerHoldWave = 1;
        [Tooltip("Guards sent each time a ghost finishes uploading. 0 turns this off.")]
        [SerializeField] private int guardsPerGhost = 1;

        [Header("Security budget")]
        [Tooltip("No guards, cameras or traps are bought within this many units (left or right) of the start, which is also the exit.")]
        [SerializeField] private float securitySafeRadius = 12f;

        [Header("Neon depth")]
        [Tooltip("Per sorting layer: how bright neon tubes are and how strong their halo is. Layers not listed keep full strength. Read by NeonDepth.")]
        [SerializeField] private List<NeonDepthEntry> neonDepth = new List<NeonDepthEntry>
        {
            new NeonDepthEntry { layer = "Background 3", tubeBrightness = 0.7f, haloStrength = 0.75f },
            new NeonDepthEntry { layer = "Background 2", tubeBrightness = 0.55f, haloStrength = 0.5f },
            new NeonDepthEntry { layer = "Background 1", tubeBrightness = 0.4f, haloStrength = 0.3f },
        };

        [Tooltip("Physics layers whose colliders block a light zone that sorts behind them (buildings, walls). Triggers count. Default: Environment + Background.")]
        [SerializeField] private LayerMask lightBlockers = (1 << 7) | (1 << 14);

        [Header("Debug loadout")]
        [Tooltip("Replace Mouse's starting kit with the debug loadout at the start of each raid.")]
        [SerializeField] private bool useDebugLoadout = false;
        [Tooltip("A copy of Mouse's CharacterSettings with the mid-game board, chips and hacks.")]
        [SerializeField] private CharacterSettings debugLoadout = null;

        public SkipStage SkipStage => skipStage;
        public bool InfiniteMomentum => infiniteMomentum;
        public bool ShowDamageNumbers => showDamageNumbers;
        public float ShatterMagnitude => shatterMagnitude;
        public float InteractDistance => interactDistance;

        public bool SpawnEnemies => this.spawnEnemies;
        public bool SpawnChaser => this.spawnChaser;

        public bool SkipTypewriter => this.skipTypewriter;

        public int GuardsPerAlarm => this.guardsPerAlarm;
        public float AlarmCooldown => this.alarmCooldown;

        public int MaxActiveGuards => this.maxActiveGuards;
        public int MaxGuardsPerLevel => this.maxGuardsPerLevel;
        public int ImplantAlarm => this.implantAlarm;
        public float GhostUploadSeconds => this.ghostUploadSeconds;
        public int MaxGhosts => this.maxGhosts;
        public float HoldGuardInterval => this.holdGuardInterval;
        public int GuardsPerHoldWave => this.guardsPerHoldWave;
        public int GuardsPerGhost => this.guardsPerGhost;

        public float SecuritySafeRadius => this.securitySafeRadius;

        public IReadOnlyList<NeonDepthEntry> NeonDepth => this.neonDepth;
        public LayerMask LightBlockers => this.lightBlockers;

        public bool UseDebugLoadout => this.useDebugLoadout;
        public CharacterSettings DebugLoadout => this.debugLoadout;
    }
}
