using ThirteenthNight.Field;
using UnityEngine;

namespace ThirteenthNight.Combat
{
    // Switches a fighter between its field look (side sprite, blade drawn in) and its duel look
    // (front or back pose sprites plus a separate blade that can swing in any direction).
    public class FighterRig : MonoBehaviour
    {
        [SerializeField] SpriteBillboard body;
        [SerializeField] BladeRig blade;
        [SerializeField] Texture2D[] duelPoses = new Texture2D[5]; // index by Pose
        [SerializeField] bool isHero;
        [SerializeField] Vector2 guardVec = new Vector2(0.45f, 0.9f);

        public SpriteBillboard Body => body;
        public BladeRig Blade => blade;
        public Vector2 GuardVec => guardVec;
        public Pose CurrentPose { get; private set; } = Pose.Guard;

        Vector2[] Hands => isHero ? PoseLayout.HeroHands : PoseLayout.EnemyHands;

        void Start()
        {
            if (blade != null) blade.gameObject.SetActive(false);
        }

        public void EnterDuel()
        {
            body.SetView(isHero ? SpriteView.Back : SpriteView.Front);
            blade.gameObject.SetActive(true);
            SetPose(Pose.Guard);
            blade.Snap(guardVec);
        }

        public void ExitDuel()
        {
            blade.gameObject.SetActive(false);
            body.SetView(SpriteView.Side);
        }

        public void SetPose(Pose pose)
        {
            CurrentPose = pose;
            var tex = duelPoses[(int)pose];
            if (tex != null) body.SetTexture(tex);
            blade.SetHand(Hands[(int)pose]);
        }

        public void Guard(float duration)
        {
            SetPose(Pose.Guard);
            blade.TweenTo(guardVec, duration);
        }
    }
}
