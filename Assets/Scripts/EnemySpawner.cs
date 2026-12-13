using System.Collections;
using System.Collections.Generic;
using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务08版（替换任务06版）：10 波完整关卡生成器。
    /// 本版改动：支持 4 种敌人预制体混编（游魂/疾行鬼/重甲尸/妖王Boss），
    /// 波次表写死在代码里（见 Waves），Inspector 只需拖 4 个预制体，
    /// 不用逐波填表——新手操作最省，代价是调波次要改代码重编译，
    /// 等以后做多地图再抽成数据表。混编顺序按比例交错，
    /// 不是一坨同种排队；第 10 波小怪出完最后出妖王。
    /// 波间符箓、失败停止、等开始按钮等行为与任务06版相同。
    /// 注意：原有字段名全部保留，覆盖脚本后 Inspector 引用不会丢；
    /// waveCounts 旧字段保留停用（防引用丢失），数值不再生效。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("敌人预制体（4 个都要拖）")]
        [Tooltip("游魂：原 Enemy 预制体")]
        [SerializeField] private GameObject enemyPrefab;

        [Tooltip("疾行鬼预制体（任务08新增）")]
        [SerializeField] private GameObject fastPrefab;

        [Tooltip("重甲尸预制体（任务08新增）")]
        [SerializeField] private GameObject armorPrefab;

        [Tooltip("妖王 Boss 预制体（任务08新增，第10波收尾）")]
        [SerializeField] private GameObject bossPrefab;

        [Tooltip("每隔几秒生成一个敌人")]
        [SerializeField] private float spawnInterval = 0.9f;

        [Header("波次设置")]
        [Tooltip("旧字段（任务03-06用），任务08起波次表写死在代码里，此值不再生效，留着防引用丢失")]
        [SerializeField] private int[] waveCounts = { 5, 8, 12 };

        [Tooltip("点开始后等几秒才出第一波，给玩家建塔的时间")]
        [SerializeField] private float firstWaveDelay = 5f;

        [Tooltip("一波清空后，隔几秒开始下一波")]
        [SerializeField] private float waveInterval = 3f;

        [Header("路径")]
        [Tooltip("按顺序拖入 Waypoint_0、Waypoint_1、Waypoint_2……")]
        [SerializeField] private Transform[] waypoints;

        // 波次表：每行一波，依次是 { 游魂, 疾行鬼, 重甲尸, 妖王 } 数量。
        // 总血量从第1波约180递增到第9波约1320，第10波含妖王约1308。
        private static readonly int[,] Waves =
        {
            {  6, 0, 0, 0 },  // 第1波：纯游魂热身
            {  8, 2, 0, 0 },  // 第2波：疾行鬼登场
            {  8, 4, 1, 0 },  // 第3波：重甲尸登场
            { 10, 4, 2, 0 },
            { 10, 6, 3, 0 },
            { 12, 6, 4, 0 },
            { 12, 8, 5, 0 },
            { 14, 8, 6, 0 },
            { 14, 10, 8, 0 }, // 第9波：小怪峰值
            {  8, 6, 4, 1 },  // 第10波：少量小怪 + 妖王收尾
        };

        private bool wavesStarted;

        private void Start()
        {
            if (enemyPrefab == null || fastPrefab == null
                || armorPrefab == null || bossPrefab == null)
            {
                Debug.LogError("EnemySpawner：4 个敌人预制体槽没拖满（游魂/疾行/重甲/妖王）");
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

            GameManager.Instance.OnGameEnded += StopAllCoroutines;
            Debug.Log("等待开始：点「开始游戏」后出怪");
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded -= StopAllCoroutines;
            }
        }

        /// <summary>玩家点「开始游戏」时由 GameFlow 调用，只生效第一次。</summary>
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
            int totalWaves = Waves.GetLength(0);
            Debug.Log($"第一波将在 {firstWaveDelay} 秒后开始，先建塔！");
            yield return new WaitForSeconds(firstWaveDelay);

            for (int wave = 0; wave < totalWaves; wave++)
            {
                GameManager.Instance.SetWave(wave + 1, totalWaves);
                List<GameObject> queue = BuildWaveQueue(wave);
                Debug.Log($"第 {wave + 1} 波开始，共 {queue.Count} 个敌人"
                    + $"（游魂{Waves[wave, 0]}/疾行{Waves[wave, 1]}/重甲{Waves[wave, 2]}"
                    + (Waves[wave, 3] > 0 ? "/妖王登场！" : "") + "）");

                foreach (GameObject prefab in queue)
                {
                    GameObject enemy = Instantiate(prefab);
                    EnemyMover mover = enemy.GetComponent<EnemyMover>();
                    if (mover != null)
                    {
                        mover.Init(waypoints);
                    }
                    else
                    {
                        Debug.LogError($"EnemySpawner：预制体 {prefab.name} 上没有 EnemyMover，敌人不会动");
                    }
                    yield return new WaitForSeconds(spawnInterval);
                }

                while (EnemyHealth.ActiveEnemies.Count > 0)
                {
                    yield return null;
                }

                if (wave < totalWaves - 1)
                {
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

            GameManager.Instance.Win();
        }

        /// <summary>
        /// 按波次表生成出怪队列：三种小怪按剩余比例交错，
        /// 避免同种扎堆；妖王永远排在最后压轴。
        /// </summary>
        private List<GameObject> BuildWaveQueue(int wave)
        {
            GameObject[] prefabs = { enemyPrefab, fastPrefab, armorPrefab };
            int[] remaining = { Waves[wave, 0], Waves[wave, 1], Waves[wave, 2] };
            int[] totals = { Waves[wave, 0], Waves[wave, 1], Waves[wave, 2] };
            var queue = new List<GameObject>();

            int left = remaining[0] + remaining[1] + remaining[2];
            while (left > 0)
            {
                // 选「剩余占比」最高的那种，保证均匀交错。
                int pick = -1;
                float bestRatio = -1f;
                for (int t = 0; t < 3; t++)
                {
                    if (remaining[t] <= 0)
                    {
                        continue;
                    }
                    float ratio = (float)remaining[t] / totals[t];
                    if (ratio > bestRatio)
                    {
                        bestRatio = ratio;
                        pick = t;
                    }
                }
                queue.Add(prefabs[pick]);
                remaining[pick]--;
                left--;
            }

            for (int i = 0; i < Waves[wave, 3]; i++)
            {
                queue.Add(bossPrefab);
            }

            return queue;
        }
    }
}
