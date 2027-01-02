using UnityEngine;
using UnityEngine.UI;
using HomeTownStory.Audio;
using HomeTownStory.Building;
using HomeTownStory.Core;
using HomeTownStory.Economy;
using HomeTownStory.Input;

namespace HomeTownStory.UI
{
    /// <summary>
    /// Modern translucent in-game Phone UI:
    /// Cheat Dialpad (all Section 13 codes), Radio Switcher (5 stations),
    /// Funny Side Job launcher, and Grid Plot Builder shortcuts.
    /// </summary>
    public class PhoneUiController : MonoBehaviour
    {
        [SerializeField] private GameObject phonePanel;
        [SerializeField] private InputField codeInput;
        [SerializeField] private Text statusText;
        [SerializeField] private Text radioLabel;

        public void Bind(GameObject panel, InputField input, Text status, Text radio)
        {
            phonePanel = panel;
            codeInput = input;
            statusText = status;
            radioLabel = radio;
            if (phonePanel != null) phonePanel.SetActive(false);
        }

        public void TogglePhone()
        {
            if (phonePanel == null) return;
            bool next = !phonePanel.activeSelf;
            phonePanel.SetActive(next);
            InputManager.Instance?.ResetAllInputs();
        }

        public void SubmitCode()
        {
            if (codeInput == null) return;
            string res = CheatManager.Instance != null ? CheatManager.Instance.ExecuteCode(codeInput.text) : "Cheat manager missing";
            if (statusText != null) statusText.text = res;
        }

        public void RunQuickCheat(string code)
        {
            string res = CheatManager.Instance != null ? CheatManager.Instance.ExecuteCode(code) : "Cheat manager missing";
            if (statusText != null) statusText.text = res;
        }

        public void CycleRadio()
        {
            if (RadioSystem.Instance == null) return;
            string label = RadioSystem.Instance.CycleStation();
            if (radioLabel != null) radioLabel.text = label;
            if (statusText != null) statusText.text = label;
        }

        public void StartFunnyJob()
        {
            SideJobManager.Instance?.StartRandomFunnyJob();
            if (statusText != null && SideJobManager.Instance != null)
                statusText.text = $"Started: {SideJobManager.Instance.ActiveJobName}";
        }

        public void BuildCycle() => PlotBuilderSystem.Instance?.CyclePieceType();
        public void BuildRotate() => PlotBuilderSystem.Instance?.RotatePiece90();
        public void BuildPlace() => PlotBuilderSystem.Instance?.PlaceInFrontOfPlayer();
        public void BuildDelete() => PlotBuilderSystem.Instance?.DeleteLastPiece();

        public void QuickPaisa() => RunQuickCheat("PAISA");
        public void QuickFullHealth() => RunQuickCheat("FULLHEALTH");
        public void QuickSupercar() => RunQuickCheat("SUPERCAR");
        public void QuickHeli() => RunQuickCheat("UDANKHATOLA");
        public void QuickRain() => RunQuickCheat("BARISH");
        public void QuickSlowMo() => RunQuickCheat("SLOWMO");
    }
}
