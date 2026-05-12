using System.Collections.Generic;
using UnityEngine;

namespace MaiGame
{
    public sealed class WaveDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PrototypeSceneBootstrap sceneBootstrap;
        [SerializeField] private FpsPlayerMotor playerMotor;
        [SerializeField] private FpsPlayerLook playerLook;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private GameUiController gameUiController;
        [SerializeField] private Transform enemyTemplate;
        [SerializeField] private Transform enemyRoot;
        [SerializeField] private Transform pickupTemplate;
        [SerializeField] private Transform pickupRoot;

        [Header("Waves")]
        [SerializeField] private float timeBetweenWaves = 1.5f;
        [SerializeField] private KeyCode restartKey = KeyCode.R;
        [SerializeField] private float pickupHealAmount = 35f;
        [SerializeField] private int maxEnemiesPerWave = 6;
        [SerializeField] private float extraSpawnRingRadius = 2.4f;

        [Header("Spawn Safety")]
        [SerializeField] private LayerMask enemySpawnBlockerMask;
        [SerializeField] private float enemySpawnSearchStep = 1.5f;
        [SerializeField] private int enemySpawnSearchRings = 3;

        private readonly List<EnemyHealth> activeEnemies = new List<EnemyHealth>();
        private readonly Collider[] spawnBlockerHits = new Collider[16];

        private Transform[] enemySpawnPoints;
        private Transform[] pickupSpawnPoints;
        private int currentWave;
        private float waveTimer;
        private bool wavePending;
        private bool restartPending;
        private bool wavePickupSpawned;

        public int CurrentWave => currentWave;
        public int ActiveEnemyCount => activeEnemies.Count;
        public int TargetEnemyCount => GetEnemyCountForWave(Mathf.Max(1, currentWave));
        public bool IsRestartPending => restartPending;
        public bool IsWavePending => wavePending;
        public bool HasWavePickupSpawned => wavePickupSpawned;
        public float WaveCountdown => wavePending ? Mathf.Max(0f, waveTimer) : 0f;

        private void Start()
        {
            if (enemySpawnBlockerMask.value == 0)
            {
                enemySpawnBlockerMask = LayerMask.GetMask(GameLayers.Environment);
            }

            CacheSpawnPoints();
            RestartRun();
        }

        private void Update()
        {
            CleanupEnemyList();

            if (playerHealth != null && playerHealth.IsDead)
            {
                restartPending = true;
            }

            if (gameUiController != null && gameUiController.BlocksGameplayInput)
            {
                return;
            }

            if (restartPending)
            {
                if (Input.GetKeyDown(restartKey))
                {
                    RestartRun();
                }

                return;
            }

            if (activeEnemies.Count == 0)
            {
                if (currentWave > 0 && !wavePickupSpawned)
                {
                    SpawnWavePickup();
                }

                if (!wavePending)
                {
                    wavePending = true;
                    waveTimer = timeBetweenWaves;
                }

                waveTimer -= Time.deltaTime;
                if (waveTimer <= 0f)
                {
                    StartNextWave();
                }
            }
        }

        private void RestartRun()
        {
            currentWave = 0;
            wavePending = false;
            restartPending = false;
            waveTimer = 0f;
            wavePickupSpawned = false;

            ResetPlayer();
            DespawnAllEnemies();
            DespawnAllPickups();
            StartNextWave();
        }

        public void ForceRestartRun()
        {
            RestartRun();
        }

        private void StartNextWave()
        {
            wavePending = false;
            wavePickupSpawned = false;
            currentWave++;
            GameAudioController.Instance?.PlayWaveStart(currentWave);

            if (enemyTemplate == null || enemyRoot == null || enemySpawnPoints == null || enemySpawnPoints.Length == 0)
            {
                return;
            }

            var spawnCount = GetEnemyCountForWave(currentWave);
            for (var i = 0; i < spawnCount; i++)
            {
                var spawnPoint = enemySpawnPoints[i % enemySpawnPoints.Length];
                var desiredPosition = GetDesiredSpawnPosition(spawnPoint, i);
                SpawnEnemy(desiredPosition, spawnPoint.name);
            }
        }

        private void SpawnEnemy(Vector3 desiredPosition, string spawnPointName)
        {
            if (!TryResolveEnemySpawnPosition(desiredPosition, out var spawnPosition))
            {
                Debug.LogWarning($"WaveDirector skipped enemy spawn at '{spawnPointName}' because no safe position was found near {desiredPosition}.");
                return;
            }

            var spawned = Instantiate(enemyTemplate.gameObject, spawnPosition, Quaternion.identity, enemyRoot);
            spawned.name = $"Enemy_Wave_{currentWave}_{activeEnemies.Count + 1}";
            spawned.SetActive(true);

            var enemyHealth = spawned.GetComponent<EnemyHealth>();
            var enemyMotor = spawned.GetComponent<EnemyMotor>();
            var enemyCombat = spawned.GetComponent<EnemyCombatController>();

            if (enemyHealth != null)
            {
                enemyHealth.ResetState();
                activeEnemies.Add(enemyHealth);
            }

            if (enemyMotor != null)
            {
                enemyMotor.ResetState(playerMotor != null ? playerMotor.transform : null, spawnPosition);
            }

            if (enemyCombat != null)
            {
                enemyCombat.ResetState();
            }
        }

        private void ResetPlayer()
        {
            if (sceneBootstrap == null || sceneBootstrap.PlayerSpawn == null)
            {
                return;
            }

            var spawn = sceneBootstrap.PlayerSpawn;

            playerHealth?.ResetState();
            playerMotor?.ResetState(spawn.position, spawn.rotation);
            playerLook?.ResetView(spawn.eulerAngles.y, 0f);
        }

        private void DespawnAllEnemies()
        {
            for (var i = enemyRoot.childCount - 1; i >= 0; i--)
            {
                var child = enemyRoot.GetChild(i);
                if (enemyTemplate != null && child == enemyTemplate)
                {
                    continue;
                }

                Destroy(child.gameObject);
            }

            activeEnemies.Clear();
        }

        private void DespawnAllPickups()
        {
            if (pickupRoot == null)
            {
                return;
            }

            for (var i = pickupRoot.childCount - 1; i >= 0; i--)
            {
                var child = pickupRoot.GetChild(i);
                if (pickupTemplate != null && child == pickupTemplate)
                {
                    continue;
                }

                Destroy(child.gameObject);
            }
        }

        private void SpawnWavePickup()
        {
            wavePickupSpawned = true;

            if (pickupTemplate == null || pickupRoot == null || pickupSpawnPoints == null || pickupSpawnPoints.Length == 0)
            {
                return;
            }

            var spawnPoint = pickupSpawnPoints[Random.Range(0, pickupSpawnPoints.Length)];
            var pickup = Instantiate(pickupTemplate.gameObject, spawnPoint.position, Quaternion.identity, pickupRoot);
            pickup.name = $"HealthPickup_Wave_{currentWave}";
            pickup.SetActive(true);

            var healthPickup = pickup.GetComponent<HealthPickup>();
            if (healthPickup != null)
            {
                healthPickup.Configure(pickupHealAmount);
            }
        }

        private void CleanupEnemyList()
        {
            for (var i = activeEnemies.Count - 1; i >= 0; i--)
            {
                var enemy = activeEnemies[i];
                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy)
                {
                    activeEnemies.RemoveAt(i);
                }
            }
        }

        private void CacheSpawnPoints()
        {
            if (sceneBootstrap == null || sceneBootstrap.SpawnRoot == null)
            {
                enemySpawnPoints = new Transform[0];
                return;
            }

            var points = new List<Transform>();
            var pickupPoints = new List<Transform>();
            for (var i = 0; i < sceneBootstrap.SpawnRoot.childCount; i++)
            {
                var child = sceneBootstrap.SpawnRoot.GetChild(i);
                if (child.name.StartsWith("EnemySpawn_"))
                {
                    points.Add(child);
                }
                else if (child.name.StartsWith("HealPickupSpawn_"))
                {
                    pickupPoints.Add(child);
                }
            }

            enemySpawnPoints = points.ToArray();
            pickupSpawnPoints = pickupPoints.ToArray();
        }

        private int GetEnemyCountForWave(int wave)
        {
            return Mathf.Clamp(wave, 1, Mathf.Max(1, maxEnemiesPerWave));
        }

        private Vector3 GetDesiredSpawnPosition(Transform spawnPoint, int spawnIndex)
        {
            if (enemySpawnPoints == null || enemySpawnPoints.Length == 0)
            {
                return spawnPoint.position;
            }

            var spawnGroupIndex = spawnIndex / enemySpawnPoints.Length;
            if (spawnGroupIndex <= 0)
            {
                return spawnPoint.position;
            }

            var ringRadius = extraSpawnRingRadius * spawnGroupIndex;
            var baseAngle = (spawnIndex % enemySpawnPoints.Length) * Mathf.PI * 0.72f;
            var angleOffset = spawnGroupIndex * Mathf.PI * 0.5f;
            var angle = baseAngle + angleOffset;
            var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * ringRadius;
            return spawnPoint.position + offset;
        }

        private bool TryResolveEnemySpawnPosition(Vector3 desiredPosition, out Vector3 safePosition)
        {
            if (IsEnemySpawnPositionClear(desiredPosition))
            {
                safePosition = desiredPosition;
                return true;
            }

            for (var ring = 1; ring <= enemySpawnSearchRings; ring++)
            {
                var radius = ring * enemySpawnSearchStep;
                const int samplesPerRing = 8;
                for (var sample = 0; sample < samplesPerRing; sample++)
                {
                    var angle = (Mathf.PI * 2f * sample) / samplesPerRing;
                    var candidate = desiredPosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                    if (IsEnemySpawnPositionClear(candidate))
                    {
                        safePosition = candidate;
                        return true;
                    }
                }
            }

            safePosition = desiredPosition;
            return false;
        }

        private bool IsEnemySpawnPositionClear(Vector3 candidatePosition)
        {
            if (enemyTemplate == null)
            {
                return true;
            }

            var capsuleCollider = enemyTemplate.GetComponent<CapsuleCollider>();
            if (capsuleCollider == null)
            {
                return !Physics.CheckSphere(candidatePosition + Vector3.up, 0.6f, enemySpawnBlockerMask, QueryTriggerInteraction.Ignore);
            }

            var scale = enemyTemplate.lossyScale;
            var radius = Mathf.Max(0.05f, capsuleCollider.radius * Mathf.Max(scale.x, scale.z));
            var scaledHeight = Mathf.Max(capsuleCollider.height * scale.y, radius * 2f);
            var halfHeight = Mathf.Max(radius, scaledHeight * 0.5f);
            var pointOffset = Mathf.Max(0f, halfHeight - radius);
            var worldCenter = candidatePosition + capsuleCollider.center;
            var point1 = worldCenter + Vector3.up * pointOffset;
            var point2 = worldCenter - Vector3.up * pointOffset;
            var overlapCount = Physics.OverlapCapsuleNonAlloc(
                point1,
                point2,
                radius,
                spawnBlockerHits,
                enemySpawnBlockerMask,
                QueryTriggerInteraction.Ignore);

            if (overlapCount <= 0)
            {
                return true;
            }

            for (var i = 0; i < overlapCount; i++)
            {
                var hitCollider = spawnBlockerHits[i];
                spawnBlockerHits[i] = null;
                if (hitCollider == null)
                {
                    continue;
                }

                if (IsGroundSupportCollider(hitCollider, candidatePosition))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private static bool IsGroundSupportCollider(Collider hitCollider, Vector3 candidatePosition)
        {
            var candidateFeetY = candidatePosition.y + 0.05f;
            return hitCollider.bounds.max.y <= candidateFeetY;
        }
    }
}

