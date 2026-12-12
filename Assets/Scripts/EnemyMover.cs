using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务01：让敌人沿一组路点（Waypoint）依次移动。
    /// 路点就是地图上预先摆好的空物体，敌人从第0个走到最后一个。
    /// </summary>
    public class EnemyMover : MonoBehaviour
    {
        [Header("移动")]
        [Tooltip("每秒移动多少个 Unity 单位")]
        [SerializeField] private float moveSpeed = 2f;

        [Tooltip("离路点多近算到达")]
        [SerializeField] private float arriveDistance = 0.05f;

        // 路点数组由 EnemySpawner 在生成敌人时传入，
        // 这样所有敌人共用同一条路径，不用逐个在 Inspector 里拖。
        private Transform[] waypoints;
        private int currentIndex;

        public void Init(Transform[] pathWaypoints)
        {
            waypoints = pathWaypoints;
            currentIndex = 0;

            if (waypoints != null && waypoints.Length > 0)
            {
                transform.position = waypoints[0].position;
            }
        }

        private void Update()
        {
            if (waypoints == null || currentIndex >= waypoints.Length)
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
                    Debug.Log("敌人到达村口（任务01验收点）");
                    Destroy(gameObject);
                }
            }
        }
    }
}
