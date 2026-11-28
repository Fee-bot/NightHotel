using System.Collections.Generic;
using NightHotel.Framework;
using UnityEngine;

namespace NightHotel.Game.Controllers
{
    public sealed class EnemySpawnController : GameSceneView
    {
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float moveSpeed = 1f;

        private readonly List<Transform> enemies = new List<Transform>();
        private bool initialized;

        public override void OnGameReady(GameController game)
        {
            if (initialized) return;
            initialized = true;

            if (enemyPrefab == null)
            {
                Debug.LogWarning("EnemySpawnController: 未指定 Enemy Prefab。", this);
                return;
            }
            if (target == null)
            {
                Debug.LogWarning("EnemySpawnController: 未指定 Target。", this);
                return;
            }

            var uniquePoints = new HashSet<Transform>();
            if (spawnPoints != null)
                foreach (var point in spawnPoints)
                {
                    if (point == null || !uniquePoints.Add(point)) continue;
                    enemies.Add(Instantiate(enemyPrefab, point.position, point.rotation).transform);
                }

            if (enemies.Count == 0)
                Debug.LogWarning("EnemySpawnController: 没有有效的 Spawn Points。", this);
        }

        private void Update()
        {
            if (target == null) return;
            for (var i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy == null) { enemies.RemoveAt(i); continue; }
                enemy.position = Vector3.MoveTowards(enemy.position, target.position, moveSpeed * Time.deltaTime);
            }
        }
    }
}
