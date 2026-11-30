using GamePackages.Core.Validation;
using NaughtyAttributes;
using System;
using UnityEngine;

namespace IncreGame
{
    public enum EnemyState
    {
        None = 0,
        Main,
        Push,
        PushDeath,
        Hide
    }

    public struct Enemy
    {
        public int type;
        public int startHealth;
        public float radius;
        public int revard;

        [NonSerialized] public Vector2 pos;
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
        public Vector2 pushDir { get; set; }

        static int gorowTrigger = Animator.StringToHash("grow");

        public EnemyState State
        {
            get => state; set
            {
                if (state == value)
                    return;

                if (state == EnemyState.Hide)
                    gameObject.SetActive(true);

                state = value;

                if (value == EnemyState.Hide)
                    gameObject.SetActive(false);


                if (State == EnemyState.Main)
                {
                    flashSprite.SetAmount(0);
                    //spriteRenderer.color = mainColor;
                }

                if (State == EnemyState.Push)
                {
                    flashSprite.SetAmount(1);
                    //spriteRenderer.color = pushColor;
                }

                if (State == EnemyState.PushDeath)
                {
                    flashSprite.SetAmount(1);
                }
            }
        }

        EnemyState state;

        [Button]
        public void ApplyRadius()
        {
            transform.localScale = Vector3.one * (Radius * 2);
        }

        public void ApplySortingOrder()
        {
            flashSprite.SpriteRenderer.sortingOrder = GameUtils.SortingOrderFromY(transform.position.y - radius);
        }

        public void PlayGrow()
        {
            viewAnimator.SetTrigger(gorowTrigger);
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Radius);
        }
#endif 
    }
}
