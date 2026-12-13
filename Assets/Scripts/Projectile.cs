using System.Collections.Generic;
using Shigandang.Enemy;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务07版（替换任务02版）：塔发出的子弹，自动追踪目标敌人。
    /// 目标在子弹飞到之前先死了，子弹就自己消失，不报错。
    /// 本版新增溅射：splashRadius 大于 0 时（八卦塔），命中后对
    /// 落点周围该半径内的所有敌人各造成一份伤害；
    /// 等于 0 时（剑卫）和以前一样只打目标一个。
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
        private float splashRadius;

        public void Init(EnemyHealth targetEnemy, int projectileDamage, float projectileSplashRadius)
        {
            target = targetEnemy;
            damage = projectileDamage;
            splashRadius = projectileSplashRadius;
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
                Hit();
                Destroy(gameObject);
            }
        }

        private void Hit()
        {
            if (splashRadius <= 0f)
            {
                // 单体（剑卫）：只打目标。
                target.TakeDamage(damage);
                return;
            }

            // 范围（八卦）：查活着的敌人名单，落点半径内全打。
            // 先复制一份名单再遍历，因为敌人死亡时会把自己从名单移除，
            // 直接遍历原名单会报错。
            Vector3 hitPoint = target.transform.position;
            int hitCount = 0;
            foreach (EnemyHealth enemy in new List<EnemyHealth>(EnemyHealth.ActiveEnemies))
            {
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                if (Vector3.Distance(hitPoint, enemy.transform.position) <= splashRadius)
                {
                    enemy.TakeDamage(damage);
                    hitCount++;
                }
            }

            Debug.Log("八卦溅射：命中 " + hitCount + " 个敌人");
        }
    }
}
