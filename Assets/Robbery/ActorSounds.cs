using UnityEngine;

namespace RobAndRepeat
{
    // Each actor owns its voice sources. Patrol and civilians share the same sight transitions.
    internal sealed class ActorSounds
    {
        readonly AudioSource grunt, suspicion;
        readonly GameObject head;
        readonly Cue gaspCue;
        AudioSource gasp;

        internal ActorSounds(GameObject head, bool femaleVoice)
        {
            this.head = head;
            gaspCue = femaleVoice ? Cue.WomanNpcGasp : Cue.NpcGasp;
            grunt = SpatialSound.Attach(head, femaleVoice ? Cue.WomanHitGrunt : Cue.HitGrunt);
            suspicion = SpatialSound.Attach(head, femaleVoice ? Cue.WomanNpcSuspicion : Cue.NpcSuspicion);
        }

        internal void Listen(ActorVision vision)
        {
            vision.SuspicionStarted += Suspicious;
            vision.Alerted += Alert;
        }

        void Suspicious()
        {
            if (!suspicion.isPlaying && suspicion.clip) suspicion.Play();
        }

        void Alert()
        {
            suspicion.Stop();
            SpatialSound.PlayAlert();
        }

        internal void Gasp()
        {
            suspicion.Stop();
            if (!gasp) gasp = SpatialSound.Attach(head, gaspCue);
            if (gasp.clip) gasp.Play();
        }

        internal void Hit()
        {
            suspicion.Stop();
            if (gasp) gasp.Stop();
            grunt.Stop();
            if (grunt.clip) grunt.Play();
        }
    }

    internal enum Contact { Miss, Solid, Flesh, Kill }

    internal static class CombatSounds
    {
        internal static Cue Equip(WeaponType weapon) => weapon switch
        {
            WeaponType.Pistol => Cue.PistolSwitch,
            WeaponType.Knife => Cue.KnifeSwitch,
            _ => Cue.Silent
        };

        internal static Cue Impact(StrikeKind strike, Contact contact) => (strike, contact) switch
        {
            (StrikeKind.Bullet, Contact.Kill) => Cue.GunKill,
            (StrikeKind.Bullet, _) => Cue.Silent, // Shot and victim grunt already cover nonlethal hits.
            (_, Contact.Kill) => Cue.BackstabKill,
            (_, Contact.Flesh) => Cue.KnifeHit,
            (_, Contact.Solid) => Cue.MeleeContact,
            _ => Cue.KnifeMiss
        };

        internal static Cue Surface(BulletSurface surface) => surface switch
        {
            BulletSurface.Metal => Cue.ImpactMetal,
            BulletSurface.Glass => Cue.ImpactGlass,
            BulletSurface.Wood => Cue.ImpactWood,
            _ => Cue.ImpactConcrete
        };

        internal static void Hit(ActorSounds voice, StrikeKind strike, Vector3 point, bool killed)
        {
            voice.Hit();
            SpatialSound.PlayAt(Impact(strike, killed ? Contact.Kill : Contact.Flesh), point);
        }
    }
}
