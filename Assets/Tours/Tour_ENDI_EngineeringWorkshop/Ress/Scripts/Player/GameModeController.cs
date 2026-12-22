using System;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.UI;

public enum GameMode
{
    NotSelected,
    Vr,
    Desktop
}

/// <summary>
/// Стартовый выбор режима: VR-контроллеры или обычное управление с ПК.
/// До выбора режима сценарий не запускается, XR Device Simulator выключен,
/// поэтому меню можно нажать лучом контроллера или мышью. После выбора режима
/// показывается обучающий видеоролик, а по его окончании (или по кнопке
/// «Пропустить») запускается этап S01.
/// </summary>
[DefaultExecutionOrder(-50)]
public class GameModeController : MonoBehaviour
{
    [SerializeField] private StageManager _stages;
    [SerializeField] private Canvas _menuCanvas;
    [SerializeField] private GameObject _simulator;
    [SerializeField] private GameObject[] _xrObjects = Array.Empty<GameObject>();
    [SerializeField] private XRInputModalityManager _modality;
    [SerializeField] private DesktopPlayerController _desktopPlayer;
    [SerializeField] private DesktopInteractor _desktopInteractor;
    [SerializeField] private XRUIInputModule _uiInput;
    [SerializeField] private IntroVideoController _introVideo;

    public GameMode Mode { get; private set; } = GameMode.NotSelected;
    public bool HasSelectedMode => Mode != GameMode.NotSelected;

    public void Configure(StageManager stages, Canvas menuCanvas, GameObject simulator,
        GameObject[] xrObjects, XRInputModalityManager modality, DesktopPlayerController desktopPlayer,
        DesktopInteractor desktopInteractor, XRUIInputModule uiInput, IntroVideoController introVideo)
    {
        _stages = stages;
        _menuCanvas = menuCanvas;
        _simulator = simulator;
        _xrObjects = xrObjects ?? Array.Empty<GameObject>();
        _modality = modality;
        _desktopPlayer = desktopPlayer;
        _desktopInteractor = desktopInteractor;
        _uiInput = uiInput;
        _introVideo = introVideo;
    }

    private void Awake()
    {
        if (_stages == null) _stages = FindFirstObjectByType<StageManager>();
        if (_uiInput == null) _uiInput = FindFirstObjectByType<XRUIInputModule>();

        if (_menuCanvas != null) _menuCanvas.gameObject.SetActive(true);
        if (_simulator != null) _simulator.SetActive(false);
        if (_desktopPlayer != null) _desktopPlayer.enabled = false;
        if (_desktopInteractor != null) _desktopInteractor.enabled = false;
        if (_introVideo != null) _introVideo.gameObject.SetActive(false);

        if (_uiInput != null)
        {
            _uiInput.enableXRInput = true;
            _uiInput.enableMouseInput = true;
            _uiInput.enableTouchInput = true;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void SelectVr() => Apply(GameMode.Vr);

    public void SelectDesktop() => Apply(GameMode.Desktop);

    private void Apply(GameMode mode)
    {
        if (Mode != GameMode.NotSelected)
        {
            Debug.LogWarning($"[GameMode] Режим уже выбран: {Mode}", this);
            return;
        }

        Mode = mode;
        bool vr = mode == GameMode.Vr;

        bool useSimulator = ShouldUseSimulator(vr);

        if (_menuCanvas != null) _menuCanvas.gameObject.SetActive(false);
        if (_simulator != null) _simulator.SetActive(useSimulator);

        if (_xrObjects != null)
            foreach (var obj in _xrObjects)
                if (obj != null) obj.SetActive(vr);

        if (_modality != null) _modality.enabled = vr;
        if (_desktopPlayer != null) _desktopPlayer.enabled = !vr;
        if (_desktopInteractor != null) _desktopInteractor.enabled = !vr;

        if (_uiInput != null)
        {
            _uiInput.enableXRInput = vr;
            // После выбора режима мышь в UI обрабатывает только DesktopInteractor
            // (в режиме ПК), иначе одно нажатие срабатывало бы дважды.
            _uiInput.enableMouseInput = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Debug.Log(vr
            ? (useSimulator
                ? "[GameMode] Выбран режим VR-контроллеров (XR Device Simulator включён)."
                : "[GameMode] Выбран режим VR-контроллеров (OpenXR, реальные контроллеры).")
            : "[GameMode] Выбран режим ПК: WASD, обзор — ПКМ, взаимодействие — ЛКМ.", this);

        if (_introVideo != null)
        {
            Debug.Log("[GameMode] Показан обучающий видеоролик перед стартом сценария.", this);
            _introVideo.Play(BeginScenario);
        }
        else
        {
            BeginScenario();
        }
    }

    /// <summary>
    /// XR Device Simulator нужен только в редакторе и только когда нет активной VR-гарнитуры:
    /// в сборке с OpenXR он добавлял бы виртуальные устройства и конфликтовал с реальными контроллерами.
    /// </summary>
    private static bool ShouldUseSimulator(bool vr)
    {
        if (!vr) return false;
#if UNITY_EDITOR
        return !XRSettings.isDeviceActive;
#else
        return false;
#endif
    }

    private void BeginScenario()
    {
        if (_stages != null)
        {
            _stages.GoTo(0);
        }
        else
        {
            Debug.LogError("[GameMode] Не назначен StageManager", this);
        }
    }
}
