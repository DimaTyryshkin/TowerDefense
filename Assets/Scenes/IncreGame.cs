using Game.Common;
using Game.Upgrades;
using GamePackages.Audio;
using GamePackages.Core;
using GamePackages.Core.Validation;
using GamePackages.InputSystem;
using NaughtyAttributes;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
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
        List<UpgradeRule> upgradeList;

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

            upgradeList = new();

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


            for (int i = 1; i < addEnemyButtons.Length; i++)
                addEnemyButtons[i].gameObject.SetActive(GetUpgrade(UpgradeName.OpenEnemy, i).IsOpen);

            enemyRule.SpawnNewEnmey(enemyPrefabs[0], (Vector2)firstEnemyPos.position);
            //if (clearEnemy || GetUpgrade(UpgradeName.AmountEnemy, 0).IntValue <= startSpawn)
            //    enemyRule.enemyObjects[0].transform.position = (Vector2)firstEnemyPos.position;

            for (int i = 1; i < startSpawn; i++)
                enemyRule.SpawnNewEnmey(enemyPrefabs[0]);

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
            UpgradeRule AddRule(UpgradeRule rule)
            {
                rule.game = this;
                upgradeList.Add(rule);
                rule.Init();
                return rule;
            }

            Assert.AreEqual(addEnemyButtons.Length, upgrades.GetAll(UpgradeName.AmountEnemy).Length);
            Assert.AreEqual(addEnemyButtons.Length, enemyPrefabs.Length);

            for (int i = 0; i < addEnemyButtons.Length; i++)
            {
                int n = i;
                addEnemyButtons[n].Click += () => ClickBuyEnemy?.Invoke(n);
                AddRule(new UpgradeRule()
                {
                    button = addEnemyButtons[n],
                    upgradeData = GetUpgrade(UpgradeName.AmountEnemy, n),
                    ApplyUpgrade = upgrade =>
                    {
                        if (upgrade.IsOpen)
                            enemyRule.SpawnFlySeeding(enemyPrefabs[n]);

                        //upgradesMenuButton.SetActive(enemyes.Count > enemyesToOpenUpgrades);
                        //bool isOpenUpgrades = addEnemy1Upgrade.Level.level > enemyesToOpenUpgrades;
                        //addDamageButton.gameObject.SetActive(isOpenUpgrades);
                        //addRangeButton.gameObject.SetActive(isOpenUpgrades);
                        //addEnemy2Button.gameObject.SetActive(isOpenUpgrades);
                    }
                });
            }

            if (!clearEnemy)
            {
                for (int enemyIndex = 0; enemyIndex < addEnemyButtons.Length; enemyIndex++)
                {
                    int enemyAmount = upgrades.Get(UpgradeName.AmountEnemy, enemyIndex).IntValue;
                    for (int n = 0; n < enemyAmount; n++)
                        enemyRule.SpawnNewEnmey(enemyPrefabs[enemyIndex]);
                }
            }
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

            foreach (UpgradeRule item in upgradeList)
            {
                item.DrawButton(playerMoney);
            }
        }

        [System.Serializable]
        class UpgradeRule
        {
            public UpgradeButton button;
            public UpgradeData2 upgradeData;
            public IncreGame game;
            public UnityAction<UpgradeData2> ApplyUpgrade;

            public void Init()
            {
                button.Click += () =>
                {
                    if (Keyboard.current.shiftKey.isPressed)
                    {
                        while (game.playerMoney >= upgradeData.IntCost && upgradeData.NotMaxLevel)
                            OnClick();
                    }
                    else
                    {
                        OnClick();
                    }
                };

                button.DrawLabel(upgradeData.GuiName);
            }

            public void DrawAllForEditor()
            {
#if UNITY_EDITOR
                Undo.RegisterCompleteObjectUndo(button, "DrawButton");
                button.DrawLabel(upgradeData.GuiName);
                DrawButton(int.MaxValue);
#endif
            }

            void OnClick()
            {
                game.playerMoney.Value -= upgradeData.IntCost;
                upgradeData.AddLevel();
                CallApplyUpgrade();
            }

            public void CallApplyUpgrade()
            {
                ApplyUpgrade.Invoke(upgradeData);
            }

            public void DrawButton(int playerMomey)
            {
                int cost = upgradeData.IntCost;
                button.Draw(
                    playerMomey >= cost,
                    cost,
                    upgradeData.Level,
                    upgradeData.MaxLevel);
            }
        }
    }
}
