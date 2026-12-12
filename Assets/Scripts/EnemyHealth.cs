using System.Collections.Generic;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务02：敌人的生命值。
    /// 同时维护一份“当前活着的敌人”名单，塔索敌时直接查这份名单，
    /// 不用每帧在整个场景里搜索。敌人生成时登记、消失时注销。
    /// </summary>
    public class EnemyHealth : MonoBehaviour
    {
        // static 表示这份名单属于 EnemyHealth 这个类本身，
        // 所有敌人共用同一份，而不是每个敌人各有一份。
        private static readonly List<EnemyHealth> activeEnemies = new List<EnemyHealth>();

        public static IReadOnlyList<EnemyHealth> ActiveEnemies => activeEnemies;

        [Header("生命")]
        [Tooltip("敌人最多能承受多少伤害")]
        [SerializeField] private int maxHealth = 30;

        private int currentHealth;

        public bool IsAlive => currentHealth > 0;

        private void OnEnable()
        {
            currentHealth = maxHealth;
            activeEnemies.Add(this);
        }

        private void OnDisable()
        {
            activeEnemies.Remove(this);
        }

        public void TakeDamage(int damage)
        {
            if (!IsAlive)
            {
                return;
            }

            currentHealth -= damage;

            if (currentHealth <= 0)
            {
                Debug.Log("敌人被击杀");
                Destroy(gameObject);
            }
        }
    }
}
