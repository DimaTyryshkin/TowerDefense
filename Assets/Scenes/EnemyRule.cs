using GamePackages.Audio;
using GamePackages.Core;
using GamePackages.Core.Validation;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.InputSystem;
using Rnd = UnityEngine.Random;

namespace IncreGame
{
    public class EnemyRule : MonoBehaviour
    {
        [SerializeField, IsntNull] Transform cursor;

        [SerializeField] float woodRadius;
        [SerializeField, IsntNull] GameObject woodPrefab;
        [SerializeField, IsntNull] FlySeedlingAnimator woodFlyPrefab;

        [Space]
        [SerializeField] float respawnRange = 2;
        [SerializeField] float offsetToCenter = 0.5f;
        [SerializeField] float woodFlyRange = 1;

        [Header("Push")]
        [SerializeField] float pushTime;
        [SerializeField] float pushSpeed;
        [SerializeField] float respawnDelay;
        [SerializeField, IsntNull] SoundsSet pushHit;

        [Header("FlyMoney")]
        [SerializeField, IsntNull] Transform moneyGuiPoint;
        [SerializeField, IsntNull] FlyMoneyAnimation moneyInFlyPrefab;

        [Header("Seeding")]
        //[SerializeField, IsntNull] int seedingCost1cost;
        [SerializeField, IsntNull] RectTransform seedingSpawn;
        [SerializeField, IsntNull] FlySeedlingAnimator flySeedlingAnimator;

        [SerializeField, IsntNull] IncreGame game;

        int flyWoodSide = 1;
        float radius;
        Vector2 cursorPos;
        Vector2 oldCursorPos;

        DynamicObjectPool pool;
        List<SpriteRenderer> woods;
        UpgradeData2[] damageEnemyUpg;


        int enemyCount;
        [NonSerialized] public List<EnemyObject> enemyObjects;
        [NonSerialized] public Enemy[] enemyes;

        void LateUpdate()
        {
            if (game.isPause)
                return;

            //if (guiHit.IsGuiUnderPointer)
            //    return;

            oldCursorPos = cursorPos;
            Vector2 mousePos = Mouse.current.position.ReadValue();
            cursorPos = game.gameCamera.ScreenPointToWorldPointOnPlane(mousePos, Plaine.XY);
            cursor.position = cursorPos;
        }

        void Update()
        {
            // getTransform 5 %
            // getPosition 1.1 %
            // pool.Get 3.7 %
            // AppSounds.Play; // 4.6 %

            if (game.isPause)
                return;

            float dt = Time.deltaTime;
            float time = Time.time;
            float pushEndTime = time + pushTime;
            float respawnTime = time + respawnDelay;
            Vector2 cursodVelocity = (cursorPos - oldCursorPos) * dt;

            // == Attack ===
            //int maxAttack = attackPeriodUpgrade.IntValue;

            int i = -1;
            foreach (ref var enemy in enemyes.AsSpan(0, enemyCount))
            {
                i++;
                if (enemy.State is EnemyState.Main)
                {
                    Vector2 pos = enemy.position;
                    if (Vector2.Distance(pos, cursorPos) < radius + enemy.Radius)
                    {
                        int hpChange = GetDamage(enemy);

                        // === Летят бревна
                        for (int n = 0; n < hpChange * enemy.Revard; n++)
                        {
                            var newFlyWood = pool.Get(woodFlyPrefab); // 3.7 %
                            newFlyWood.transform.Rotate(0, 0, Rnd.Range(0, 360));
                            newFlyWood.Init(null, pos, GetPosForWood(pos));
                            newFlyWood.gameObject.SetActive(true);
                            newFlyWood.FlyFinish += WoodInFly_Landing;
                        }

                        // === сразу летят деньги
                        //var newFlyMoney = pool.Get(moneyInFlyPrefab);
                        //newFlyMoney.Init(Mathf.RoundToInt(enemy.Revard * hpChange), enemy.transform.position, moneyWorldPoint);
                        //newFlyMoney.gameObject.SetActive(true);
                        //newFlyMoney.FlyFinish += MoneyInFly_FinishFly;

                        AppSounds.Play(pushHit); // 5 %
                        enemy.health -= hpChange;
                        enemy.pushEndTime = pushEndTime;
                        enemy.State = EnemyState.Push;
                        enemyObjects[i].State = EnemyState.Push;
                    }
                }
                else if (enemy.State is EnemyState.Push)
                {
                    if (time > enemy.pushEndTime)
                    {
                        if (enemy.health > 0)
                        {
                            enemyObjects[i].State = EnemyState.Main;
                            enemy.State = EnemyState.Main;
                        }
                        else
                        {
                            enemyObjects[i].State = EnemyState.Hide;
                            enemy.State = EnemyState.Hide;
                            enemy.pushEndTime = respawnTime;
                        }
                    }
                }
                else if (enemy.State is EnemyState.Hide)
                {
                    if (time >= enemy.pushEndTime)
                    {
                        RespawnEnemy(ref enemy, enemyObjects[i]);
                    }
                }
            }

            //UpdateMove(); 

            UpdateWood();
        }

        UpgradeData2 GetUpgrade(UpgradeName upgradeName, int number = 0) => game.upgrades.Get(upgradeName, number);

        int GetDamage(Enemy enemy)
        {
            UpgradeData2 upgrade = damageEnemyUpg[enemy.type];
            return enemy.health <= upgrade.IntValue ? enemy.health : 1;
        }

        public void Init()
        {
            enemyes = new Enemy[512];
            enemyObjects = new();
            woods = new();
            pool = DynamicObjectPool.GetInst();

            float radius = game.upgrades.GetAll(UpgradeName.Radius).Sum(x => x.Value);
            SetupRange(radius);

            damageEnemyUpg = game.upgrades.GetAll(UpgradeName.DamageEnemy);
            Assert.AreEqual(damageEnemyUpg.Length, game.enemyPrefabs.Length);
        }

        void SetupRange(float radius)
        {
            this.radius = radius;
            cursor.localScale = Vector3.one * (radius * 2);
        }

        Vector2 GetPosForWood(Vector2 treePos)
        {
            //return fieldRect.Clamp(treePos + Random.onUnitCircle * woodFlyRange);

            float dx = Rnd.Range(woodFlyRange * 0.1f, woodFlyRange);
            flyWoodSide *= -1;
            return game.fieldRect.Clamp(treePos + new Vector2(dx * flyWoodSide, -0.3f));
        }

        private void MoneyInFly_FinishFly(FlyMoneyAnimation flyMoney)
        {
            game.AddMoney(flyMoney.Money);
            pool.Return(flyMoney.gameObject);
        }

        bool woodDoNotStay => true;
        private void WoodInFly_Landing(FlySeedlingAnimator flyAnimator)
        {
            if (woodDoNotStay)
            {
                var newFlyMoney = pool.Get(moneyInFlyPrefab);
                newFlyMoney.Init(1, flyAnimator.EndPos, game.moneyWorldPoint);
                newFlyMoney.gameObject.SetActive(true);
                newFlyMoney.transform.rotation = flyAnimator.transform.rotation;
                newFlyMoney.FlyFinish += MoneyInFly_FinishFly;
            }
            else
            {
                var wood = GetWoodForRespawn();
                if (!wood)
                    wood = InstantiateNewWood(woodPrefab);

                wood.transform.position = flyAnimator.EndPos;
                wood.sortingOrder = GameUtils.SortingOrderFromY(wood.transform.position.y - woodRadius);
                wood.gameObject.SetActive(true);
            }

            pool.Return(flyAnimator.gameObject);
        }

        public void SpawnSeeding(EnemyObject prefab)
        {
            var posAndDir = GetPosForEnemy();

            var newItem = pool.Get(flySeedlingAnimator);
            newItem.Init(prefab, game.buySeedingButtonWorldPoint, posAndDir.pos);
            //newItem.Init(prefab, GuiHit.GetWorldPoint(seedingSpawn, gameCamera), posAndDir.pos);
            newItem.gameObject.SetActive(true);
            newItem.FlyFinish += Seeding_OnLand;
        }

        void RespawnEnemy(ref Enemy enemy, EnemyObject enemyObject)
        {
            var posAndDir = GetPosForEnemy();
            RespawnEnemy(ref enemy, enemyObject, posAndDir.pos);
        }

        void RespawnEnemy(ref Enemy enemy, EnemyObject enemyObject, Vector2 pos)
        {
            enemy.health = enemy.startHealth;
            enemy.State = EnemyState.Main;
            enemy.position = pos;
            enemyObject.transform.position = pos;
            enemyObject.ApplySortingOrder(pos.y);
            enemyObject.State = EnemyState.Main;
            enemyObject.PlayGrow();
        }

        public void SpawnNewEnmey(EnemyObject prefab)
        {
            int index = InstantiateNewEnmey(prefab);
            RespawnEnemy(ref enemyes[index], enemyObjects[index]);
            enemyObjects[index].gameObject.SetActive(true);
        }

        public void SpawnNewEnmey(EnemyObject prefab, Vector2 pos)
        {
            int index = InstantiateNewEnmey(prefab);
            RespawnEnemy(ref enemyes[index], enemyObjects[index], pos);
            enemyObjects[index].gameObject.SetActive(true);
        }

        private void Seeding_OnLand(FlySeedlingAnimator animator)
        {
            SpawnNewEnmey(animator.EnemyPrefab, animator.EndPos);

            pool.Return(animator.gameObject);
            animator.gameObject.SetActive(false);
        }

        int InstantiateNewEnmey(EnemyObject prefab)
        {
            int index = enemyObjects.Count;
            var enemy = Instantiate(prefab);
            enemy.ApplyRadius();
            enemyObjects.Add(enemy);
            enemyCount = enemyObjects.Count;
            Array.Resize(ref enemyes, enemyCount);
            enemyes[index] = enemy.enemy;
            return index;
        }

        (Vector2 pos, Vector2 dir) GetPosForEnemy()
        {
            Vector2 ClampRectWithBounce(Rect rect, Vector2 p)
            {
                if (p.x < rect.xMin)
                    p.x = rect.xMin + (rect.xMin - p.x);
                if (p.x > rect.xMax)
                    p.x = rect.xMax - (p.x - rect.xMax);
                if (p.y < rect.yMin)
                    p.y = rect.yMin + (rect.yMin - p.y);
                if (p.y > rect.yMax)
                    p.y = rect.yMax - (p.y - rect.yMax);

                return p;
            }

            //Vector2 p1 = new Vector2(fieldRect.xMax, fieldRect.yMin);
            //Vector2 p2 = new Vector2(fieldRect.xMax, fieldRect.yMax);
            //return
            //    (new Vector2(fieldRect.xMax, Rnd.Range(fieldRect.yMin, fieldRect.yMax)),
            //    (new Vector2(-5, 0) + Rnd.onUnitCircle).normalized);

            if (enemyCount > 0)
            {
                int index = 0;
                int offset = Rnd.Range(0, enemyCount);
                for (int i = 0; i < enemyCount; i++)
                {
                    int realIndex = (i + offset) % enemyCount;
                    if (enemyes[realIndex].State == EnemyState.Main)
                    {
                        index = realIndex;
                        break;
                    }
                }

                Vector2 p = enemyes[index].position;
                p -= p.normalized * offsetToCenter;
                p = ClampRectWithBounce(game.fieldRect, p + Rnd.insideUnitCircle * respawnRange);

                return (p, Vector2.zero);
            }

            return (game.fieldRect.RandomPoint(), Vector2.zero);

            // 2 enemy.transform.position = fieldRect.RandomPointOnSide();

        }

        SpriteRenderer InstantiateNewWood(GameObject prefab)
        {
            var item = Instantiate(prefab);
            item.gameObject.SetActive(true);
            woods.Add(item.GetComponent<SpriteRenderer>());
            return item.GetComponent<SpriteRenderer>();
        }

        SpriteRenderer GetWoodForRespawn()
        {
            foreach (var wood in woods)
            {
                if (wood.transform.position.x > 1000)
                    return wood;
            }

            return null;
        }

        void UpdateWood()
        {
            foreach (var wood in woods)
            {
                Vector2 fromCursorToEnemy = (Vector2)wood.transform.position - cursorPos;
                if (fromCursorToEnemy.magnitude < radius + woodRadius)
                {
                    var newFlyMoney = pool.Get(moneyInFlyPrefab);
                    newFlyMoney.Init(1, wood.transform.position, game.moneyWorldPoint);
                    newFlyMoney.gameObject.SetActive(true);
                    newFlyMoney.FlyFinish += MoneyInFly_FinishFly;

                    wood.gameObject.SetActive(false);
                }
            }
        }

        /*UpdateMove
        void UpdateMove()
        {
            foreach (var enemy in enemyes)
            {

                //if (enemy.State == EnemyState.Main)
                //{
                //    Vector2 dirToCustle = custleCenter.position - enemy.transform.position;

                //    if (dirToCustle.magnitude < custleRadius)
                //    {
                //        RespawnEnemy(enemy);
                //    }
                //    else
                //    {
                //        enemy.transform.position += (Vector3)(dirToCustle.normalized * enemySpeed * Time.deltaTime);
                //    }
                //}


                if (enemy.State is EnemyState.Push)
                {
                    enemy.transform.position += (Vector3)(enemy.pushDir * pushSpeed * Time.deltaTime);

                    if (Time.time > enemy.pushEndTime)
                    {
                        //bool isPushOut = !fieldRect.Contains((Vector2)enemy.transform.position);

                        enemy.State = EnemyState.Main;
                    }
                }

                if (enemy.State is EnemyState.PushDeath)
                {
                    if (Time.time > enemy.pushEndTime)
                        KillEnmey(enemy);
                }

                if (enemy.State is EnemyState.Main)
                {
                    enemy.transform.position += (Vector3)(enemy.pushDir * enemySpeed * Time.deltaTime);
                }


                Vector2 p = enemy.transform.position;
                //Vector2 dir = enemy.pushDir;

                // 1 Бесконечное поле 
                //if (p.x < fieldRect.xMin)
                //    p.x = fieldRect.xMax;
                //else if (p.x > fieldRect.xMax)
                //    p.x = fieldRect.xMin;
                //else if (p.y < fieldRect.yMin)
                //    p.y = fieldRect.yMax;
                //else if (p.y > fieldRect.yMax)
                //    p.y = fieldRect.yMin;


                // 2 Респавн 
                //if (p.x < fieldRect.xMin ||
                //    p.x > fieldRect.xMax ||
                //    p.y < fieldRect.yMin ||
                //    p.y > fieldRect.yMax)
                //    RespawnEnemyRandom(enemy); 

                // 3 Отскок от стены

                if (p.x < fieldRect.xMin)
                {
                    enemy.pushDir = Vector2.Reflect(enemy.pushDir, Vector2.right);
                    p.x = fieldRect.xMin;
                }
                else if (p.x > fieldRect.xMax)
                {
                    enemy.pushDir = Vector2.Reflect(enemy.pushDir, Vector2.left);
                    p.x = fieldRect.xMax;
                }
                else if (p.y < fieldRect.yMin)
                {
                    enemy.pushDir = Vector2.Reflect(enemy.pushDir, Vector2.up);
                    p.y = fieldRect.yMin;
                }
                else if (p.y > fieldRect.yMax)
                {
                    enemy.pushDir = Vector2.Reflect(enemy.pushDir, Vector2.down);
                    p.y = fieldRect.yMax;
                }

                enemy.transform.position = p;
            }
        }
        */

    }
}
