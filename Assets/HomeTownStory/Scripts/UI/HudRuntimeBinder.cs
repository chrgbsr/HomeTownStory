using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using HomeTownStory.Core;
using HomeTownStory.Police;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Guarantees 100% of mobile HUD buttons, hold-to-fire/aim triggers,
    /// minimap taps, phone controls, pause rows, and Court Hearing buttons work
    /// reliably inside Android IL2CPP builds (fixes wiped Editor AddListener delegates!).
    /// Also adds tactile UI click audio feedback to every button press.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class HudRuntimeBinder : MonoBehaviour
    {
        private void Awake()
        {
            EnsureEventSystemInput();

            var safe = transform.Find("SafeArea");
            if (safe == null) return;

            // Keep LookPad strictly behind EVERY button so it never swallows button touches!
            var lookPad = safe.Find("LookPad");
            if (lookPad != null) lookPad.SetAsFirstSibling();

            var hud = GetComponent<MobileHUDController>();
            var phone = GetComponent<PhoneUiController>();
            var minimap = FindFirstObjectByType<MinimapController>(FindObjectsInactive.Include);
            var fullMap = FindFirstObjectByType<FullMapController>(FindObjectsInactive.Include);
            var court = FindFirstObjectByType<CourtCaseSystem>(FindObjectsInactive.Include);

            if (hud != null)
            {
                BindClick(safe, "Btn_JUMP", hud.OnJumpTap);
                BindClick(safe, "Btn_CAM", hud.OnCameraTap);
                BindClick(safe, "Btn_PAUSE", hud.OnTogglePause);
                BindClick(safe, "Btn_TALK", hud.OnTalkTap);

                BindHold(safe, "CombatHUD/Btn_FIRE", hud.OnFireDown, hud.OnFireUp);
                BindHold(safe, "CombatHUD/Btn_AIM", hud.OnAimDown, hud.OnAimUp);
                BindClick(safe, "CombatHUD/Btn_RELOAD", hud.OnReloadTap);
                BindClick(safe, "CombatHUD/WeaponBadge", hud.OnNextWeaponTap);

                BindClick(safe, "VehicleHUD/Btn_HORN", hud.OnHornTap);
                BindClick(safe, "VehicleHUD/Btn_LIGHTS", hud.OnLightsTap);
                BindClick(safe, "VehicleHUD/Btn_FLIP", hud.OnFlipTap);
                BindClick(safe, "VehicleHUD/Btn_EXIT", hud.OnExitVehicleTap);

                BindClick(safe, "MissionBanner/Btn_SKIP", hud.OnSkipMissionTap);
                BindClick(safe, "LetterboxOverlay/TopBar/Btn_SKIP CUTSCENE", hud.OnSkipCutsceneTap);

                BindClick(safe, "PausePanel/Btn_LOW", hud.SetPresetLow);
                BindClick(safe, "PausePanel/Btn_MED", hud.SetPresetMedium);
                BindClick(safe, "PausePanel/Btn_HIGH", hud.SetPresetHigh);
                BindClick(safe, "PausePanel/Btn_AUTO", hud.SetPresetAuto);
                BindClick(safe, "PausePanel/Btn_RESUME", hud.OnTogglePause);

                BindClick(safe, "PausePanel/Phase4EnvRow/Btn_DAY", hud.SetTimeDay);
                BindClick(safe, "PausePanel/Phase4EnvRow/Btn_NIGHT", hud.SetTimeNight);
                BindClick(safe, "PausePanel/Phase4EnvRow/Btn_CLEAR", hud.SetWeatherClear);
                BindClick(safe, "PausePanel/Phase4EnvRow/Btn_RAIN", hud.SetWeatherRain);

                BindClick(safe, "PausePanel/Phase6PoliceRow/Btn_+1 STAR", hud.AddWantedStarTest);
                BindClick(safe, "PausePanel/Phase6PoliceRow/Btn_CLEAR ★", hud.ClearWantedTest);
                BindClick(safe, "PausePanel/Phase6PoliceRow/Btn_ARREST", hud.TriggerArrestTest);

                BindClick(safe, "PausePanel/Phase7SaveRow/Btn_SAVE SLOT 1", hud.OnSaveSlot1);
                BindClick(safe, "PausePanel/Phase7SaveRow/Btn_LOAD SLOT 1", hud.OnLoadSlot1);
            }

            if (minimap != null)
                BindClick(safe, "MinimapCard", minimap.OnMinimapTap);

            if (fullMap != null)
            {
                BindClick(safe, "FullMapPanel/Btn_ZOOM +", fullMap.ZoomIn);
                BindClick(safe, "FullMapPanel/Btn_ZOOM -", fullMap.ZoomOut);
                BindClick(safe, "FullMapPanel/Btn_ROTATE", fullMap.ToggleMinimapRotate);
                BindClick(safe, "FullMapPanel/Btn_CLEAR WP", fullMap.ClearWaypoint);
                BindClick(safe, "FullMapPanel/Btn_CLOSE", fullMap.Close);
            }

            if (phone != null)
            {
                BindClick(safe, "Btn_PHONE", phone.TogglePhone);
                BindClick(safe, "PhonePanel/Btn_DIAL", phone.SubmitCode);
                BindClick(safe, "PhonePanel/Btn_PAISA", phone.QuickPaisa);
                BindClick(safe, "PhonePanel/Btn_FULLHP", phone.QuickFullHealth);
                BindClick(safe, "PhonePanel/Btn_SUPERCAR", phone.QuickSupercar);
                BindClick(safe, "PhonePanel/Btn_HELI", phone.QuickHeli);
                BindClick(safe, "PhonePanel/Btn_BARISH", phone.QuickRain);
                BindClick(safe, "PhonePanel/Btn_SLOWMO", phone.QuickSlowMo);
                BindClick(safe, "PhonePanel/Btn_RADIO: OFF", phone.CycleRadio);
                BindClick(safe, "PhonePanel/Btn_FUNNY JOB", phone.StartFunnyJob);
                BindClick(safe, "PhonePanel/Btn_PIECE", phone.BuildCycle);
                BindClick(safe, "PhonePanel/Btn_ROT 90°", phone.BuildRotate);
                BindClick(safe, "PhonePanel/Btn_PLACE", phone.BuildPlace);
                BindClick(safe, "PhonePanel/Btn_DELETE", phone.BuildDelete);
                BindClick(safe, "PhonePanel/Btn_CLOSE", phone.TogglePhone);
            }

            if (court != null)
            {
                BindClick(safe, "CourtCasePanel/Btn_PAY BAIL", court.OnPayBail);
                BindClick(safe, "CourtCasePanel/Btn_COMMUNITY SVC", court.OnCommunityService);
                BindClick(safe, "CourtCasePanel/Btn_JAIL SKIP (6H)", court.OnJailTimeSkip);
                BindClick(safe, "CourtCasePanel/Btn_LAWYER ₹250", court.OnHireCheapLawyer);
                BindClick(safe, "CourtCasePanel/Btn_LAWYER ₹800", court.OnHireNormalLawyer);
                BindClick(safe, "CourtCasePanel/Btn_EXPERT ₹2000", court.OnHireExpertLawyer);
            }
        }

        private static void EnsureEventSystemInput()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null) return;
            var uiMod = es.GetComponent<InputSystemUIInputModule>();
            if (uiMod != null && uiMod.actionsAsset == null)
                uiMod.AssignDefaultActions();
        }

        private static void BindClick(Transform root, string path, UnityEngine.Events.UnityAction action)
        {
            if (action == null) return;
            var t = root.Find(path);
            if (t == null) return;
            var btn = t.GetComponent<Button>();
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayUiClick();
                action.Invoke();
            });
        }

        private static void BindHold(Transform root, string path, UnityEngine.Events.UnityAction onDown, UnityEngine.Events.UnityAction onUp)
        {
            var t = root.Find(path);
            if (t == null) return;
            var btn = t.GetComponent<Button>();
            if (btn != null) btn.onClick.RemoveAllListeners();

            var et = t.GetComponent<EventTrigger>();
            if (et == null) et = t.gameObject.AddComponent<EventTrigger>();
            et.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ =>
            {
                AudioManager.Instance?.PlayUiClick();
                onDown?.Invoke();
            });
            et.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => onUp?.Invoke());
            et.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => onUp?.Invoke());
            et.triggers.Add(exit);
        }
    }
}
