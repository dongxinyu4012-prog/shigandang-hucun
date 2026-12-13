using UnityEngine;

namespace Shigandang.Core
{
    /// <summary>
    /// 任务05新增：《石敢当护村》的招牌系统——灯影机制。
    /// 场景中央一盏长明灯，光圈内塔攻速 +20%；
    /// 光圈外是影区，敌人移速 +15%，但被击杀时金币 +30%。
    /// 玩家可以花金币添油扩光，也可以免费熄灯缩小光圈引怪赚钱。
    /// 本脚本挂在 Lamp 物体上，用单例让塔和敌人随时查询
    /// “我现在在不在光里”（IsInLight）。
    /// 任务06新增 AddRadiusPermanent()，供油灯符永久扩光。
    /// </summary>
    public class LampController : MonoBehaviour
    {
        public static LampController Instance { get; private set; }

        [Header("光圈半径")]
        [Tooltip("开局光圈半径，单位是 Unity 单位")]
        [SerializeField] private float startRadius = 3.5f;

        [Tooltip("熄灯能缩到的最小半径")]
        [SerializeField] private float minRadius = 1.5f;

        [Tooltip("添油能扩到的最大半径")]
        [SerializeField] private float maxRadius = 5.5f;

        [Tooltip("每次添油/熄灯半径变化多少")]
        [SerializeField] private float radiusStep = 0.8f;

        [Header("添油花费")]
        [Tooltip("添油扩光一次花多少金币（熄灯免费）")]
        [SerializeField] private int expandCost = 30;

        [Header("灯影数值")]
        [Tooltip("光圈内塔的开火间隔倍率，0.8 表示间隔变短、攻速 +20%")]
        [SerializeField] private float towerIntervalMultiplier = 0.8f;

        [Tooltip("影区敌人移速倍率，1.15 表示快 15%")]
        [SerializeField] private float shadowSpeedMultiplier = 1.15f;

        [Tooltip("影区击杀金币倍率，1.3 表示多 30%（10 金币变 13）")]
        [SerializeField] private float shadowRewardMultiplier = 1.3f;

        [Header("光圈视觉")]
        [Tooltip("把 Lamp 下面的 LightCircle 物体拖进来，半径变化时它会跟着缩放")]
        [SerializeField] private Transform lightCircle;

        private float currentRadius;

        public float CurrentRadius => currentRadius;
        public float TowerIntervalMultiplier => towerIntervalMultiplier;
        public float ShadowSpeedMultiplier => shadowSpeedMultiplier;
        public float ShadowRewardMultiplier => shadowRewardMultiplier;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("LampController：场景里有多个 Lamp，只保留第一个");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            currentRadius = startRadius;
            RefreshVisual();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// 判断某个位置在不在光圈内。塔开火、敌人移动、敌人被击杀时
        /// 都会调用它，所以半径一变，效果立刻实时生效。
        /// 只比水平面距离（忽略 Z），2D 游戏这样就够了。
        /// </summary>
        public bool IsInLight(Vector3 position)
        {
            float dx = position.x - transform.position.x;
            float dy = position.y - transform.position.y;
            float distance = Mathf.Sqrt(dx * dx + dy * dy);
            return distance <= currentRadius;
        }

        /// <summary>添油扩光按钮调用：花金币，半径变大。</summary>
        public void ExpandLight()
        {
            if (currentRadius >= maxRadius - 0.001f)
            {
                Debug.Log("灯影：光圈已经最大了（半径 " + currentRadius.ToString("0.0") + "），不用再添油");
                return;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogError("LampController：场景里没有 GameManager，无法扣金币");
                return;
            }

            // TrySpendGold 钱不够会返回 false 并打印「金币不足」提示。
            if (!GameManager.Instance.TrySpendGold(expandCost))
            {
                return;
            }

            currentRadius = Mathf.Min(maxRadius, currentRadius + radiusStep);
            RefreshVisual();
            Debug.Log("灯影：添油扩光，花费 " + expandCost + " 金币，光圈半径变为 " + currentRadius.ToString("0.0"));
        }

        /// <summary>熄灯引怪按钮调用：免费，半径变小，影区变大。</summary>
        public void ShrinkLight()
        {
            if (currentRadius <= minRadius + 0.001f)
            {
                Debug.Log("灯影：光圈已经最小了（半径 " + currentRadius.ToString("0.0") + "），再熄灯就全黑了");
                return;
            }

            currentRadius = Mathf.Max(minRadius, currentRadius - radiusStep);
            RefreshVisual();
            Debug.Log("灯影：熄灯引怪，光圈半径变为 " + currentRadius.ToString("0.0") + "，影区敌人更快但掉钱更多");
        }

        /// <summary>
        /// 油灯符调用：光圈半径永久增加，不花金币，
        /// 但仍受 maxRadius 上限约束（和添油共用同一个上限）。
        /// </summary>
        public void AddRadiusPermanent(float amount)
        {
            currentRadius = Mathf.Min(maxRadius, currentRadius + amount);
            RefreshVisual();
            Debug.Log("灯影：油灯符生效，光圈半径变为 " + currentRadius.ToString("0.0"));
        }

        // Circle 精灵默认直径 1 个单位，所以缩放 = 半径 × 2（直径）。
        private void RefreshVisual()
        {
            if (lightCircle == null)
            {
                Debug.LogWarning("LampController：Light Circle 槽是空的，光圈视觉不会随半径缩放");
                return;
            }

            float diameter = currentRadius * 2f;
            lightCircle.localScale = new Vector3(diameter, diameter, 1f);
        }
    }
}
