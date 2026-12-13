using Shigandang.Core;
using Shigandang.Enemy;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务07版（替换任务06版）：防御塔。自动寻找射程内最近的敌人，
    /// 按固定间隔发射追踪子弹。灯影（光内间隔乘 0.8）与符箓
    /// （剑符伤害、疾风符间隔）倍率照常生效。
    /// 本版新增溅射半径 splashRadius：0 = 单体（剑卫），
    /// 大于 0 时子弹命中后对落点周围该半径内所有敌人造成伤害（八卦）。
    /// 两种塔共用这一个脚本，区别只在预制体上的数值。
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

        [Tooltip("溅射半径：0=只打目标一个（剑卫），1.2=打落点周围一圈（八卦）")]
        [SerializeField] private float splashRadius = 0f;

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

            projectileObject.GetComponent<Projectile>().Init(target, finalDamage, splashRadius);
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
