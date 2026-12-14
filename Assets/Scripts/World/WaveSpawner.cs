using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;

namespace TinySwordsARPG.World
{
    public class WaveSpawner : MonoBehaviour
    {
        public static WaveSpawner Instance { get; private set; }

        [Header("Enemy Prefabs")]
        [SerializeField] private GameObject redWarriorPrefab;
        [SerializeField] private GameObject redArcherPrefab;
        [SerializeField] private GameObject purpleMonkPrefab;
        [SerializeField] private GameObject blackLancerBossPrefab;
        [SerializeField] private GameObject spawnFxPrefab;

        [Header("Spawn Points")]
        [SerializeField] private Transform[] spawnPoints;

        public int CurrentWave { get; private set; }
        public int TotalWaves => 3;
        public int EnemiesRemaining => _aliveEnemies.Count + _pendingSpawns;
        public EnemyBase ActiveBoss { get; private set; }

        public event Action<int, int, string> OnWaveStarted; // waveNum, totalWaves, title
        public event Action<int> OnEnemiesRemainingChanged;
        public event Action<EnemyBase> OnBossSpawned;

        private readonly List<EnemyBase> _aliveEnemies = new List<EnemyBase>();
        private int _pendingSpawns;
        private bool _wavesRunning;

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                if (GameManager.Instance.State == GameState.Playing && !_wavesRunning)
                {
                    StartCoroutine(RunWavesRoutine());
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        public void Configure(GameObject warrior, GameObject archer, GameObject monk, GameObject boss, GameObject spawnFx, Transform[] points)
        {
            redWarriorPrefab = warrior;
            redArcherPrefab = archer;
            purpleMonkPrefab = monk;
            blackLancerBossPrefab = boss;
            spawnFxPrefab = spawnFx;
            spawnPoints = points;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.Playing && !_wavesRunning)
            {
                StartCoroutine(RunWavesRoutine());
            }
        }

        private IEnumerator RunWavesRoutine()
        {
            _wavesRunning = true;

            // Wave 1: Skirmish on the Island
            yield return RunSingleWave(1, "WAVE 1 · SHORE SKIRMISH", new[]
            {
                redWarriorPrefab, redWarriorPrefab, redArcherPrefab, redWarriorPrefab, redArcherPrefab
            });

            if (!IsStillPlaying()) yield break;
            yield return new WaitForSeconds(2.0f);

            // Wave 2: Crimson Raid + Monk Support
            yield return RunSingleWave(2, "WAVE 2 · CRIMSON RAID", new[]
            {
                redWarriorPrefab, redArcherPrefab, purpleMonkPrefab, redWarriorPrefab, redArcherPrefab, redWarriorPrefab
            });

            if (!IsStillPlaying()) yield break;
            yield return new WaitForSeconds(2.4f);

            // Wave 3: Iron Bastion Siege (Boss!)
            yield return RunSingleWave(3, "FINAL WAVE · BLACK LANCER COMMANDER", new[]
            {
                blackLancerBossPrefab, redWarriorPrefab, redArcherPrefab, purpleMonkPrefab, redWarriorPrefab
            });

            if (IsStillPlaying())
            {
                yield return new WaitForSeconds(0.8f);
                GameManager.Instance?.TriggerVictory();
            }
        }

        private IEnumerator RunSingleWave(int waveIndex, string title, GameObject[] prefabs)
        {
            CurrentWave = waveIndex;
            _pendingSpawns = prefabs.Length;
            OnWaveStarted?.Invoke(waveIndex, TotalWaves, title);
            OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
            AudioManager.Instance?.PlayWaveHorn();

            yield return new WaitForSeconds(1.1f);

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (!IsStillPlaying()) yield break;
                GameObject prefab = prefabs[i];
                if (prefab != null)
                {
                    Vector3 pos = GetSpawnPosition(i);
                    if (spawnFxPrefab != null)
                    {
                        Instantiate(spawnFxPrefab, pos, Quaternion.identity);
                    }
                    GameObject go = Instantiate(prefab, pos, Quaternion.identity);
                    EnemyBase enemy = go.GetComponent<EnemyBase>();
                    if (enemy != null)
                    {
                        _aliveEnemies.Add(enemy);
                        enemy.OnEnemyDied += HandleEnemyDied;
                        if (enemy.Data != null && enemy.Data.isBoss)
                        {
                            ActiveBoss = enemy;
                            OnBossSpawned?.Invoke(enemy);
                        }
                    }
                }
                _pendingSpawns = Mathf.Max(0, _pendingSpawns - 1);
                OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
                yield return new WaitForSeconds(0.55f);
            }

            while (IsStillPlaying() && _aliveEnemies.Count > 0)
            {
                yield return null;
            }
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            _aliveEnemies.Remove(enemy);
            if (ActiveBoss == enemy)
            {
                ActiveBoss = null;
                OnBossSpawned?.Invoke(null);
            }
            OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
        }

        private Vector3 GetSpawnPosition(int index)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform pt = spawnPoints[index % spawnPoints.Length];
                if (pt != null)
                {
                    return pt.position + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(-0.6f, 0.6f), 0f);
                }
            }
            float angle = index * 1.4f;
            return new Vector3(Mathf.Cos(angle) * 7f, Mathf.Sin(angle) * 4f, 0f);
        }

        private bool IsStillPlaying()
        {
            return GameManager.Instance != null &&
                   (GameManager.Instance.State == GameState.Playing || GameManager.Instance.State == GameState.Paused);
        }
    }
}
