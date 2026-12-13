using System.Collections.Generic;
using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Enemy
{
    /// <summary>
    /// 任务05版（替换任务03版）：敌人的生命值。
    /// 同时维护一份“当前活着的敌人”名单，塔索敌时直接查这份名单，
    /// 不用每帧在整个场景里搜索。敌人生成时登记、消失时注销。
    /// 被击杀时给玩家发金币奖励。
    /// 本版接入灯影：在影区（光圈外）被击杀，金币 +30%（10 变 13）。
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

        [Header("奖励")]
        [Tooltip("被击杀时奖励多少金币")]
        [SerializeField] private int killReward = 10;

        private int currentHealth;
        private bool rewardGiven;

        public bool IsAlive => currentHealth > 0;

        private void OnEnable()
        {
            currentHealth = maxHealth;
            rewardGiven = false;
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

            if (currentHealth <= 0 && !rewardGiven)
            {
                rewardGiven = true;

                // 灯影判定：死在影区的敌人金币 +30%。
                int reward = killReward;
                bool inShadow = LampController.Instance != null
                    && !LampController.Instance.IsInLight(transform.position);
                if (inShadow)
                {
                    reward = Mathf.RoundToInt(killReward * LampController.Instance.ShadowRewardMultiplier);
                    Debug.Log("敌人被击杀（影区，金币 +" + reward + "）");
                }
                else
                {
                    Debug.Log("敌人被击杀（金币 +" + reward + "）");
                }

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddGold(reward);
                }
                Destroy(gameObject);
            }
        }
    }
}
