using System.Collections;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务01：按固定间隔生成敌人，并把同一条路径交给每个敌人。
    /// 后面做波次系统时，这个脚本会升级成读波次配置的版本。
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [Header("生成设置")]
        [Tooltip("敌人预制体（Prefab）")]
        [SerializeField] private GameObject enemyPrefab;

        [Tooltip("一共生成几个敌人")]
        [SerializeField] private int enemyCount = 5;

        [Tooltip("每隔几秒生成一个")]
        [SerializeField] private float spawnInterval = 1f;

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

            StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            for (int i = 0; i < enemyCount; i++)
            {
                GameObject enemy = Instantiate(enemyPrefab);
                enemy.GetComponent<EnemyMover>().Init(waypoints);
                yield return new WaitForSeconds(spawnInterval);
            }
        }
    }
}
