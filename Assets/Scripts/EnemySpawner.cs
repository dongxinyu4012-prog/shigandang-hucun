using System.Collections;
using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务03：波次生成器（替换任务01的单波版本）。
    /// 一共 3 波，数量递增；一波全部生成完、且场上敌人清空后，
    /// 间隔几秒自动开始下一波，不用玩家点按钮。
    /// 最后一波清空后通知 GameManager 判胜；失败时立即停止生成。
    /// 注意：enemyPrefab、spawnInterval、waypoints 三个字段名和任务01版相同，
    /// 覆盖脚本后 Inspector 里原来拖好的引用不会丢。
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

        [Tooltip("开局等几秒才出第一波，给玩家建塔的时间")]
        [SerializeField] private float firstWaveDelay = 5f;

        [Tooltip("一波清空后，隔几秒开始下一波")]
        [SerializeField] private float waveInterval = 3f;

        [Header("路径")]
        [Tooltip("按顺序拖入 Waypoint_0、Waypoint_1、Waypoint_2……")]
        [SerializeField] private Transform[] waypoints;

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

            StartCoroutine(WaveRoutine());
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded -= StopAllCoroutines;
            }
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
                    Debug.Log($"第 {wave + 1} 波结束，{waveInterval} 秒后下一波");
                    yield return new WaitForSeconds(waveInterval);
                }
            }

            // 全部波次生成完且场上无敌人，胜利。
            GameManager.Instance.Win();
        }
    }
}
