using UnityEngine;

namespace IronReliquary.Gameplay
{
    public struct MechCommandFrame
    {
        public Vector2 MoveInput;         // x = strafe (-1..1), y = forward (-1..1)
        public Vector3 WorldAimPoint;     // converged world-space point weapons track
        public float DesiredCameraYaw;    // horizontal reference yaw for WASD movement
        public bool WantsBoost;
        public bool WantsDash;
        public Vector2 DashDirection;     // local x/z relative to movement yaw
        public bool WantsHover;
        public bool FireLeftArm;
        public bool FireRightArm;
        public bool FireCarapace;
        public bool TriggerAbility;
        public bool WantsManualVent;
    }

    /// <summary>
    /// Shared input abstraction implemented by both PlayerInputDriver and BotAIDriver
    /// so all 14 mechs obey identical locomotion, weapon, heat, and shield rules.
    /// Ready for a future Android TouchInputDriver implementation.
    /// </summary>
    public interface IMechInputSource
    {
        MechCommandFrame SampleCommand(float dt);
    }
}
