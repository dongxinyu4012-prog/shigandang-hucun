using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务03版（替换任务01版）：让敌人沿一组路点（Waypoint）依次移动。
    /// 路点就是地图上预先摆好的空物体，敌人从第0个走到最后一个。
    /// 本版新增：到达最后一个路点（村口）时扣玩家 1 点生命。
    /// </summary>
    public class EnemyMover : MonoBehaviour
    {
        [Header("移动")]
        [Tooltip("每秒移动多少个 Unity 单位")]
        [SerializeField] private float moveSpeed = 2f;

        [Tooltip("离路点多近算到达")]
        [SerializeField] private float arriveDistance = 0.05f;

        [Header("到达村口")]
        [Tooltip("到达村口时扣玩家几点生命")]
        [SerializeField] private int lifeDamage = 1;

        // 路点数组由 EnemySpawner 在生成敌人时传入，
        // 这样所有敌人共用同一条路径，不用逐个在 Inspector 里拖。
        private Transform[] waypoints;
        private int currentIndex;
        private bool reachedEnd;

        public void Init(Transform[] pathWaypoints)
        {
            waypoints = pathWaypoints;
            currentIndex = 0;
            reachedEnd = false;

            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0].position;
            }
        }

        private void Update()
        {
            if (reachedEnd || waypoints == null || currentIndex >= waypoints.Length)
            {
                return;
            }

            Transform target = waypoints[currentIndex];

            // MoveTowards：朝目标移动固定步长，不会冲过头。
            // 乘 Time.deltaTime 是为了让速度与帧率无关。
            transform.position = Vector3.MoveTowards(
                transform.position,
                target.position,
                moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, target.position) <= arriveDistance)
            {
                currentIndex++;

                if (currentIndex >= waypoints.Length)
                {
                    reachedEnd = true;
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.LoseLife(lifeDamage);
                    }
                    Destroy(gameObject);
                }
            }
        }
    }
}
