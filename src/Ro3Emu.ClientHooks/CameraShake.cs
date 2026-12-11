using System;
using UnityEngine;

namespace Ro3Emu.ClientHooks
{
    /// <summary>
    /// Turns the camera shake off (the client has no setting for it). Every combat shake (skill casts in
    /// LC_Skill_Function.TryExecuteSkillCamera, hits in LC_DamageHelper, perform effects in LC_PerformEffect_Mgr.ShakeCamera)
    /// first asks lc_skill_function.IsCameraShakeCD(shakeData) and only dispatches LC_NotifyId.Camera.ShakeCamera when it
    /// is false; the module function is looked up at call time, so answering "on cooldown" always stops them all.
    /// RD_CameraEffect.Shake calls m_kCamera:SetShake directly, so RD_GameCamera.SetShake is made a no-op through the
    /// class table as well (the ShakeCamera event keeps the original it captured at registration, but only the gated
    /// dispatches above reach it). Set RO3EMU_CAMERA_SHAKE=1 to keep the game's shake.
    /// </summary>
    internal static class CameraShake
    {
        public delegate bool IsCdFunction(object shake);
        public delegate void SetShakeMethod(object self, object shake);

        // Kept alive here: Lua holds pushed delegates only weakly through xLua's object pool.
        private static readonly IsCdFunction AlwaysOnCooldown = _ => true;
        private static readonly SetShakeMethod NoShake = (_, __) => { };

        internal static void Install(Obf_R.Obf_ff skillFunction, Obf_R.Obf_ff gameCamera)
        {
            if (Environment.GetEnvironmentVariable("RO3EMU_CAMERA_SHAKE") == "1")
            {
                Debug.Log("[Ro3Emu.CameraShake] kept on (RO3EMU_CAMERA_SHAKE=1)");
                return;
            }
            try
            {
                bool gate = skillFunction?.Obf_RuA<Obf_R.Obf_Ef>("IsCameraShakeCD") != null;
                if (gate) skillFunction.Obf_luA<string, IsCdFunction>("IsCameraShakeCD", AlwaysOnCooldown);
                bool camera = gameCamera?.Obf_RuA<Obf_R.Obf_Ef>("SetShake") != null;
                if (camera) gameCamera.Obf_luA<string, SetShakeMethod>("SetShake", NoShake);
                Debug.Log("[Ro3Emu.CameraShake] off: IsCameraShakeCD " + (gate ? "replaced" : "not found")
                    + ", RD_GameCamera.SetShake " + (camera ? "replaced" : "not found"));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ro3Emu.CameraShake] " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
