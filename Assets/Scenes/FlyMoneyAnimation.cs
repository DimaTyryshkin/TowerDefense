using UnityEngine;

namespace IncreGame
{
    struct FlyMoney
    {
        public float t;
        public int money;
        public float flyTime;
        public Vector2 endPos;
        public Vector2 startPos;
        public Transform view;
        public bool isActive;

        public void Init(FlyMoneyAnimation common, int money, Vector2 startPos, Vector2 endPos)
        {
            t = 0;
            isActive = true;
            this.startPos = startPos;
            this.endPos = endPos;
            this.money = money;
            flyTime = Vector2.Distance(startPos, endPos) / common.flySpeed;
        }

        public bool MoveToTarget(FlyMoneyAnimation common)
        {
            t += Time.deltaTime / flyTime;
            if (t > 1)
            {
                isActive = false;
                return true;
            }
            else
            {
                view.position = Vector2.Lerp(startPos, endPos, common.flyMoneyAnimationCurve.Evaluate(t));
                return false;
            }
        }
    }

    class FlyMoneyAnimation : MonoBehaviour
    {
        public float flySpeed;
        public AnimationCurve flyMoneyAnimationCurve;
    }
}
