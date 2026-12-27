using UnityEngine;

namespace RobAndRepeat
{
    internal struct Footsteps
    {
        AudioSource source;
        float progress;

        internal void ResetStride() => progress = 0;

        internal bool Advance(Transform feet, Vector3 movement, float stepLength, bool sprint = false, float gain = 1f)
        {
            movement.y = 0;
            float distance = movement.magnitude;
            if (distance < .0001f) return false;
            progress += distance / stepLength;
            if (progress < 1f) return false;
            progress %= 1f;
            if (!source) source = SpatialSound.Attach(feet.gameObject, Cue.Footstep);
            if (source.clip) source.PlayOneShot(source.clip, gain * (sprint ? 1.1f : 1f));
            return true;
        }
    }

    internal struct PlayerMotion
    {
        // Scale ground travel only. Jump physics, stamina, perception and action clocks stay in real seconds.
        internal const float FreeRoamMultiplier = 1.25f;
        internal static float SpeedScale(bool freeRoam) => freeRoam ? FreeRoamMultiplier : 1f;

        internal const float WalkSpeed = 3.1f, SprintSpeed = 5.6f;
        internal const float UnarmedSpeed = (WalkSpeed + SprintSpeed) * .5f;
        const float MovementGain=.5f;
        // The counter is 1.09 m tall. Leave 11 cm of clearance at the apex.
        const float JumpHeight = 1.2f, Gravity = 24f;
        const float JumpBuffer = .1f, GroundGrace = .08f;
        float verticalSpeed, jumpRemaining, graceRemaining;
        Footsteps steps;
        AudioSource landing;
        bool jumped;

        internal void ClearJump() => jumpRemaining = 0;

        internal void ResetTravel()
        {
            steps.ResetStride();
            verticalSpeed=jumpRemaining=graceRemaining=0;
            jumped=false;
        }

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
#if UNITY_EDITOR || RR_ALPHA_LEVELS
            // On alpha stair ramps the floor can descend faster than the normal 2 m/s
            // ground bias. Keep the capsule on a walkable 45-degree slope instead of
            // alternating between flight and impact. Leave jumps and free fall alone.
            if (grounded && !jumped && rise<0 && actor && actor.Visiting!=null)
                rise=Mathf.Min(rise,-Mathf.Min(player.stepOffset,horizontal.magnitude*dt));
#endif
            var hits = player.Move(horizontal * dt + Vector3.up * rise);
            if (jumped && player.isGrounded && verticalSpeed <= 0)
            {
                jumped = false;
                steps.ResetStride();
                if (actor) actor.MovementSound(Store.SoundEvent.Landing);
                if (!landing) landing = SpatialSound.Attach(player.gameObject, Cue.JumpLanding);
                if (landing.clip) landing.PlayOneShot(landing.clip,MovementGain);
            }
            else if (!crouched && grounded && player.isGrounded && horizontal.sqrMagnitude > 0)
            {
                bool stepped=steps.Advance(player.transform, player.transform.position - before, sprinting ? 1.55f : 1.2f, sprinting,MovementGain);
                if (stepped && sprinting && actor) actor.MovementSound(Store.SoundEvent.Sprint);
            }
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
            if ((hits & CollisionFlags.Below) != 0 && verticalSpeed < 0) verticalSpeed = -2f;
        }
    }
}
