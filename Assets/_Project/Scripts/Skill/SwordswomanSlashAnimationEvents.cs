using UnityEngine;

namespace EasternFantasy.Skill
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class SwordswomanSlashAnimationEvents : MonoBehaviour
    {
        private SwordswomanSkillCaster caster;
        private SwordswomanDrawingAttack drawingAttack;
        private void Awake()
        {
            caster = GetComponentInParent<SwordswomanSkillCaster>();
            drawingAttack = GetComponentInParent<SwordswomanDrawingAttack>();
        }
        public void DrawingRelease()
        {
            if (drawingAttack != null) drawingAttack.Release();
        }
        public void DashSlashStart()
        {
            if (caster != null) caster.OnDashSlashStart();
        }
        public void DashSlashSweep(int phase)
        {
            if (caster != null) caster.OnDashSlashSweep(phase);
        }
    }
}
