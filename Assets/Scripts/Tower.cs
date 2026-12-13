using Shigandang.Core;
using Shigandang.Enemy;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务06版（替换任务05版）：防御塔。自动寻找射程内最近的敌人，
    /// 按固定间隔发射追踪子弹。
    /// 本版接入灯影：塔在光圈内时开火间隔乘 0.8（攻速 +20%），
    /// 每次开火时实时判定，扩光/熄灯立刻影响下一发。
    /// 本版接入符箓：剑符放大伤害、疾风符缩短间隔，
    /// 倍率存在 TalismanManager，与灯影倍率相乘。
    /// </summary>
    public class Tower : MonoBehaviour
    {
        [Header("攻击")]
        [Tooltip("射程，单位是 Unity 单位")]
        [SerializeField] private float range = 3f;

        [Tooltip("每发子弹的伤害")]
        [SerializeField] private int damage = 10;

        [Tooltip("两次发射之间隔几秒")]
        [SerializeField] private float fireInterval = 0.8f;

        [Header("子弹")]
        [Tooltip("把 Projectile 预制体拖进来")]
        [SerializeField] private GameObject projectilePrefab;

        private float fireTimer;

        private void Update()
        {
            fireTimer -= Time.deltaTime;

            if (fireTimer > 0f)
            {
                return;
            }

            EnemyHealth target = FindNearestEnemyInRange();

            if (target == null)
            {
                return;
            }

            FireAt(target);

            // 灯影判定：塔在光圈内攻速 +20%（间隔乘 0.8）。
            float interval = fireInterval;
            if (LampController.Instance != null && LampController.Instance.IsInLight(transform.position))
            {
                interval *= LampController.Instance.TowerIntervalMultiplier;
            }
            if (TalismanManager.Instance != null)
            {
                interval *= TalismanManager.Instance.IntervalMultiplier;
            }
            fireTimer = interval;
        }

        private EnemyHealth FindNearestEnemyInRange()
        {
            EnemyHealth nearest = null;
            float nearestDistance = range;

            foreach (EnemyHealth enemy in EnemyHealth.ActiveEnemies)
            {
                if (enemy == null || !enemy.IsAlive)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, enemy.transform.position);

                if (distance <= nearestDistance)
                {
                    nearest = enemy;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        private void FireAt(EnemyHealth target)
        {
            if (projectilePrefab == null)
            {
                Debug.LogError("Tower：没有拖入 Projectile Prefab");
                return;
            }

            GameObject projectileObject = Instantiate(
                projectilePrefab,
                transform.position,
                Quaternion.identity);

            // 剑符伤害倍率，至少打 1 点。
            int finalDamage = damage;
            if (TalismanManager.Instance != null)
            {
                finalDamage = Mathf.Max(1,
                    Mathf.RoundToInt(damage * TalismanManager.Instance.DamageMultiplier));
            }

            projectileObject.GetComponent<Projectile>().Init(target, finalDamage);
        }

        // 在 Scene 视图里选中塔时画出射程圈，方便摆位时看覆盖范围。
        // 只在编辑器里显示，游戏运行时看不见。
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
