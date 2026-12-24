using UnityEngine;
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("RobAndRepeat.Tests")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("RobAndRepeat.PlayMode")]

namespace RobAndRepeat
{
    // Names match repo-owned Resources/Audio clips. Never serialize these values into saves.
    internal enum Cue
    {
        Silent,
        IbuprofenBottleOpen, IbuprofenBottleDrop, AdrenalineInjection, AdrenalineActivation, AdrenalineSyringeDrop,
        ItemPickup, DuffleFull, OfficeDoorOpen, SafeDoorOpen, RegisterOpen, TypewriterReturn,
        Footstep, JumpLanding, HitGrunt, NpcSuspicion, NpcGasp,
        PistolSwitch, PistolDryFire, PistolShot, BulletWhiz, PistolReload, CasingDrop, KnifeSwitch, KnifeMiss,
        ImpactGlass, ImpactMetal, ImpactWood, ImpactConcrete,
        KnifeHit, BackstabKill, MeleeContact, GunKill,
        MenuClick, PlayerAlert, PhoneDial, BuildingAlarm, BustedPolice, HeatSiren, HeatCleared,
        TaserAim, TaserFire, TaserStun, LockDigit, LockCodeSuccess, LockpickBreak,
        LockpickPin, LockpickTurn, LockpickSuccess,
        GarageMusic, CornerStoreMusic, MissionBendMusic, MissionBendSolo, ExitEmpty, ExitWithCash, JewelryLoot, JewelryDrop,
        PlayerImpact, PlayerPain, PlayerHeartbeat,
        WomanHitGrunt, WomanNpcSuspicion, WomanNpcGasp, ShoeSqueak, ClothRustle, StaffKeyPickup, KeycardAccess, CanHandling, PlasticWrap, GlassBottle, ElectronicPart, PaperDocument, OpenContainer, TradeComplete, TradeDenied, MissionComplete, TrackerActivation, TrackerPlacement, SecurityBypass
    }

    internal enum AudioRoute { World, Hud, Music }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class AudioCatalog
    {
        internal static AudioRoute Route(this Cue cue) => cue switch
        {
            Cue.GarageMusic or Cue.CornerStoreMusic or Cue.MissionBendMusic or Cue.MissionBendSolo or Cue.ExitEmpty or Cue.ExitWithCash => AudioRoute.Music,
            Cue.TradeComplete or Cue.TradeDenied or Cue.MissionComplete or Cue.IbuprofenBottleOpen or Cue.AdrenalineInjection or Cue.AdrenalineActivation or
            Cue.PlayerPain or Cue.PlayerImpact or Cue.PlayerHeartbeat or Cue.PistolDryFire or Cue.MenuClick or Cue.PlayerAlert or Cue.PhoneDial or Cue.BuildingAlarm or Cue.BustedPolice
                or Cue.HeatSiren or Cue.HeatCleared or Cue.GunKill or Cue.TaserAim or Cue.TaserFire
                or Cue.TaserStun or Cue.LockDigit or Cue.LockCodeSuccess or Cue.LockpickBreak
                or Cue.LockpickPin or Cue.LockpickTurn or Cue.LockpickSuccess => AudioRoute.Hud,
            _ => AudioRoute.World
        };

        internal static bool Loops(this Cue cue) => cue is Cue.PlayerHeartbeat or Cue.PhoneDial or Cue.TaserStun
            or Cue.JewelryLoot or Cue.LockpickTurn or Cue.GarageMusic or Cue.CornerStoreMusic or Cue.MissionBendMusic or Cue.MissionBendSolo;

        internal static float Range(this Cue cue) => cue == Cue.PistolShot ? 24f : 8f;

        internal static float Gain(this Cue cue) => cue switch
        {
            Cue.BulletWhiz => .55f,
            Cue.PlayerImpact => .1f,
            Cue.PlayerHeartbeat => .35f,
            Cue.Footstep => .1f,
            Cue.ShoeSqueak => .12f,
            Cue.ClothRustle => .28f,
            Cue.JumpLanding => .8f,
            Cue.ImpactGlass or Cue.ImpactMetal or Cue.ImpactWood => .65f,
            Cue.CasingDrop => .45f,
            Cue.KnifeMiss or Cue.RegisterOpen or Cue.ExitEmpty => .9f,
            Cue.BuildingAlarm or Cue.SafeDoorOpen => .75f,
            Cue.TaserAim or Cue.TaserFire => .55f,
            Cue.TaserStun => .11f,
            Cue.PlayerAlert => .85f,
            Cue.LockpickBreak => .35f,
            Cue.LockDigit => .5f,
            Cue.ExitWithCash => 1.2f,
            _ => 1f
        };

        static readonly System.Collections.Generic.Dictionary<Cue, AudioClip> clips = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetClips() => clips.Clear();

        internal static AudioClip Clip(this Cue cue)
        {
            if (cue == Cue.Silent) return null;
            if (clips.TryGetValue(cue, out var clip) && clip) return clip;
            clip = Resources.Load<AudioClip>("Audio/" + cue);
            if (!clip) Debug.LogError($"Missing audio clip for {cue}");
            else clips[cue] = clip;
            return clip;
        }
    }
}
