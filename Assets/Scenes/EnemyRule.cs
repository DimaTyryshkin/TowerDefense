using GamePackages.Audio;
using GamePackages.Core;
using GamePackages.Core.Validation;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Rnd = UnityEngine.Random;

namespace IncreGame
{
    public class EnemyRule : MonoBehaviour
    {
        [SerializeField, IsntNull] Transform cursor;


        [Space]
        [SerializeField] float respawnRange = 2;
        [SerializeField] float offsetToCenter = 0.5f;
        [SerializeField] float woodFlyRange = 1;

        [Header("Push")]
        [SerializeField] float pushTime;
        [SerializeField] float respawnDelay;
        [SerializeField, IsntNull] SoundsSet pushHit;

        [Header("Seeding")]
        [SerializeField, IsntNull] Transform flySeedingPrefab;
        [SerializeField, IsntNull] FlySeedlingAnimator flySeedlingCommon;

        [Header("FlyWood")]
        [SerializeField, IsntNull] Transform flyWoodPrefab;
        [SerializeField, IsntNull] FlySeedlingAnimator flyWoodCommon;

        [Header("FlyMoney")]
        [SerializeField, IsntNull] Transform flyMoneyPrefab;
        [SerializeField, IsntNull] FlyMoneyAnimation flyMoneyCommon;

        [SerializeField, IsntNull] IncreGame game;

        public event UnityAction KillEnemy;


        float radius;
        Vector2 cursorPos;
        Vector2 oldCursorPos;

        DynamicObjectPool pool;
        UpgradeData2[] damageEnemyUpg;


        int enemyCount;
        public int EnemyCount => enemyCount;

        [NonSerialized] public List<EnemyObject> enemyObjects;
        [NonSerialized] public Enemy[] enemyes;
        [NonSerialized] FastPool<FlySeeding> flySeeding;
        [NonSerialized] FastPool<FlySeeding> flyWoods;
        [NonSerialized] FastPool<FlyMoney> flyMoney;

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
                            SpawnFlyWood(pos);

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

                            KillEnemy?.Invoke();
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

            UpdateFlyMoney();
            UpdateFlyWood();
            UpdateFlySeeding();
        }

        public void Init()
        {
            flySeedingPrefab.gameObject.SetActive(false);
            flyWoodPrefab.gameObject.SetActive(false);
            flyMoneyPrefab.gameObject.SetActive(false);

            int capacity = 1024;
            enemyes = new Enemy[capacity];
            enemyObjects = new List<EnemyObject>(capacity);//TODO а зачем это отдельно хранить?
            flySeeding = new FastPool<FlySeeding>(capacity);
            flyWoods = new FastPool<FlySeeding>(capacity);
            flyMoney = new FastPool<FlyMoney>(capacity);

            pool = DynamicObjectPool.GetInst();

            float radius = game.upgrades.GetAll(UpgradeName.Radius).Sum(x => x.Value);
            SetupRange(radius);

            damageEnemyUpg = game.upgrades.GetAll(UpgradeName.DamageEnemy);
            Assert.AreEqual(damageEnemyUpg.Length, game.enemyPrefabs.Length);
        }

        UpgradeData2 GetUpgrade(UpgradeName upgradeName, int number = 0) => game.upgrades.Get(upgradeName, number);

        int GetDamage(Enemy enemy)
        {
            UpgradeData2 upgrade = damageEnemyUpg[enemy.type];
            return enemy.health <= upgrade.IntValue ? enemy.health : 1;
        }

        void SetupRange(float radius)
        {
            this.radius = radius;
            cursor.localScale = Vector3.one * (radius * 2);
        }


        // === Seeding ===
        void UpdateFlySeeding()
        {
            int i = -1;
            foreach (ref var fly in flySeeding.items.AsSpan(0, flySeeding.Count))
            {
                i++;
                if (fly.isActive && fly.MoveToTarget(flySeedlingCommon))
                {
                    SpawnNewEnmey(fly.enemy, fly.endPos);
                    flySeeding.ReturnIndex(i);
                }
            }
        }

        public void SpawnFlySeeding(EnemyObject enemy)
        {
            bool isNew = flySeeding.IsNewIndex(out int index);
            ref FlySeeding fly = ref flySeeding.items[index];

            if (isNew)
            {
                fly.view = Instantiate(flySeedingPrefab, game.buySeedingButtonWorldPoint, Quaternion.identity);
                fly.view.gameObject.SetActive(true);
            }

            var posAndDir = GetPosForEnemy();
            fly.Init(flySeedlingCommon, enemy, game.buySeedingButtonWorldPoint, posAndDir.pos);
        }

        // === FlyWood ===
        void UpdateFlyWood()
        {
            int i = -1;
            foreach (ref var fly in flyWoods.items.AsSpan(0, flyWoods.Count))
            {
                i++;
                if (fly.isActive && fly.MoveToTarget(flyWoodCommon))
                {
                    SpawnFlyMoney(fly.endPos, 1);
                    flyWoods.ReturnIndex(i);
                }
            }
        }

        void SpawnFlyWood(Vector2 pos)
        {
            bool isNew = flyWoods.IsNewIndex(out int index);
            ref FlySeeding fly = ref flyWoods.items[index];

            if (isNew)
            {
                fly.view = Instantiate(flyWoodPrefab, pos, Quaternion.Euler(0, 0, Rnd.Range(0, 360)));
                fly.view.gameObject.SetActive(true);
            }

            fly.Init(flyWoodCommon, null, pos, GetPosForWood(pos));
        }

        static int flyWoodSide = 1;
        Vector2 GetPosForWood(Vector2 treePos)
        {
            //return fieldRect.Clamp(treePos + Random.onUnitCircle * woodFlyRange);

            float dx = Rnd.Range(woodFlyRange * 0.1f, woodFlyRange);
            flyWoodSide *= -1;
            return game.fieldRect.Clamp(treePos + new Vector2(dx * flyWoodSide, -0.3f));
        }


        // === FlyMoney ===
        void UpdateFlyMoney()
        {
            int i = -1;
            foreach (ref var fly in flyMoney.items.AsSpan(0, flyMoney.Count))
            {
                i++;
                if (fly.isActive && fly.MoveToTarget(flyMoneyCommon))
                {
                    game.AddMoney(fly.money);
                    flyMoney.ReturnIndex(i);
                }
            }
        }

        void SpawnFlyMoney(Vector2 pos, int money)
        {
            bool isNew = flyMoney.IsNewIndex(out int index);
            ref FlyMoney fly = ref flyMoney.items[index];

            if (isNew)
            {
                fly.view = Instantiate(flyMoneyPrefab, pos, Quaternion.Euler(0, 0, Rnd.Range(0, 360)));
                fly.view.gameObject.SetActive(true);
            }

            fly.Init(flyMoneyCommon, money, pos, game.moneyWorldPoint);
        }


        // === Enemy ===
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
            enemyObjects[index].gameObject.SetActive(true);
            RespawnEnemy(ref enemyes[index], enemyObjects[index]);
        }

        public void SpawnNewEnmey(EnemyObject prefab, Vector2 pos)
        {
            int index = InstantiateNewEnmey(prefab);
            enemyObjects[index].gameObject.SetActive(true);
            RespawnEnemy(ref enemyes[index], enemyObjects[index], pos);
        }

        int InstantiateNewEnmey(EnemyObject prefab)
        {
            var enemy = Instantiate(prefab);
            enemy.ApplyRadius();
            enemyObjects.Add(enemy);
            enemyCount = enemyObjects.Count;
            Array.Resize(ref enemyes, enemyCount);
            enemyes[enemyCount - 1] = enemy.enemy;
            return enemyCount - 1;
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
