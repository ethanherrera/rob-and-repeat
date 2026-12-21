using UnityEngine;

namespace RobAndRepeat
{
    internal struct Footsteps
    {
        AudioSource source;
        float progress;

        internal void ResetStride() => progress = 0;

        internal void Advance(Transform feet, Vector3 movement, float stepLength, bool sprint = false)
        {
            movement.y = 0;
            float distance = movement.magnitude;
            if (distance < .0001f) return;
            progress += distance / stepLength;
            if (progress < 1f) return;
            progress %= 1f;
            if (!source) source = SpatialSound.Attach(feet.gameObject, "Audio/Footstep");
            if (source.clip) source.PlayOneShot(source.clip, sprint ? .11f : .1f);
        }
    }

    internal struct PlayerMotion
    {
        internal const float WalkSpeed = 3.1f, SprintSpeed = 5.6f;
        // The counter is 1.09 m tall. Leave 11 cm of clearance at the apex.
        const float JumpHeight = 1.2f, Gravity = 24f;
        const float JumpBuffer = .1f, GroundGrace = .08f;
        float verticalSpeed, jumpRemaining, graceRemaining;
        Footsteps steps;
        AudioSource landing;
        bool jumped;

        internal void ClearJump() => jumpRemaining = 0;

        internal void Move(CharacterController player, Vector3 horizontal, bool jumpPressed, float dt, Robbery actor,
            bool crouched, bool sprinting)
        {
            if (jumpPressed) jumpRemaining = JumpBuffer;
            if (player.isGrounded && verticalSpeed <= 0)
                graceRemaining = GroundGrace;
            if (jumpRemaining > 0 && graceRemaining > 0)
            {
                if (actor == null || actor.TryStandForJump())
                {
                    jumped = true;
                    verticalSpeed = Mathf.Sqrt(2 * Gravity * JumpHeight);
                    graceRemaining = jumpRemaining = 0;
                }
            }
            graceRemaining = Mathf.Max(0, graceRemaining - dt);
            jumpRemaining = Mathf.Max(0, jumpRemaining - dt);

            // Integrate displacement with the average velocity for this frame.
            float rise = (verticalSpeed - .5f * Gravity * dt) * dt;
            verticalSpeed -= Gravity * dt;
            var before = player.transform.position;
            bool grounded = player.isGrounded;
            var hits = player.Move(horizontal * dt + Vector3.up * rise);
            if (jumped && player.isGrounded && verticalSpeed <= 0)
            {
                jumped = false;
                steps.ResetStride();
                if (!landing) landing = SpatialSound.Attach(player.gameObject, "Audio/JumpLanding");
                if (landing.clip) landing.PlayOneShot(landing.clip, .8f);
            }
            else if (!crouched && grounded && player.isGrounded && horizontal.sqrMagnitude > 0)
                steps.Advance(player.transform, player.transform.position - before, sprinting ? 1.55f : 1.2f, sprinting);
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((hits & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -2f;
        }
    }
}
