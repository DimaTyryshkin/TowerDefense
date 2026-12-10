using Game.Common;
using Game.Upgrades;
using GamePackages.Audio;
using GamePackages.Core;
using GamePackages.Core.Validation;
using GamePackages.InputSystem;
using NaughtyAttributes;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace IncreGame
{
    public class IncreGame : MonoBehaviour
    {
        [IsntNull] public Camera gameCamera;
        [IsntNull] public EnemyRule enemyRule;
        [IsntNull] public Tutorial tutorials;
        [SerializeField, IsntNull] GuiHit guiHit;

        [SerializeField, IsntNull] AnimationCurve moneyAnimation;
        [SerializeField, IsntNull] Transform playerMoneyRoot;
        [SerializeField, IsntNull] Transform p1;
        [SerializeField, IsntNull] Transform p2;
        [IsntNull] public Transform firstEnemyPos;
        [SerializeField, IsntNull] UpgradeTree upgradeTree;
        [SerializeField, IsntNull] AppSounds appSounds;

        [Header("Pause")]
        [SerializeField, IsntNull] GameObject pausePanel;
        [SerializeField, IsntNull] Button addMoneyButton;
        [SerializeField, IsntNull] Button restartButton;
        [SerializeField, IsntNull] Button addEnemyButton;
        [Foldout("GUI"), SerializeField, IsntNull] TMP_Text addEnemyText;

        [Header("Enemy")]
        [SerializeField] int startSpawn;

        [IsntNull] public EnemyObject[] enemyPrefabs;

        [IsntNull] public UpgradeCollection upgrades;

        [Foldout("GUI"), SerializeField, IsntNull] TMP_Text truckAmountText;
        [Foldout("GUI"), SerializeField, IsntNull] TMP_Text upgradePointsAmountText;
        [Foldout("GUI"), SerializeField, IsntNull] Button openUpgradeButton;
        [Foldout("GUI"), SerializeField, IsntNull] TMP_Text playerMoneyText;
        [Foldout("GUI"), SerializeField, IsntNull] GameObject leftPanel;
        [Foldout("GUI"), SerializeField, IsntNull] GameObject shopPanel;
        [Foldout("GUI"), SerializeField, IsntNull] GameObject upgradePanel;

        [Foldout("GUI"), SerializeField, IsntNull] GameTimer gameTimer;



        [Header("FlyMoney")]
        [SerializeField, IsntNull] Transform moneyGuiPoint;


        [Header("Seeding")]
        [SerializeField, IsntNull] RectTransform seedingSpawn;


        [Space]
        [SerializeField, IsntNull] DebugSettings debugSettings;
        [SerializeField, IsntNull] SpriteRenderer[] trucks;
        [SerializeField, IsntNull] UpgradeButton[] addEnemyButtons;

        [NonSerialized] public bool isPause;
        [NonSerialized] public Rect fieldRect;
        [NonSerialized] public Vector2 moneyWorldPoint;
        [NonSerialized] public Vector2 buySeedingButtonWorldPoint;

        public event UnityAction<int> ClickBuyEnemy;
        public event UnityAction MoneyAdded;


        BindingValue<int> playerMoney;
        BindingValue<int> truckMoney;
        float moneyAnimationStart;
        UpgradeData2[] amountEnmeyUpgrades;

        static bool ReloadAfterUpgrade { get; set; }
        public int Money => playerMoney;

        IEnumerator Start()
        {
            //playerMoneyText.text = "0";
            //truckAmountText.text = "0";

            if (!ReloadAfterUpgrade)
            {
                gameTimer.ResetStartTime();
                GameFactory.Storage.Clear();
            }

            //

            upgrades.Init();
            amountEnmeyUpgrades = upgrades.GetAll(UpgradeName.AmountEnemy);

            playerMoney.Value = GameFactory.Data.money;
            truckMoney.Value = GameFactory.Data.playerUpgradePoints;
            //canShowUpgradeButton = upgradeTree.allNodes.Any(x => !x.UpgradeData.IsMaxLevel);

            if (debugSettings.openAll)
            {
                foreach (var upg in upgrades.collection)
                {
                    if (upg.UpgradeName == UpgradeName.AmountEnemy)
                        continue;

                    if (upg.MaxLevel > 0)
                        upg.Level = upg.MaxLevel;
                    else
                        upg.SetOne();
                }
            }

            openUpgradeButton.gameObject.SetActive(!clearEnemy);
            openUpgradeButton.animator.enabled = clearEnemy;
            if (clearEnemy)
            {
                foreach (var upg in upgrades.GetAll(UpgradeName.AmountEnemy))
                    upg.ResetLevet();
            }

            enemyPrefabs.AssertSorted(x => x.Type);

            upgradeTree.gameObject.SetActive(false);
            pausePanel.SetActive(false);
            addMoneyButton.onClick.AddListener(AddMoney);
            addEnemyButton.onClick.AddListener(Spaw10Enemy);
            restartButton.onClick.AddListener(() =>
            {
                ReloadAfterUpgrade = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });

            openUpgradeButton.onClick.AddListener(() =>
            {
                GameFactory.Data.money = playerMoney;
                GameFactory.Data.playerUpgradePoints = truckMoney;
                GameFactory.Data.Save();

                isPause = true;
                upgradeTree.UpgradePoints = GameFactory.Data.playerUpgradePoints;
                upgradeTree.Show();
            });

            upgradeTree.Close += () =>
            {
                GameFactory.Data.playerUpgradePoints = upgradeTree.UpgradePoints;
                GameFactory.Data.Save();

                ReloadAfterUpgrade = true;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            };

            fieldRect = new Rect((Vector2)p1.position, (Vector2)(p2.position - p1.position));

            foreach (var enemy in enemyPrefabs)
                enemy.gameObject.SetActive(false);

            leftPanel.SetActive(true);
            shopPanel.SetActive(true);
            upgradePanel.SetActive(false);

            appSounds.Init(new AppAudioAccountData());
            AppSounds.SetAsSceneSound(appSounds);

            //addEnemy1Upgrade.SetLevel(spawnEnemyUpgrade01.IntValue);
            //addEnemy2Upgrade.SetLevel(spawnEnemyUpgrade02.IntValue);
            //addEnemy3Upgrade.SetLevel(spawnEnemyUpgrade03.IntValue);
            //addEnemy4Upgrade.SetLevel(spawnEnemyUpgrade04.IntValue);

            enemyRule.Init();
            SetupRules();
            SetupTruck();

            enemyRule.SpawnNewEnmey(enemyPrefabs[0], (Vector2)firstEnemyPos.position);
            for (int enemyIndex = 0; enemyIndex < addEnemyButtons.Length; enemyIndex++)
            {
                int enemyAmount = upgrades.Get(UpgradeName.AmountEnemy, enemyIndex).IntValue;
                for (int n = enemyRule.EnemyCount; n < enemyAmount; n++)
                    enemyRule.SpawnNewEnmey(enemyPrefabs[enemyIndex]);
            }

            //for (int i = 1; i < startSpawn; i++)
            //    enemyRule.SpawnNewEnmey(enemyPrefabs[0]);

            UpdateGui();

            yield return null;
            GetWorldPositions();

            if (!ReloadAfterUpgrade)
                tutorials.Init();
        }

        [Button]
        void Spaw10Enemy()
        {
            for (int enemyIndex = 0; enemyIndex < enemyPrefabs.Length - 1; enemyIndex++)
                for (int i = 0; i < 10; i++)
                    enemyRule.SpawnNewEnmey(enemyPrefabs[enemyIndex]);

            Debug.Log($"Count={enemyRule.enemyObjects.Count}");
            addEnemyText.text = enemyRule.enemyObjects.Count.ToString();
        }

        private void Update()
        {
            float scale = moneyAnimation.Evaluate(Time.time - moneyAnimationStart);
            playerMoneyRoot.SetLocalScale(new Vector3(scale, scale, scale));

            UpdateGui();
        }


        void GetWorldPositions()
        {
            moneyWorldPoint = GuiHit.GetWorldPoint(moneyGuiPoint, gameCamera);
            buySeedingButtonWorldPoint = GuiHit.GetWorldPoint(seedingSpawn, gameCamera);
        }

        private void LateUpdate()
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                isPause = !isPause;
                pausePanel.SetActive(isPause);
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            GizmosExtension.DrawRect(fieldRect);
        }
#endif


        bool clearEnemy => false;

        UpgradeData2 GetUpgrade(UpgradeName upgradeName, int number = 0) => upgrades.Get(upgradeName, number);

        void SetupRules()
        {
            Assert.AreEqual(addEnemyButtons.Length, upgrades.GetAll(UpgradeName.AmountEnemy).Length);
            Assert.AreEqual(addEnemyButtons.Length, enemyPrefabs.Length);

            for (int i = 0; i < addEnemyButtons.Length; i++)
            {
                UpgradeData2 upgradeData = amountEnmeyUpgrades[i];
                EnemyObject ememyPobect = enemyPrefabs[i];
                UpgradeButton button = addEnemyButtons[i];
                int n = i;
                int nextEnemyIndex = n + 1;

                button.gameObject.SetActive(upgradeData.IsOpen);
                button.DrawLabel(upgradeData.GuiName);
                button.Click += () =>
                {
                    if (Keyboard.current.shiftKey.isPressed)
                    {
                        while (playerMoney >= upgradeData.IntCost && upgradeData.NotMaxLevel)
                        {
                            OnClickBuyEnmey(upgradeData, ememyPobect);
                        }
                    }
                    else
                    {
                        OnClickBuyEnmey(upgradeData, ememyPobect);
                    }

                    bool needOpen = nextEnemyIndex < amountEnmeyUpgrades.Length && !amountEnmeyUpgrades[nextEnemyIndex].IsOpen;
                    if (needOpen)
                        addEnemyButtons[nextEnemyIndex].gameObject.SetActive(true);

                    ClickBuyEnemy?.Invoke(n);
                };
            }
        }

        void OnClickBuyEnmey(UpgradeData2 upgradeData, EnemyObject ememyPobect)
        {
            playerMoney.Value -= upgradeData.IntCost;
            upgradeData.AddLevel();
            enemyRule.SpawnFlySeeding(ememyPobect);
        }

        void SetupTruck()
        {
            UpgradeData2[] upgList = upgrades.GetAll(UpgradeName.OpenEnemy);
            //Assert.AreEqual(trucks.Length, upgList.Length);

            foreach (var item in trucks)
                item.gameObject.SetActive(false);


            bool TrySetTruck(SpriteRenderer truckView, UpgradeData2 upg)
            {
                if (upg.IsOpen)
                {
                    truckView.gameObject.SetActive(true);
                    truckView.sortingOrder = GameUtils.SortingOrderFromMinY(truckView);
                    return true;
                }

                return false;
            }

            for (int i = upgList.Length - 1; i >= 0; i--)
            {
                if (TrySetTruck(trucks[Mathf.Min(i, trucks.Length - 1)], upgList[i]))
                    return;
            }

            throw new Exception($"нет открытых {UpgradeName.TruckCapacity}");
        }

        public void AddMoney(int add)
        {
#if UNITY_EDITOR
            add *= debugSettings.RewadrFactor;
#endif
            //if (playerMoney >= addEnemy1Upgrade.GetSumCost(excessMoneyToOpenShop - 1))
            //    leftPanel.SetActive(true);

            moneyAnimationStart = Time.time;
            playerMoney.Value += add;
            truckMoney.Value += add;
            MoneyAdded?.Invoke();
        }

        [Button]
        void AddMoney()
        {
            AddMoney(10000 / debugSettings.RewadrFactor);
        }

        void UpdateGui()
        {
            if (BindingValue.Changed(ref playerMoney))
                GameUtils.IntToSting(playerMoneyText, playerMoney);

            if (BindingValue.Changed(ref truckMoney))
            {
                GameUtils.IntToSting(truckAmountText, truckMoney);
                GameUtils.IntToSting(upgradePointsAmountText, truckMoney);
            }

            for (int i = 0; i < addEnemyButtons.Length; i++)
            {
                UpgradeData2 upgradeData = amountEnmeyUpgrades[i];
                UpgradeButton button = addEnemyButtons[i];

                button.Draw(
                    playerMoney >= upgradeData.IntCost,
                    upgradeData.IntCost,
                    upgradeData.Level,
                    upgradeData.MaxLevel);
            }
        }
    }
}
