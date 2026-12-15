using UnityEngine;

public class ScenarioControls : MonoBehaviour
{
    [SerializeField] private StageManager _stages;
    [SerializeField] private bool _enableKeyboard = true;

    public void Configure(StageManager stages)
    {
        _stages = stages;
    }

    private void Awake()
    {
        if (_stages == null) _stages = FindFirstObjectByType<StageManager>();
    }

    private void Update()
    {
        if (!_enableKeyboard || _stages == null) return;
        if (!_stages.IsRunning) return;

#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.nKey.wasPressedThisFrame) _stages.Next();
        if (keyboard.bKey.wasPressedThisFrame) _stages.Previous();
        // R занята XR Device Simulator (переключение режима мыши).
        if (keyboard.f5Key.wasPressedThisFrame) _stages.Restart();
#else
        if (Input.GetKeyDown(KeyCode.N)) _stages.Next();
        if (Input.GetKeyDown(KeyCode.B)) _stages.Previous();
        if (Input.GetKeyDown(KeyCode.F5)) _stages.Restart();
#endif
    }
}
