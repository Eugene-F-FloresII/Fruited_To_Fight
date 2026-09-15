using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Controllers;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Pool;
using Shared.Events;
using Shared.Enums;

namespace Gameplay.Wisps
{
    public class LightningWisp : WispProjectile
    {
        [Header("Lightning Wisp Settings")]
        [SerializeField] private int _maxJumps;
        [SerializeField] private float _jumpRadius;
        [SerializeField] private float _jumpDelay = 0.2f;
        [SerializeField] private GameObject _lightningVisualPrefab;

        private CancellationTokenSource _cts;
        private ObjectPool<GameObject> _visualPool;

        private void Awake()
        {
            _visualPool = new ObjectPool<GameObject>(
                createFunc: () => Instantiate(_lightningVisualPrefab),
                actionOnGet: (obj) => obj.SetActive(true),
                actionOnRelease: (obj) => obj.SetActive(false),
                actionOnDestroy: (obj) => Destroy(obj),
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 20
            );
        }

        private void Start()
        {
            _circleCollider2D.radius = _wispConfig.Range;
        }

        private void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }

        public override void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out EnemyController enemyController))
            { 
                if (!EnemyInRange.Contains(enemyController))
                {
                    EnemyInRange.Add(enemyController);
                }
            }
        }

        public override void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out EnemyController enemyController))
            {
                if (EnemyInRange.Contains(enemyController))
                {
                    EnemyInRange.Remove(enemyController);
                }
            }
        }

        public override void FireProjectile(EnemyController enemy)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            int chainCount = _wispConfig.WispLevel != null
                ? Mathf.Max(1, _wispConfig.WispLevel.Value)
                : 1;

            // Build spread target list: unique enemies sorted by distance, fallback to primary
            List<EnemyController> targets = GetSpreadTargets(enemy, chainCount);

            foreach (EnemyController chainTarget in targets)
            {
                // each chain (projectile) gets its own isolated hit list so chains don't block each other
                List<EnemyController> chainHitList = new List<EnemyController>();
                LightningBounce(transform.position, chainTarget, _maxJumps, chainHitList, _cts.Token);
            }
        }

        /// <summary>
        /// Returns a prioritized list of starting targets for spread chains (projectiles).
        /// Picks unique enemies sorted by closest distance up to chainCount.
        /// Falls back to the primary target for any remaining slots.
        /// </summary>
        private List<EnemyController> GetSpreadTargets(EnemyController primaryTarget, int chainCount)
        {
            List<EnemyController> result = new List<EnemyController>();

            // sort all valid enemies in range by distance (closest first)
            List<EnemyController> sorted = EnemyInRange
                .Where(e => e != null && e.gameObject.activeInHierarchy)
                .OrderBy(e => Vector2.Distance(transform.position, e.transform.position))
                .ToList();

            for (int i = 0; i < chainCount; i++)
            {
                // use unique enemy slot if available, otherwise fallback to primary
                result.Add(i < sorted.Count ? sorted[i] : primaryTarget);
            }

            return result;
        }

        private static readonly List<Collider2D> _overlapResults = new List<Collider2D>();

        /// <summary>
        /// Returns the closest unchained enemy within jump radius, excluding those already hit by this chain.
        /// </summary>
        private EnemyController GetNextTarget(EnemyController currentTarget, List<EnemyController> chainHitList)
        {
            // use Physics2D with a pre-allocated List to avoid array allocations (adhering to List over Arrays standard)
            _overlapResults.Clear();
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapCircle(currentTarget.transform.position, _jumpRadius, filter, _overlapResults);
            
            EnemyController bestTarget = null;
            float closestDistance = float.MaxValue;

            foreach (var col in _overlapResults)
            {
                if (col.TryGetComponent(out EnemyController enemy))
                {
                    if (enemy != null && enemy.gameObject.activeInHierarchy && !chainHitList.Contains(enemy))
                    {
                        float distance = Vector2.Distance(currentTarget.transform.position, enemy.transform.position);
                        if (distance < closestDistance)
                        {
                            closestDistance = distance;
                            bestTarget = enemy;
                        }
                    }
                }
            }

            return bestTarget;
        }

        /// <summary>
        /// Recursively bounces lightning between enemies, tracking hits per chain via chainHitList.
        /// </summary>
        private void LightningBounce(Vector3 startPos, EnemyController currentTarget, int jumpsLeft, List<EnemyController> chainHitList, CancellationToken token)
        {
            if (currentTarget == null || token.IsCancellationRequested) return;
            
            chainHitList.Add(currentTarget);

            if (_wispConfig != null)
            {
                if (_wispConfig.Afflictions != null)
                {
                    foreach (var affliction in _wispConfig.Afflictions)
                    {
                        currentTarget.ApplyAffliction(affliction);
                    }
                }

                currentTarget.TakeDamage(_wispConfig.Damage, DamageSourceInfo.FromWisp(WispType.Lightning));
                
                if (_wispConfig.HitEffectPrefab != null && _wispConfig.HitEffectPrefab.RuntimeKeyIsValid())
                {
                    Events_VFX.SpawnVFXEvent?.Invoke(_wispConfig.HitEffectPrefab, currentTarget.transform.position, Quaternion.identity, currentTarget.transform.localScale, 1f);
                }
            }

            // get visual from pool and set it up
            GameObject visual = _visualPool.Get();
            visual.transform.position = startPos;
            Vector2 direction = (Vector2)currentTarget.transform.position - (Vector2)startPos;
            visual.transform.right = direction;
            
            // preserve the original Y and Z scale (thickness) of the prefab
            visual.transform.localScale = new Vector3(direction.magnitude, visual.transform.localScale.y, visual.transform.localScale.z);
            
            // handle visual despawn independently
            DespawnVisual(visual, token).Forget();

            if (jumpsLeft <= 0) return;

            EnemyController nextTarget = GetNextTarget(currentTarget, chainHitList);
            if (nextTarget != null)
            {
                LightningBounce(currentTarget.transform.position, nextTarget, jumpsLeft - 1, chainHitList, token);
            }
        }

        private async UniTask DespawnVisual(GameObject visual, CancellationToken token)
        {
            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(_jumpDelay), cancellationToken: token);
            }
            catch (OperationCanceledException)
            {
                // task canceled, just clean up
            }
            finally
            {
                if (visual != null)
                {
                    _visualPool.Release(visual);
                }
            }
        }
    }
}
