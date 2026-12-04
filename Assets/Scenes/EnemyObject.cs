using GamePackages.Core.Validation;
using NaughtyAttributes;
using System;
using UnityEngine;

namespace IncreGame
{
    public enum EnemyState : byte
    {
        None = 0,
        Main,
        Push,
        PushDeath,
        Hide
    }

    [Serializable]
    public struct Enemy
    {
        public int type;
        public int startHealth;//TODO
        public float Radius;//TODO
        public int Revard; //TODO
        [NonSerialized] public Vector2 position;
        [NonSerialized] public int health;
        [NonSerialized] public float pushEndTime;
        [NonSerialized] public EnemyState State;
    }

    public class EnemyObject : MonoBehaviour
    {
        public Enemy enemy;

        [SerializeField] int type;
        [SerializeField] int startHealth;
        [SerializeField] float radius;
        [SerializeField] int revard;
        [SerializeField] Color mainColor;
        [SerializeField] Color pushColor;
        [SerializeField] Color deathColor;
        [SerializeField, IsntNull] Animator viewAnimator;
        [SerializeField, IsntNull] FlashSprite flashSprite;

        public int Type => type;
        public int StartHealth => startHealth;
        public float Radius => radius;
        public int Revard => revard;

        public int health { get; set; }
        public float pushEndTime { get; set; }

        static int gorowTrigger = Animator.StringToHash("grow");

        [NonSerialized] EnemyState state;
        public EnemyState State
        {
            get => state; set
            {
                if (state == value)
                    return;

                if (state == EnemyState.Hide)
                    gameObject.SetActive(true);

                if (value == EnemyState.Hide)
                    gameObject.SetActive(false);

                if (value == EnemyState.Main)
                {
                    flashSprite.SetAmount(0);
                    //spriteRenderer.color = mainColor;
                }

                if (value == EnemyState.Push)
                {
                    flashSprite.SetAmount(1);
                    //spriteRenderer.color = pushColor;
                }

                if (value == EnemyState.PushDeath)
                {
                    flashSprite.SetAmount(1);
                }

                state = value;
            }
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
#endif

        [Button]
        public void ApplyRadius()
        {
            transform.localScale = Vector3.one * (Radius * 2);
        }

        public void ApplySortingOrder(float y)
        {
            flashSprite.SpriteRenderer.sortingOrder = GameUtils.SortingOrderFromY(y - radius);
        }

        public void PlayGrow()
        {
            viewAnimator.SetTrigger(gorowTrigger);
        }


    }
}
