using System.Collections.Generic;
using Shigandang.Core;
using Shigandang.Enemy;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务09版（替换任务07版）：防御塔，三种塔共用这一个脚本，
    /// 区别只在预制体上的数值。
    /// - 剑卫：单体高伤（splashRadius = 0）。
    /// - 八卦：范围溅射（splashRadius = 1.6）。
    /// - 令牌：增益辅助（isSupport = true），自己不攻击，
    ///   光环半径 2.8 内的友方塔攻速 +25%；多座令牌不叠加，
    ///   只取最强的一座。光环倍率与灯影、符箓倍率相乘。
    /// 本版新增：塔注册表 ActiveTowers（仿敌人名单）、
    /// 点击塔弹升级面板、塔升级（最高 3 级，每级伤害 +40%，
    /// 令牌光环 25% → 35% → 45%，费用 = 建造价 × 0.8）。
    /// 注意：点击塔需要预制体上有 Collider2D（Box Collider 2D）。
    /// </summary>
    public class Tower : MonoBehaviour
    {
        /// <summary>场上所有塔的注册表，令牌光环靠它找友方塔。</summary>
        public static readonly List<Tower> ActiveTowers = new List<Tower>();

        [Header("身份")]
        [Tooltip("塔的名字，升级面板上显示，如 剑卫 / 八卦 / 令牌")]
        [SerializeField] private string towerName = "剑卫";

        [Tooltip("建造价格，升级费用 = 这个价格 × 0.8")]
        [SerializeField] private int buildCost = 50;

        [Header("攻击")]
        [Tooltip("射程，单位是 Unity 单位")]
        [SerializeField] private float range = 3f;

        [Tooltip("每发子弹的伤害（1 级基础值，升级后每级 +40%）")]
        [SerializeField] private int damage = 10;

        [Tooltip("两次发射之间隔几秒")]
        [SerializeField] private float fireInterval = 0.8f;

        [Tooltip("溅射半径：0=只打目标一个（剑卫），1.6=打落点周围一圈（八卦）")]
        [SerializeField] private float splashRadius = 0f;

        [Header("令牌光环（只有令牌塔勾 Is Support）")]
        [Tooltip("勾上后这座塔不攻击，改为给光环内的友方塔加攻速")]
        [SerializeField] private bool isSupport = false;

        [Tooltip("光环半径")]
        [SerializeField] private float auraRadius = 2.8f;

        [Tooltip("1 级光环攻速加成，0.25 = +25%（每升一级再 +10 个百分点）")]
        [SerializeField] private float auraBonus = 0.25f;

        [Header("子弹")]
        [Tooltip("把 Projectile 预制体拖进来（令牌塔不用拖）")]
        [SerializeField] private GameObject projectilePrefab;

        private const int MaxLevel = 3;

        private int level = 1;
        private float fireTimer;
        private SpriteRenderer spriteRenderer;

        public string TowerName => towerName;
        public bool IsSupport => isSupport;
        public int Level => level;
        public bool IsMaxLevel => level >= MaxLevel;
        public float AuraRadius => auraRadius;

        /// <summary>升级费用 = 建造价 × 0.8（剑卫 40 / 八卦 64 / 令牌 56）。</summary>
        public int UpgradeCost => Mathf.RoundToInt(buildCost * 0.8f);

        /// <summary>当前等级的单发伤害（不含符箓倍率）：每级 +40%。</summary>
        public int CurrentDamage =>
            Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Pow(1.4f, level - 1)));

        /// <summary>下一级的单发伤害（满级时等于当前）。</summary>
        public int NextLevelDamage =>
            Mathf.Max(1, Mathf.RoundToInt(damage * Mathf.Pow(1.4f, Mathf.Min(level, MaxLevel - 1))));

        /// <summary>当前等级的光环攻速加成：25% → 35% → 45%。</summary>
        public float CurrentAuraBonus => auraBonus + 0.1f * (level - 1);

        /// <summary>下一级的光环攻速加成（满级时等于当前）。</summary>
        public float NextLevelAuraBonus =>
            auraBonus + 0.1f * Mathf.Min(level, MaxLevel - 1);

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (!ActiveTowers.Contains(this))
            {
                ActiveTowers.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveTowers.Remove(this);
        }

        private void Update()
        {
            // 令牌塔不攻击，只提供光环。
            if (isSupport)
            {
                return;
            }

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

            // 间隔倍率连乘：灯影（光内 ×0.8）× 疾风符 × 令牌光环。
            float interval = fireInterval;
            if (LampController.Instance != null && LampController.Instance.IsInLight(transform.position))
            {
                interval *= LampController.Instance.TowerIntervalMultiplier;
            }
            if (TalismanManager.Instance != null)
            {
                interval *= TalismanManager.Instance.IntervalMultiplier;
            }
            // 光环攻速 +25% = 间隔除以 1.25。
            interval /= 1f + StrongestAuraBonus();
            fireTimer = interval;
        }

        /// <summary>
        /// 自己受到的最强令牌光环加成（不叠加，只取最高的一座）。
        /// 没有令牌罩着时返回 0。
        /// </summary>
        private float StrongestAuraBonus()
        {
            float strongest = 0f;

            foreach (Tower tower in ActiveTowers)
            {
                if (tower == null || tower == this || !tower.isSupport)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, tower.transform.position);
                if (distance <= tower.auraRadius && tower.CurrentAuraBonus > strongest)
                {
                    strongest = tower.CurrentAuraBonus;
                }
            }

            return strongest;
        }

        /// <summary>光环半径内有几座友方攻击塔（建成令牌时打印用）。</summary>
        public int CountAlliesInAura()
        {
            int count = 0;

            foreach (Tower tower in ActiveTowers)
            {
                if (tower == null || tower == this || tower.isSupport)
                {
                    continue;
                }

                if (Vector3.Distance(transform.position, tower.transform.position) <= auraRadius)
                {
                    count++;
                }
            }

            return count;
        }

        // 点击已建好的塔：弹升级面板（需要预制体上有 Collider2D）。
        private void OnMouseDown()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
            {
                return;
            }

            if (BuildMenu.Instance != null)
            {
                BuildMenu.Instance.OpenUpgradeFor(this);
            }
            else
            {
                Debug.LogError("Tower：场景里没有 BuildMenu，升级面板打不开");
            }
        }

        /// <summary>
        /// 尝试升级：满级或金币不足时打印提示、不扣钱，返回 false。
        /// 成功时扣费、等级 +1、塔变大 15%、颜色变深 15%。
        /// </summary>
        public bool TryUpgrade()
        {
            if (IsMaxLevel)
            {
                Debug.Log(towerName + "已经满级（Lv" + MaxLevel + "），不能再升了");
                return false;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogError("Tower：场景里没有 GameManager");
                return false;
            }

            // 先扣钱，扣成功才升级。钱不够 TrySpendGold 会打印提示。
            if (!GameManager.Instance.TrySpendGold(UpgradeCost))
            {
                return false;
            }

            level++;

            // 升级的外观反馈：变大一圈、颜色深一档，一眼能看出等级。
            transform.localScale *= 1.15f;
            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.r *= 0.85f;
                color.g *= 0.85f;
                color.b *= 0.85f;
                spriteRenderer.color = color;
            }

            if (isSupport)
            {
                Debug.Log(towerName + "升级到 Lv" + level
                    + "，光环攻速 +" + Mathf.RoundToInt(CurrentAuraBonus * 100f) + "%");
            }
            else
            {
                Debug.Log(towerName + "升级到 Lv" + level + "，伤害 " + CurrentDamage);
            }

            return true;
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

            // 等级伤害再乘剑符倍率，至少打 1 点。
            int finalDamage = CurrentDamage;
            if (TalismanManager.Instance != null)
            {
                finalDamage = Mathf.Max(1,
                    Mathf.RoundToInt(CurrentDamage * TalismanManager.Instance.DamageMultiplier));
            }

            projectileObject.GetComponent<Projectile>().Init(target, finalDamage, splashRadius);
        }

        // 在 Scene 视图里选中塔时画圈：攻击塔画射程，令牌画光环。
        // 只在编辑器里显示，游戏运行时看不见。
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isSupport ? Color.yellow : Color.cyan;
            Gizmos.DrawWireSphere(transform.position, isSupport ? auraRadius : range);
        }
    }
}
