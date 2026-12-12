using Shigandang.Enemy;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务02：塔发出的子弹，自动追踪目标敌人。
    /// 目标在子弹飞到之前先死了，子弹就自己消失，不报错。
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        [Header("飞行")]
        [Tooltip("每秒移动多少个 Unity 单位")]
        [SerializeField] private float moveSpeed = 8f;

        [Tooltip("离敌人多近算命中")]
        [SerializeField] private float hitDistance = 0.15f;

        private EnemyHealth target;
        private int damage;

        public void Init(EnemyHealth targetEnemy, int projectileDamage)
        {
            target = targetEnemy;
            damage = projectileDamage;
        }

        private void Update()
        {
            // 目标已经消失（被别的塔打死或走到了村口），子弹跟着消失。
            if (target == null || !target.IsAlive)
            {
                Destroy(gameObject);
                return;
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                target.transform.position,
                moveSpeed * Time.deltaTime);

            if (Vector3.Distance(transform.position, target.transform.position) <= hitDistance)
            {
                target.TakeDamage(damage);
                Destroy(gameObject);
            }
        }
    }
}
