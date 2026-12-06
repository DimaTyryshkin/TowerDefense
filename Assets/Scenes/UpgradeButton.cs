using GamePackages.Core.Validation;
using NaughtyAttributes;
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace IncreGame
{
    public class UpgradeButton : MonoBehaviour
    {
        [SerializeField, IsntNull] Button button;
        [SerializeField, IsntNull] Image image;
        [SerializeField, IsntNull] GameObject greenBack;
        [SerializeField, IsntNull] GameObject grayBask;
        [SerializeField, IsntNull] GameObject maxLevelPanel;
        [SerializeField, IsntNull] GameObject mainPanel;
        [SerializeField, IsntNull] TMP_Text labelText1;
        [SerializeField, IsntNull] TMP_Text labelText2;
        [SerializeField, IsntNull] TMP_Text costText1;
        [SerializeField, IsntNull] TMP_Text levelText1;
        [SerializeField, IsntNull] TMP_Text levelText2;

        public event UnityAction Click;

        private void Start()
        {
            button.onClick.AddListener(OnClick);
        }

        void OnClick()
        {
            Click?.Invoke();
        }

        public void DrawLabel(string label)
        {
            labelText1.text = label;
            labelText2.text = label;
        }

        public void DrawImage(Sprite sprite)
        {
            image.sprite = sprite;
        }

        BindingValue<int> cost;
        BindingValue<int> level;
        BindingValue<int> maxLevel;
        BindingValue<bool> isMaxLevel;
        BindingValue<bool> canClick;
        BindingValue<bool> notEnought;

        public void Draw(bool available, int costValue, int levelValue, int maxLevelValue)
        {
            cost.Value = costValue;
            level.Value = levelValue;
            maxLevel.Value = maxLevelValue;

            isMaxLevel.Value = level >= maxLevel && maxLevel > 0;
            canClick.Value = !isMaxLevel && available;
            notEnought.Value = !isMaxLevel && !available;

            if (BindingValue.Changed(ref canClick))
            {
                Debug.Log("Changed(canClick)");
                greenBack.SetActive(canClick);
                grayBask.SetActive(!canClick);
                canClick.IsChanged = false;

            }

            if (BindingValue.Changed(ref isMaxLevel))
            {
                Debug.Log("Changed(isMaxLevel)");
                maxLevelPanel.SetActive(isMaxLevel);
                mainPanel.SetActive(!isMaxLevel);
            }

            if (BindingValue.Changed(ref cost))
            {
                Debug.Log("Changed(cost)");
                costText1.text = CostToStr(cost);
            }

            if (BindingValue.Changed(ref level, ref maxLevel))
            {
                Debug.Log("Changed(level,maxLevel)");
                string txt = LevelToStr(level, maxLevel);
                levelText1.text = txt;
                levelText2.text = txt;
            }
        }

        string LevelToStr(int level, int maxLevel) // 4-42%
        {
            if (maxLevel == 0)
                return level.ToString("N0", CultureInfo.InvariantCulture); // 2.7%

            if (level == maxLevel && maxLevel > 0)
                return "MAX";

            return FormattableString.Invariant($"{level:N0}/{maxLevel}");// level.ToString("N0", CultureInfo.InvariantCulture) + "/" + maxLevel; // concat 0-17%
        }

        string CostToStr(int cost) => cost.ToString("N0", CultureInfo.InvariantCulture);

        [Button]
        void DrawMax()
        {
            Draw(true, 5, 2, 2);
        }

        [Button]
        void DrawNotEnought()
        {
            Draw(false, 7, 5, 6);
        }

        [Button]
        void DrawCanBuy()
        {
            Draw(true, 10, 10, 13);
        }
    }
}
