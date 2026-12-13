using UnityEngine;

namespace HackedDesign
{
    /// <summary>A still copy of Mouse's current sprite that keeps nearby guards distracted. Built at runtime by Decoy.</summary>
    public class DecoyHologram : MonoBehaviour
    {
        private const float DistractRefresh = 0.5f;
        private const float MeleeHeight = 2f;

        private Vector3 lurePoint;
        private float endTime;
        private float lureRadius;
        private float meleeRange;

        public static DecoyHologram Spawn(PlayerController player, Vector3 position, float duration, float lureRadius, float meleeRange, Color tint)
        {
            var go = new GameObject("Decoy");
            go.transform.position = position;

            var source = player.Character.GetComponentInChildren<SpriteRenderer>();
            if (source != null)
            {
                var art = new GameObject("Hologram");
                art.transform.SetParent(go.transform, false);
                art.transform.position = position + (source.transform.position - player.transform.position);
                art.transform.rotation = source.transform.rotation;
                art.transform.localScale = source.transform.lossyScale;
                var renderer = art.AddComponent<SpriteRenderer>();
                renderer.sprite = source.sprite;
                renderer.flipX = source.flipX;
                renderer.flipY = source.flipY;
                renderer.color = tint;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.sortingOrder = source.sortingOrder - 1;
            }

            var hologram = go.AddComponent<DecoyHologram>();
            hologram.lurePoint = position;
            hologram.endTime = Time.time + duration;
            hologram.lureRadius = lureRadius;
            hologram.meleeRange = meleeRange;
            return hologram;
        }

        private void Update()
        {
            if (Time.time >= this.endTime)
            {
                Destroy(this.gameObject);
                return;
            }

            foreach (var hit in Physics2D.OverlapCircleAll(this.lurePoint, this.lureRadius))
            {
                if (!hit.CompareTag(Tags.Enemy))
                {
                    continue;
                }

                var enemy = hit.GetComponentInParent<EnemyController>();
                if (enemy == null || enemy.Character == null || enemy.Character.IsDead)
                {
                    continue;
                }

                var offset = enemy.transform.position - this.lurePoint;
                if (Mathf.Abs(offset.x) <= this.meleeRange && Mathf.Abs(offset.y) <= MeleeHeight)
                {
                    Debug.Log($"Decoy reached by {enemy.name}", this);
                    Destroy(this.gameObject);
                    return;
                }

                enemy.Distract(this.lurePoint, DistractRefresh);
            }
        }
    }
}
