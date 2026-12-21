using UnityEngine;

namespace RobAndRepeat
{
    internal struct PlayerMotion
    {
        internal const float WalkSpeed = 3.1f, SprintSpeed = 5.6f;
        // The counter is 1.09 m tall. Leave 11 cm of clearance at the apex.
        const float JumpHeight = 1.2f, Gravity = 24f;
        const float JumpBuffer = .1f, GroundGrace = .08f;
        float verticalSpeed, jumpRemaining, graceRemaining;

        internal void ClearJump() => jumpRemaining = 0;

        internal void Move(CharacterController player, Vector3 horizontal, bool jumpPressed, float dt, Robbery actor = null)
        {
            if (jumpPressed) jumpRemaining = JumpBuffer;
            if (player.isGrounded && verticalSpeed <= 0)
                graceRemaining = GroundGrace;
            if (jumpRemaining > 0 && graceRemaining > 0)
            {
                if (actor == null || actor.TryStandForJump())
                {
                    verticalSpeed = Mathf.Sqrt(2 * Gravity * JumpHeight);
                    graceRemaining = jumpRemaining = 0;
                }
            }
            graceRemaining = Mathf.Max(0, graceRemaining - dt);
            jumpRemaining = Mathf.Max(0, jumpRemaining - dt);

            // Integrate displacement with the average velocity for this frame.
            float rise = (verticalSpeed - .5f * Gravity * dt) * dt;
            verticalSpeed -= Gravity * dt;
            var hits = player.Move(horizontal * dt + Vector3.up * rise);
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((hits & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -2f;
        }
    }
}
