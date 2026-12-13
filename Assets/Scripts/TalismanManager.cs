using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shigandang.Core
{
    /// <summary>
    /// 任务06新增：波间符箓三选一。
    /// 每波结束（非最后一波）由 EnemySpawner 调用 WaitForChoice()：
    /// 从 6 张符箓里随机抽 3 张不重复的，弹出面板并暂停游戏，
    /// 玩家点选 1 张后应用效果、关闭面板、恢复游戏，
    /// 然后生成器再等 3 秒出下一波。
    /// 全局倍率（塔伤害/塔间隔/敌人移速）也存在这里，
    /// Tower 和 EnemyMover 每次计算时读取，与灯影倍率相乘。
    /// 挂在一个空物体 TalismanManager 上。
    /// </summary>
    public class TalismanManager : MonoBehaviour
    {
        public static TalismanManager Instance { get; private set; }

        [Header("符箓面板（把 Canvas 里的 TalismanPanel 拖进来）")]
        [Tooltip("符箓面板，平时隐藏，每波结束时弹出")]
        [SerializeField] private GameObject talismanPanel;

        [Tooltip("3 个按钮各自子物体 Text，Size 填 3，按左中右顺序拖入")]
        [SerializeField] private Text[] optionTexts;

        // 全局倍率，选到对应符箓时叠乘。塔和敌人实时读取。
        public float DamageMultiplier { get; private set; } = 1f;        // 剑符
        public float IntervalMultiplier { get; private set; } = 1f;      // 疾风符（越小越快）
        public float EnemySpeedMultiplier { get; private set; } = 1f;    // 镇妖符

        // 符箓池：名字 + 效果说明。顺序和 Apply 里的编号对应。
        private static readonly string[] TalismanNames =
        {
            "剑符", "疾风符", "金蟾符", "回春符", "油灯符", "镇妖符"
        };

        private static readonly string[] TalismanDescriptions =
        {
            "全塔伤害 +20%",
            "全塔攻速 +15%",
            "立即获得 60 金币",
            "生命 +2",
            "光圈半径永久 +0.5",
            "全体敌人移速 -10%"
        };

        private readonly int[] currentOptions = new int[3];
        private bool waitingForChoice;
        private bool choiceMade;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("TalismanManager：场景里有多个 TalismanManager，只保留第一个");
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            // 开局先藏好面板，哪怕编辑时忘了取消勾选也不会挡画面。
            if (talismanPanel != null)
            {
                talismanPanel.SetActive(false);
            }

            // 游戏结束时藏起面板，避免和结算面板叠在一起。
            // 这里只藏面板，不动 timeScale（结算暂停由 GameManager 管）。
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded += HidePanel;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameEnded -= HidePanel;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HidePanel()
        {
            waitingForChoice = false;
            if (talismanPanel != null)
            {
                talismanPanel.SetActive(false);
            }
        }

        /// <summary>
        /// EnemySpawner 在每波结束（非最后一波）时调用并等待它完成。
        /// 弹出三选一面板、暂停游戏，玩家选完才返回。
        /// 面板引用没拖好时直接跳过选择，绝不把游戏卡死在暂停里。
        /// </summary>
        public IEnumerator WaitForChoice()
        {
            if (talismanPanel == null || optionTexts == null || optionTexts.Length < 3
                || optionTexts[0] == null || optionTexts[1] == null || optionTexts[2] == null)
            {
                Debug.LogWarning("TalismanManager：面板或按钮文字没拖全，本波跳过符箓选择");
                yield break;
            }

            DrawThreeOptions();

            for (int i = 0; i < 3; i++)
            {
                int id = currentOptions[i];
                optionTexts[i].text = TalismanNames[id] + "\n" + TalismanDescriptions[id];
            }

            choiceMade = false;
            waitingForChoice = true;
            talismanPanel.SetActive(true);
            Time.timeScale = 0f;
            Debug.Log("符箓：选择一张符箓");

            // timeScale=0 时 WaitForSeconds 不走，所以用逐帧等待。
            // 按钮点击不受 timeScale 影响，照常能点。
            while (!choiceMade)
            {
                yield return null;
            }

            waitingForChoice = false;
            talismanPanel.SetActive(false);

            // 恢复游戏。万一选择期间游戏已结束，就不恢复，
            // 让结算面板保持暂停（重开时 GameFlow 会改回 1）。
            if (GameManager.Instance == null || !GameManager.Instance.IsGameEnded)
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// 3 个按钮的 OnClick 分别绑这个方法，参数填 0、1、2（左中右）。
        /// </summary>
        public void Choose(int slot)
        {
            if (!waitingForChoice || choiceMade)
            {
                return;
            }

            if (slot < 0 || slot >= 3)
            {
                Debug.LogWarning("TalismanManager：Choose 参数应为 0、1 或 2，收到 " + slot);
                return;
            }

            Apply(currentOptions[slot]);
            choiceMade = true;
        }

        // 从 6 张里随机抽 3 张不重复的（洗牌后取前 3）。
        private void DrawThreeOptions()
        {
            List<int> pool = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int temp = pool[i];
                pool[i] = pool[j];
                pool[j] = temp;
            }

            for (int i = 0; i < 3; i++)
            {
                currentOptions[i] = pool[i];
            }
        }

        private void Apply(int id)
        {
            switch (id)
            {
                case 0: // 剑符
                    DamageMultiplier *= 1.2f;
                    Debug.Log("符箓：选择了剑符，全塔伤害 +20%（当前伤害倍率 x"
                        + DamageMultiplier.ToString("0.00") + "）");
                    break;
                case 1: // 疾风符：攻速 +15% = 开火间隔除以 1.15
                    IntervalMultiplier /= 1.15f;
                    Debug.Log("符箓：选择了疾风符，全塔攻速 +15%（当前间隔倍率 x"
                        + IntervalMultiplier.ToString("0.00") + "）");
                    break;
                case 2: // 金蟾符
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddGold(60);
                    }
                    Debug.Log("符箓：选择了金蟾符，金币 +60");
                    break;
                case 3: // 回春符
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddLives(2);
                    }
                    Debug.Log("符箓：选择了回春符，生命 +2");
                    break;
                case 4: // 油灯符
                    if (LampController.Instance != null)
                    {
                        LampController.Instance.AddRadiusPermanent(0.5f);
                    }
                    Debug.Log("符箓：选择了油灯符，光圈半径永久 +0.5");
                    break;
                case 5: // 镇妖符
                    EnemySpeedMultiplier *= 0.9f;
                    Debug.Log("符箓：选择了镇妖符，全体敌人移速 -10%（当前敌速倍率 x"
                        + EnemySpeedMultiplier.ToString("0.00") + "）");
                    break;
            }
        }
    }
}
