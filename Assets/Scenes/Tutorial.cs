using GamePackages.Core.Validation;
using GamePackages.InputSystem;
using UnityEngine;

namespace IncreGame
{
    public class Tutorial : MonoBehaviour
    {
        [SerializeField, IsntNull] RectTransform moveMouseHelp;
        [SerializeField, IsntNull] IncreGame game;
        [SerializeField, IsntNull] Transform mouserTutorialPos;
        [SerializeField, IsntNull] GameObject buyEnemyHelp;


        public void Start()
        {
            buyEnemyHelp.gameObject.SetActive(false);
            moveMouseHelp.gameObject.SetActive(false);
        }

        public void Init()
        {
            Init01();
            Init02();
        }

        void Init01()
        {
            moveMouseHelp.position = GuiHit.WorldPointToCanvasWorldPoint(mouserTutorialPos.position, moveMouseHelp, game.gameCamera);
            moveMouseHelp.gameObject.SetActive(true);
            game.enemyRule.KillEnemy += OnKillEnemy;
        }
        void OnKillEnemy()
        {
            game.enemyRule.KillEnemy -= OnKillEnemy;
            moveMouseHelp.gameObject.SetActive(false);
        }

        UpgradeData2 enemyAmountUpgrade;
        void Init02()
        {
            enemyAmountUpgrade = game.upgrades.Get(UpgradeName.AmountEnemy, 0);
            game.MoneyAdded += OnAddMoney;
            game.ClickBuyEnemy += OnClickBuyEnemy;
        }
        private void OnAddMoney()
        {
            if (enemyAmountUpgrade.GetCostSum(2) < game.Money)
            {
                buyEnemyHelp.gameObject.SetActive(true);
                game.MoneyAdded -= OnAddMoney;
            }
        }
        private void OnClickBuyEnemy(int enemyIndex)
        {
            game.MoneyAdded -= OnAddMoney;
            game.ClickBuyEnemy -= OnClickBuyEnemy;
            buyEnemyHelp.gameObject.SetActive(false);
        }


    }
}
