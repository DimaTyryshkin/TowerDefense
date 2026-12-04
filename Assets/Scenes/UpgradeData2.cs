using Game.Common;
using GamePackages.Core;
using GamePackages.Core.Validation;
using NaughtyAttributes;
using UnityEngine;
using System;



#if UNITY_EDITOR
using UnityEditor;
#endif

namespace IncreGame
{
    public enum UpgradeName
    {
        Default = -1,
        None = 0,
        TruckCapacity = 1,
        Radius = 2,
        OpenEnemy = 3,
        AmountEnemy = 4,
        DamageEnemy = 5
    }

    [CreateAssetMenu]
    public class UpgradeData2 : ScriptableObject
    {
        public UpgradeName UpgradeName;
        public int UpgradeNumber;
        [SerializeField] int maxLevel;
        [SerializeField] bool openFromStart;

        [SerializeField] string guiName;
        [SerializeField, ShowAssetPreview, IsntNull] Sprite sprite;

        [Header("Cost")]
        [SerializeField] int startCost;
        [SerializeField, ShowIf(nameof(ManyLevels))] int lastCost;

        [Header("Value")]
        [SerializeField] float startValue;
        [SerializeField] float lastValue;


        public string GuiName => guiName;
        public bool OpenFromStart => openFromStart;
        public Sprite Sprite => sprite;

        public float Value { get; private set; }
        public float Cost { get; private set; }
        public int IntValue { get; private set; }
        public bool IsOpen => lvl > 0;
        public bool IsMaxLevel => lvl == maxLevel;
        public int IntCost;

        public int MaxLevel => maxLevel;
        public bool NotMaxLevel => lvl < maxLevel || maxLevel == 0;
        public bool ManyLevels => maxLevel != 1;

        [NonSerialized] string thisName;
        [NonSerialized] int lvl;

        public int Level
        {
            get //2.5 %
            {
                return lvl;
            }
            set
            {
                if (lvl == value)
                    return;

                lvl = value;
                GameFactory.Data.upgrades[thisName] = lvl;
                UpdateValues(lvl);
            }
        }

        public void Init()
        {
            thisName = name;
            lvl = GameFactory.Data.upgrades.GetOrDefault(thisName, 0);
            UpdateValues(lvl);
        }

        void UpdateValues(int level)
        {
            Value = GetValue(level);
            IntValue = Mathf.FloorToInt(Value);

            Cost = GetCost(level);
            IntCost = Mathf.FloorToInt(Cost);
        }


        public void AddLevel()
        {
            Level++;
        }

        [Button]
        public void ResetLevet()
        {
            //GameFactory.Data.upgrades[name] = 1;
            Level = 0;
        }

        [Button]
        public void SetOne() => Level = 1;

        [Button]
        public void AddOne() => Level++;

        [Button]
        public void LogLevel() => Debug.Log(Level);

        public float GetValue(int level)
        {
            if (maxLevel == 0)
                return startValue;

            //return ((lastValue - startValue) / (maxLevel - 1)) * (level - 1) + startValue; // Линейный рост от Lvl1
            return ((float)(lastValue - startValue) / maxLevel) * level + startValue; // Линейный рост от Lvl0
        }

        public int GetCostSum(int level)
        {
            float sum = 0;
            for (int i = 0; i < level; i++)
                sum += GetCost(i);

            return Mathf.FloorToInt(sum);
        }

        public int GetCost(int level)
        {
            if (maxLevel == 0)
                return startCost;

            // return ((lastCost - startCost) / (maxLevel - 1)) * (level - 1) + startCost; // Линейный рост от Lvl1
            float cost = ((float)(lastCost - startCost) / maxLevel) * level + startCost; // Линейный рост от Lvl0
            return Mathf.FloorToInt(cost); ;
        }

        [Button]
        public void Rename()
        {
# if UNITY_EDITOR
            string newName = $"{ObjectNameFroUpgrade()}Upgrade";
            AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(this), newName);
            thisName = null;
            ResetLevet();
#endif
        }

        public string ObjectNameFroUpgrade() => $"{UpgradeName}{(UpgradeNumber >= 0 ? UpgradeNumber.ToString("00") : string.Empty)}";

        [ShowNativeProperty] float Cost0 => GetCost(0);
        [ShowNativeProperty] float Cost1 => GetCost(1);
        [ShowNativeProperty] float CostLast => GetCost(maxLevel - 1);
        [ShowNativeProperty] float CostSum => GetCostSum(maxLevel);
        [ShowNativeProperty] float Value0 => GetValue(0);
        [ShowNativeProperty] float Value1 => GetValue(1);
        [ShowNativeProperty] float ValueLast => GetValue(maxLevel);
        [ShowNativeProperty] float ActualLevel => Level;
    }
}
