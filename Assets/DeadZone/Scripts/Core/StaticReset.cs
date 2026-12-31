using UnityEngine;

namespace DeadZone
{
    // Project memakai "Enter Play Mode Options" tanpa Reload Domain (Play lebih cepat), jadi field static
    // tidak otomatis kosong di antara sesi Play. Semua cache/singleton dikosongkan di sini sebelum game boot,
    // supaya sesi Play kedua dst. tidak memakai objek yang sudah dihancurkan.
    static class StaticReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAll()
        {
            Game.ResetStatics(); AudioManager.ResetStatics(); CameraRig.ResetStatics(); View.ResetStatics();
            Mission.ResetStatics(); Settings.ResetStatics(); HUD.ResetStatics(); UIRoot.ResetStatics();
            PixelText.ResetStatics(); MapUI.ResetStatics(); NavArrow.ResetStatics(); ControlHint.ResetStatics(); MenuKit.ResetStatics(); Art.ResetStatics(); SoldierArt.ResetStatics(); LightKit.ResetStatics();
            Player.ResetStatics(); PlayerBar.ResetStatics(); Enemy.ResetStatics(); Boss.ResetStatics(); BossHazard.ResetStatics(); Survivor.ResetStatics(); LaserSight.ResetStatics();
            Level.ResetStatics(); Siege.ResetStatics(); AirStrike.ResetStatics(); SpawnDoors.ResetStatics(); ShadowKit.ResetStatics(); FarCull.ResetStatics(); CityBuilder.ResetStatics(); CarModel.ResetStatics(); StreetModel.ResetStatics(); CampModel.ResetStatics(); Body3DKit.ResetStatics(); Gun3D.ResetStatics(); Corpse3D.ResetStatics(); Item3D.ResetStatics(); Fire.ResetStatics(); RescueHeli.ResetStatics(); GunTower.ResetStatics(); SearchLight.ResetStatics(); BattleTank.ResetStatics(); Patient.ResetStatics(); Medic.ResetStatics(); PoliceStandoff.ResetStatics(); HospitalWorld.ResetStatics(); HospitalLift.ResetStatics(); StairExit.ResetStatics(); HospitalZone.ResetStatics(); HospitalPower.ResetStatics(); StreetWorld.ResetStatics(); Chapter2Intro.ResetStatics(); Cop.ResetStatics(); Civilian.ResetStatics();
            FX.ResetStatics(); Pickup.ResetStatics(); IntroCutscene.ResetStatics(); RoofScars.ResetStatics(); CutsceneKit.ResetStatics(); MenuWorld.ResetStatics(); PostFX.ResetStatics(); NightVision.ResetStatics();
        }
    }
}
