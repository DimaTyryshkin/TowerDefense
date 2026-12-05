using UnityEngine;

namespace IncreGame
{
    struct FlySeeding
    {
        public float t; //TODO t =  F(time, timeStartFly,flyTime )
        public float flyTime;
        public float timeStartFly;
        public Vector2 endPos;
        public Vector2 startPos;

        public Transform view;
        public EnemyObject enemy;
        public bool isActive;

        public void Init(FlySeedlingAnimator common, EnemyObject enemy, Vector2 startPos, Vector2 endPos)
        {
            t = 0;
            isActive = true;
            timeStartFly = Time.time + common.stayTime;
            this.startPos = startPos;
            this.endPos = endPos;
            this.enemy = enemy;

            flyTime = 0.2f + (Vector2.Distance(startPos, endPos) + common.height) / common.flySpeed;
        }

        public bool MoveToTarget(FlySeedlingAnimator common)
        {
            if (Time.time <= timeStartFly)
                t = 0;
            else
                t += Time.deltaTime / flyTime;

            if (t > 1)
            {
                view.position = new Vector3(-1000, -1000, -1000);
                isActive = false;
                return true;
            }
            else
            {
                float t2 = common.tCurve.Evaluate(t);
                Vector2 pos = Vector2.Lerp(startPos, endPos, t2);
                pos.y += common.yCurve.Evaluate(t2) * common.height;
                view.position = pos;

                return false;
            }

        }
    }

    class FlySeedlingAnimator : MonoBehaviour
    {
        public float flySpeed;
        public float stayTime;
        public float height;
        public AnimationCurve yCurve;
        public AnimationCurve tCurve;

        float t;
        float flyTime;
        float timeStartFly;
        EnemyObject enemyPrefab;
        Vector2 endPos;
        Vector2 startPos;
    }
}
