using System.Collections;
using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务06版（替换任务04版）：波次生成器。
    /// 本版改动：不再一进游戏就自动出怪，改为等玩家点「开始游戏」后，
    /// 由 GameFlow 调用 BeginWaves() 才开始波次。
    /// 本版改动：每波结束（非最后一波）先弹符箓三选一并暂停，
    /// 玩家选完恢复，再等 waveInterval 秒出下一波；
    /// 最后一波清空直接胜利，不弹符箓。失败立即停止（同前）。
    /// 需要场景里有 TalismanManager；没有则跳过选择、照常推进。
    /// 注意：所有字段名和任务03版相同，覆盖脚本后 Inspector 引用不会丢。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("生成设置")]
        [Tooltip("敌人预制体（Prefab）")]
        [SerializeField] private GameObject enemyPrefab;

        [Tooltip("每隔几秒生成一个敌人")]
        [SerializeField] private float spawnInterval = 1f;

        [Header("波次设置")]
        [Tooltip("每一波的敌人数量，数组长度就是总波数")]
        [SerializeField] private int[] waveCounts = { 5, 8, 12 };

        [Tooltip("点开始后等几秒才出第一波，给玩家建塔的时间")]
        [SerializeField] private float firstWaveDelay = 5f;

        [Tooltip("一波清空后，隔几秒开始下一波")]
        [SerializeField] private float waveInterval = 3f;

        [Header("路径")]
        [Tooltip("按顺序拖入 Waypoint_0、Waypoint_1、Waypoint_2……")]
        [SerializeField] private Transform[] waypoints;

        // 防止开始按钮被连点两次、波次跑两遍。
        private bool wavesStarted;

        private void Start()
        {
            if (enemyPrefab == null)
            {
                Debug.LogError("EnemySpawner：没有拖入 Enemy Prefab");
                return;
            }

            if (waypoints == null || waypoints.Length < 2)
            {
                Debug.LogError("EnemySpawner：Waypoints 至少需要 2 个路点");
                return;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogError("EnemySpawner：场景里没有 GameManager，波次无法判定胜负");
                return;
            }

            // 游戏结束（尤其失败）时，立刻停掉生成协程。
            GameManager.Instance.OnGameEnded += StopAllCoroutines;

            // 任务04起不在这里自动开始，等 GameFlow 调用 BeginWaves()。
            Debug.Log("等待开始：点「开始游戏」后出怪");
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded -= StopAllCoroutines;
            }
        }

        /// <summary>
        /// 玩家点「开始游戏」时由 GameFlow 调用，正式开始波次。
        /// 只生效第一次，重复调用直接忽略。
        /// </summary>
        public void BeginWaves()
        {
            if (wavesStarted)
            {
                return;
            }

            wavesStarted = true;
            StartCoroutine(WaveRoutine());
        }

        private IEnumerator WaveRoutine()
        {
            Debug.Log($"第一波将在 {firstWaveDelay} 秒后开始，先建塔！");
            yield return new WaitForSeconds(firstWaveDelay);

            for (int wave = 0; wave < waveCounts.Length; wave++)
            {
                GameManager.Instance.SetWave(wave + 1, waveCounts.Length);
                Debug.Log($"第 {wave + 1} 波开始，共 {waveCounts[wave]} 个敌人");

                for (int i = 0; i < waveCounts[wave]; i++)
                {
                    GameObject enemy = Instantiate(enemyPrefab);
                    enemy.GetComponent<EnemyMover>().Init(waypoints);
                    yield return new WaitForSeconds(spawnInterval);
                }

                // 等这一波的敌人全部被击杀或到达村口，再进入下一波。
                while (EnemyHealth.ActiveEnemies.Count > 0)
                {
                    yield return null;
                }

                if (wave < waveCounts.Length - 1)
                {
                    // 波间符箓三选一：面板弹出期间游戏暂停、不刷怪，
                    // 玩家选完（timeScale 已恢复）才继续往下走。
                    if (TalismanManager.Instance != null
                        && !GameManager.Instance.IsGameEnded)
                    {
                        yield return TalismanManager.Instance.WaitForChoice();
                    }

                    if (GameManager.Instance.IsGameEnded)
                    {
                        yield break;
                    }

                    Debug.Log($"第 {wave + 1} 波结束，{waveInterval} 秒后下一波");
                    yield return new WaitForSeconds(waveInterval);
                }
            }

            // 全部波次生成完且场上无敌人，胜利。
            GameManager.Instance.Win();
        }
    }
}
